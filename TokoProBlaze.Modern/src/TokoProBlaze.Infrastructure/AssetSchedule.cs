namespace TokoProBlaze.Infrastructure;

/// <summary>Aturan penyusutan satu aset.</summary>
/// <param name="Metode">"GL" garis lurus, "ST" saldo menurun, "TP" tanpa penyusutan.</param>
/// <param name="Posting">"B" per bulan, "T" per tahun.</param>
/// <param name="Tanggal">Tanggal penyusutan 1-31; 32 = akhir bulan.</param>
/// <param name="Dilepas">Tanggal pelepasan; jadwal berhenti di sini.</param>
/// <param name="MulaiBerikutnya">SusutMulai "1": tidak mulai di bulan (atau tahun) perolehan.</param>
public sealed record AssetTerms(
    string Metode, DateTime TglPerolehan, decimal Nilai, int MasaPakai, decimal Persentase, decimal NilaiSisa,
    string Posting, int Tanggal, int Bulan, bool MulaiBerikutnya, DateTime? Dilepas = null);

public sealed record ScheduleLine(int No, DateTime Tgl, decimal Jumlah, decimal Sisa);

/// <summary>Terjemahan fDEPR (modMain): urutan hitung dan pembulatannya sengaja sama.</summary>
public static class AssetSchedule
{
    public static List<ScheduleLine> Build(AssetTerms t)
    {
        var lines = new List<ScheduleLine>();
        if (t.Metode == "TP" || t.MasaPakai <= 0 || t.Nilai <= 0)
        {
            return lines;
        }

        var yearly = t.Posting == "T";
        var bought = t.TglPerolehan.Date;
        DateTime first;
        if (yearly)
        {
            first = Day(t.Tanggal, t.Bulan, bought.Year);
            if (first < bought) first = Day(first.Day, first.Month, first.Year + 1);
            if (t.MulaiBerikutnya && first.Year == bought.Year) first = Day(first.Day, first.Month, first.Year + 1);
        }
        else
        {
            first = Day(t.Tanggal, bought.Month, bought.Year);
            if (first < bought) first = NextMonth(first, first.Day);
            if (t.MulaiBerikutnya && first.Month == bought.Month) first = NextMonth(first, first.Day);
        }

        var released = t.Dilepas?.Date ?? DateTime.MaxValue;
        var previous = first;     // baris terakhir yang ditulis; awalnya bulan mulai
        bool InReleaseMonth() => previous.Year == released.Year && previous.Month == released.Month;
        var buy = bought;
        var last = Day(bought.Day, bought.Month, bought.Year + t.MasaPakai);
        var anchor = new DateTime(first.Year, first.Month, 1);
        var monthly = first;
        var post = DateTime.MinValue;
        var book = t.Nilai;       // nilai buku menurut perhitungan tahunan
        var monthBook = t.Nilai;  // nilai buku menurut baris yang ditulis (bulanan)
        var yearBook = t.Nilai;   // nilai buku menurut baris yang ditulis (tahunan)
        decimal carried = 0, amount = 0;
        var residualBase = Residual(t);
        var no = 0;

        while (post < last && book > t.NilaiSisa)
        {
            if (t.Metode == "GL")
                amount = 100m / t.MasaPakai * (t.Nilai - t.NilaiSisa) / 100;
            else if (t.Metode == "ST")
                amount = (decimal)(1 - Math.Pow((double)(residualBase / t.Nilai), 1.0 / t.MasaPakai)) * book;

            post = t.Tanggal == 32 ? anchor.AddMonths(1).AddDays(-1) : Day(t.Tanggal, anchor.Month, anchor.Year);

            if (book - amount <= t.NilaiSisa)
            {
                amount = book - t.NilaiSisa;
                book = t.NilaiSisa;
            }
            else
            {
                book -= amount;
            }

            if (yearly)
            {
                if (InReleaseMonth() || post > released) return lines;
                var months = (post.Year - buy.Year) * 12 + post.Month - buy.Month;
                if (months == 0) months = 12;
                var cut = Math.Truncate(months * amount / 12);
                var posted = carried + cut;
                carried = amount - cut;
                if (post != released)
                {
                    if (post > last) post = last;
                    if (post >= last || book <= t.NilaiSisa)
                    {
                        posted = yearBook - t.NilaiSisa;
                        book = t.NilaiSisa;
                    }
                }

                if (posted != 0)
                {
                    no++;
                    yearBook -= posted;
                    previous = post;
                    if (posted > 0) lines.Add(new(no, post, posted, yearBook));
                }
            }
            else if (amount != 0)
            {
                var perMonth = Math.Truncate(amount / 12);
                for (var i = 0; i < 12; i++)
                {
                    if (InReleaseMonth() || monthly >= released) return lines;
                    no++;
                    if (no == t.MasaPakai * 12)
                    {
                        perMonth += monthBook - perMonth - t.NilaiSisa;
                        post = last;
                    }

                    monthBook -= perMonth;
                    previous = monthly;
                    if (perMonth > 0) lines.Add(new(no, monthly, perMonth, monthBook));
                    monthly = NextMonth(monthly, t.Tanggal);
                }
            }

            anchor = new DateTime(anchor.Year + 1, anchor.Month, 1);
            buy = new DateTime(buy.Year + 1, buy.Month, 1);
        }

        return lines;
    }

    /// <summary>DoHitungResidu: sisa teoretis, dipakai rumus saldo menurun.</summary>
    private static decimal Residual(AssetTerms t)
    {
        var book = t.Nilai;
        for (var i = 0; i < t.MasaPakai; i++)
        {
            book -= (t.Metode == "GL" ? t.Nilai : book) * t.Persentase / 100;
        }

        return book;
    }

    private static DateTime Day(int day, int month, int year) =>
        new(year, month, Math.Clamp(day, 1, DateTime.DaysInMonth(year, month)));

    private static DateTime NextMonth(DateTime date, int day) =>
        date.Month == 12 ? Day(day, 1, date.Year + 1) : Day(day, date.Month + 1, date.Year);
}

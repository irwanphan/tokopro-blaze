using System.Globalization;
using System.Text.RegularExpressions;

namespace TokoProBlaze.Infrastructure;

public sealed record CheckRow(string C1, string C2, string C3, string C4, string C5, string C6);

public sealed record CheckResult(List<string> Titles, List<CheckRow> Rows);

/// <summary>
/// Menu "Cek Posting" dan "Repair Stok" TokoPro. Query di folder PostingCheck adalah isi Lap_*.qry desktop, tidak diubah.
/// </summary>
public sealed class LegacyMySqlPostingCheck(string connectionString)
{
    private const int MaxStockDays = 31;
    private const int MaxRows = 5000;

    private static readonly Dictionary<string, (string File, (string Column, string Title)[] Columns)> Checks = new()
    {
        ["invalid-calc"] = ("InvalidCalc", [("TipeForm", "Jenis"), ("NoForm", "No Form"), ("TglForm", "Tanggal"), ("sKet", "Keterangan")]),
        ["invalid-stok"] = ("InvalidStok", [("Kode", "Kode"), ("Nama", "Nama Barang"), ("Qty", "Qty"), ("QtyReady", "Qty Ready"), ("HPPQty", "Qty seharusnya"), ("HPPQtyReady", "Ready seharusnya")]),
        ["stok-minus"] = ("StokMinus", [("Tanggal", "Tanggal"), ("Kode", "Kode"), ("Nama", "Nama Barang"), ("QtyMinus", "Qty")]),
        ["invalid-posting"] = ("InvalidPosting", [("TipeForm", "Jenis"), ("NoForm", "No Form"), ("TglForm", "Tanggal"), ("sKet", "Keterangan")]),
        ["dobel-posting"] = ("DobelPosting", [("TipeForm", "Jenis"), ("NoForm", "No Form"), ("KodeBarang", "Kode Barang"), ("KodeGudang", "Gudang"), ("JumlahPosting", "Jumlah"), ("Tabel", "Tabel")]),
    };

    public async Task<CheckResult> RunAsync(string check, DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        if (!Checks.TryGetValue(check, out var definition)) throw new PurchaseRejectedException("Pemeriksaan tidak dikenal.");
        (from, to) = (from.Date, to.Date);
        if (to < from) throw new PurchaseRejectedException("Tanggal sampai sebelum tanggal dari.");

        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var company = await work.Row("SELECT dtStartingPeriod FROM tbumum LIMIT 1");
        var start = Convert.ToDateTime(company!["dtStartingPeriod"], CultureInfo.InvariantCulture);
        // Tanpa filter gudang, bagian [IF_ONLY_KODE1_NOT_NULL:...] dibuang seperti di desktop.
        var sql = Regex.Replace(Load(definition.File), @"\[IF_ONLY_KODE1_NOT_NULL:[^\]]*\]", "").Replace("#STARTINGPERIOD#", Day(start));

        // Query posting dari source ini memakai tabel tbhpp, yang tidak ada di semua database.
        if (sql.Contains("tbhpp", StringComparison.OrdinalIgnoreCase) && await work.Row("SHOW TABLES LIKE 'tbhpp'", []) is null)
        {
            // Dobel Posting punya dua bagian (HPP dan GL); bagian GL tetap bisa dipakai.
            if (check != "dobel-posting")
                throw new PurchaseRejectedException("Query pemeriksaan ini untuk database yang punya tabel HPP; belum bisa dipakai di database ini.");
            sql = sql[(sql.IndexOf("UNION ALL", StringComparison.OrdinalIgnoreCase) + "UNION ALL".Length)..];
        }

        // Seperti desktop, stok minus dihitung per tanggal, satu query tiap hari.
        var days = new List<DateTime> { from };
        if (check == "stok-minus")
        {
            if ((to - from).Days >= MaxStockDays) throw new PurchaseRejectedException($"Stok minus paling banyak {MaxStockDays} hari sekali cek.");
            days = Enumerable.Range(0, (to - from).Days + 1).Select(i => from.AddDays(i)).ToList();
        }

        var rows = new List<CheckRow>();
        foreach (var day in days)
        {
            var query = sql.Replace("#TGLDARI#", Day(day)).Replace("#TGLSAMPAI#", Day(to));
            // Query ini tidak memakai parameter, jadi tanda ":=" dan "@" di dalamnya dibiarkan.
            foreach (var row in await work.Rows(query, []))
            {
                var cells = definition.Columns.Select(c => row.TryGetValue(c.Column, out var value) ? Text(value) : "").ToList();
                // Baris bantu tanpa isi (dari variabel query Invalid Posting) dibuang.
                if (cells.All(c => c == "")) continue;
                while (cells.Count < 6) cells.Add("");
                rows.Add(new CheckRow(cells[0], cells[1], cells[2], cells[3], cells[4], cells[5]));
                if (rows.Count >= MaxRows) break;
            }

            if (rows.Count >= MaxRows) break;
        }

        return new CheckResult(definition.Columns.Select(c => c.Title).ToList(), rows);
    }

    /// <summary>btnRepairStok: stok semua barang dihitung ulang dari transaksinya.</summary>
    public async Task RepairStockAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var company = await work.Row("SELECT SettingLain FROM tbumum LIMIT 1");
        if (Text(company!["SettingLain"]).Contains("Approval", StringComparison.OrdinalIgnoreCase))
        {
            throw new PurchaseRejectedException("Pengaturan Approval belum didukung; pakai TokoPro lama.");
        }

        // Sama dengan desktop. Fungsi fQtyK dihitung per baris, jadi bisa beberapa menit.
        await work.Run("""
            UPDATE tbqty SET Qty=fQtyK(KodeBarang,KodeGudang,'T','9999-12-31'), QtyReady=fQtyK(KodeBarang,KodeGudang,'R','9999-12-31')
            """);
        await work.Run("UPDATE tbumum SET TglReposting='9999-12-31'");
        await work.CommitAsync();
    }

    private static string Load(string name)
    {
        using var stream = typeof(LegacyMySqlPostingCheck).Assembly.GetManifestResourceStream($"PostingCheck.{name}.sql")
            ?? throw new InvalidOperationException($"Query {name} tidak ikut ter-build.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private static string Day(DateTime date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string Text(object value) => value switch
    {
        DBNull => "",
        DateTime date => Day(date),
        byte[] bytes => System.Text.Encoding.UTF8.GetString(bytes),
        _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? "",
    };
}

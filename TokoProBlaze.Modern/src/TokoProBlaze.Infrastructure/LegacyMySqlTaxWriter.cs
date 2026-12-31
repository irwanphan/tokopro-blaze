using System.Globalization;

namespace TokoProBlaze.Infrastructure;

public sealed record TaxPeriod(DateTime Dari, DateTime Sampai);
public sealed record TaxRate(string KodeMU, decimal Kurs);

/// <summary>Kurs Pajak (fKursPajak) dan penyusunan jurnal Bayar Pajak (frmJurnalUmum.BayarPajak).</summary>
public sealed class LegacyMySqlTaxWriter(string connectionString)
{
    private static readonly CultureInfo Id = CultureInfo.GetCultureInfo("id-ID");

    /// <summary>Minggu Senin-Minggu, dari minggu ini mundur sampai awal pembukuan.</summary>
    public async Task<List<TaxPeriod>> PeriodsAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var company = await work.Row("SELECT dtStartingPeriod FROM tbumum LIMIT 1");
        var start = Convert.ToDateTime(company!["dtStartingPeriod"], CultureInfo.InvariantCulture).Date;
        var monday = DateTime.Today.AddDays(-(((int)DateTime.Today.DayOfWeek + 6) % 7));
        var periods = new List<TaxPeriod> { new(monday, monday.AddDays(6)) };
        while (monday >= start)
        {
            monday = monday.AddDays(-7);
            periods.Add(new(monday, monday.AddDays(6)));
        }

        return periods;
    }

    public async Task<List<TaxRate>> RatesAsync(DateTime from, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        return (await work.Rows("""
            SELECT m.Kode, IFNULL(k.KursMU,1) Kurs
            FROM tbmu m LEFT JOIN tbkurspajak k ON m.Kode=k.KodeMU AND k.TglDari=@dari AND k.TglSampai=@sampai
            WHERE m.Kode<>(SELECT IFNULL(KodeMU,'') FROM tbumum LIMIT 1) ORDER BY m.Kode
            """, new() { ["dari"] = from.Date, ["sampai"] = from.Date.AddDays(6) }))
            .Select(r => new TaxRate(Text(r["Kode"]), Number(r["Kurs"]))).ToList();
    }

    public async Task SaveRatesAsync(DateTime from, List<TaxRate> rates, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        if (rates.Count == 0) throw new PurchaseRejectedException("Tidak ada mata uang asing.");
        if (rates.Any(r => r.Kurs <= 0)) throw new PurchaseRejectedException("Kurs harus lebih dari nol.");
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var (first, last) = (from.Date, from.Date.AddDays(6));
        var period = $"{first:dd/MM/yyyy} - {last:dd/MM/yyyy}|";
        foreach (var rate in rates)
        {
            var values = new Dictionary<string, object?> { ["dari"] = first, ["sampai"] = last, ["mu"] = rate.KodeMU, ["kurs"] = rate.Kurs };
            var stored = await work.Row("SELECT KursMU FROM tbkurspajak WHERE KodeMU=@mu AND TglDari=@dari AND TglSampai=@sampai", values);
            await work.Run(stored is null
                ? "INSERT INTO tbkurspajak (TglDari, TglSampai, KodeMU, KursMU) VALUES (@dari, @sampai, @mu, @kurs)"
                : "UPDATE tbkurspajak SET KursMU=@kurs WHERE KodeMU=@mu AND TglDari>=@dari AND TglSampai<=@sampai", values);
            await work.Run("UPDATE tbfakturpajak SET KursPajak=@kurs WHERE TglForm>=@dari AND TglForm<=@sampai AND KodeMU=@mu", values);
            period += $"{rate.KodeMU}={rate.Kurs.ToString("#,##0.########", Id)}; ";
        }

        await work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, 'Kurs Pajak', '', 'KURS', CURDATE(), CURTIME(), @awal, '')
            """, new() { ["user"] = userId, ["komputer"] = workstation, ["awal"] = period.Length > 255 ? period[..255] : period });
        await work.CommitAsync();
    }

    /// <summary>Isi jurnal penyetoran pajak sampai akhir masa; hanya disusun, belum disimpan.</summary>
    public async Task<JournalDraft> PaymentAsync(int year, int month, CancellationToken cancellationToken = default)
    {
        var first = new DateTime(year, month, 1);
        var last = first.AddMonths(1).AddDays(-1);
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);

        const string Open = "WHERE CONCAT(YEAR(TglForm),MID(CONCAT('0',MONTH(TglForm)),-2)) NOT IN (SELECT ThnBln FROM tbtutupbuku WHERE TingkatTutup='1') ";
        var pending = await work.Row($"""
            SELECT TipeForm, NoForm FROM (
              SELECT * FROM (
                (SELECT _latin1'FB' TipeForm, NoForm, TglForm FROM tbfakturbeli {Open} AND bHutangAwal='0')
                UNION ALL (SELECT _latin1'RB' TipeForm, NoForm, TglForm FROM tbreturbeli {Open} AND TB_Teretur IS NOT NULL)
                UNION ALL (SELECT _latin1'FJ' TipeForm, NoForm, TglForm FROM tbfakturjual {Open} AND bPiutangAwal='0' AND Catatan<>'PENDING')
                UNION ALL (SELECT _latin1'RJ' TipeForm, NoForm, TglForm FROM tbreturjual {Open} AND Catatan<>'PENDING')
              ) ttt GROUP BY TipeForm, NoForm
            ) tt1
            WHERE CONCAT(TipeForm,_latin1'/',NoForm) NOT IN (SELECT tbju.NoForm FROM tbju WHERE tbju.NoForm=CONCAT(tt1.TipeForm,_latin1'/',tt1.NoForm) AND tbju.bAuto='1')
               OR CONCAT(TipeForm,_latin1'/',NoForm) IN (SELECT tbju.NoForm FROM tbju WHERE tbju.NoForm=CONCAT(tt1.TipeForm,_latin1'/',tt1.NoForm) AND tbju.Catatan='Perlu posting...' AND tbju.bAuto='1')
            LIMIT 1
            """);
        var name = Id.DateTimeFormat.GetMonthName(month);
        if (pending is not null)
        {
            throw new PurchaseRejectedException(
                $"{name} {year}: ada Faktur/Retur belum posting. Silakan Posting Tutup Buku atau Posting Transaksi Baru.");
        }

        var period = $": Masa Pajak {name} {year}";
        var plain = period.Replace(":", "");
        var settings = await work.Row("SELECT IFNULL(KodeAkunPPNDipungutBendaharawan,'') Dipungut, IFNULL(KodeAkunPPNDibebaskan,'') Bebas FROM tbumum LIMIT 1");
        var ppn = await work.Row("SELECT IFNULL(KodeAkunPajakKeluaran,'') Keluaran, IFNULL(KodeAkunPajakMasukan,'') Masukan FROM tbpajak WHERE Kode LIKE 'PPN%' LIMIT 1");
        var (output, input) = ppn is null ? ("", "") : (Text(ppn["Keluaran"]), Text(ppn["Masukan"]));
        var cash = Text((await work.Row("SELECT Kode FROM tbakun WHERE bRekeningKas='1' ORDER BY Kode LIMIT 1"))?["Kode"] ?? "");
        // Akun induk atau yang tidak ada tidak diisikan, seperti desktop.
        var leaves = (await work.Rows("SELECT Kode FROM tbakun WHERE bMaster='0'"))
            .Select(r => Text(r["Kode"])).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var items = new List<JournalLine>();
        void Add(string account, string note, decimal amount, bool debit)
        {
            if (amount != 0 && leaves.Contains(account))
            {
                items.Add(new JournalLine(account, note, debit ? amount : 0, debit ? 0 : amount));
            }
        }

        async Task<decimal> Balance(string account) => Number((await work.Row("""
            SELECT IFNULL(SUM(i.DebetIDR-i.KreditIDR),0) N FROM tbju j JOIN tbju_item i ON i.NoForm=j.NoForm
            WHERE i.KodeAkun=@akun AND j.TglForm<=@sampai
            """, new() { ["akun"] = account, ["sampai"] = last }))!["N"]);

        var outputTax = 0m;
        foreach (var (account, note) in new[] { (Text(settings!["Dipungut"]), "PPN Dipungut Bendaharawan"), (Text(settings["Bebas"]), "PPN Dibebaskan") })
        {
            var amount = account == "" ? 0 : await Balance(account);
            if (amount <= 0) continue;
            outputTax -= amount;
            Add(output, note + period, amount, true);
            Add(account, note + period, amount, false);
        }

        // Akun pajak selain PPN (PPh): kewajiban disetor, piutang pajak dibebankan.
        var others = await work.Rows("""
            SELECT Akun, Tipe, Biaya FROM (
              SELECT p.KodeAkunPajakKeluaran Akun, a.KodeTipeAkun Tipe, IF(MID(a.KodeTipeAkun,1,2)='01',p.KodeAkunPajakMasukan,'') Biaya
              FROM tbpajak p JOIN tbakun a ON p.KodeAkunPajakKeluaran=a.Kode WHERE p.Kode NOT LIKE 'PPN%' AND a.KodeTipeAkun<'07'
              UNION SELECT p.KodeAkunKredit, a.KodeTipeAkun, IF(MID(a.KodeTipeAkun,1,2)='01',p.KodeAkunPajakMasukan,'')
              FROM tbpajak p JOIN tbakun a ON p.KodeAkunKredit=a.Kode WHERE p.Kode NOT LIKE 'PPN%' AND a.KodeTipeAkun<'07'
              UNION SELECT p.KodeAkunPajakMasukan, a.KodeTipeAkun, IF(MID(a.KodeTipeAkun,1,2)='01',p.KodeAkunPajakMasukan,'')
              FROM tbpajak p JOIN tbakun a ON p.KodeAkunPajakMasukan=a.Kode WHERE p.Kode NOT LIKE 'PPN%' AND a.KodeTipeAkun<'07'
            ) t GROUP BY Akun
            """);
        var withholding = 0m;
        foreach (var other in others)
        {
            var (account, type) = (Text(other["Akun"]), Text(other["Tipe"]));
            var amount = await Balance(account);
            if (amount == 0) continue;
            if (type.StartsWith("03", StringComparison.Ordinal) || type.StartsWith("04", StringComparison.Ordinal))
            {
                Add(account, "Setor PPh" + period, -amount, true);
                withholding -= amount;
            }
            else if (type.StartsWith("01", StringComparison.Ordinal) || type.StartsWith("02", StringComparison.Ordinal))
            {
                Add(Text(other["Biaya"]), "PPh Bendaharawan" + period, amount, true);
                Add(account, "PPh Bendaharawan" + period, amount, false);
            }
        }

        Add(cash, "Setor PPh" + period, withholding, false);

        outputTax -= output == "" ? 0 : await Balance(output);
        // outputTax kini saldo kredit PPN Keluaran dikurangi yang dipungut/dibebaskan.
        if (outputTax > 0) Add(output, "PPN Keluaran" + period, outputTax, true);
        var inputTax = input == "" ? 0 : await Balance(input);
        if (inputTax > 0) Add(input, "PPN Masukan" + period, inputTax, false);

        if (outputTax > inputTax) Add(cash, "Penyerahan PPN" + plain, outputTax - inputTax, false);
        else Add(input, "PPN lebih bayar" + plain, inputTax - outputTax, true);

        if (items.Count == 0) throw new PurchaseRejectedException($"Tidak ada pajak yang perlu disetor sampai {name} {year}.");
        return new JournalDraft("", DateTime.Today, "Penyerahan Pajak" + plain, items);
    }

    private static string Text(object value) => value is DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    private static decimal Number(object value) => value is DBNull ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
}

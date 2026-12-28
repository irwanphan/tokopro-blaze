using System.Globalization;

namespace TokoProBlaze.Infrastructure;

public sealed record AccountOption(string Kode, string Nama);

/// <param name="Penerimaan">Penerimaan Barang yang masih Menunggu pada bulan itu.</param>
public sealed record ClosingMonth(int Bulan, bool SebelumAwal, bool Tutup, int Jurnal, int Penerimaan);
/// <param name="BelumTutup">Bulan paling awal yang belum tutup buku (yyyyMM), kosong kalau tidak ada.</param>
public sealed record ClosingStatus(int Tahun, int TahunAwal, string BelumTutup, string TerakhirTutup, List<ClosingMonth> Bulan);

public sealed record TrialRow(string Kode, string Nama, bool Anak, bool Induk, decimal Debet, decimal Kredit);
public sealed record TrialBalance(List<TrialRow> Rows, decimal TotalDebet, decimal TotalKredit);

public sealed record BalanceRow(string TipeKode, string Tipe, bool Aktiva, string Induk, string Kode, string Nama, decimal Jumlah);
public sealed record BalanceSheet(List<BalanceRow> Rows, decimal TotalAktiva, decimal TotalPasiva);

/// <param name="Jumlah">Kredit dikurangi debet: pendapatan positif, biaya negatif.</param>
public sealed record ProfitRow(string KodeLR, string NamaLR, string Label, string Kode, string Nama, decimal Jumlah);
public sealed record ProfitLoss(List<ProfitRow> Rows);

public sealed record LedgerLine(DateTime? Tanggal, string Ref, string Keterangan, decimal Debet, decimal Kredit, decimal Saldo);
public sealed record LedgerAccount(string Kode, string Nama, decimal SaldoAwal, decimal Debet, decimal Kredit, decimal SaldoAkhir, List<LedgerLine> Lines);
public sealed record Ledger(List<LedgerAccount> Accounts, bool Dipotong);

/// <summary>
/// Laporan akuntansi dari jurnal (tbju), hanya membaca. Rumusnya mengikuti query laporan TokoPro lama
/// (Lap_NeracaSaldo, Lap_Neraca, Lap_LabaRugi, Lap_BukuBesar) tanpa pemisahan cabang.
/// </summary>
public sealed class LegacyMySqlAccountingReports(string connectionString)
{
    private const int LedgerLimit = 5000;

    private sealed record Account(string Kode, string Nama, string Tipe, string NamaTipe, string Normal, bool Induk,
        string KodeLR, string NamaLR, string Label)
    {
        public bool LabaRugi => string.CompareOrdinal(Tipe, "06") >= 0;
    }

    /// <summary>Saldo debet-kredit sebelum periode dan mutasinya selama periode.</summary>
    private sealed record Balance(decimal Before, decimal During)
    {
        public decimal End => Before + During;
    }

    private sealed record Books(List<Account> Accounts, Dictionary<string, Balance> Balances, string LabaBerjalan)
    {
        public Balance Of(string kode) => Balances.GetValueOrDefault(kode) ?? new Balance(0, 0);

        /// <summary>Kode induk akun modal dengan nama tertentu, seperti variabel pada query lama.</summary>
        public string? Equity(Func<string, bool> name) =>
            Accounts.FirstOrDefault(a => a.Tipe == "05" && name(a.Nama.ToUpperInvariant()))?.Kode.Split('.')[0];
    }

    private static bool Under(string kode, string? root) => root is not null && kode.StartsWith(root, StringComparison.OrdinalIgnoreCase);

    public async Task<List<AccountOption>> AccountsAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        return (await work.Rows("SELECT Kode, Nama FROM tbakun ORDER BY Kode"))
            .Select(r => new AccountOption(Text(r["Kode"]), Text(r["Nama"]))).ToList();
    }

    /// <param name="month">0 untuk satu tahun.</param>
    public async Task<TrialBalance> TrialBalanceAsync(int year, int month, CancellationToken cancellationToken = default)
    {
        var from = new DateTime(year, month == 0 ? 1 : month, 1);
        var books = await ReadAsync(from, from.AddMonths(month == 0 ? 12 : 1).AddDays(-1), cancellationToken);
        var prive = books.Equity(n => n.StartsWith("PRIVE"));
        var incomeBefore = books.Accounts.Where(a => a.LabaRugi).Sum(a => books.Of(a.Kode).Before);
        var priveBefore = books.Accounts.Where(a => Under(a.Kode, prive)).Sum(a => books.Of(a.Kode).Before);

        var rows = books.Accounts.Select(a =>
        {
            var balance = books.Of(a.Kode);
            decimal value;
            if (a.Induk)
            {
                var children = books.Accounts.Where(c => c.Kode.StartsWith(a.Kode + ".", StringComparison.OrdinalIgnoreCase));
                value = children.Sum(c => a.LabaRugi ? books.Of(c.Kode).During : books.Of(c.Kode).End);
            }
            else if (a.Kode == books.LabaBerjalan) value = balance.End + incomeBefore + priveBefore;
            else value = a.LabaRugi || Under(a.Kode, prive) ? balance.During : balance.End;

            var debit = a.Normal == "D";
            return new TrialRow(a.Kode, a.Nama, a.Kode.Contains('.'), a.Induk, debit ? value : 0, debit ? 0 : -value);
        }).ToList();
        return new TrialBalance(rows, rows.Where(r => !r.Induk).Sum(r => r.Debet), rows.Where(r => !r.Induk).Sum(r => r.Kredit));
    }

    public async Task<BalanceSheet> BalanceSheetAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var books = await ReadAsync(date, date, cancellationToken);
        var modal = books.Accounts.FirstOrDefault(a => a.Tipe == "05" && !a.Induk && a.Nama.StartsWith("MODAL", StringComparison.OrdinalIgnoreCase))?.Kode;
        var absorbed = new[] { books.Equity(n => n.Contains("PRIVE")), books.Equity(n => n.StartsWith("HIBAH")), books.Equity(n => n.StartsWith("HIST")) };
        bool Absorbed(string kode) => absorbed.Any(root => Under(kode, root));
        var income = -books.Accounts.Where(a => a.LabaRugi).Sum(a => books.Of(a.Kode).End);
        var toModal = -books.Accounts.Where(a => Absorbed(a.Kode)).Sum(a => books.Of(a.Kode).End);
        var names = books.Accounts.ToDictionary(a => a.Kode, a => a.Nama, StringComparer.OrdinalIgnoreCase);

        var rows = books.Accounts
            .Where(a => !a.LabaRugi && !a.Induk && !Absorbed(a.Kode))
            .Select(a =>
            {
                var assets = a.Tipe is "01" or "02";
                var value = (assets ? 1 : -1) * books.Of(a.Kode).End;
                if (a.Kode == books.LabaBerjalan) value += income;
                if (a.Kode == modal) value += toModal;
                var parent = a.Kode.Contains('.') ? names.GetValueOrDefault(a.Kode.Split('.')[0], "") : "";
                return new BalanceRow(a.Tipe, a.NamaTipe, assets, parent, a.Kode, a.Nama, value);
            })
            .Where(r => r.Jumlah != 0)
            .OrderBy(r => r.TipeKode, StringComparer.Ordinal).ThenBy(r => r.Kode, StringComparer.OrdinalIgnoreCase)
            .ToList();
        return new BalanceSheet(rows, rows.Where(r => r.Aktiva).Sum(r => r.Jumlah), rows.Where(r => !r.Aktiva).Sum(r => r.Jumlah));
    }

    public async Task<ProfitLoss> ProfitLossAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var books = await ReadAsync(from, to, cancellationToken);
        return new ProfitLoss(books.Accounts
            .Where(a => a.LabaRugi)
            .Select(a => new ProfitRow(a.KodeLR, a.NamaLR, a.Label, a.Kode, a.Nama, -books.Of(a.Kode).During))
            .Where(r => Math.Round(r.Jumlah) != 0)
            // Akun tanpa kelompok laba rugi ditaruh paling bawah.
            .OrderBy(r => r.KodeLR == "" ? "99" : r.KodeLR, StringComparer.Ordinal).ThenBy(r => r.Kode, StringComparer.OrdinalIgnoreCase)
            .ToList());
    }

    public async Task<Ledger> LedgerAsync(DateTime from, DateTime to, string first, string last, CancellationToken cancellationToken = default)
    {
        var books = await ReadAsync(from, to, cancellationToken);
        var chosen = books.Accounts
            .Where(a => string.Compare(a.Kode, first, StringComparison.OrdinalIgnoreCase) >= 0
                        && string.Compare(a.Kode, last, StringComparison.OrdinalIgnoreCase) <= 0)
            .ToList();

        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows($"""
            SELECT i.KodeAkun, j.NoForm, j.TglForm, j.bAuto, i.DebetIDR, i.KreditIDR,
              CASE
                WHEN j.NoForm LIKE 'TA/%' THEN CONCAT('Perolehan Aset: ', IFNULL((SELECT Nama FROM tbaset WHERE Kode=MID(j.NoForm,4)),''))
                WHEN j.NoForm LIKE 'SA/%' THEN CONCAT('Penyusutan Aset: ',
                  IFNULL((SELECT Nama FROM tbaset WHERE Kode=MID(MID(j.NoForm,4),1,LENGTH(MID(j.NoForm,4))-4)),''))
                ELSE JU_KET(j.NoForm, i.Keterangan)
              END AS Keterangan
            FROM tbju j JOIN tbju_item i ON i.NoForm=j.NoForm
            WHERE j.TglForm>=@dari AND j.TglForm<@sampai AND i.KodeAkun>=@awal AND i.KodeAkun<=@akhir
            ORDER BY j.TglForm, j.NoForm, i.NoItem
            LIMIT {LedgerLimit + 1}
            """, new() { ["dari"] = from.Date, ["sampai"] = to.Date.AddDays(1), ["awal"] = first, ["akhir"] = last });
        var cut = rows.Count > LedgerLimit;
        if (cut) rows.RemoveAt(rows.Count - 1);
        var lines = rows.ToLookup(r => Text(r["KodeAkun"]), StringComparer.OrdinalIgnoreCase);
        var income = books.Accounts.Where(a => a.LabaRugi).ToList();

        var accounts = new List<LedgerAccount>();
        foreach (var account in chosen)
        {
            var current = account.Kode == books.LabaBerjalan;
            if (!lines.Contains(account.Kode) && !current) continue;
            var sign = account.Normal == "D" ? 1 : -1;
            var opening = account.LabaRugi ? 0 : sign * books.Of(account.Kode).Before;
            if (current) opening += sign * income.Sum(a => books.Of(a.Kode).Before);

            // Urutan TokoPro lama: per tanggal, jurnal yang menambah saldo dulu, lalu nomor.
            var ordered = lines[account.Kode]
                .GroupBy(r => Text(r["NoForm"]))
                .Select(g => (Rows: g, Date: Convert.ToDateTime(g.First()["TglForm"], CultureInfo.InvariantCulture),
                    Adds: sign * g.Sum(r => Number(r["DebetIDR"]) - Number(r["KreditIDR"])) > 0))
                .OrderBy(g => g.Date).ThenBy(g => g.Adds ? 0 : 1).ThenBy(g => g.Rows.Key, StringComparer.OrdinalIgnoreCase);

            var saldo = opening;
            var result = new List<LedgerLine>();
            void Add(DateTime? date, string reference, string note, decimal debit, decimal credit)
            {
                saldo += sign * (debit - credit);
                result.Add(new LedgerLine(date, reference, note, debit, credit, saldo));
            }

            foreach (var group in ordered)
            {
                foreach (var row in group.Rows)
                {
                    var noForm = group.Rows.Key;
                    var reference = Text(row["bAuto"]) == "1" && !noForm.EndsWith("HISTBALANCE--") && !noForm.EndsWith("DBLAMA--")
                        ? noForm[(noForm.IndexOf('/') + 1)..]
                        : noForm;
                    Add(group.Date, reference, Text(row["Keterangan"]), Number(row["DebetIDR"]), Number(row["KreditIDR"]));
                }
            }

            if (current)
            {
                // Akun laba berjalan menampilkan jumlah pendapatan dan biaya periode, bukan per transaksi.
                var revenue = -income.Where(a => a.Tipe == "06").Sum(a => books.Of(a.Kode).During);
                var expense = income.Where(a => a.Tipe == "07").Sum(a => books.Of(a.Kode).During);
                if (revenue != 0) Add(null, "", "TOTAL PENDAPATAN", 0, revenue);
                if (expense != 0) Add(null, "", "TOTAL BIAYA", expense, 0);
                if (result.Count == 0 && opening == 0) continue;
            }

            accounts.Add(new LedgerAccount(account.Kode, account.Nama, opening,
                result.Sum(l => l.Debet), result.Sum(l => l.Kredit), saldo, result));
        }

        return new Ledger(accounts, cut);
    }

    /// <summary>Hanya membaca; TokoPro lama juga menambah baris tbtutupbuku saat layarnya dibuka, ini tidak.</summary>
    public async Task<ClosingStatus> ClosingStatusAsync(int year, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var company = await work.Row("SELECT dtStartingPeriod FROM tbumum LIMIT 1");
        var start = Convert.ToDateTime(company!["dtStartingPeriod"], CultureInfo.InvariantCulture);
        var open = await work.Row("SELECT MIN(ThnBln) Bulan FROM tbtutupbuku WHERE TingkatTutup='0' AND ThnBln>=@awal",
            new() { ["awal"] = start.ToString("yyyyMM", CultureInfo.InvariantCulture) });
        var last = await work.Row("SELECT MAX(ThnBln) Bulan FROM tbtutupbuku WHERE TingkatTutup<>'0' AND ThnBln>=@awal",
            new() { ["awal"] = start.ToString("yyyyMM", CultureInfo.InvariantCulture) });
        var values = new Dictionary<string, object?> { ["tahun"] = year, ["dari"] = new DateTime(year, 1, 1), ["sampai"] = new DateTime(year + 1, 1, 1) };
        var closed = (await work.Rows("SELECT ThnBln FROM tbtutupbuku WHERE TingkatTutup<>'0' AND ThnBln LIKE CONCAT(@tahun,'%')", values))
            .Select(r => Text(r["ThnBln"])).ToHashSet();
        async Task<Dictionary<int, int>> PerMonth(string sql) => (await work.Rows(sql, values))
            .ToDictionary(r => (int)Number(r["Bulan"]), r => (int)Number(r["Jumlah"]));
        var journals = await PerMonth("SELECT MONTH(TglForm) Bulan, COUNT(*) Jumlah FROM tbju WHERE TglForm>=@dari AND TglForm<@sampai GROUP BY 1");
        var waiting = await PerMonth("SELECT MONTH(TglForm) Bulan, COUNT(*) Jumlah FROM tbterimabarang WHERE Status<>'P' AND TglForm>=@dari AND TglForm<@sampai GROUP BY 1");

        var months = Enumerable.Range(1, 12).Select(m => new ClosingMonth(m,
            new DateTime(year, m, 1) < new DateTime(start.Year, start.Month, 1),
            closed.Contains($"{year}{m:00}"), journals.GetValueOrDefault(m), waiting.GetValueOrDefault(m))).ToList();
        return new ClosingStatus(year, start.Year, open is null ? "" : Text(open["Bulan"]), last is null ? "" : Text(last["Bulan"]), months);
    }

    private async Task<Books> ReadAsync(DateTime from, DateTime to, CancellationToken cancellationToken)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var accounts = (await work.Rows("""
            SELECT a.Kode, a.Nama, a.KodeTipeAkun, t.Nama NamaTipe, a.KolomNormal, a.bMaster,
              IFNULL(lr.Kode,'') KodeLR, IFNULL(lr.Nama,'') NamaLR, IFNULL(lr.Label,'') Label
            FROM tbakun a
              JOIN tbtipeakun t ON t.Kode=a.KodeTipeAkun
              LEFT JOIN tbtipelr lr ON lr.Kode=a.KodeTipeLR
            ORDER BY a.Kode
            """)).Select(r => new Account(Text(r["Kode"]), Text(r["Nama"]), Text(r["KodeTipeAkun"]), Text(r["NamaTipe"]),
                Text(r["KolomNormal"]), Text(r["bMaster"]) == "1", Text(r["KodeLR"]), Text(r["NamaLR"]), Text(r["Label"]))).ToList();

        var balances = (await work.Rows("""
            SELECT i.KodeAkun,
              SUM(IF(j.TglForm<@dari, i.DebetIDR-i.KreditIDR, 0)) Sebelum,
              SUM(IF(j.TglForm<@dari, 0, i.DebetIDR-i.KreditIDR)) Periode
            FROM tbju j JOIN tbju_item i ON i.NoForm=j.NoForm
            WHERE j.TglForm<@sampai
            GROUP BY i.KodeAkun
            """, new() { ["dari"] = from.Date, ["sampai"] = to.Date.AddDays(1) }))
            .ToDictionary(r => Text(r["KodeAkun"]), r => new Balance(Number(r["Sebelum"]), Number(r["Periode"])), StringComparer.OrdinalIgnoreCase);

        var company = await work.Row("SELECT IFNULL(KodeAkunLabaBerjalan,'') Kode FROM tbumum LIMIT 1");
        return new Books(accounts, balances, company is null ? "" : Text(company["Kode"]));
    }

    private static string Text(object value) => value is DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";

    private static decimal Number(object value) =>
        value is DBNull or "" ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
}

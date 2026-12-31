using MySqlConnector;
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
public sealed record PeriodicRow(string KodeLR, string NamaLR, string Label, string LabelUrut, string Kode, string Nama, bool Hpp,
    decimal JumlahHpp, decimal Jumlah, decimal JumlahHidden, decimal JumlahTot);
public sealed record PeriodicProfit(List<PeriodicRow> Rows);
public sealed record RecapRow(string Kelompok, string Nama, List<int> Jumlah, List<decimal> Total);
public sealed record Recap(List<string> MataUang, List<RecapRow> Rows);
public sealed record WorksheetRow(string Kode, string Nama, bool Induk, decimal[] Nilai);
public sealed record Worksheet(List<WorksheetRow> Rows, decimal[] Total, decimal Laba);

public sealed record CashAmount(decimal Kas, decimal Bank, decimal Total);
/// <param name="Rincian">Baris rincian per akun; tidak ikut dijumlahkan.</param>
/// <param name="SetelahJumlah">TokoPro lama mencetaknya di bawah baris jumlah, walau tetap ikut terjumlah (transfer rekening).</param>
public sealed record CashLine(string Uraian, bool Rincian, CashAmount Jumlah, bool SetelahJumlah = false);
public sealed record CashFlow(CashAmount Awal, List<CashLine> Masuk, CashAmount TotalMasuk,
    List<CashLine> Keluar, CashAmount TotalKeluar, CashAmount Akhir);

/// <param name="Jenis">0 akun, 1 modal awal, 2 subtotal, 3 modal akhir.</param>
public sealed record EquityRow(string Kode, string Nama, decimal Jumlah, int Jenis);
public sealed record EquityChanges(List<EquityRow> Rows);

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

    /// <summary>Laba rugi dengan harga pokok periodik (persediaan awal + pembelian - persediaan akhir).</summary>
    public async Task<PeriodicProfit> PeriodicProfitAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        // Query desktop memakai variabel MySQL (@KodeAkunHPP dan lainnya).
        var settings = new MySqlConnectionStringBuilder(connectionString) { AllowUserVariables = true };
        await using var work = await Work.OpenAsync(settings.ConnectionString, "", cancellationToken);
        var company = await work.Row("SELECT dtStartingPeriod FROM tbumum LIMIT 1");
        using var stream = typeof(LegacyMySqlAccountingReports).Assembly.GetManifestResourceStream("PeriodicProfit.sql")!;
        var rows = await work.Rows(await new StreamReader(stream).ReadToEndAsync(cancellationToken),
            new() { ["dari"] = from.Date, ["sampai"] = to.Date, ["awalbuku"] = Convert.ToDateTime(company!["dtStartingPeriod"], CultureInfo.InvariantCulture).Date });

        static decimal Number(object value) => value is DBNull ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
        static string Word(object value) => value is byte[] bytes ? System.Text.Encoding.UTF8.GetString(bytes) : Text(value);
        return new PeriodicProfit(rows
            .Select(r => new PeriodicRow(Word(r["KodeTipeLR"]), Word(r["NamaTipeLR"]), Word(r["LabelTipeLR"]), Word(r["LabelUrut"]),
                Word(r["Kode"]), Word(r["Nama"]), Word(r["TipeKode"]) == "HPP",
                Number(r["JumlahHPP"]), Number(r["Jumlah"]), Number(r["JumlahHidden"]), Number(r["JumlahTOT"])))
            // Urutan kelompok seperti laporan desktop: label lalu sub-kelompok, sisanya mengikuti kode.
            .OrderBy(r => r.LabelUrut, StringComparer.OrdinalIgnoreCase).ThenBy(r => r.KodeLR, StringComparer.Ordinal)
            .ToList());
    }

    /// <summary>Neraca lajur per akhir bulan; bulan 0 berarti satu tahun penuh.</summary>
    public async Task<Worksheet> WorksheetAsync(int year, int month, CancellationToken cancellationToken = default)
    {
        var start = new DateTime(year, month == 0 ? 1 : month, 1);
        var settings = new MySqlConnectionStringBuilder(connectionString) { AllowUserVariables = true };
        await using var work = await Work.OpenAsync(settings.ConnectionString, "", cancellationToken);
        using var stream = typeof(LegacyMySqlAccountingReports).Assembly.GetManifestResourceStream("Worksheet.sql")!;
        var rows = await work.Rows(await new StreamReader(stream).ReadToEndAsync(cancellationToken), new()
        {
            ["awal"] = start.AddDays(-1),
            ["akhir"] = start.AddMonths(month == 0 ? 12 : 1).AddDays(-1),
        });

        string[] columns = ["AwalDebet", "AwalKredit", "MutasiDebet", "MutasiKredit", "AkhirDebet", "AkhirKredit",
            "LRDebet", "LRKredit", "ModalDebet", "ModalKredit", "NeracaDebet", "NeracaKredit"];
        static decimal Number(object value) => value is DBNull ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
        return new Worksheet(
            rows.Select(r => new WorksheetRow(Text(r["KodeAkun"]), Text(r["NamaAkun"]), Text(r["bMaster"]) == "1",
                columns.Select(c => Number(r[c])).ToArray())).ToList(),
            // Kolom berawalan garis bawah bernilai nol pada akun induk, supaya total tidak dobel.
            columns.Select(c => rows.Sum(r => Number(r["_" + c]))).ToArray(),
            rows.Sum(r => Number(r["LR"])));
    }

    private sealed record RecapSource(string Kelompok, string Nama, string Tabel, string? Total, string? Saring, string? MataUang);

    // Daftar dan saringan per jenis transaksi mengikuti frmRekapan; MataUang null = hanya dihitung di mata uang utama.
    private static readonly RecapSource[] RecapSources =
    [
        new("Penjualan", "Pesanan Penjualan", "tbpesanjual", "TotalNET", null, "KodeMU"),
        new("Penjualan", "Faktur Penjualan", "tbfakturjual", "TotalNET", "TipeForm='FJ'", "KodeMU"),
        new("Penjualan", "Pengiriman Barang", "tbkirimbarang", null, null, "KodeMU"),
        new("Penjualan", "Retur Penjualan", "tbreturjual", "TotalNET", null, "KodeMU"),
        new("Penjualan", "Sampel Produk", "tbsampelproduk", "TotalBiaya", null, null),
        new("Penjualan", "Surat Jalan", "tbsj", null, null, null),
        new("Penjualan", "Daftar Penagihan", "tbtagihjual", null, null, null),
        new("Penjualan", "Penukaran Poin", "tbtukarpoin", null, null, null),
        new("Pembelian", "Pesanan Pembelian", "tbpesanbeli", "TotalNET", null, "KodeMU"),
        new("Pembelian", "Faktur Pembelian", "tbfakturbeli", "TotalNET", "TipeForm='FB'", "KodeMU"),
        new("Pembelian", "Penerimaan Barang", "tbterimabarang", null, null, "KodeMU"),
        new("Pembelian", "Retur Pembelian", "tbreturbeli", "TotalNET", null, "KodeMU"),
        new("Keuangan", "Transfer Rekening", "tbtransferrek t JOIN tbakun a ON a.Kode=t.KodeAkunDari", "JumlahTransfer", null, "a.Init_KodeMU"),
        new("Keuangan", "Pelunasan Piutang", "tblunasjual", "TotalNET", null, "KodeMU"),
        new("Keuangan", "Pelunasan Hutang", "tblunasbeli", "TotalNET", null, "KodeMU"),
        new("Keuangan", "Penerimaan Lainnya", "tbkasmasuk", "TotalNET", null, "KodeMU"),
        new("Keuangan", "Pengeluaran Lainnya", "tbkaskeluar", "TotalNET", null, "KodeMU"),
        new("Keuangan", "Down Payment", "tbdp", "Jumlah", null, "KodeMU"),
        new("Keuangan", "Debet Note", "tbfakturbeli", "TotalNET", "TipeForm='DN'", "KodeMU"),
        new("Keuangan", "Credit Note", "tbfakturjual", "TotalNET", "TipeForm='CN'", "KodeMU"),
        new("Akuntansi", "Jurnal Umum", "tbju", "TotalDebetIDR", "bAuto='0'", null),
        new("Inventori", "Mutasi antar Gudang", "tbmutasigudang", null, null, null),
        new("Inventori", "Koreksi Stok", "tbkoreksistok", null, null, null),
        new("Inventori", "Assembling", "tbrepacking", "TotalBiaya", null, null),
        new("Inventori", "Item Used", "tbitemused", "TotalBiaya", "NoFormSVJ IS NULL AND NoFormSVB IS NULL", null),
        new("Inventori", "Penukaran Barang", "tbtukarbarang", "TotalBiaya", null, null),
        new("Inventori", "Konsinyasi", "tbkonsinyasi", "TotalNET", null, "KodeMU"),
        new("Inventori", "Retur Konsinyasi", "tbreturkonsinyasi", null, null, null),
        new("Servis", "Pesanan Servis dari Pelanggan", "tbservispelanggan", "TotalBiaya", null, null),
        new("Servis", "Pesanan Servis ke Pemasok", "tbservispemasok", "TotalBiaya", null, null),
        new("Servis", "Selesai Servis dari Pemasok", "tbservispemasok", "TotalBiaya", "StatusServis='S'", null),
        new("Servis", "Selesai Servis ke Pelanggan", "tbservispelanggan", "TotalBiaya", "StatusServis='S'", null),
        new("Servis", "Batal Servis ke Pemasok", "tbservispemasok", "TotalBiaya", "StatusServis='B'", null),
        new("Servis", "Batal Servis dari Pelanggan", "tbservispelanggan", "TotalBiaya", "StatusServis='B'", null),
        new("Servis", "Item Used (Servis)", "tbitemused", "TotalBiaya", "CONCAT(IFNULL(NoFormSVJ,''), IFNULL(NoFormSVB,''))<>''", null),
    ];

    public async Task<Recap> RecapAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var company = await work.Row("SELECT IFNULL(KodeMU,'') Kode, dtStartingPeriod FROM tbumum LIMIT 1");
        var main = Text(company!["Kode"]);
        // Desktop menggeser tanggal yang lebih lama dari awal pembukuan.
        var start = Convert.ToDateTime(company["dtStartingPeriod"], CultureInfo.InvariantCulture).Date;
        var (first, last) = (from.Date < start ? start : from.Date, to.Date < start ? start : to.Date);
        var currencies = (await work.Rows("SELECT Kode FROM tbmu WHERE Kode=@utama UNION SELECT Kode FROM tbmu", new() { ["utama"] = main }))
            .Select(r => Text(r["Kode"])).ToList();

        var rows = new List<RecapRow>();
        foreach (var source in RecapSources)
        {
            var row = new RecapRow(source.Kelompok, source.Nama, [], []);
            foreach (var currency in currencies)
            {
                if (source.MataUang is null && !currency.Equals(main, StringComparison.OrdinalIgnoreCase))
                {
                    row.Jumlah.Add(0);
                    row.Total.Add(0);
                    continue;
                }

                var result = await work.Row($"""
                    SELECT COUNT(NoForm) Jumlah, {(source.Total is null ? "0" : $"IFNULL(SUM({source.Total}),0)")} Total
                    FROM {source.Tabel}
                    WHERE TglForm>=@dari AND TglForm<=@sampai
                    {(source.MataUang is null ? "" : $"AND {source.MataUang}=@mu")} {(source.Saring is null ? "" : $"AND {source.Saring}")}
                    """, new() { ["dari"] = first, ["sampai"] = last, ["mu"] = currency });
                row.Jumlah.Add(Convert.ToInt32(result!["Jumlah"], CultureInfo.InvariantCulture));
                row.Total.Add(Convert.ToDecimal(result["Total"], CultureInfo.InvariantCulture));
            }

            rows.Add(row);
        }

        return new Recap(currencies, rows);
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

    private static readonly Dictionary<string, string> FormNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["K"] = "Koreksi Stok", ["U"] = "Item Used", ["NB"] = "Penukaran Barang", ["R"] = "Assembling", ["KN"] = "Konsinyasi",
        ["RN"] = "Retur Konsinyasi", ["FJ"] = "Faktur Penjualan", ["KB"] = "Pengiriman Barang", ["RJ"] = "Retur Penjualan",
        ["FB"] = "Faktur Pembelian", ["TB"] = "Penerimaan Barang", ["RB"] = "Retur Pembelian", ["SP"] = "Sampel Produk",
        ["TR"] = "Transfer Rekening", ["LJ"] = "Pelunasan Piutang", ["LB"] = "Pelunasan Hutang", ["KK"] = "Pengeluaran Lainnya",
        ["KM"] = "Penerimaan Lainnya", ["DP"] = "Down Payment", ["ROV"] = "Refund Overpay", ["CN"] = "Credit Note",
        ["DN"] = "Debet Note", ["BG"] = "Giro Cek", ["SVJ"] = "Servis Pelanggan", ["SVB"] = "Servis Pemasok",
        ["TA"] = "Perolehan Aset", ["KA"] = "Pelepasan Aset", ["JU"] = "Jurnal Umum",
    };

    /// <summary>Arus kas dan bank (akun 1000 dan 1001), rumusnya dari Lap_ArusKas tanpa pemisahan cabang.</summary>
    public async Task<CashFlow> CashFlowAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var period = new Dictionary<string, object?> { ["dari"] = from.Date, ["sampai"] = to.Date };
        CashAmount Amount(Dictionary<string, object> r) => new(Number(r["Kas"]), Number(r["Bank"]), Number(r["Total"]));
        static CashAmount Sum(IEnumerable<CashAmount> items) =>
            items.Aggregate(new CashAmount(0, 0, 0), (a, b) => new CashAmount(a.Kas + b.Kas, a.Bank + b.Bank, a.Total + b.Total));

        const string CashAccount = "(i.KodeAkun LIKE '1000%' OR i.KodeAkun LIKE '1001%') AND i.KodeAkun IN (SELECT Kode FROM tbakun)";
        var opening = Amount((await work.Row($"""
            SELECT SUM(IF(i.KodeAkun LIKE '1000%', i.DebetIDR-i.KreditIDR, 0)) Kas,
                   SUM(IF(i.KodeAkun LIKE '1001%', i.DebetIDR-i.KreditIDR, 0)) Bank, SUM(i.DebetIDR-i.KreditIDR) Total
            FROM tbju j JOIN tbju_item i ON i.NoForm=j.NoForm
            WHERE j.TglForm<@dari AND {CashAccount}
            """, period))!);

        // Per jenis transaksi: debet adalah uang masuk, kredit uang keluar.
        var journals = await work.Rows($"""
            SELECT MID(j.NoForm,1,INSTR(j.NoForm,'/')-1) Tipe, MAX(INSTR(j.NoForm,'HISTBALANCE')>0) Histori,
                   SUM(IF(i.KodeAkun LIKE '1000%', i.DebetIDR, 0)) KasMasuk, SUM(IF(i.KodeAkun LIKE '1001%', i.DebetIDR, 0)) BankMasuk, SUM(i.DebetIDR) Masuk,
                   SUM(IF(i.KodeAkun LIKE '1000%', i.KreditIDR, 0)) KasKeluar, SUM(IF(i.KodeAkun LIKE '1001%', i.KreditIDR, 0)) BankKeluar, SUM(i.KreditIDR) Keluar
            FROM tbju j JOIN tbju_item i ON i.NoForm=j.NoForm
            WHERE j.TglForm>=@dari AND j.TglForm<=@sampai AND {CashAccount}
            GROUP BY 1
            """, period);
        string Name(Dictionary<string, object> r) =>
            FormNames.GetValueOrDefault(Text(r["Tipe"])) ?? (Number(r["Histori"]) != 0 ? "Historical Balance" : "-----");

        // Rincian per akun untuk penerimaan dan pengeluaran lain, dibagi menurut porsi pembayaran lewat kas atau bank.
        async Task<List<(string Order, CashLine Line)>> Other(string table, string order)
        {
            static string Part(string account) =>
                $"SUM(IF(t.KodeAkunVia1 LIKE '{account}%', i.Jumlah*t.JumlahVia1/t.TotalNET, 0)" +
                $"+IF(t.KodeAkunVia2 LIKE '{account}%', i.Jumlah*t.JumlahVia2/t.TotalNET, 0)" +
                $"-IF(t.KodeAkunSaldo LIKE '{account}%', i.Jumlah*t.JumlahSaldo/t.TotalNET, 0))";
            var rows = await work.Rows($"""
                SELECT a.Nama, {Part("1000")} Kas, {Part("1001")} Bank, SUM(i.Jumlah) Total
                FROM {table} t JOIN {table}_item i ON i.NoForm=t.NoForm JOIN tbakun a ON a.Kode=i.KodeAkun
                WHERE t.TglForm>=@dari AND t.TglForm<=@sampai
                  AND (t.KodeAkunVia1 LIKE '1000%' OR t.KodeAkunVia1 LIKE '1001%' OR t.KodeAkunVia2 LIKE '1000%' OR t.KodeAkunVia2 LIKE '1001%')
                GROUP BY i.KodeAkun
                """, period);
            return rows.Where(r => Number(r["Total"]) != 0)
                .Select(r => (order, new CashLine(Text(r["Nama"]), true, Amount(r)))).ToList();
        }

        async Task<List<(string Order, CashLine Line)>> Transfer(string account, string via, string amount, string order, string suffix)
        {
            var rows = await work.Rows($"""
                SELECT CONCAT(a.Nama, '{suffix}') Nama, SUM(IF(t.{via} LIKE '1000%', t.{amount}, 0)) Kas,
                       SUM(IF(t.{via} LIKE '1001%', t.{amount}, 0)) Bank,
                       SUM(IF(t.{via} LIKE '1000%' OR t.{via} LIKE '1001%', t.{amount}, 0)) Total
                FROM tbtransferrek t JOIN tbakun a ON a.Kode=t.{account}
                WHERE t.TglForm>=@dari AND t.TglForm<=@sampai AND (t.{via} LIKE '1000%' OR t.{via} LIKE '1001%')
                GROUP BY t.{account}
                """, period);
            return rows.Where(r => Number(r["Total"]) != 0)
                .Select(r => (order, new CashLine(Text(r["Nama"]), true, Amount(r)))).ToList();
        }

        // Urutan baris mengikuti kolom urut pada query lama.
        static List<CashLine> Ordered(List<(string Order, CashLine Line)> lines, string totalOrder) => lines
            .OrderBy(l => l.Order, StringComparer.Ordinal).ThenBy(l => l.Line.Uraian, StringComparer.OrdinalIgnoreCase)
            .Select(l => l.Line with { SetelahJumlah = string.CompareOrdinal(l.Order, totalOrder) > 0 }).ToList();

        var moneyIn = journals.Where(r => Number(r["Masuk"]) != 0).Select(r => (
            Order: Text(r["Tipe"]).ToUpperInvariant() switch { "FJ" or "KB" or "LJ" => "102", "KM" => "103", "TR" => "198", _ => "109" },
            Line: new CashLine(Name(r), false, new CashAmount(Number(r["KasMasuk"]), Number(r["BankMasuk"]), Number(r["Masuk"]))))).ToList();
        moneyIn.AddRange(await Other("tbkasmasuk", "104"));
        moneyIn.AddRange(await Transfer("KodeAkunPotongDiterima", "KodeAkunTuju", "PotongDiterima", "199", " (pemotongan)"));

        var moneyOut = journals.Where(r => Number(r["Keluar"]) != 0).Select(r => (
            Order: Text(r["Tipe"]).ToUpperInvariant() switch { "FB" or "TB" or "LB" => "210", "KK" => "211", "TR" => "298", _ => "219" },
            Line: new CashLine(Name(r), false, new CashAmount(Number(r["KasKeluar"]), Number(r["BankKeluar"]), Number(r["Keluar"]))))).ToList();
        moneyOut.AddRange(await Other("tbkaskeluar", "212"));
        moneyOut.AddRange(await Transfer("KodeAkunBiayaTransfer", "KodeAkunVia_BiayaTransfer", "BiayaTransfer", "299", ""));
        moneyOut.AddRange(await Transfer("KodeAkunBiayaDiterima", "KodeAkunVia_BiayaDiterima", "BiayaDiterima", "299b", ""));

        var totalIn = Sum(moneyIn.Where(l => !l.Line.Rincian).Select(l => l.Line.Jumlah));
        var totalOut = Sum(moneyOut.Where(l => !l.Line.Rincian).Select(l => l.Line.Jumlah));
        var closing = new CashAmount(opening.Kas + totalIn.Kas - totalOut.Kas,
            opening.Bank + totalIn.Bank - totalOut.Bank, opening.Total + totalIn.Total - totalOut.Total);
        return new CashFlow(opening, Ordered(moneyIn, "110"), totalIn, Ordered(moneyOut, "220"), totalOut, closing);
    }

    /// <summary>Perubahan modal satu bulan (0 = satu tahun), rumusnya dari Lap_PerubahanModal tanpa pemisahan cabang.</summary>
    public async Task<EquityChanges> EquityChangesAsync(int year, int month, CancellationToken cancellationToken = default)
    {
        var from = new DateTime(year, month == 0 ? 1 : month, 1);
        var books = await ReadAsync(from, from.AddMonths(month == 0 ? 12 : 1).AddDays(-1), cancellationToken);
        var current = books.Equity(n => n.StartsWith("LABA") && !n.Contains("TAHAN"));
        var retained = books.Equity(n => n.StartsWith("LABA") && n.Contains("TAHAN"));
        // Kredit dikurangi debet, supaya modal bernilai positif.
        var income = -books.Accounts.Where(a => a.LabaRugi).Sum(a => books.Of(a.Kode).End);
        var equity = books.Accounts.Where(a => a.Tipe == "05" && !a.Induk).ToList();
        var capital = equity.Where(a => !Under(a.Kode, current) && !Under(a.Kode, retained)).ToList();

        var rows = new List<EquityRow>();
        if (capital.Count > 0)
            rows.Add(new EquityRow("", "MODAL AWAL", -capital.Sum(a => books.Of(a.Kode).Before), 1));
        var changed = capital.Where(a => books.Of(a.Kode).During != 0).ToList();
        rows.AddRange(changed.Select(a => new EquityRow(a.Kode, a.Nama, -books.Of(a.Kode).During, 0)));
        if (changed.Count > 0)
            rows.Add(new EquityRow("", "", -capital.Sum(a => books.Of(a.Kode).End), 2));
        rows.AddRange(equity.Where(a => Under(a.Kode, current))
            .Select(a => new EquityRow(a.Kode, a.Nama, -books.Of(a.Kode).End + income, 0)));
        rows.AddRange(equity.Where(a => Under(a.Kode, retained) && books.Balances.ContainsKey(a.Kode))
            .Select(a => new EquityRow(a.Kode, a.Nama, -books.Of(a.Kode).End, 0)));
        var end = from.AddMonths(month == 0 ? 12 : 1).AddDays(-1);
        rows.Add(new EquityRow("", $"MODAL per {end.ToString("d MMMM yyyy", CultureInfo.GetCultureInfo("id-ID"))}",
            -equity.Sum(a => books.Of(a.Kode).End) + income, 3));
        return new EquityChanges(rows);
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

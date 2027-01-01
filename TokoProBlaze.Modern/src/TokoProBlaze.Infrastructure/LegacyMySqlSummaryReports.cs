using System.Globalization;
using System.Text.RegularExpressions;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

/// <param name="Type">t teks, m teks beberapa baris, d tanggal, n angka, p persen.</param>
public sealed record ReportColumn(string Slot, string Title, string Type, bool Total, bool Hidden);

public sealed record ReportRow(string Key,
    string? T1, string? T2, string? T3, string? T4, string? T5, string? T6, string? T7, string? T8, string? T9, string? T10, string? T11, string? T12,
    DateTime? D1, DateTime? D2, DateTime? D3,
    decimal? N1, decimal? N2, decimal? N3, decimal? N4, decimal? N5, decimal? N6, decimal? N7, decimal? N8);

public sealed record ReportResult(List<ReportColumn> Columns, List<ReportRow> Rows, List<ReportColumn> DetailColumns, List<ReportRow> Details);

/// <summary>
/// Laporan pembelian, penjualan, dan serial/batch TokoPro yang tampil apa adanya. Query di folder QueryReports adalah isi Lap_*.qry
/// desktop; satu-satunya yang dibuang adalah UPDATE penanda lunas di Daftar Hutang dan Daftar Piutang (Master-Detail).
/// </summary>
public sealed partial class LegacyMySqlSummaryReports(string connectionString)
{
    private const int MaxRows = 30000;
    private static readonly string[] SerialColumns = ["SN|Serial Number|t", "KodeBarang|Kode Barang|t", "NamaBarang|Nama Barang|t",
        "strTipeForm|Tipe Form|t", "NoForm|No Form|t", "TglForm|Tgl Form|d", "KodeGudang|Gudang|t", "NamaPemasok|Nama Pemasok|t-",
        "KodeGrup|Grup|t-", "KodeMerk|Merk|t-"];
    private static readonly CultureInfo Indonesian = CultureInfo.GetCultureInfo("id-ID");

    // Tiap kolom: "KolomQuery|Judul|tipe"; akhiran * berarti dijumlahkan, - berarti awalnya tersembunyi.
    private static readonly Dictionary<string, (string Query, string[] Columns)> Reports = new()
    {
        ["hutang-master"] = ("DaftarHutang", ["Kode|Kode Pemasok|t", "Nama|Nama|t", "KodeMU|MU|t", "TotalHutang|Total Hutang|n*",
            "JumlahFaktur|Jumlah Faktur|n*", "JumlahRetur|Jumlah Retur|n*", "Kota|Kota|t", "LimitHutang|Limit Hutang|n",
            "Telp|Telp|t-", "ContactPerson|Contact Person|t-", "Alamat|Alamat|t-"]),
        ["hutang-periode"] = ("DaftarHutang3", ["NamaPemasok|Nama Pemasok|t", "NoTampil|No Form|t", "TglForm|Tgl Form|d",
            "NotaPemasok|Nota Pemasok|t", "TglPemasok|Tgl Pemasok|d-", "JatuhTempo|Jatuh Tempo|d", "KodeMU|MU|t-",
            "SubTotal|Sub Total|n*-", "TotalDiskon2|Diskon|n*-", "DPP|DPP|n*-", "TotalPajak|Pajak|n*-",
            "TotalNET|Total NET|n*", "Terutang|Terutang|n*", "KodePemasok|Kode Pemasok|t-", "KodeSB|Syarat Bayar|t-", "Catatan|Catatan|t-"]),
        ["saldo-hutang"] = ("SaldoHutang", ["KodePemasok|Kode Pemasok|t", "NamaPemasok|Nama Pemasok|t", "SaldoAwal|Awal|n*",
            "Debet|Tambah|n*", "Kredit|Kurang|n*", "SaldoAkhir|Akhir|n*", "Kota|Kota|t-", "TelpHP|Telp/HP|t-", "Alamat|Alamat|t-"]),
        ["hutang-ekspedisi"] = ("DaftarHutangEkspedisi", ["NoForm|No Form|t", "TglForm|Tgl Form|d", "TipeForm|Tipe Form|t",
            "NamaPemasok|Nama Pemasok|t", "NamaJasaKirim|Kirim Via|t", "TotalFBK|Total FBK|n*", "TotalKubikasi|Total Kubikasi|n*",
            "Terutang|Terutang|n*", "KodePemasok|Kode Pemasok|t-"]),
        ["beli-per-item"] = ("KuantitasNilaiPembelianPerItem", ["KodeBarang|Kode Barang|t", "NamaBarang|Nama Barang|t",
            "Qty|Qty|t", "RumusanSatuan|Isi Satuan|t-", "Nilai|Nilai|n*", "JumlahHargaNET|Jumlah Harga NET|n*", "DPP|DPP|n*-",
            "PPN|PPN|n*-", "KodeMU|MU|t-", "KodeMerk|Merk|t-", "KodeGrup|Grup|t-", "QtyK|QtyK|n-"]),
        ["beli-per-pemasok"] = ("KuantitasNilaiPembelianPerPemasok", ["NamaPemasok|Nama Pemasok|t", "KodeBarang|Kode Barang|t",
            "NamaBarang|Nama Barang|t", "Qty|Qty|t", "Nilai|Nilai|n*", "JumlahHargaNET|Jumlah Harga NET|n*",
            "KodePemasok|Kode Pemasok|t-", "KodeMU|MU|t-", "RumusanSatuan|Isi Satuan|t-", "QtyK|QtyK|n-"]),
        ["banding-item"] = ("PerbandinganNilaiPembelianPerItem", ["KodeBarang|Kode Barang|t", "NamaBarang|Nama Barang|t",
            "ValueMin4|{4}|n*", "ValueMin3|{3}|n*", "ValueMin2|{2}|n*", "ValueMin1|{1}|n*", "Value|{0}|n*",
            "KodeMerk|Merk|t-", "KodeGrup|Grup|t-", "RumusanSatuan|Isi Satuan|t-"]),
        ["banding-pemasok"] = ("PerbandinganNilaiPembelianPerPemasok", ["NamaPemasok|Nama Pemasok|t", "KodeBarang|Kode Barang|t",
            "NamaBarang|Nama Barang|t", "ValueMin4|{4}|n*", "ValueMin3|{3}|n*", "ValueMin2|{2}|n*", "ValueMin1|{1}|n*", "Value|{0}|n*",
            "KodePemasok|Kode Pemasok|t-"]),
        ["rasio-hutang"] = ("PerbandinganRasioHutang", ["KodePemasok|Kode Pemasok|t", "NamaPemasok|Nama Pemasok|t", "KodeMU|MU|t",
            "HutangAwal|Hutang Awal|n*", "Penambahan|Penambahan|n*", "Pelunasan|Pelunasan|n*", "HutangAkhir|Hutang Akhir|n*",
            "Persentase|Persentase|p*"]),
        ["banding-harga-beli"] = ("PerbandinganHargaBeli", ["KodeBarang|Kode Barang|t", "NamaBarang|Nama Barang|t",
            "HargaBeli1|Harga Beli *|m", "HargaBeli2|Harga Beli **|m", "HargaBeli3|Harga Beli ***|m", "QtyReady|Qty Ready|t",
            "QtyTotal|Qty Total|t", "NamaPemasok|Nama Pemasok|t-", "RumusanSatuan|Isi Satuan|t-", "KodeMerk|Merk|t-", "KodeGrup|Grup|t-"]),
        ["batch"] = ("BatchNumber", ["KodeBarang|Kode Barang|t", "NamaBarang|Nama Barang|t", "CatatanItem|Batch Num|t",
            "TglExpired|Tgl Expired|d", "QtySisa|Jumlah Stok|t", "KodeGudang|Gudang|t", "Rak|Rak|t", "KodePemasok|Kode Pemasok|t-"]),
        ["sn-ready"] = ("SNReady", ["KodeBarang|Kode Barang|t", "NamaBarang|Nama Barang|t", "Ready_Qty|Qty Ready|n*",
            "KodeGrup|Grup|t-", "KodeMerk|Merk|t-", "KodePemasok|Kode Pemasok|t-"]),
        ["sn-masuk"] = ("SNMasuk", SerialColumns),
        ["sn-keluar"] = ("SNKeluar", SerialColumns),
        ["sn-tracing"] = ("SNTracing", ["TglForm|Tgl Form|d", "strTipeForm|Tipe Form|t", "NoForm|No Form|t", "KodeGudang|Gudang|t",
            "KodeBarang|Kode Barang|t", "NamaBarang|Nama Barang|t", "Masuk|Masuk|n*", "Keluar|Keluar|n*", "NamaPemasok|Nama Pemasok|t-"]),
        ["sn-invalid"] = ("SNInvalid", ["KodeBarang|Kode Barang|t", "NamaBarang|Nama Barang|t", "SN|SN|t", "KodeGudang|Gudang|t",
            "Qty|Qty|n", "bNonAktif|Non-aktif|t"]),
    };

    private static readonly string[] ReadyDetailColumns = ["SN|Serial Number|t", "KodeGudang|Gudang|t", "strTipeForm|Tipe Form|t",
        "NoForm|No Form|t", "TglForm|Tgl Form|d"];

    private static readonly string[] DetailColumns = ["NoFormTampil|No Form|t", "TglForm|Tgl Form|d", "TipeForm|Tipe Form|t",
        "NotaPemasok|Nota Pemasok|t", "TglPemasok|Tgl Pemasok|d", "JatuhTempo|Jatuh Tempo|d", "TotalNET|Total NET|n*",
        "Terutang|Terutang|n*", "KodeMU|MU|t", "KursInfo|Kurs Info|t-"];

    /// <param name="from">Untuk laporan per tanggal: tanggal acuannya. Untuk perbandingan: bulan yang dipilih.</param>
    /// <param name="warehouse">Kosong berarti semua; begitu juga <paramref name="item"/>.</param>
    public async Task<ReportResult> ReportAsync(string kind, DateTime from, DateTime to, string warehouse = "", string item = "", string serial = "", string code = "",
        CancellationToken cancellationToken = default)
    {
        if (!Reports.TryGetValue(kind, out var report) && !SalesReports.TryGetValue(kind, out report)) throw new PurchaseRejectedException("Laporan tidak dikenal.");
        if (kind == "kartu-poin" && code == "") throw new PurchaseRejectedException("Isi kode pelanggan.");
        if (from.Date > to.Date) throw new PurchaseRejectedException("Rentang tanggal terbalik.");
        if (kind == "sn-tracing" && serial == "") throw new PurchaseRejectedException("Isi serial number yang dilacak.");
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var company = await work.Row("SELECT IFNULL(KodeMU,'') KodeMU, dtStartingPeriod FROM tbumum LIMIT 1");
        var currency = Text(company?["KodeMU"]);
        var startingPeriod = Convert.ToDateTime(company!["dtStartingPeriod"], CultureInfo.InvariantCulture).Date;

        // Daftar Hutang menampilkan semua mata uang; saldo dan perbandingan memakai mata uang utama.
        var filtered = kind is "saldo-hutang" or "banding-item" or "banding-pemasok" or "saldo-piutang"
            || kind.StartsWith("banding-jual-", StringComparison.Ordinal) ? currency : "";
        // Arti #KODE1# dan #KODE2# tergantung laporannya, mengikuti urutan filter desktop.
        var (code1, code2) = kind switch
        {
            "batch" => (warehouse, ""),
            "sn-ready" or "sn-masuk" or "sn-keluar" => (warehouse, item),
            "sn-tracing" => (item, serial),
            "kartu-poin" or "komisi-total" or "komisi-faktur" => (code, ""),
            "komisi-item" => (code, item),
            // Omzet: mata uang, lalu salesman.
            "omzet-harian" or "omzet-bulanan" or "omzet-tahunan" => (currency, code),
            _ => (filtered, ""),
        };
        string Fill(string name) => Prepare(name, from.Date, to.Date, code1, code2, currency, startingPeriod);

        var titles = Enumerable.Range(0, 5).Select(n => new DateTime(from.Year, from.Month, 1).AddMonths(-n).ToString("MMM yyyy", Indonesian)).ToArray();
        try
        {
            var (detail, key, definitions) = kind switch
            {
                "hutang-master" => ("DaftarHutang_Det", "KodePemasok_KodeMU", DetailColumns),
                "sn-ready" => ("SNReady_Det", "KodeBarang", ReadyDetailColumns),
                "piutang-master" => ("DaftarPiutang_Det", "KodePelanggan_KodeMU", ReceivableDetailColumns),
                "lr-item-md" => ("LRPerItem_Det", "KodeBarang", ProfitDetailColumns),
                _ => ("", null, []),
            };
            var (columns, rows) = await ReadAsync(work, Fill(report.Query), report.Columns, key, titles);
            if (detail == "") return new(columns, rows, [], []);
            var (detailColumns, details) = await ReadAsync(work, Fill(detail), definitions, key, titles);
            return new(columns, rows, detailColumns, details);
        }
        catch (MySqlException ex)
        {
            throw new PurchaseRejectedException($"Laporan tidak bisa dijalankan: {ex.Message}");
        }
    }

    private static string Prepare(string name, DateTime from, DateTime to, string code1, string code2, string currency, DateTime startingPeriod)
    {
        using var stream = typeof(LegacyMySqlSummaryReports).Assembly.GetManifestResourceStream($"QueryReports.Lap_{name}.sql")
            ?? throw new InvalidOperationException($"Query {name} tidak ikut terbangun.");
        using var reader = new StreamReader(stream);
        var sql = OptionalFilter().Replace(reader.ReadToEnd(), m => (m.Groups[1].Value == "1" ? code1 : code2) != "" ? m.Groups[2].Value : "");
        static string Day(DateTime date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var month = new DateTime(from.Year, from.Month, 1);
        // #BLNTHN-n# = akhir bulan ke-n sebelum bulan yang dipilih.
        for (var n = 5; n >= 1; n--) sql = sql.Replace($"#BLNTHN-{n}#", Day(month.AddMonths(1 - n).AddDays(-1)));
        sql = BranchBlock().Replace(sql, "");
        sql = sql.Replace("#STARTINGPERIOD#", Day(startingPeriod))
            .Replace("#STRTGLDARI-1#", from.AddDays(-1).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture))
            .Replace("#THN#", from.Year.ToString(CultureInfo.InvariantCulture))
            .Replace("#BLNTHN#", Day(month.AddMonths(1).AddDays(-1)))
            .Replace("#TGLDARI#", Day(from)).Replace("#TGLSAMPAI#", Day(to))
            .Replace("#KODE1#", MySqlHelper.EscapeString(code1)).Replace("#KODE2#", MySqlHelper.EscapeString(code2))
            .Replace("#MU_DEFAULT#", MySqlHelper.EscapeString(currency)).Replace("#MUDEFAULT#", MySqlHelper.EscapeString(currency))
            .Replace("#LOGINUSERID#", "web");
        // Cabang, proyek, dan "diperiksa oleh" tidak dipakai versi web.
        return Unused().Replace(sql, "");
    }

    private static async Task<(List<ReportColumn>, List<ReportRow>)> ReadAsync(Work work, string sql, string[] definitions, string? key, string[] titles)
    {
        var data = await work.RowsFirstColumn(sql);
        if (data.Count > MaxRows) throw new PurchaseRejectedException($"Lebih dari {MaxRows} baris. Persempit rentang tanggalnya.");
        int texts = 0, dates = 0, numbers = 0;
        var columns = definitions.Select(definition =>
        {
            var parts = definition.Split('|');
            var type = parts[2][..1];
            var slot = type switch { "d" => $"D{++dates}", "n" or "p" => $"N{++numbers}", _ => $"T{++texts}" };
            return (Source: parts[0], Column: new ReportColumn(slot, string.Format(parts[1], titles), type, parts[2].Contains('*'), parts[2].Contains('-')));
        }).ToList();
        if (texts > 12 || dates > 3 || numbers > 8) throw new InvalidOperationException("Kolom laporan melebihi slot baris.");

        var rows = data.Select(r =>
        {
            var t = new string?[12];
            var d = new DateTime?[3];
            var n = new decimal?[8];
            foreach (var (source, column) in columns)
            {
                if (!r.TryGetValue(source, out var value)) throw new InvalidOperationException($"Kolom {source} tidak ada di query.");
                var index = int.Parse(column.Slot[1..], CultureInfo.InvariantCulture) - 1;
                if (column.Slot[0] == 'T') t[index] = Text(value);
                else if (value is DBNull || Text(value) == "") continue;
                else if (column.Slot[0] == 'D') d[index] = Convert.ToDateTime(value, CultureInfo.InvariantCulture);
                else n[index] = Convert.ToDecimal(value, CultureInfo.InvariantCulture);
            }

            return new ReportRow(key is null ? "" : Text(r[key]), t[0], t[1], t[2], t[3], t[4], t[5], t[6], t[7], t[8], t[9], t[10], t[11], d[0], d[1], d[2],
                n[0], n[1], n[2], n[3], n[4], n[5], n[6], n[7]);
        }).ToList();
        return (columns.Select(c => c.Column).ToList(), rows);
    }

    private static string Text(object? value) => value switch
    {
        null or DBNull => "",
        byte[] bytes => System.Text.Encoding.UTF8.GetString(bytes),
        _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? "",
    };

    [GeneratedRegex(@"\[IF_ONLY_KODE(\d)_NOT_NULL:([^\]]*)\]")]
    private static partial Regex OptionalFilter();

    // Bagian UNION khusus antar cabang.
    [GeneratedRegex(@"\[CABANG:[^\]]*\]")]
    private static partial Regex BranchBlock();

    [GeneratedRegex("#(CABANG|CABANG_[A-Z]+|APPROVAL|APPROVAL_[A-Z_]+|NAMAPROYEK|NAMAPROYEK_NULL|DIPERIKSAOLEH|DIPERIKSAOLEH_NULL|JOINTABELPROYEK|JOINTABELDIPERIKSA-FJ)#")]
    private static partial Regex Unused();
}

using System.Globalization;

namespace TokoProBlaze.Infrastructure;

public sealed record ReceivableRow(
    string Tipe, string KodePelanggan, string NamaPelanggan, string KodeSalesman, string NamaSalesman, string Area, string TipePelanggan,
    string NoForm, string NoTampil, DateTime TglForm, DateTime? JatuhTempo, int Umur, string MataUang, decimal Total, decimal Terutang,
    decimal PpnDipungut, decimal PiutangGiro, string NoGiro, string NoTeretur, string Catatan);

public sealed record ReceivableCardRow(
    DateTime? Tanggal, string Tipe, string NoForm, string Keterangan, decimal? Debet, decimal? Kredit, decimal Saldo, string NoFakturPajak);

public sealed record ReportCustomer(string Kode, string Nama);

public sealed record ProfitDocumentRow(
    string Tipe, string NoForm, DateTime TglForm, string KodePelanggan, string NamaPelanggan, string KodeSalesman, string NamaSalesman,
    string Area, string NamaArea, string TipePelanggan, decimal Total, decimal Nilai, decimal Hpp, decimal Laba, decimal Terutang);

public sealed record ProfitItemRow(
    string Tipe, string NoForm, DateTime TglForm, string KodePelanggan, string NamaPelanggan, string KodeBarang, string NamaBarang,
    string Grup, string Merk, string Divisi, string Pemasok, decimal Qty, string Satuan, decimal QtyKecil, string SatuanKecil,
    decimal HargaSatuan, string Diskon, decimal DiskonRp, decimal JumlahHarga, decimal Nilai, decimal Hpp, decimal Laba, decimal Margin,
    decimal Dpp, decimal HppBeli, decimal LabaBeli);

public sealed record InvoiceItemRow(
    string NoForm, DateTime TglForm, string KodeBarang, string NamaBarang, string Grup, string Merk, string Divisi, string Gudang,
    string KodeSalesman, string NamaSalesman, string KodePelanggan, string NamaPelanggan, string Kota, string Area, string TipePelanggan,
    decimal Qty, string Satuan, decimal QtyKecil, string SatuanKecil, decimal HargaSatuan, string Diskon, decimal DiskonRp, bool Pajak,
    decimal JumlahHarga, decimal DiskonItem, decimal DiskonFaktur, decimal JumlahNet, decimal Dpp, decimal Ppn, decimal BiayaKirim, decimal Total,
    string MataUang, string NoFakturPajak, string Catatan);

/// <summary>Laporan penjualan yang barisnya dibaca langsung, seperti layar Daftar/Detail TokoPro (frmDaftarTransaksi).</summary>
public sealed class LegacyMySqlSalesReports(string connectionString)
{
    // Lebih dari ini ditolak, bukan dipotong: total yang terpotong bisa dikira benar.
    private const int MaxRows = 30000;

    /// <summary>Detail Faktur Penjualan (Det_FJ): satu baris per barang di faktur; isi paket tidak ikut.</summary>
    public async Task<List<InvoiceItemRow>> InvoiceItemsAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        Require(from.Date <= to.Date, "Rentang tanggal terbalik.");
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows($"""
            SELECT t.NoForm, t.TglForm, i.KodeBarang, i.NamaBarang, b.KodeGrup, b.KodeMerk, b.KodeDivisi, i.KodeGudang,
              t.KodeSalesman, s.Nama NamaSalesman, t.KodePelanggan, ci.Nama NamaPelanggan, c.Kota, c.KodeAreaPelanggan, c.KodeTipePelanggan,
              i.Qty, i.Satuan, i.QtyK, b.Satuan1, b.Satuan2, b.Satuan3, b.Satuan4, i.HargaSatuan, i.Diskon, i.DiskonRp, i.bPajak,
              i.JumlahHarga, i.NETDiskonItem, i.NETDiskonFaktur, i.JumlahHargaNET,
              FLOOR(i.HargaJualDPP) Dpp, i.JumlahHargaNET-i.HargaJualDPP Ppn, IF(i.NoItem=1, t.BiayaKirim, 0) BiayaKirim,
              t.KodeMU, p.NoFakturPajak, t.Catatan
            FROM tbfakturjual t
            JOIN tbfakturjual_item i ON i.NoForm=t.NoForm
            JOIN tbbarang b ON b.Kode=i.KodeBarang
            LEFT JOIN tbpelanggan c ON c.Kode=t.KodePelanggan
            LEFT JOIN tbpelanggan ci ON ci.Kode=i.KodePelanggan
            LEFT JOIN tbsalesman s ON s.Kode=t.KodeSalesman
            LEFT JOIN tbfakturpajak p ON p.NoForm=t.NoForm AND p.TipeForm='FJ' AND p.Kelompok='K'
            WHERE t.TipeForm='FJ' AND i.KodePaket IS NULL AND t.TglForm BETWEEN @from AND @to
            ORDER BY i.KodeBarang, t.TglForm, t.NoForm, i.NoItem
            LIMIT {MaxRows + 1}
            """, new() { ["from"] = from.Date, ["to"] = to.Date });
        Require(rows.Count <= MaxRows, $"Lebih dari {MaxRows.ToString("#,##0", CultureInfo.GetCultureInfo("id-ID"))} baris. Persempit rentang tanggalnya.");
        return rows.Select(Row).ToList();
    }

    /// <summary>Piutang yang masih terbuka per tanggal (Lap_DaftarPiutang2); dipakai juga oleh Aging.</summary>
    public async Task<List<ReceivableRow>> ReceivablesAsync(DateTime asOf, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var (currency, giroAccount) = await CompanyAsync(work);
        var rows = await work.Rows(OpenReceivablesSql, new() { ["asOf"] = asOf.Date, ["mu"] = "", ["muDef"] = currency, ["bg"] = giroAccount });
        return rows.Select(r =>
        {
            var date = Date(r["TglForm"]) ?? asOf.Date;
            return new ReceivableRow(Text(r["Tipe"]), Text(r["KodePelanggan"]), Text(r["NamaPelanggan"]), Text(r["KodeSalesman"]), Text(r["NamaSalesman"]),
                Text(r["KodeAreaPelanggan"]), Text(r["KodeTipePelanggan"]), Text(r["NoForm"]), Text(r["NoTampil"]), date, Date(r["JatuhTempo"]),
                (asOf.Date - date.Date).Days, Text(r["KodeMU"]), Number(r["Total"]), Number(r["Terutang"]), Number(r["PpnDipungut"]),
                Number(r["PiutangGiro"]), Text(r["NoGiro"]), Text(r["NoTeretur"]), Text(r["Catatan"]));
        }).ToList();
    }

    /// <summary>Kartu Piutang (Lap_KartuPiutang): saldo awal, lalu mutasi dengan saldo berjalan.</summary>
    public async Task<List<ReceivableCardRow>> ReceivableCardAsync(string customer, DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        Require(customer.Trim() != "", "Pilih pelanggan dulu.");
        Require(from.Date <= to.Date, "Rentang tanggal terbalik.");
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var (currency, _) = await CompanyAsync(work);
        Dictionary<string, object?> parameters = new()
        {
            ["customer"] = customer.Trim(), ["from"] = from.Date, ["to"] = to.Date, ["mu"] = currency, ["muDef"] = currency
        };
        var balance = Number((await work.Row(ReceivableOpeningSql, parameters))!["Saldo"]);
        // Seperti desktop, saldo awal hanya tampil di kolom Saldo.
        List<ReceivableCardRow> card = [new(null, "", "", FormattableString.Invariant($"Saldo Piutang per {from.AddDays(-1):dd'/'MM'/'yyyy}"), null, null, balance, "")];
        foreach (var r in await work.Rows(ReceivableCardSql, parameters))
        {
            decimal? debit = r["Debet"] is DBNull ? null : Number(r["Debet"]);
            decimal? credit = r["Kredit"] is DBNull ? null : Number(r["Kredit"]);
            balance += (debit ?? 0) - (credit ?? 0);
            card.Add(new(Date(r["Tanggal"]), Text(r["Tipe"]), Text(r["NoForm"]), Text(r["Keterangan"]), debit, credit, balance, Text(r["NoFakturPajak"])));
        }

        return card;
    }

    public async Task<List<ReportCustomer>> CustomersAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        return (await work.Rows("SELECT Kode, Nama FROM tbpelanggan ORDER BY Nama, Kode"))
            .Select(r => new ReportCustomer(Text(r["Kode"]), Text(r["Nama"]))).ToList();
    }

    private static async Task<(string Currency, string GiroAccount)> CompanyAsync(Work work)
    {
        var company = await work.Row("SELECT IFNULL(KodeMU,'') KodeMU, IFNULL(KodeAkunBG,'') KodeAkunBG FROM tbumum LIMIT 1");
        Require(company is not null, "Pengaturan perusahaan tidak ditemukan.");
        return (Text(company!["KodeMU"]), Text(company["KodeAkunBG"]));
    }

    private static DateTime? Date(object value) =>
        value is DBNull || Text(value) == "" ? null : Convert.ToDateTime(value, CultureInfo.InvariantCulture);

    private const string OpenReceivablesSql = """
SELECT 'Z' Urut, IF(t.bPiutangAwal='1','Awal','FJ') Tipe, t.KodePelanggan, c.Nama NamaPelanggan, c.KodeAreaPelanggan, c.KodeTipePelanggan, t.KodeSalesman, s.Nama NamaSalesman,
  t.NoForm, t.NoForm NoTampil, t.TglForm, t.JatuhTempo, t.KodeMU, t.TotalNET Total,
  (t.TotalNET-(t.JumlahVia1+t.JumlahVia2-t.JumlahSaldo))-(SELECT IFNULL(SUM(x.JumlahBayar0+x.JumlahDiskon0),0) FROM tblunasjual h JOIN tblunasjual_item x ON x.NoForm=h.NoForm WHERE h.TglForm<=@asOf AND x.NoFaktur=t.NoForm AND x.TipeForm=t.TipeForm)-IF(c.KodeTipePajak IN ('02','03'), t.TotalPajak, 0) Terutang,
  IF(c.KodeTipePajak IN ('02','03'), t.TotalPajak, 0) PpnDipungut, 0 PiutangGiro, '' NoGiro, '' NoTeretur, t.Catatan
FROM tbfakturjual t LEFT JOIN tbsalesman s ON s.Kode=t.KodeSalesman LEFT JOIN tbpelanggan c ON c.Kode=t.KodePelanggan
WHERE t.TglForm<=@asOf AND t.TipeForm='FJ' AND (@mu='' OR t.KodeMU=@mu)
HAVING Terutang<>0
UNION ALL
SELECT 'CN', 'CN', t.KodePelanggan, c.Nama NamaPelanggan, c.KodeAreaPelanggan, c.KodeTipePelanggan, t.KodeSalesman, s.Nama,
  t.NoForm, t.NoForm, t.TglForm, NULL, t.KodeMU, -t.TotalNET,
  -(t.TotalNET-(t.JumlahVia1+t.JumlahVia2-t.JumlahSaldo))-(SELECT IFNULL(SUM(x.JumlahBayar0+x.JumlahDiskon0),0) FROM tblunasjual h JOIN tblunasjual_item x ON x.NoForm=h.NoForm WHERE h.TglForm<=@asOf AND x.NoFaktur=t.NoForm AND x.TipeForm=t.TipeForm) Terutang, 0, 0, '', '', t.Catatan
FROM tbfakturjual t LEFT JOIN tbsalesman s ON s.Kode=t.KodeSalesman LEFT JOIN tbpelanggan c ON c.Kode=t.KodePelanggan
WHERE t.TglForm<=@asOf AND t.TipeForm='CN' AND (@mu='' OR t.KodeMU=@mu)
  AND NOT EXISTS (SELECT 1 FROM tbfjcn f WHERE f.NoFormCN=t.NoForm)
HAVING Terutang<0
UNION ALL
SELECT 'RJ', 'RJ', t.KodePelanggan, c.Nama NamaPelanggan, c.KodeAreaPelanggan, c.KodeTipePelanggan, t.KodeSalesman, s.Nama,
  t.NoForm, t.NoForm, t.TglForm, NULL, t.KodeMU, -t.TotalNET,
  -(t.TotalNET-(t.JumlahVia1+t.JumlahVia2-t.JumlahSaldo))-(SELECT IFNULL(SUM(x.JumlahBayar0+x.JumlahDiskon0),0) FROM tblunasjual h JOIN tblunasjual_item x ON x.NoForm=h.NoForm WHERE h.TglForm<=@asOf AND x.NoRetur=t.NoForm) Terutang, 0, 0, '', CONCAT(IFNULL(t.FJ_Teretur,''),IFNULL(t.KB_Teretur,'')), t.Catatan
FROM tbreturjual t LEFT JOIN tbsalesman s ON s.Kode=t.KodeSalesman LEFT JOIN tbpelanggan c ON c.Kode=t.KodePelanggan
WHERE t.TglForm<=@asOf AND (@mu='' OR t.KodeMU=@mu)
  AND NOT EXISTS (SELECT 1 FROM tbfjcn f WHERE f.NoFormRJ=t.NoForm)
HAVING Terutang<0
UNION ALL
SELECT 'SSVJ', 'SSVJ', t.KodePelanggan, c.Nama NamaPelanggan, c.KodeAreaPelanggan, c.KodeTipePelanggan, '', '',
  t.NoForm, t.NoForm, t.TglSelesai, NULL, @muDef, t.TotalBiaya,
  (t.TotalBiaya-(t.JumlahVia1+t.JumlahVia2-t.JumlahSaldo))-(SELECT IFNULL(SUM(x.JumlahBayar0+x.JumlahDiskon0),0) FROM tblunasjual h JOIN tblunasjual_item x ON x.NoForm=h.NoForm WHERE h.TglForm<=@asOf AND x.NoServis=t.NoForm) Terutang, 0, 0, '', '', ''
FROM tbservispelanggan t LEFT JOIN tbpelanggan c ON c.Kode=t.KodePelanggan
WHERE t.TglSelesai<=@asOf AND (@mu='' OR @mu=@muDef)
HAVING Terutang>0
UNION ALL
SELECT 'KA', 'KA', t.K_KodePelanggan, c.Nama NamaPelanggan, c.KodeAreaPelanggan, c.KodeTipePelanggan, '', '',
  t.Kode, t.Kode, t.K_TglRef, NULL, t.K_KodeMU, t.K_HargaJual,
  (t.K_HargaJual-(t.K_JumlahVia1+t.K_JumlahVia2-t.K_JumlahSaldo))-(SELECT IFNULL(SUM(x.JumlahBayar0+x.JumlahDiskon0),0) FROM tblunasjual h JOIN tblunasjual_item x ON x.NoForm=h.NoForm WHERE h.TglForm<=@asOf AND x.KodeAset=t.Kode) Terutang, 0, 0, '', '', t.Catatan
FROM tbaset t LEFT JOIN tbpelanggan c ON c.Kode=t.K_KodePelanggan
WHERE t.K_TglRef<=@asOf AND t.K_Status='J' AND (@mu='' OR t.K_KodeMU=@mu)
HAVING Terutang>0
UNION ALL
SELECT 'BG', 'BG', t.KodePelanggan, c.Nama NamaPelanggan, c.KodeAreaPelanggan, c.KodeTipePelanggan, '', '',
  t.NoForm, CONCAT(t.NamaBank,' ',t.NoBG), t.JatuhTempo, t.JatuhTempo, @muDef, t.Jumlah,
  t.Jumlah-(SELECT IFNULL(SUM(x.JumlahBayar0+x.JumlahDiskon0),0) FROM tblunasjual h JOIN tblunasjual_item x ON x.NoForm=h.NoForm WHERE h.TglForm<=@asOf AND x.NoGiro=t.NoForm) Terutang, 0, 0, '', '', t.Catatan
FROM tbbg t LEFT JOIN tbpelanggan c ON c.Kode=t.KodePelanggan
WHERE t.JatuhTempo<=@asOf AND t.bTolak='1' AND t.KodePelanggan IS NOT NULL AND (@mu='' OR @mu=@muDef)
HAVING Terutang>0
UNION ALL
SELECT 'BG', 'BG', f.KodePelanggan, c.Nama NamaPelanggan, c.KodeAreaPelanggan, c.KodeTipePelanggan, f.KodeSalesman, s.Nama,
  f.NoForm, f.NoForm, f.TglForm, f.JatuhTempo, f.KodeMU, f.TotalNET, 0 Terutang, 0,
  (SELECT IFNULL(SUM(x.JumlahBayar0+x.JumlahDiskon0),0) FROM tblunasjual h JOIN tblunasjual_item x ON x.NoForm=h.NoForm
    WHERE h.TglForm<=@asOf AND x.NoFaktur=f.NoForm AND (h.KodeAkunVia1=@bg OR h.KodeAkunVia2=@bg)) PiutangGiro,
  GROUP_CONCAT(t.NoBG SEPARATOR '; '), '', f.Catatan
FROM tbbg t LEFT JOIN tblunasjual h ON t.NoFormIN=h.NoForm LEFT JOIN tblunasjual_item x ON h.NoForm=x.NoForm
  LEFT JOIN tbfakturjual f ON x.NoFaktur=f.NoForm LEFT JOIN tbsalesman s ON f.KodeSalesman=s.Kode LEFT JOIN tbpelanggan c ON f.KodePelanggan=c.Kode
WHERE t.TipeFormIN='LJ' AND x.TipeForm='FJ' AND t.bTolak='1' AND t.bLunasIN='0' AND (@mu='' OR f.KodeMU=@mu)
GROUP BY f.NoForm
HAVING PiutangGiro>0
ORDER BY Urut DESC, NoForm
""";

    private const string ReceivableOpeningSql = """
SELECT IFNULL(SUM(Nilai),0) Saldo FROM (
SELECT (t.TotalNET-(t.JumlahVia1+t.JumlahVia2-t.JumlahSaldo))-IF(c.KodeTipePajak IN ('02','03'), t.TotalPajak, 0) Nilai FROM tbfakturjual t JOIN tbpelanggan c ON c.Kode=t.KodePelanggan WHERE t.TipeForm='FJ' AND t.KodeMU=@mu AND t.KodePelanggan=@customer AND t.TglForm<@from
UNION ALL
SELECT -(t.TotalNET-(t.JumlahVia1+t.JumlahVia2-t.JumlahSaldo)) Nilai FROM tbfakturjual t WHERE t.TipeForm='CN' AND t.KodeMU=@mu AND t.KodePelanggan=@customer AND NOT EXISTS (SELECT 1 FROM tbfjcn f WHERE f.NoFormCN=t.NoForm) AND t.TglForm<@from
UNION ALL
SELECT t.TotalBiaya-(t.JumlahVia1+t.JumlahVia2-t.JumlahSaldo) Nilai FROM tbservispelanggan t WHERE @mu=@muDef AND t.KodePelanggan=@customer AND t.TglSelesai<@from
UNION ALL
SELECT -(t.TotalNET-(t.JumlahVia1+t.JumlahVia2-t.JumlahSaldo)) Nilai FROM tbreturjual t WHERE t.KodeMU=@mu AND t.KodePelanggan=@customer AND NOT EXISTS (SELECT 1 FROM tbfjcn f WHERE f.NoFormRJ=t.NoForm) AND t.TglForm<@from
UNION ALL
SELECT t.K_HargaJual-(t.K_JumlahVia1+t.K_JumlahVia2-t.K_JumlahSaldo) Nilai FROM tbaset t WHERE t.K_KodeMU=@mu AND t.K_KodePelanggan=@customer AND t.K_Status='J' AND t.K_TglRef<@from
UNION ALL
SELECT t.Jumlah FROM tbbg t WHERE @mu=@muDef AND t.KodePelanggan=@customer AND t.bTolak='1' AND t.JatuhTempo<@from
UNION ALL
SELECT -(x.JumlahBayar0+x.JumlahDiskon0) FROM tblunasjual h JOIN tblunasjual_item x ON x.NoForm=h.NoForm JOIN tbfakturjual t ON x.NoFaktur=t.NoForm WHERE t.TipeForm='FJ' AND t.KodeMU=@mu AND t.KodePelanggan=@customer AND h.TglForm<@from
UNION ALL
SELECT -(x.JumlahBayar0+x.JumlahDiskon0) FROM tblunasjual h JOIN tblunasjual_item x ON x.NoForm=h.NoForm JOIN tbfakturjual t ON x.NoFaktur=t.NoForm WHERE t.TipeForm='CN' AND t.KodeMU=@mu AND t.KodePelanggan=@customer AND h.TglForm<@from
UNION ALL
SELECT -(x.JumlahBayar0+x.JumlahDiskon0) FROM tblunasjual h JOIN tblunasjual_item x ON x.NoForm=h.NoForm JOIN tbservispelanggan t ON x.NoServis=t.NoForm WHERE @mu=@muDef AND t.KodePelanggan=@customer AND h.TglForm<@from
UNION ALL
SELECT -(x.JumlahBayar0+x.JumlahDiskon0) FROM tblunasjual h JOIN tblunasjual_item x ON x.NoForm=h.NoForm JOIN tbreturjual t ON x.NoRetur=t.NoForm WHERE t.KodeMU=@mu AND t.KodePelanggan=@customer AND h.TglForm<@from
UNION ALL
SELECT -(x.JumlahBayar0+x.JumlahDiskon0) FROM tblunasjual h JOIN tblunasjual_item x ON x.NoForm=h.NoForm JOIN tbaset t ON x.KodeAset=t.Kode WHERE t.K_KodeMU=@mu AND t.K_KodePelanggan=@customer AND t.K_Status='J' AND h.TglForm<@from
UNION ALL
SELECT -(x.JumlahBayar0+x.JumlahDiskon0) FROM tblunasjual h JOIN tblunasjual_item x ON x.NoForm=h.NoForm JOIN tbbg t ON x.NoGiro=t.NoForm WHERE @mu=@muDef AND t.KodePelanggan=@customer AND t.bTolak='1' AND h.TglForm<@from
) awal
""";

    private const string ReceivableCardSql = """
SELECT 'FJ' Tipe, t.NoForm NoForm, t.TglForm Tanggal, '01' Urut, CONCAT('Faktur Penjualan ',t.NoForm) Keterangan, (t.TotalNET-(t.JumlahVia1+t.JumlahVia2-t.JumlahSaldo))-IF(c.KodeTipePajak IN ('02','03'), t.TotalPajak, 0) Debet, NULL Kredit, (SELECT MIN(p.NoFakturPajak) FROM tbfakturpajak p WHERE p.NoForm=t.NoForm AND p.TipeForm='FJ') NoFakturPajak
  FROM tbfakturjual t JOIN tbpelanggan c ON c.Kode=t.KodePelanggan WHERE t.TipeForm='FJ' AND t.KodeMU=@mu AND t.KodePelanggan=@customer AND t.TglForm BETWEEN @from AND @to HAVING Debet<>0
UNION ALL
SELECT 'CN' Tipe, t.NoForm NoForm, t.TglForm Tanggal, '02' Urut, CONCAT('Credit Note ',t.NoForm) Keterangan, -(t.TotalNET-(t.JumlahVia1+t.JumlahVia2-t.JumlahSaldo)) Debet, NULL Kredit, '' NoFakturPajak
  FROM tbfakturjual t WHERE t.TipeForm='CN' AND t.KodeMU=@mu AND t.KodePelanggan=@customer AND NOT EXISTS (SELECT 1 FROM tbfjcn f WHERE f.NoFormCN=t.NoForm) AND t.TglForm BETWEEN @from AND @to HAVING Debet<>0
UNION ALL
SELECT 'SSVJ' Tipe, t.NoForm NoForm, t.TglSelesai Tanggal, '03' Urut, CONCAT('Service Customer ',t.NoForm) Keterangan, t.TotalBiaya-(t.JumlahVia1+t.JumlahVia2-t.JumlahSaldo) Debet, NULL Kredit, '' NoFakturPajak
  FROM tbservispelanggan t WHERE @mu=@muDef AND t.KodePelanggan=@customer AND t.TglSelesai BETWEEN @from AND @to HAVING Debet<>0
UNION ALL
SELECT 'RJ' Tipe, t.NoForm NoForm, t.TglForm Tanggal, '04' Urut, CONCAT('Retur Penjualan ',t.NoForm) Keterangan, -(t.TotalNET-(t.JumlahVia1+t.JumlahVia2-t.JumlahSaldo)) Debet, NULL Kredit, (SELECT MIN(CONCAT('RET: ',p.NoTeretur)) FROM tbfakturpajak p WHERE p.NoForm=t.NoForm AND p.TipeForm='RJ') NoFakturPajak
  FROM tbreturjual t WHERE t.KodeMU=@mu AND t.KodePelanggan=@customer AND NOT EXISTS (SELECT 1 FROM tbfjcn f WHERE f.NoFormRJ=t.NoForm) AND t.TglForm BETWEEN @from AND @to HAVING Debet<>0
UNION ALL
SELECT 'KA' Tipe, t.Kode NoForm, t.K_TglRef Tanggal, '05' Urut, CONCAT('Pelepasan Aset ',t.Kode) Keterangan, t.K_HargaJual-(t.K_JumlahVia1+t.K_JumlahVia2-t.K_JumlahSaldo) Debet, NULL Kredit, '' NoFakturPajak
  FROM tbaset t WHERE t.K_KodeMU=@mu AND t.K_KodePelanggan=@customer AND t.K_Status='J' AND t.K_TglRef BETWEEN @from AND @to HAVING Debet<>0
UNION ALL
SELECT 'BG', t.NoForm, t.JatuhTempo, '03', CONCAT('Giro Ditolak ',t.NamaBank,' ',t.NoBG), t.Jumlah Debet, NULL, ''
  FROM tbbg t WHERE @mu=@muDef AND t.KodePelanggan=@customer AND t.bTolak='1' AND t.JatuhTempo BETWEEN @from AND @to HAVING Debet<>0
UNION ALL
SELECT 'LJ', h.NoForm, h.TglForm, '06', CONCAT('Pelunasan Penjualan ',h.NoForm,': Faktur ',t.NoForm), NULL, x.JumlahBayar0+x.JumlahDiskon0, ''
  FROM tblunasjual h JOIN tblunasjual_item x ON x.NoForm=h.NoForm JOIN tbfakturjual t ON x.NoFaktur=t.NoForm WHERE t.TipeForm='FJ' AND t.KodeMU=@mu AND t.KodePelanggan=@customer AND h.TglForm BETWEEN @from AND @to
UNION ALL
SELECT 'LJ', h.NoForm, h.TglForm, '07', CONCAT('Pelunasan Penjualan ',h.NoForm,': Credit Note ',t.NoForm), NULL, x.JumlahBayar0+x.JumlahDiskon0, ''
  FROM tblunasjual h JOIN tblunasjual_item x ON x.NoForm=h.NoForm JOIN tbfakturjual t ON x.NoFaktur=t.NoForm WHERE t.TipeForm='CN' AND t.KodeMU=@mu AND t.KodePelanggan=@customer AND h.TglForm BETWEEN @from AND @to
UNION ALL
SELECT 'LJ', h.NoForm, h.TglForm, '08', CONCAT('Pelunasan Penjualan ',h.NoForm,': Service ',t.NoForm), NULL, x.JumlahBayar0+x.JumlahDiskon0, ''
  FROM tblunasjual h JOIN tblunasjual_item x ON x.NoForm=h.NoForm JOIN tbservispelanggan t ON x.NoServis=t.NoForm WHERE @mu=@muDef AND t.KodePelanggan=@customer AND h.TglForm BETWEEN @from AND @to
UNION ALL
SELECT 'LJ', h.NoForm, h.TglForm, '09', CONCAT('Pelunasan Penjualan ',h.NoForm,': Retur ',t.NoForm), NULL, x.JumlahBayar0+x.JumlahDiskon0, ''
  FROM tblunasjual h JOIN tblunasjual_item x ON x.NoForm=h.NoForm JOIN tbreturjual t ON x.NoRetur=t.NoForm WHERE t.KodeMU=@mu AND t.KodePelanggan=@customer AND h.TglForm BETWEEN @from AND @to
UNION ALL
SELECT 'LJ', h.NoForm, h.TglForm, '10', CONCAT('Pelunasan Penjualan ',h.NoForm,': Aset ',t.Kode), NULL, x.JumlahBayar0+x.JumlahDiskon0, ''
  FROM tblunasjual h JOIN tblunasjual_item x ON x.NoForm=h.NoForm JOIN tbaset t ON x.KodeAset=t.Kode WHERE t.K_KodeMU=@mu AND t.K_KodePelanggan=@customer AND t.K_Status='J' AND h.TglForm BETWEEN @from AND @to
UNION ALL
SELECT 'LJ', h.NoForm, h.TglForm, '08', CONCAT('Pelunasan Penjualan ',h.NoForm,': Giro Ditolak ',CONCAT(t.NamaBank,' ',t.NoBG)), NULL, x.JumlahBayar0+x.JumlahDiskon0, ''
  FROM tblunasjual h JOIN tblunasjual_item x ON x.NoForm=h.NoForm JOIN tbbg t ON x.NoGiro=t.NoForm WHERE @mu=@muDef AND t.KodePelanggan=@customer AND t.bTolak='1' AND h.TglForm BETWEEN @from AND @to
ORDER BY Tanggal, Urut, NoForm
""";

    /// <summary>Laba rugi penjualan per dokumen (Lap_LRPerFaktur); rekap pelanggan, area, dan salesman dihitung dari sini.</summary>
    public async Task<List<ProfitDocumentRow>> ProfitByDocumentAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        Require(from.Date <= to.Date, "Rentang tanggal terbalik.");
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var costs = await CostsAsync(work, to.Date);
        var parameters = new Dictionary<string, object?> { ["from"] = from.Date, ["to"] = to.Date };
        var cost = (await SoldLinesAsync(work, parameters))
            .GroupBy(l => (l.Tipe, l.NoForm.ToUpperInvariant()))
            .ToDictionary(g => g.Key, g => g.Sum(l => l.Qty * (costs.Find(l.KodeBarang, l.Date, withServices: true) is { } c ? c.Average + c.Shipping : 0)));
        return (await work.Rows(ProfitDocumentsSql, parameters)).Select(r =>
        {
            var (type, noForm) = (Text(r["Tipe"]), Text(r["NoForm"]));
            var sign = type == "RJ" ? -1 : 1;
            var value = Number(r["Nilai"]);
            var hpp = cost.GetValueOrDefault((type, noForm.ToUpperInvariant()));
            return new ProfitDocumentRow(type, noForm, Date(r["TglForm"]) ?? from.Date, Text(r["KodePelanggan"]), Text(r["NamaPelanggan"]),
                Text(r["KodeSalesman"]), Text(r["NamaSalesman"]), Text(r["KodeAreaPelanggan"]), Text(r["NamaArea"]), Text(r["KodeTipePelanggan"]),
                sign * Number(r["TotalNET"]), sign * value, sign * hpp, sign * (value - hpp), Number(r["Terutang"]));
        }).OrderBy(r => r.Tipe, StringComparer.Ordinal).ThenBy(r => r.NoForm, StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>Laba rugi penjualan per barang (Lap_LRPerItem2): satu baris per barang per dokumen; isi paket dijumlah ke paketnya.</summary>
    public async Task<List<ProfitItemRow>> ProfitByItemAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        Require(from.Date <= to.Date, "Rentang tanggal terbalik.");
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var costs = await CostsAsync(work, to.Date);
        var lines = await SoldLinesAsync(work, new() { ["from"] = from.Date, ["to"] = to.Date });
        var products = (await work.Rows("""
            SELECT b.Kode, b.Nama, b.KodeGrup, b.KodeMerk, b.KodeDivisi, p.Nama Pemasok, b.Satuan1, b.Satuan2, b.Satuan3, b.Satuan4
            FROM tbbarang b LEFT JOIN tbpemasok p ON p.Kode=b.KodePemasok
            """)).ToDictionary(r => Text(r["Kode"]), StringComparer.OrdinalIgnoreCase);

        // Baris isi paket ikut baris paket di atasnya.
        var sold = new List<List<SoldLine>>();
        foreach (var document in lines.GroupBy(l => (l.Tipe, l.NoForm)))
        {
            List<SoldLine>? current = null;
            foreach (var line in document.OrderBy(l => l.No))
            {
                if (!line.IsPackagePart || current is null) sold.Add(current = []);
                current.Add(line);
            }
        }

        Require(sold.Count <= MaxRows, $"Lebih dari {MaxRows.ToString("#,##0", CultureInfo.GetCultureInfo("id-ID"))} baris. Persempit rentang tanggalnya.");

        var result = new List<ProfitItemRow>();
        foreach (var group in sold)
        {
            var head = group[0];
            if (!products.TryGetValue(head.KodeItem, out var product)) continue;
            var sign = head.Tipe == "RJ" ? -1 : 1;
            decimal value = 0, hpp = 0, dpp = 0, purchase = 0;
            foreach (var line in group)
            {
                value += sign * line.Value;
                dpp += sign * line.Dpp;
                if (costs.Find(line.KodeBarang, line.Date, withServices: false) is not { } c) continue;
                hpp += sign * line.Qty * (c.Average + c.Shipping);
                purchase += sign * line.Qty * c.Last;
            }

            var unit = new[] { "Satuan4", "Satuan3", "Satuan2", "Satuan1" }.Select(n => Text(product[n])).FirstOrDefault(u => u != "") ?? "";
            result.Add(new ProfitItemRow(head.Tipe, head.NoForm, head.Date, head.Customer, head.CustomerName,
                Text(product["Kode"]), Text(product["Nama"]), Text(product["KodeGrup"]), Text(product["KodeMerk"]), Text(product["KodeDivisi"]),
                Text(product["Pemasok"]), sign * head.UnitQty, head.Unit, sign * (head.IsPackagePart ? 0 : head.Qty), unit,
                head.Price, head.Discount, head.DiscountRp, sign * group.Sum(l => l.Gross), value, hpp, value - hpp,
                value == 0 ? 0 : Math.Round((value - hpp) / Math.Abs(value) * 100, 2), dpp, purchase, dpp - purchase));
        }

        return result.OrderBy(r => r.KodeBarang, StringComparer.OrdinalIgnoreCase).ThenBy(r => r.NoForm, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private sealed record SoldLine(string Tipe, string NoForm, DateTime Date, string Customer, string CustomerName, int No,
        string KodeBarang, string KodeItem, bool IsPackagePart, decimal UnitQty, string Unit, decimal Qty, decimal Price,
        string Discount, decimal DiscountRp, decimal Gross, decimal Value, decimal Dpp);

    private static async Task<List<SoldLine>> SoldLinesAsync(Work work, Dictionary<string, object?> parameters) =>
        (await work.Rows(SoldLinesSql, parameters)).Select(r => new SoldLine(Text(r["Tipe"]), Text(r["NoForm"]), Date(r["TglForm"]) ?? default,
            Text(r["KodePelanggan"]), Text(r["NamaPelanggan"]), (int)Number(r["NoItem"]), Text(r["KodeBarang"]), Text(r["KodeItem"]),
            Number(r["IsiPaket"]) == 1, Number(r["Qty"]), Text(r["Satuan"]), Number(r["QtyK"]), Number(r["HargaSatuan"]),
            Text(r["Diskon"]), Number(r["DiskonRp"]), Number(r["JumlahHarga"]), Number(r["Nilai"]), Number(r["Dpp"]))).ToList();

    private sealed record Cost(DateTime Date, string Source, decimal Last, decimal Shipping, decimal Average, bool ServiceOnly);

    private sealed class Costs(Dictionary<string, List<Cost>> byProduct)
    {
        /// <summary>Harga pokok terakhir pada atau sebelum tanggal jual.</summary>
        public Cost? Find(string product, DateTime date, bool withServices) =>
            byProduct.TryGetValue(product, out var list) ? list.FirstOrDefault(c => c.Date <= date && (withServices || !c.ServiceOnly)) : null;
    }

    private static async Task<Costs> CostsAsync(Work work, DateTime to)
    {
        var company = await work.Row("SELECT dtStartingPeriod FROM tbumum LIMIT 1");
        Require(company is not null, "Pengaturan perusahaan tidak ditemukan.");
        var rows = await work.Rows(CostSql, new() { ["start"] = company!["dtStartingPeriod"], ["to"] = to });
        return new Costs(rows.GroupBy(r => Text(r["KodeBarang"]), StringComparer.OrdinalIgnoreCase).ToDictionary(
            g => g.Key,
            g => g.Select(r => new Cost(Date(r["TglForm"]) ?? default, Text(r["Sumber"]), Number(r["HPPK"]), Number(r["FBKK"]),
                    Number(r["AvgHargaBeliK"]), Number(r["Jasa"]) == 1))
                .OrderByDescending(c => c.Date).ThenByDescending(c => c.Source, StringComparer.OrdinalIgnoreCase).ToList(),
            StringComparer.OrdinalIgnoreCase));
    }

    private const string CostSql = """
SELECT CAST('1900-01-01' AS DATE) TglForm, '0' Sumber, Kode KodeBarang, 0 HPPK, 0 FBKK, 0 AvgHargaBeliK, 1 Jasa FROM tbbarang WHERE KodeTipeBarang IN ('JAS','NON')
UNION ALL
SELECT CAST('1900-01-01' AS DATE), '0', KodeBarang, HPPK, FBKK, AvgHargaBeliK, 0 FROM tbqty GROUP BY KodeBarang
UNION ALL
SELECT t1.TglForm, CONCAT('9',t1.NoForm), t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK, 0
FROM tbfakturbeli t1 JOIN tbfakturbeli_item t2 ON t1.NoForm=t2.NoForm WHERE t1.TglForm BETWEEN @start AND @to AND t1.TipeForm='FB' AND (t1.TipeKirim='I' OR t1.TipeKirim='A') AND t2.TB_Terproses IS NULL AND t2.KN_Terproses IS NULL
UNION ALL
SELECT t1.TglForm, CONCAT('8',t1.NoForm), t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK, 0
FROM tbterimabarang t1 JOIN tbterimabarang_item t2 ON t1.NoForm=t2.NoForm WHERE t1.TglForm BETWEEN @start AND @to
UNION ALL
SELECT t1.TglForm, CONCAT('7',t1.NoForm), t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK, 0
FROM tbrepacking t1 JOIN tbrepacking_item t2 ON t1.NoForm=t2.NoForm WHERE t1.TglForm BETWEEN @start AND @to AND t2.QtyT>0
UNION ALL
SELECT t1.TglForm, CONCAT('6',t1.NoForm), t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK, 0
FROM tbkonsinyasi t1 JOIN tbkonsinyasi_item t2 ON t1.NoForm=t2.NoForm WHERE t1.TglForm BETWEEN @start AND @to AND t1.TipeKonsinyasi='S'
UNION ALL
SELECT t1.TglForm, '1', t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK, 0
FROM tbfakturbeli t1 JOIN tbfakturbeli_item t2 ON t1.NoForm=t2.NoForm WHERE t1.TglForm BETWEEN @start AND @to AND t1.TipeForm='DN' AND t1.TipePilih='PD'
""";

    private const string SoldLinesSql = """
SELECT 'FJ' Tipe, t.NoForm, t.TglForm, t.KodePelanggan, c.Nama NamaPelanggan, i.NoItem, i.Qty, i.Satuan, i.HargaSatuan, i.Diskon, i.DiskonRp, i.KodeBarang, IF(i.KodePaket IS NULL,i.KodeBarang,i.KodePaket) KodeItem, IF(i.KodePaket IS NULL,0,1) IsiPaket,
  i.QtyK, i.JumlahHarga JumlahHarga, i.JumlahHargaNET*t.KursMU Nilai, i.HargaJualDPP*t.KursMU Dpp
FROM tbfakturjual t JOIN tbfakturjual_item i ON t.NoForm=i.NoForm LEFT JOIN tbpelanggan c ON c.Kode=t.KodePelanggan
WHERE t.TglForm BETWEEN @from AND @to AND t.TipeForm='FJ' AND t.bPiutangAwal='0'
GROUP BY i.NoForm, i.KodeBarang, i.NoItem
UNION ALL
SELECT 'RJ' Tipe, t.NoForm, t.TglForm, t.KodePelanggan, c.Nama NamaPelanggan, i.NoItem, i.Qty, i.Satuan, i.HargaSatuan, i.Diskon, i.DiskonRp, i.KodeBarang, IF(i.KodePaket IS NULL,i.KodeBarang,i.KodePaket) KodeItem, IF(i.KodePaket IS NULL,0,1) IsiPaket,
  i.QtyK, i.JumlahHarga JumlahHarga, i.JumlahHargaNET*t.KursMU Nilai, i.HargaJualDPP*t.KursMU Dpp
FROM tbreturjual t JOIN tbreturjual_item i ON t.NoForm=i.NoForm LEFT JOIN tbpelanggan c ON c.Kode=t.KodePelanggan
WHERE t.TglForm BETWEEN @from AND @to AND t.KB_Teretur IS NULL
GROUP BY i.NoForm, i.KodeBarang, i.NoItem
""";

    private const string ProfitDocumentsSql = """
SELECT 'FJ' Tipe, t.NoForm, t.TglForm, t.KodePelanggan, c.Nama NamaPelanggan, t.KodeSalesman, s.Nama NamaSalesman,
  c.KodeAreaPelanggan, a.Nama NamaArea, c.KodeTipePelanggan, t.TotalNET, (t.TotalNET-t.BiayaKirim)*t.KursMU Nilai,
  t.TotalNET-(t.JumlahVia1+t.JumlahVia2-t.JumlahSaldo)-(SELECT IFNULL(SUM(x.JumlahBayar0+x.JumlahDiskon0),0) FROM tblunasjual h JOIN tblunasjual_item x ON x.NoForm=h.NoForm WHERE x.NoFaktur=t.NoForm AND x.TipeForm=t.TipeForm) Terutang
FROM tbfakturjual t LEFT JOIN tbpelanggan c ON c.Kode=t.KodePelanggan LEFT JOIN tbsalesman s ON s.Kode=t.KodeSalesman
  LEFT JOIN tbareapelanggan a ON a.Kode=c.KodeAreaPelanggan
WHERE t.TglForm BETWEEN @from AND @to AND t.TipeForm='FJ' AND t.bPiutangAwal='0'
UNION ALL
SELECT 'RJ' Tipe, t.NoForm, t.TglForm, t.KodePelanggan, c.Nama NamaPelanggan, t.KodeSalesman, s.Nama NamaSalesman,
  c.KodeAreaPelanggan, a.Nama NamaArea, c.KodeTipePelanggan, t.TotalNET, t.TotalNET*t.KursMU Nilai,
  -t.TotalNET-(t.JumlahVia1+t.JumlahVia2-t.JumlahSaldo)-(SELECT IFNULL(SUM(x.JumlahBayar0+x.JumlahDiskon0),0) FROM tblunasjual h JOIN tblunasjual_item x ON x.NoForm=h.NoForm WHERE x.NoRetur=t.NoForm AND x.TipeForm='RJ') Terutang
FROM tbreturjual t LEFT JOIN tbpelanggan c ON c.Kode=t.KodePelanggan LEFT JOIN tbsalesman s ON s.Kode=t.KodeSalesman
  LEFT JOIN tbareapelanggan a ON a.Kode=c.KodeAreaPelanggan
WHERE t.TglForm BETWEEN @from AND @to AND t.KB_Teretur IS NULL
""";

    private static InvoiceItemRow Row(Dictionary<string, object> r)
    {
        var smallest = new[] { "Satuan4", "Satuan3", "Satuan2", "Satuan1" }.Select(n => Text(r[n])).FirstOrDefault(u => u != "") ?? "";
        var dpp = Number(r["Dpp"]);
        var ppn = Number(r["Ppn"]);
        var shipping = Number(r["BiayaKirim"]);
        return new InvoiceItemRow(
            Text(r["NoForm"]), Convert.ToDateTime(r["TglForm"], CultureInfo.InvariantCulture), Text(r["KodeBarang"]), Text(r["NamaBarang"]),
            Text(r["KodeGrup"]), Text(r["KodeMerk"]), Text(r["KodeDivisi"]), Text(r["KodeGudang"]),
            Text(r["KodeSalesman"]), Text(r["NamaSalesman"]), Text(r["KodePelanggan"]), Text(r["NamaPelanggan"]), Text(r["Kota"]),
            Text(r["KodeAreaPelanggan"]), Text(r["KodeTipePelanggan"]),
            Number(r["Qty"]), Text(r["Satuan"]), Number(r["QtyK"]), smallest, Number(r["HargaSatuan"]), Text(r["Diskon"]), Number(r["DiskonRp"]),
            Text(r["bPajak"]) == "1",
            Number(r["JumlahHarga"]), Number(r["NETDiskonItem"]), Number(r["NETDiskonFaktur"]), Number(r["JumlahHargaNET"]),
            dpp, ppn, shipping, dpp + ppn + shipping, Text(r["KodeMU"]), Text(r["NoFakturPajak"]), Text(r["Catatan"]));
    }

    private static string Text(object value) => value is DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    private static decimal Number(object value) => value is DBNull || Text(value) == "" ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);

    private static void Require(bool ok, string message)
    {
        if (!ok) throw new PurchaseRejectedException(message);
    }
}

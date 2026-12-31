using System.Globalization;

namespace TokoProBlaze.Infrastructure;

public sealed record SalesLineRow(string NoForm, DateTime TglForm, string Status, string KodePelanggan, string NamaPelanggan, string NamaSalesman, string KodeBarang, string NamaBarang, string Gudang, decimal Qty, string Satuan, decimal QtyKecil, string SatuanKecil, string QtyTerproses, string QtyPending, decimal HargaSatuan, string Diskon, decimal JumlahHarga, string Jenis, string Referensi, string Faktur, string Catatan);

public sealed record CollectionLineRow(string NoForm, DateTime TglForm, string Status, string NamaKolektor, string NamaSalesman, string Tipe, string NoTertagih, string KodePelanggan, string NamaPelanggan, decimal NilaiNota, decimal Ditagih, decimal Terlunasi, string Catatan);

/// <summary>Daftar Detail pesanan, pengiriman, retur, dan penagihan (Det_PJ, Det_KJ, Det_RJ, Det_TG): satu baris per item.</summary>
public sealed class LegacyMySqlSalesDetails(string connectionString)
{
    private const int MaxRows = 30000;

    // Kolom yang hanya dimiliki sebagian jenis diisi kosong di jenis lain.
    private static readonly Dictionary<string, (string Table, string Columns, string Where)> Kinds = new()
    {
        ["pesanan"] = ("tbpesanjual", """
            CONCAT(IF(i.QtyTerprosesK>=i.QtyK,'Completed | ',''),IF(t.Status='M','Belum Disetujui',IF(t.Status LIKE '%A','Mengantri',
              IF(t.Status LIKE '%U','Menunggu',IF(t.Status LIKE '%P','Terproses',IF(t.Status LIKE '%C','Closed','')))))) Status,
            '' Gudang, QTY_FORMAT(b.Kode,i.QtyTerprosesK,NULL,' ',',') QtyTerproses,
            QTY_FORMAT(b.Kode,i.QtyK-i.QtyTerprosesK,CONCAT('!!!',i.Satuan),' ',',') QtyPending, '' Jenis, '' Referensi, '' Faktur
            """, "AND t.Status<>''"),
        ["kirim"] = ("tbkirimbarang", """
            '' Status, i.KodeGudang Gudang, '' QtyTerproses, '' QtyPending, '' Jenis, i.PJ_Terproses Referensi, i.FJ_Terproses Faktur
            """, ""),
        ["retur"] = ("tbreturjual", """
            '' Status, i.KodeGudang Gudang, '' QtyTerproses, '' QtyPending,
            IF(t.FJ_Teretur IS NOT NULL,'Faktur Penjualan',IF(t.KB_Teretur IS NOT NULL,'Pengiriman Barang','')) Jenis,
            CONCAT(IFNULL(t.FJ_Teretur,''),IFNULL(t.KB_Teretur,'')) Referensi, '' Faktur
            """, ""),
    };

    public async Task<List<SalesLineRow>> LinesAsync(string kind, DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        if (!Kinds.TryGetValue(kind, out var definition)) throw new PurchaseRejectedException("Daftar tidak dikenal.");
        var rows = await QueryAsync($"""
            SELECT t.NoForm, t.TglForm, t.KodePelanggan, c.Nama NamaPelanggan, s.Nama NamaSalesman, t.Catatan,
              i.KodeBarang, i.NamaBarang, i.Qty, i.Satuan, i.QtyK, b.Satuan1, b.Satuan2, b.Satuan3, b.Satuan4,
              i.HargaSatuan, i.Diskon, i.JumlahHarga, {definition.Columns}
            FROM {definition.Table} t
            JOIN {definition.Table}_item i ON i.NoForm=t.NoForm
            JOIN tbbarang b ON b.Kode=i.KodeBarang
            LEFT JOIN tbpelanggan c ON c.Kode=t.KodePelanggan
            LEFT JOIN tbsalesman s ON s.Kode=t.KodeSalesman
            WHERE t.TglForm BETWEEN @from AND @to AND i.KodePaket IS NULL {definition.Where}
            ORDER BY i.KodeBarang, t.TglForm, t.NoForm, i.NoItem
            LIMIT {MaxRows + 1}
            """, from, to, cancellationToken);
        return rows.Select(r => new SalesLineRow(Text(r["NoForm"]), Date(r["TglForm"]), Text(r["Status"]), Text(r["KodePelanggan"]),
            Text(r["NamaPelanggan"]), Text(r["NamaSalesman"]), Text(r["KodeBarang"]), Text(r["NamaBarang"]), Text(r["Gudang"]),
            Number(r["Qty"]), Text(r["Satuan"]), Number(r["QtyK"]),
            new[] { "Satuan4", "Satuan3", "Satuan2", "Satuan1" }.Select(n => Text(r[n])).FirstOrDefault(u => u != "") ?? "",
            Text(r["QtyTerproses"]), Text(r["QtyPending"]), Number(r["HargaSatuan"]), Text(r["Diskon"]), Number(r["JumlahHarga"]),
            Text(r["Jenis"]), Text(r["Referensi"]), Text(r["Faktur"]), Text(r["Catatan"]))).ToList();
    }

    public async Task<List<CollectionLineRow>> CollectionLinesAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var rows = await QueryAsync($"""
            SELECT t.NoForm, t.TglForm, IF(t.Status='U','Menunggu','Kembali') Status, k.Nama NamaKolektor, s.Nama NamaSalesman, t.Catatan,
              i.TipeForm Tipe,
              CONCAT(IFNULL(i.NoFaktur,''),IFNULL(i.NoRetur,''),IFNULL(i.NoServis,''),IFNULL(i.KodeAset,''),
                IFNULL((SELECT CONCAT(NamaBank,' ',NoBG) FROM tbbg WHERE NoForm=i.NoGiro),''),IFNULL(i.NoTagih,'')) NoTertagih,
              COALESCE((SELECT KodePelanggan FROM tbfakturjual WHERE NoForm=i.NoFaktur), (SELECT KodePelanggan FROM tbreturjual WHERE NoForm=i.NoRetur),
                (SELECT K_KodePelanggan FROM tbaset WHERE Kode=i.KodeAset), (SELECT KodePelanggan FROM tbservispelanggan WHERE NoForm=i.NoServis),
                i.TGRekap_KodePelanggan, (SELECT KodePelanggan FROM tbbg WHERE NoForm=i.NoGiro)) KodePelanggan,
              COALESCE((SELECT TotalNET FROM tbfakturjual WHERE NoForm=i.NoFaktur), (SELECT TotalNET FROM tbreturjual WHERE NoForm=i.NoRetur),
                (SELECT K_HargaJual FROM tbaset WHERE Kode=i.KodeAset), (SELECT TotalBiaya FROM tbservispelanggan WHERE NoForm=i.NoServis),
                IF(i.NoTagih IS NOT NULL, i.TGRekap_TotalNET, NULL), (SELECT Jumlah FROM tbbg WHERE NoForm=i.NoGiro)) NilaiNota,
              i.JumlahPiutang, i.DiskonSB
            FROM tbtagihjual t
            JOIN tbtagihjual_item i ON i.NoForm=t.NoForm
            LEFT JOIN tbkolektor k ON k.Kode=t.KodeKolektor
            LEFT JOIN tbsalesman s ON s.Kode=t.KodeSalesman
            WHERE t.TglForm BETWEEN @from AND @to
            ORDER BY t.TglForm, t.NoForm, i.NoItem
            LIMIT {MaxRows + 1}
            """, from, to, cancellationToken);

        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var names = (await work.Rows("SELECT Kode, Nama FROM tbpelanggan"))
            .ToDictionary(r => Text(r["Kode"]), r => Text(r["Nama"]), StringComparer.OrdinalIgnoreCase);

        return rows.Select(r =>
        {
            var type = Text(r["Tipe"]);
            var value = Number(r["NilaiNota"]);
            var billed = Number(r["JumlahPiutang"]);
            // CN dan retur mengurangi tagihan; potongan SB hanya untuk faktur.
            var settled = type switch
            {
                "FJ" => value - billed - Number(r["DiskonSB"]),
                "CN" or "RJ" => -value - billed,
                _ => value - billed,
            };
            var customer = Text(r["KodePelanggan"]);
            return new CollectionLineRow(Text(r["NoForm"]), Date(r["TglForm"]), Text(r["Status"]), Text(r["NamaKolektor"]),
                Text(r["NamaSalesman"]), type, Text(r["NoTertagih"]), customer, names.GetValueOrDefault(customer, ""), value, billed,
                settled, Text(r["Catatan"]));
        }).ToList();
    }

    private async Task<List<Dictionary<string, object>>> QueryAsync(string sql, DateTime from, DateTime to, CancellationToken cancellationToken)
    {
        if (from.Date > to.Date) throw new PurchaseRejectedException("Rentang tanggal terbalik.");
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows(sql, new() { ["from"] = from.Date, ["to"] = to.Date });
        if (rows.Count > MaxRows) throw new PurchaseRejectedException($"Lebih dari {MaxRows} baris. Persempit rentang tanggalnya.");
        return rows;
    }

    private static string Text(object value) => value switch
    {
        DBNull => "",
        byte[] bytes => System.Text.Encoding.UTF8.GetString(bytes),
        _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? "",
    };

    private static decimal Number(object value) => value is DBNull ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);

    private static DateTime Date(object value) => Convert.ToDateTime(value, CultureInfo.InvariantCulture);
}

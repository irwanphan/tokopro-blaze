using System.Globalization;

namespace TokoProBlaze.Infrastructure;

public sealed record PurchaseLineRow(string NoForm, DateTime TglForm, string Status, string KodePemasok, string NamaPemasok, string KodeBarang, string NamaBarang, string Gudang, decimal Qty, string Satuan, decimal QtyKecil, string SatuanKecil, string QtyTerproses, string QtyPending, decimal HargaSatuan, string Diskon, decimal DiskonHarga, decimal DiskonJumlah, decimal JumlahHarga, string Jenis, string Referensi, string Faktur, string Catatan);

/// <summary>Daftar Detail pesanan, faktur, penerimaan, dan retur pembelian (Det_PB, Det_FB, Det_TB, Det_RB): satu baris per item.</summary>
public sealed class LegacyMySqlPurchaseDetails(string connectionString)
{
    private const int MaxRows = 30000;

    // Kolom yang hanya dimiliki sebagian jenis diisi kosong di jenis lain.
    private static readonly Dictionary<string, (string Table, string Columns, string Where)> Kinds = new()
    {
        ["pesanan"] = ("tbpesanbeli", """
            CONCAT(IF(i.QtyTerprosesK>=i.QtyK,'Completed | ',''),IF(t.Status='M','Belum Disetujui',IF(t.Status LIKE '%A','Mengantri',
              IF(t.Status LIKE '%U','Menunggu',IF(t.Status LIKE '%P','Terproses',IF(t.Status LIKE '%C','Closed','')))))) Status,
            '' Gudang, QTY_FORMAT(b.Kode,i.QtyTerprosesK,NULL,' ',',') QtyTerproses,
            QTY_FORMAT(b.Kode,i.QtyK-i.QtyTerprosesK,CONCAT('!!!',i.Satuan),' ',',') QtyPending, '' Jenis, '' Referensi, '' Faktur
            """, "AND t.Status<>''"),
        ["faktur"] = ("tbfakturbeli", """
            '' Status, i.KodeGudang Gudang, '' QtyTerproses, '' QtyPending, '' Jenis,
            CONCAT_WS(', ',NULLIF(i.PB_Terproses,''),NULLIF(i.TB_Terproses,''),NULLIF(i.KN_Terproses,'')) Referensi, '' Faktur
            """, "AND t.TipeForm='FB' AND t.bHutangAwal='0'"),
        ["terima"] = ("tbterimabarang", """
            '' Status, i.KodeGudang Gudang, '' QtyTerproses, '' QtyPending, '' Jenis, i.PB_Terproses Referensi,
            COALESCE(NULLIF(i.FB_Terproses,''),t.FB_Pemroses) Faktur
            """, ""),
        ["retur"] = ("tbreturbeli", """
            '' Status, i.KodeGudang Gudang, '' QtyTerproses, '' QtyPending,
            IF(t.FB_Teretur IS NOT NULL,'Faktur Pembelian',IF(t.TB_Teretur IS NOT NULL,'Penerimaan Barang','')) Jenis,
            CONCAT(IFNULL(t.FB_Teretur,''),IFNULL(t.TB_Teretur,'')) Referensi, '' Faktur
            """, ""),
    };

    public async Task<List<PurchaseLineRow>> LinesAsync(string kind, DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        if (!Kinds.TryGetValue(kind, out var definition)) throw new PurchaseRejectedException("Daftar tidak dikenal.");
        if (from.Date > to.Date) throw new PurchaseRejectedException("Rentang tanggal terbalik.");
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows($"""
            SELECT t.NoForm, t.TglForm, t.KodePemasok, p.Nama NamaPemasok, t.Catatan,
              i.KodeBarang, i.NamaBarang, i.Qty, i.Satuan, i.QtyK, b.Satuan1, b.Satuan2, b.Satuan3, b.Satuan4,
              i.HargaSatuan, i.Diskon, i.DiskonRp, i.DiskonRp2, i.JumlahHarga, {definition.Columns}
            FROM {definition.Table} t
            JOIN {definition.Table}_item i ON i.NoForm=t.NoForm
            JOIN tbbarang b ON b.Kode=i.KodeBarang
            LEFT JOIN tbpemasok p ON p.Kode=t.KodePemasok
            WHERE t.TglForm BETWEEN @from AND @to {definition.Where}
            ORDER BY i.KodeBarang, t.TglForm, t.NoForm, i.NoItem
            LIMIT {MaxRows + 1}
            """, new() { ["from"] = from.Date, ["to"] = to.Date });
        if (rows.Count > MaxRows) throw new PurchaseRejectedException($"Lebih dari {MaxRows} baris. Persempit rentang tanggalnya.");
        return rows.Select(r => new PurchaseLineRow(Text(r["NoForm"]), Convert.ToDateTime(r["TglForm"], CultureInfo.InvariantCulture),
            Text(r["Status"]), Text(r["KodePemasok"]), Text(r["NamaPemasok"]), Text(r["KodeBarang"]), Text(r["NamaBarang"]), Text(r["Gudang"]),
            Number(r["Qty"]), Text(r["Satuan"]), Number(r["QtyK"]),
            new[] { "Satuan4", "Satuan3", "Satuan2", "Satuan1" }.Select(n => Text(r[n])).FirstOrDefault(u => u != "") ?? "",
            Text(r["QtyTerproses"]), Text(r["QtyPending"]), Number(r["HargaSatuan"]), Text(r["Diskon"]), Number(r["DiskonRp"]),
            Number(r["DiskonRp2"]), Number(r["JumlahHarga"]), Text(r["Jenis"]), Text(r["Referensi"]), Text(r["Faktur"]), Text(r["Catatan"]))).ToList();
    }

    private static string Text(object value) => value switch
    {
        DBNull => "",
        byte[] bytes => System.Text.Encoding.UTF8.GetString(bytes),
        _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? "",
    };

    private static decimal Number(object value) => value is DBNull ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
}

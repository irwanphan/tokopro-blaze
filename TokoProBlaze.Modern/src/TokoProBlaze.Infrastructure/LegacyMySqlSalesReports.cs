using System.Globalization;

namespace TokoProBlaze.Infrastructure;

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

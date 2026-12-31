namespace TokoProBlaze.Blazor.Features.Inventori.Models;

public sealed record StockCardRow(
    DateTime? Tanggal, string Keterangan, string Batch, DateTime? Kedaluwarsa, string NoTransaksi, string NoForm,
    string Masuk, string Keluar, string QtyReady, string QtyTotal, decimal Ready, decimal Total);

public sealed record StockMovementRow(
    string Kode, string Nama, string Awal, string Masuk, string Keluar, string Koreksi, string Mutasi, string Akhir,
    string TotalAwal, string TotalMasuk, string TotalKeluar, string TotalKoreksi, string TotalMutasi, string TotalAkhir);

public sealed record BestSellerRow(string Grup, string Kode, string Nama, string IsiSatuan, string QtyLaku, decimal Qty);

public sealed record UnsoldRow(
    string Kode, string Nama, string IsiSatuan, DateTime? TerakhirBeli, string FakturBeli, string NotaPemasok, string QtyBeli,
    string QtyTotal, string QtyReady, int? HariPasif, string TerakhirJual);

public sealed record TransferDetailRow(
    string NoForm, DateTime Tanggal, string DariGudang, string DariRak, string KeGudang, string KeRak, string Kode, string Nama,
    decimal Qty, string Satuan, DateTime? Kedaluwarsa);

public sealed record AdjustmentDetailRow(
    string NoForm, DateTime Tanggal, string Kode, string Nama, decimal Qty, string Satuan, decimal HargaSatuan, decimal JumlahHarga,
    decimal JumlahHpp, string StockOpname);

public sealed record ReportItem(string Kode, string Nama);

public sealed record ReportWarehouse(string Kode, string Nama);
public sealed record ExpiringRow(
    string Kode, string Nama, string Gudang, string Rak, DateTime TglExpired, string Batch, string QtySisa, decimal Qty, string Tipe,
    string Divisi, string Merk, string Grup, string IsiSatuan, string Ukuran, string KodePemasok, string Pemasok);

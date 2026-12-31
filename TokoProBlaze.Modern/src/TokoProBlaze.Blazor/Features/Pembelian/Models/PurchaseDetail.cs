namespace TokoProBlaze.Blazor.Features.Pembelian.Models;

public sealed record PurchaseLineRow(string NoForm, DateTime TglForm, string Status, string KodePemasok, string NamaPemasok, string KodeBarang, string NamaBarang, string Gudang, decimal Qty, string Satuan, decimal QtyKecil, string SatuanKecil, string QtyTerproses, string QtyPending, decimal HargaSatuan, string Diskon, decimal DiskonHarga, decimal DiskonJumlah, decimal JumlahHarga, string Jenis, string Referensi, string Faktur, string Catatan);

namespace TokoProBlaze.Blazor.Features.Penjualan.Models;

public sealed record SalesLineRow(string NoForm, DateTime TglForm, string Status, string KodePelanggan, string NamaPelanggan, string NamaSalesman, string KodeBarang, string NamaBarang, string Gudang, decimal Qty, string Satuan, decimal QtyKecil, string SatuanKecil, string QtyTerproses, string QtyPending, decimal HargaSatuan, string Diskon, decimal JumlahHarga, string Jenis, string Referensi, string Faktur, string Catatan);

public sealed record CollectionLineRow(string NoForm, DateTime TglForm, string Status, string NamaKolektor, string NamaSalesman, string Tipe, string NoTertagih, string KodePelanggan, string NamaPelanggan, decimal NilaiNota, decimal Ditagih, decimal Terlunasi, string Catatan);

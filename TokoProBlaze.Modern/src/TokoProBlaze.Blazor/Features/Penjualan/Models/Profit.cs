namespace TokoProBlaze.Blazor.Features.Penjualan.Models;

public sealed record ProfitDocumentRow(
    string Tipe, string NoForm, DateTime TglForm, string KodePelanggan, string NamaPelanggan, string KodeSalesman, string NamaSalesman,
    string Area, string NamaArea, string TipePelanggan, decimal Total, decimal Nilai, decimal Hpp, decimal Laba, decimal Terutang);

public sealed record ProfitItemRow(
    string Tipe, string NoForm, DateTime TglForm, string KodePelanggan, string NamaPelanggan, string KodeBarang, string NamaBarang,
    string Grup, string Merk, string Divisi, string Pemasok, decimal Qty, string Satuan, decimal QtyKecil, string SatuanKecil,
    decimal HargaSatuan, string Diskon, decimal DiskonRp, decimal JumlahHarga, decimal Nilai, decimal Hpp, decimal Laba, decimal Margin,
    decimal Dpp, decimal HppBeli, decimal LabaBeli);

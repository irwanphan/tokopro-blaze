namespace TokoProBlaze.Blazor.Features.Inventori.Models;

public sealed record CostRow(
    string Kode, string Nama, string IsiSatuan, string Grup, decimal Hpp, decimal HppFbk, decimal HargaBeli1, string Diskon,
    decimal HargaBeli2, decimal SelisihHpp, decimal Selisih12, decimal Selisih2Avg);

public sealed record CostTableRow(
    DateTime? Tanggal, string Keterangan, string NamaBarang, string Tipe, string NoForm, string Masuk, string Keluar,
    string QtyReady, string QtyTotal, decimal HargaSatuan, decimal Hpp, decimal Fbk, decimal HppFbk);

public sealed record StockValueRow(
    string Kode, string Nama, string IsiSatuan, string Catatan, string Grup, decimal Hpp, decimal HppFbk,
    string Qty, decimal Nilai, decimal NilaiFbk, string QtyTotal, decimal NilaiTotal, decimal NilaiTotalFbk);

public sealed record StockValue2Row(
    string Kode, string Nama, string IsiSatuan, string Grup, decimal HppFbk, string Qty, decimal Nilai);

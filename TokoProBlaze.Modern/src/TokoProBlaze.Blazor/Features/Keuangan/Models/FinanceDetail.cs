namespace TokoProBlaze.Blazor.Features.Keuangan.Models;

public sealed record FinanceLineRow(string NoForm, DateTime TglForm, DateTime? TglEfektif, string KodePihak, string Pihak, string Petugas, string Tipe, string NoDokumen, string Kode, string Nama, decimal Qty, string Satuan, decimal Harga, decimal Nilai, decimal Bayar, decimal Diskon, decimal Debet, decimal Kredit, string Keterangan, string Catatan);

namespace TokoProBlaze.Blazor.Features.Keuangan.Models;

public sealed record CashBalanceRow(string Kode, string Nama, decimal SaldoAwal, decimal Masuk, decimal Keluar, decimal SaldoAkhir, string Keterangan);

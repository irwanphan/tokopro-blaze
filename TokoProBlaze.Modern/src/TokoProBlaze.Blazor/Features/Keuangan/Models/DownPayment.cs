namespace TokoProBlaze.Blazor.Features.Keuangan.Models;

public sealed record DownPaymentDraft(
    string NoForm, DateTime TglForm, string TipeDP, string KodePihak, string KodeAkunVia, decimal Jumlah, string Catatan);
public sealed record StoredDownPayment(DownPaymentDraft Draft, string Dipakai, string Pesanan, bool LewatGiro, int Versi);
public sealed record DownPaymentRow(
    string NoForm, DateTime TglForm, string Tipe, string KodePihak, string NamaPihak, string Rekening, decimal Jumlah, string Dipakai, string Catatan);
public sealed record DownPaymentOptions(List<CashAccount> Kas, List<CashAccount> Pelanggan, List<CashAccount> Pemasok);

namespace TokoProBlaze.Blazor.Features.Keuangan.Models;

public sealed record RefundDraft(
    string NoForm, DateTime TglForm, string TipeRefund, string KodePihak, string Sumber, string KodeAkunVia, decimal Jumlah, string Catatan);
public sealed record StoredRefund(RefundDraft Draft, bool Terbatas, int Versi);
public sealed record RefundSource(string Sumber, string NoForm, DateTime TglForm, decimal Jumlah);
public sealed record RefundRow(
    string NoForm, DateTime TglForm, string Tipe, string KodePihak, string NamaPihak, string Sumber, string Rekening, decimal Jumlah, string Catatan);
public sealed record RefundOptions(List<CashAccount> Kas, List<CashAccount> Pelanggan, List<CashAccount> Pemasok);

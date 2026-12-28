namespace TokoProBlaze.Blazor.Features.Keuangan.Models;

public sealed record CashDraftLine(string KodeAkun, string Keterangan, decimal Jumlah, int Prorata = 0);
public sealed record CashDraft(
    string NoForm, DateTime TglForm, string Pihak, string Catatan, List<CashDraftLine> Items,
    string KodeKas1, decimal Jumlah1, string? KodeKas2 = null, decimal Jumlah2 = 0);
public sealed record StoredCash(CashDraft Draft, int Versi);
public sealed record CashRow(string NoForm, DateTime TglForm, string Pihak, string Kas, decimal Total, string Catatan);
public sealed record CashAccount(string Kode, string Nama);
public sealed record CashAccounts(List<CashAccount> Kas, List<CashAccount> Semua);

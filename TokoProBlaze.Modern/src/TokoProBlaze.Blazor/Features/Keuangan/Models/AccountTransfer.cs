namespace TokoProBlaze.Blazor.Features.Keuangan.Models;

public sealed record AccountTransferDraft(
    string NoForm, DateTime TglForm, string Dari, string Tuju, decimal JumlahTransfer, decimal JumlahDiterima, string Catatan,
    decimal BiayaKirim = 0, string? AkunBiayaKirim = null, string? ViaBiayaKirim = null,
    string? AkunSelisih = null,
    decimal BiayaTerima = 0, string? AkunBiayaTerima = null, string? ViaBiayaTerima = null);
public sealed record StoredAccountTransfer(AccountTransferDraft Draft, int Versi);
public sealed record AccountTransferRow(string NoForm, DateTime TglForm, string Dari, string Tuju, decimal Transfer, decimal Diterima, decimal Biaya, string Catatan);
public sealed record AccountTransferAccounts(List<CashAccount> Kas, List<CashAccount> Biaya);

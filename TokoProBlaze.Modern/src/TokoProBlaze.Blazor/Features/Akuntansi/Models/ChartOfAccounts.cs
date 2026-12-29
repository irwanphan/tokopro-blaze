namespace TokoProBlaze.Blazor.Features.Akuntansi.Models;

public sealed record AccountDraft(string Kode, string Nama, string Kelompok, string SubKelompok, string Normal, bool RekeningKas, bool MesinEdc, string MataUang);
public sealed record AccountBalance(decimal SaldoAwal, decimal Debet, decimal Kredit, decimal SaldoAkhir);
public sealed record StoredAccount(AccountDraft Draft, AccountBalance Saldo, int Versi);
public sealed record AccountRow(string Kode, string Nama, int Tingkat, string Kelompok, string SubKelompok, string Normal, string RekeningKas, string MesinEdc, string Induk);
public sealed record SubGroup(string Kode, string Nama, string Label, int Versi);
public sealed record AccountOptions(List<AccountOption> Kelompok, List<AccountOption> SubKelompok, List<AccountOption> MataUang, string MataUangUtama, bool PakaiMataUang);

namespace TokoProBlaze.Blazor.Features.SaldoAwal.Models;

public sealed record OpeningCash(string Kode, string Nama, decimal SaldoAwal);
public sealed record OpeningGiroDraft(
    string NamaBank, string NoGiro, decimal Jumlah, DateTime JatuhTempo, DateTime TglTerbit, string Dari, string Kepada);
/// <param name="Terkunci">Alasan giro tidak bisa diubah atau dihapus.</param>
public sealed record OpeningGiro(string NoForm, OpeningGiroDraft Draft, string Terkunci);
public sealed record OpeningGiroList(DateTime AwalPeriode, List<OpeningGiro> Rows, List<string> Akun);

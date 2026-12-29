namespace TokoProBlaze.Blazor.Features.Keuangan.Models;

public sealed record GiroDraft(
    string NoForm, string NamaBank, string NoBG, decimal Jumlah, DateTime JatuhTempo, DateTime TglTerbit,
    string? KodeAkunDari, string? KodeAkunTuju, bool Kliring, DateTime TglKliring, bool Cair, DateTime TglCair, bool Tolak, string Catatan);
public sealed record StoredGiro(GiroDraft Draft, string Dari, string Kepada, string Asal, string Pakai, bool GiroAwal, string Dilunasi, int Versi);
public sealed record GiroRow(
    string NoForm, string NamaBank, string NoBG, decimal Jumlah, DateTime JatuhTempo, DateTime TglTerbit, string Status, string Pemilik,
    string Dari, string Kepada, DateTime? TglKliring, DateTime? TglCair, string Ditolak, string Catatan, string Kliring, string Cair)
{
    public string BankGiro => $"{NamaBank} {NoBG}";
}

namespace TokoProBlaze.Blazor.Features.Penjualan.Models;

/// <summary>Satu tingkat syarat dan bonus. Jumlah berupa teks karena diskon bisa ditulis bertingkat ("10+5").</summary>
public sealed class PromoTier
{
    public string SyaratJenis { get; set; } = "";
    public decimal Dari { get; set; }
    public decimal Sampai { get; set; }
    public string Kelipatan { get; set; } = "0";
    public decimal PerKelipatan { get; set; }
    public string SyaratSatuan { get; set; } = "";
    public string BonusJenis { get; set; } = "";
    public string BonusValue { get; set; } = "";
    public string BonusJumlah { get; set; } = "0";
    public string BonusSatuan { get; set; } = "";
}

public sealed record PromoDraft(
    string Kode, DateTime TglDari, DateTime TglSampai, bool OtomatisHapus, string JenisKepada, List<string> Kepada,
    string JenisTerjual, List<string> Terjual, string Gabung, List<PromoTier> Tiers);
public sealed record StoredPromo(PromoDraft Draft, string Versi);
public sealed record PromoRow(string Kode, DateTime TglDari, DateTime TglSampai, string Kepada, string Penjualan, string Keterangan);
public sealed record PromoOption(string Kode, string Nama);
public sealed record PromoItemOption(string Kode, string Nama, string Tipe, List<string> Satuan);
public sealed record PromoChoices(
    Dictionary<string, List<PromoOption>> Kepada, Dictionary<string, List<PromoOption>> Terjual, List<PromoItemOption> Items,
    int TingkatanSatuan);

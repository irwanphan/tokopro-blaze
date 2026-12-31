using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Aset.Models;

namespace TokoProBlaze.Blazor.Features.Aset.Services;

public sealed class AssetApiClient(HttpClient http)
{
    private const string Api = "api/assets";

    public async Task<List<AssetCardRow>> CardAsync(string kode, DateTime dari, DateTime sampai) =>
        await http.GetFromJsonAsync<List<AssetCardRow>>($"{Api}/card?kode={Uri.EscapeDataString(kode)}&dari={dari:yyyy-MM-dd}&sampai={sampai:yyyy-MM-dd}") ?? [];

    public async Task<List<AssetRow>> ListAsync(DateTime tgl) =>
        await http.GetFromJsonAsync<List<AssetRow>>($"{Api}?tgl={tgl:yyyy-MM-dd}") ?? [];

    public async Task<List<DepreciationRow>> MonthAsync(int tahun, int bulan) =>
        await http.GetFromJsonAsync<List<DepreciationRow>>($"{Api}/depreciation?tahun={tahun}&bulan={bulan}") ?? [];

    public async Task<AssetDepreciation?> DetailAsync(string kode) =>
        await http.GetFromJsonAsync<AssetDepreciation>($"{Api}/detail?kode={Uri.EscapeDataString(kode)}");

    public async Task<AcquisitionOptions?> OptionsAsync() => await http.GetFromJsonAsync<AcquisitionOptions>($"{Api}/acquisition/options");

    public async Task<StoredAcquisition?> AcquisitionAsync(string kode) =>
        await http.GetFromJsonAsync<StoredAcquisition>($"{Api}/acquisition?kode={Uri.EscapeDataString(kode)}");

    /// <returns>Pesan penolakan; null kalau berhasil.</returns>
    public async Task<string?> SaveAsync(AcquisitionDraft draft) => await Problem(await http.PostAsJsonAsync($"{Api}/acquisition", draft));

    public async Task<string?> DeleteAsync(string kode) => await Problem(await http.DeleteAsync($"{Api}/acquisition?kode={Uri.EscapeDataString(kode)}"));

    public async Task<DisposalOptions?> DisposalOptionsAsync() => await http.GetFromJsonAsync<DisposalOptions>($"{Api}/disposal/options");

    public async Task<DisposalView?> DisposalAsync(string kode, DateTime tgl) =>
        await http.GetFromJsonAsync<DisposalView>($"{Api}/disposal?kode={Uri.EscapeDataString(kode)}&tgl={tgl:yyyy-MM-dd}");

    public async Task<string?> SaveDisposalAsync(DisposalDraft draft) => await Problem(await http.PostAsJsonAsync($"{Api}/disposal", draft));

    public async Task<string?> DeleteDisposalAsync(string kode) => await Problem(await http.DeleteAsync($"{Api}/disposal?kode={Uri.EscapeDataString(kode)}"));

    public async Task<OpeningAssetList?> OpeningAsync() => await http.GetFromJsonAsync<OpeningAssetList>($"{Api}/opening");

    public async Task<string?> SaveOpeningAsync(OpeningAssetDraft draft, string original) =>
        await Problem(await http.PostAsJsonAsync($"{Api}/opening?asal={Uri.EscapeDataString(original)}", draft));

    public async Task<string?> DeleteOpeningAsync(string kode) => await Problem(await http.DeleteAsync($"{Api}/opening?kode={Uri.EscapeDataString(kode)}"));

    private static async Task<string?> Problem(HttpResponseMessage response)
    {
        using (response)
        {
            if (response.IsSuccessStatusCode) return null;
            if (response.StatusCode != System.Net.HttpStatusCode.BadRequest) return $"Server menjawab {(int)response.StatusCode}.";
            return (await response.Content.ReadFromJsonAsync<Error>())?.Message ?? "Permintaan ditolak.";
        }
    }

    private sealed record Error(string Message);
}

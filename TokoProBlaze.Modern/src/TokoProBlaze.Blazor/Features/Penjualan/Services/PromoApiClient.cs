using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Penjualan.Models;

namespace TokoProBlaze.Blazor.Features.Penjualan.Services;

public sealed class PromoApiClient(HttpClient httpClient)
{
    private const string Base = "/api/promos";

    private sealed record ErrorResponse(string Message);
    private sealed record Written(string Kode);

    public async Task<List<PromoRow>> ListAsync() => await httpClient.GetFromJsonAsync<List<PromoRow>>(Base) ?? [];

    public async Task<PromoChoices> ChoicesAsync() => (await httpClient.GetFromJsonAsync<PromoChoices>($"{Base}/choices"))!;

    public async Task<(StoredPromo? Promo, string? Error)> LoadAsync(string kode) =>
        await ReadAsync<StoredPromo>(await httpClient.GetAsync($"{Base}/item?kode={Uri.EscapeDataString(kode)}"));

    public async Task<string?> SaveAsync(PromoDraft draft, string? old, string? versi) =>
        (await ReadAsync<Written>(await httpClient.PostAsJsonAsync(
            versi is null ? $"{Base}/save" : $"{Base}/update?old={Uri.EscapeDataString(old!)}&versi={versi}", draft))).Error;

    public async Task<string?> DeleteAsync(string kode, string versi) =>
        (await ReadAsync<Written>(await httpClient.PostAsync($"{Base}/delete?kode={Uri.EscapeDataString(kode)}&versi={versi}", null))).Error;

    private static async Task<(T? Value, string? Error)> ReadAsync<T>(HttpResponseMessage response) where T : class
    {
        using (response)
        {
            if (response.IsSuccessStatusCode) return (await response.Content.ReadFromJsonAsync<T>(), null);
            if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
            {
                return (null, (await response.Content.ReadFromJsonAsync<ErrorResponse>())?.Message ?? "Permintaan ditolak.");
            }

            return (null, $"Server menjawab {(int)response.StatusCode}.");
        }
    }
}

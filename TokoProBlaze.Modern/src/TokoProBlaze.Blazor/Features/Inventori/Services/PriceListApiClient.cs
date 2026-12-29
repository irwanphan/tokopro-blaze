using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Inventori.Models;

namespace TokoProBlaze.Blazor.Features.Inventori.Services;

public sealed class PriceListApiClient(HttpClient httpClient)
{
    private const string Api = "/api/price-list";
    private sealed record ErrorResponse(string Message);

    public async Task<PriceListData> ListAsync(bool aktif, string gudang) =>
        (await httpClient.GetFromJsonAsync<PriceListData>($"{Api}?aktif={aktif}&gudang={Uri.EscapeDataString(gudang)}"))!;

    public async Task<string?> SaveAsync(List<PriceChange> changes)
    {
        using var response = await httpClient.PostAsJsonAsync($"{Api}/save", changes);
        if (response.IsSuccessStatusCode) return null;
        if (response.StatusCode != System.Net.HttpStatusCode.BadRequest) return $"Server menjawab {(int)response.StatusCode}.";
        return (await response.Content.ReadFromJsonAsync<ErrorResponse>())?.Message ?? "Permintaan ditolak.";
    }
}

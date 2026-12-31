using System.Net.Http.Json;

namespace TokoProBlaze.Blazor.Features.Pembelian.Services;

public sealed class PurchaseDetailApiClient(HttpClient httpClient)
{
    private sealed record ErrorResponse(string Message);

    public async Task<(List<T> Rows, string? Error)> ListAsync<T>(string kind, DateTime from, DateTime to)
    {
        using var response = await httpClient.GetAsync($"/api/purchase-details/{kind}?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");
        if (response.IsSuccessStatusCode) return ((await response.Content.ReadFromJsonAsync<List<T>>())!, null);
        if (response.StatusCode != System.Net.HttpStatusCode.BadRequest) response.EnsureSuccessStatusCode();
        return ([], (await response.Content.ReadFromJsonAsync<ErrorResponse>())?.Message ?? "Permintaan ditolak.");
    }
}

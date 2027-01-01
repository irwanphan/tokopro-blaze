using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Pembelian.Models;

namespace TokoProBlaze.Blazor.Features.Pembelian.Services;

public sealed class PurchaseSummaryApiClient(HttpClient httpClient)
{
    private sealed record ErrorResponse(string Message);

    public async Task<(SummaryResult? Result, string? Error)> LoadAsync(string kind, DateTime from, DateTime to)
    {
        using var response = await httpClient.GetAsync($"/api/purchase-summaries/{kind}?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");
        if (response.IsSuccessStatusCode) return (await response.Content.ReadFromJsonAsync<SummaryResult>(), null);
        if (response.StatusCode != System.Net.HttpStatusCode.BadRequest) response.EnsureSuccessStatusCode();
        return (null, (await response.Content.ReadFromJsonAsync<ErrorResponse>())?.Message ?? "Permintaan ditolak.");
    }
}

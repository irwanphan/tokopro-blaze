using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Umum.Models;

namespace TokoProBlaze.Blazor.Features.Umum.Services;

public sealed class SummaryReportApiClient(HttpClient httpClient)
{
    private sealed record ErrorResponse(string Message);

    public async Task<(SummaryResult? Result, string? Error)> LoadAsync(string kind, DateTime from, DateTime to, string query = "")
    {
        using var response = await httpClient.GetAsync($"/api/summary-reports/{kind}?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}{query}");
        if (response.IsSuccessStatusCode) return (await response.Content.ReadFromJsonAsync<SummaryResult>(), null);
        if (response.StatusCode != System.Net.HttpStatusCode.BadRequest) response.EnsureSuccessStatusCode();
        return (null, (await response.Content.ReadFromJsonAsync<ErrorResponse>())?.Message ?? "Permintaan ditolak.");
    }
}

using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Pengaturan.Models;

namespace TokoProBlaze.Blazor.Features.Pengaturan.Services;

public sealed class PostingCheckApiClient(HttpClient httpClient)
{
    private const string Base = "/api/posting-check";

    private sealed record ErrorResponse(string Message);

    public async Task<(CheckResult? Result, string? Error)> RunAsync(string check, DateTime from, DateTime to)
    {
        using var response = await httpClient.GetAsync($"{Base}/{check}?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");
        if (response.IsSuccessStatusCode) return (await response.Content.ReadFromJsonAsync<CheckResult>(), null);
        return (null, await ErrorAsync(response));
    }

    public async Task<string?> RepairStockAsync()
    {
        using var response = await httpClient.PostAsync($"{Base}/repair-stock", null);
        return response.IsSuccessStatusCode ? null : await ErrorAsync(response);
    }

    private static async Task<string> ErrorAsync(HttpResponseMessage response)
    {
        if (response.StatusCode != System.Net.HttpStatusCode.BadRequest) response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ErrorResponse>())?.Message ?? "Permintaan ditolak.";
    }
}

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

    public async Task<RecalculationStatus> RecalculationAsync() =>
        (await httpClient.GetFromJsonAsync<RecalculationStatus>($"{Base}/recalculate-cost"))!;

    /// <summary>action: "" (mulai), "pause", "resume", atau "stop".</summary>
    public async Task<RecalculationStatus> RecalculationActionAsync(string action = "")
    {
        using var response = await httpClient.PostAsync($"{Base}/recalculate-cost{(action == "" ? "" : "/" + action)}", null);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<RecalculationStatus>())!;
    }

    private static async Task<string> ErrorAsync(HttpResponseMessage response)
    {
        if (response.StatusCode != System.Net.HttpStatusCode.BadRequest) response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ErrorResponse>())?.Message ?? "Permintaan ditolak.";
    }
}

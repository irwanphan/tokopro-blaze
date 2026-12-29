using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Keuangan.Models;

namespace TokoProBlaze.Blazor.Features.Keuangan.Services;

public sealed class GiroApiClient(HttpClient httpClient)
{
    private const string Api = "/api/giro";
    private sealed record ErrorResponse(string Message);
    private sealed record Written(string NoForm);

    public async Task<List<GiroRow>> ListAsync(bool byIssueDate, DateTime from, DateTime to) =>
        await httpClient.GetFromJsonAsync<List<GiroRow>>($"{Api}?byIssueDate={(byIssueDate ? "true" : "false")}&from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}") ?? [];

    public async Task<List<CashAccount>> AccountsAsync() =>
        (await httpClient.GetFromJsonAsync<List<CashAccount>>($"{Api}/accounts"))!;

    public async Task<(StoredGiro? Giro, string? Error)> LoadAsync(string noForm) =>
        await ReadAsync<StoredGiro>(await httpClient.GetAsync($"{Api}/item?no={Uri.EscapeDataString(noForm)}"));

    public async Task<string?> SaveAsync(GiroDraft draft, int? versi) =>
        (await ReadAsync<Written>(await httpClient.PostAsJsonAsync(versi is null ? $"{Api}/save" : $"{Api}/save?versi={versi}", draft))).Error;

    public async Task<string?> DeleteAsync(string noForm, int versi) =>
        (await ReadAsync<Written>(await httpClient.PostAsync($"{Api}/delete?no={Uri.EscapeDataString(noForm)}&versi={versi}", null))).Error;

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

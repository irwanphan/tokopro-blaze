using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Keuangan.Models;

namespace TokoProBlaze.Blazor.Features.Keuangan.Services;

public sealed class CashApiClient(HttpClient httpClient)
{
    private sealed record NumberResponse(string Number);
    private sealed record ErrorResponse(string Message);
    private sealed record Written(string NoForm);

    public async Task<List<CashRow>> ListAsync(CashKind kind, DateTime from, DateTime to) =>
        await httpClient.GetFromJsonAsync<List<CashRow>>($"{kind.Api}?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}") ?? [];

    public async Task<CashAccounts> AccountsAsync(CashKind kind) =>
        (await httpClient.GetFromJsonAsync<CashAccounts>($"{kind.Api}/accounts"))!;

    public async Task<string> NextNumberAsync(CashKind kind, DateTime date) =>
        (await httpClient.GetFromJsonAsync<NumberResponse>($"{kind.Api}/next-number?date={date:yyyy-MM-dd}"))!.Number;

    public async Task<(StoredCash? Cash, string? Error)> LoadAsync(CashKind kind, string noForm) =>
        await ReadAsync<StoredCash>(await httpClient.GetAsync($"{kind.Api}/item?no={Uri.EscapeDataString(noForm)}"));

    public async Task<string?> SaveAsync(CashKind kind, CashDraft draft, int? versi) =>
        (await ReadAsync<Written>(await httpClient.PostAsJsonAsync(
            versi is null ? $"{kind.Api}/save" : $"{kind.Api}/update?versi={versi}", draft))).Error;

    public async Task<string?> DeleteAsync(CashKind kind, string noForm, int versi) =>
        (await ReadAsync<Written>(await httpClient.PostAsync($"{kind.Api}/delete?no={Uri.EscapeDataString(noForm)}&versi={versi}", null))).Error;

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

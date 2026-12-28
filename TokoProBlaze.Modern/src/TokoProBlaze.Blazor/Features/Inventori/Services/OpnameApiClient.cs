using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Inventori.Models;

namespace TokoProBlaze.Blazor.Features.Inventori.Services;

public sealed class OpnameApiClient(HttpClient httpClient)
{
    private const string Base = "/api/opnames";

    private sealed record NumberResponse(string Number);
    private sealed record ErrorResponse(string Message);
    private sealed record Written(string NoForm);

    public async Task<List<OpnameRow>> ListAsync(DateTime from, DateTime to) =>
        await httpClient.GetFromJsonAsync<List<OpnameRow>>($"{Base}?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}") ?? [];

    public async Task<List<OpnameDetailRow>> DetailAsync(DateTime from, DateTime to) =>
        await httpClient.GetFromJsonAsync<List<OpnameDetailRow>>($"{Base}/detail?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}") ?? [];

    public async Task<string> NextNumberAsync(DateTime date) =>
        (await httpClient.GetFromJsonAsync<NumberResponse>($"{Base}/next-number?date={date:yyyy-MM-dd}"))!.Number;

    public async Task<(OpnameItem? Item, string? Error)> ItemAsync(string code) =>
        await ReadAsync<OpnameItem>(await httpClient.GetAsync($"{Base}/item-info?code={Uri.EscapeDataString(code)}"));

    public async Task<(StoredOpname? Opname, string? Error)> LoadAsync(string noForm) =>
        await ReadAsync<StoredOpname>(await httpClient.GetAsync($"{Base}/item?no={Uri.EscapeDataString(noForm)}"));

    public async Task<(AdjustmentDraft? Draft, string? Error)> AdjustmentDraftAsync(string noForm) =>
        await ReadAsync<AdjustmentDraft>(await httpClient.GetAsync($"{Base}/adjustment-draft?no={Uri.EscapeDataString(noForm)}"));

    public async Task<string?> SaveAsync(OpnameDraft draft, int? versi) =>
        (await ReadAsync<Written>(await httpClient.PostAsJsonAsync(
            versi is null ? $"{Base}/save" : $"{Base}/update?versi={versi}", draft))).Error;

    public async Task<string?> DeleteAsync(string noForm, int versi) =>
        (await ReadAsync<Written>(await httpClient.PostAsync($"{Base}/delete?no={Uri.EscapeDataString(noForm)}&versi={versi}", null))).Error;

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

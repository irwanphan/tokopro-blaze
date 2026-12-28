using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Akuntansi.Models;

namespace TokoProBlaze.Blazor.Features.Akuntansi.Services;

public sealed class JournalApiClient(HttpClient httpClient)
{
    private const string Api = "api/journal";

    private sealed record NumberResponse(string Number);
    private sealed record ErrorResponse(string Message);
    private sealed record Written(string NoForm);

    public async Task<List<JournalRow>> ListAsync(DateTime from, DateTime to, bool automatic) =>
        await httpClient.GetFromJsonAsync<List<JournalRow>>($"{Api}?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}&automatic={(automatic ? "true" : "false")}") ?? [];

    public async Task<List<AccountOption>> AccountsAsync() =>
        await httpClient.GetFromJsonAsync<List<AccountOption>>($"{Api}/accounts") ?? [];

    public async Task<string> NextNumberAsync(DateTime date) =>
        (await httpClient.GetFromJsonAsync<NumberResponse>($"{Api}/next-number?date={date:yyyy-MM-dd}"))!.Number;

    public async Task<(StoredJournal? Journal, string? Error)> LoadAsync(string noForm) =>
        await ReadAsync<StoredJournal>(await httpClient.GetAsync($"{Api}/item?no={Uri.EscapeDataString(noForm)}"));

    public async Task<string?> SaveAsync(JournalDraft draft, int? versi) =>
        (await ReadAsync<Written>(await httpClient.PostAsJsonAsync($"{Api}/save{(versi is null ? "" : $"?versi={versi}")}", draft))).Error;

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

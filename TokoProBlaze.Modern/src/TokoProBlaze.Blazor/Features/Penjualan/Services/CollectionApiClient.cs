using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Penjualan.Models;

namespace TokoProBlaze.Blazor.Features.Penjualan.Services;

public sealed class CollectionApiClient(HttpClient httpClient)
{
    private const string Api = "api/collections";
    private sealed record NumberResponse(string Number);
    private sealed record ErrorResponse(string Message);
    private sealed record Written(string NoForm);

    public async Task<List<CollectionRow>> ListAsync(DateTime from, DateTime to) =>
        await httpClient.GetFromJsonAsync<List<CollectionRow>>($"{Api}?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}") ?? [];

    public async Task<CollectionOptions> OptionsAsync() =>
        (await httpClient.GetFromJsonAsync<CollectionOptions>($"{Api}/options"))!;

    public async Task<List<CollectionInvoice>> CandidatesAsync(DateTime date, string noForm) =>
        await httpClient.GetFromJsonAsync<List<CollectionInvoice>>($"{Api}/candidates?date={date:yyyy-MM-dd}&no={Uri.EscapeDataString(noForm)}") ?? [];

    public async Task<string> NextNumberAsync(DateTime date) =>
        (await httpClient.GetFromJsonAsync<NumberResponse>($"{Api}/next-number?date={date:yyyy-MM-dd}"))!.Number;

    public async Task<(StoredCollection? Stored, string? Error)> LoadAsync(string noForm) =>
        await ReadAsync<StoredCollection>(await httpClient.GetAsync($"{Api}/item?no={Uri.EscapeDataString(noForm)}"));

    public async Task<string?> SaveAsync(CollectionDraft draft, string? versi) =>
        (await ReadAsync<Written>(await httpClient.PostAsJsonAsync(
            versi is null ? $"{Api}/save" : $"{Api}/update?versi={versi}", draft))).Error;

    public Task<string?> ReturnedAsync(string noForm, string versi) => PostAsync("returned", noForm, versi);

    public async Task<string?> DepositAsync(string noForm, string versi, List<string> customers, bool mark) =>
        (await ReadAsync<Written>(await httpClient.PostAsJsonAsync(
            $"{Api}/deposit?no={Uri.EscapeDataString(noForm)}&versi={versi}&mark={mark}", customers))).Error;

    public Task<string?> DeleteAsync(string noForm, string versi) => PostAsync("delete", noForm, versi);

    private async Task<string?> PostAsync(string action, string noForm, string versi) =>
        (await ReadAsync<Written>(await httpClient.PostAsync($"{Api}/{action}?no={Uri.EscapeDataString(noForm)}&versi={versi}", null))).Error;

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

using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Inventori.Models;

namespace TokoProBlaze.Blazor.Features.Inventori.Services;

public sealed class ItemUseApiClient(HttpClient httpClient)
{
    private const string Base = "/api/item-uses";

    private sealed record NumberResponse(string Number);
    private sealed record ErrorResponse(string Message);
    private sealed record Written(string NoForm);

    public async Task<List<ItemUseRow>> ListAsync(DateTime from, DateTime to) =>
        await httpClient.GetFromJsonAsync<List<ItemUseRow>>($"{Base}?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}") ?? [];

    public async Task<List<ItemUseDetailRow>> DetailAsync(DateTime from, DateTime to) =>
        await httpClient.GetFromJsonAsync<List<ItemUseDetailRow>>($"{Base}/detail?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}") ?? [];

    public async Task<string> NextNumberAsync(DateTime date) =>
        (await httpClient.GetFromJsonAsync<NumberResponse>($"{Base}/next-number?date={date:yyyy-MM-dd}"))!.Number;

    public async Task<ItemUseChoices> ChoicesAsync() =>
        (await httpClient.GetFromJsonAsync<ItemUseChoices>($"{Base}/choices"))!;

    public async Task<(StoredItemUse? Use, string? Error)> LoadAsync(string noForm) =>
        await ReadAsync<StoredItemUse>(await httpClient.GetAsync($"{Base}/item?no={Uri.EscapeDataString(noForm)}"));

    public async Task<string?> SaveAsync(ItemUseDraft draft, int? versi) =>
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

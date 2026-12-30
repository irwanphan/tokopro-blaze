using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Penjualan.Models;

namespace TokoProBlaze.Blazor.Features.Penjualan.Services;

public sealed class WaybillApiClient(HttpClient httpClient)
{
    private const string Base = "/api/waybills";

    private sealed record NumberResponse(string Number);
    private sealed record ErrorResponse(string Message);
    private sealed record Written(string NoForm);

    public async Task<List<WaybillRow>> ListAsync(DateTime from, DateTime to) =>
        await httpClient.GetFromJsonAsync<List<WaybillRow>>($"{Base}?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}") ?? [];

    public async Task<WaybillOptions> OptionsAsync() =>
        (await httpClient.GetFromJsonAsync<WaybillOptions>($"{Base}/options"))!;

    public async Task<string> NextNumberAsync(DateTime date) =>
        (await httpClient.GetFromJsonAsync<NumberResponse>($"{Base}/next-number?date={date:yyyy-MM-dd}"))!.Number;

    public async Task<(List<WaybillSource>? Items, string? Error)> SourcesAsync(string customer, string noForm, DateTime date) =>
        await ReadAsync<List<WaybillSource>>(await httpClient.GetAsync(
            $"{Base}/sources?customer={Uri.EscapeDataString(customer)}&no={Uri.EscapeDataString(noForm)}&date={date:yyyy-MM-dd}"));

    public async Task<(List<WaybillLine>? Items, string? Error)> RecapAsync(List<WaybillSourceRef> sources) =>
        await ReadAsync<List<WaybillLine>>(await httpClient.PostAsJsonAsync($"{Base}/recap", sources));

    public async Task<(StoredWaybill? Item, string? Error)> LoadAsync(string noForm) =>
        await ReadAsync<StoredWaybill>(await httpClient.GetAsync($"{Base}/item?no={Uri.EscapeDataString(noForm)}"));

    public async Task<string?> SaveAsync(WaybillDraft draft, string? versi) =>
        (await ReadAsync<Written>(await httpClient.PostAsJsonAsync(versi is null ? $"{Base}/save" : $"{Base}/save?versi={versi}", draft))).Error;

    public async Task<string?> DeleteAsync(string noForm, string versi) =>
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

            response.EnsureSuccessStatusCode();
            return (null, "Permintaan gagal.");
        }
    }
}

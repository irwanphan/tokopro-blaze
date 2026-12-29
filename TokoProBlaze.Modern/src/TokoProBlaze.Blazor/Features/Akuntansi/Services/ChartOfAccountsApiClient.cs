using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Akuntansi.Models;

namespace TokoProBlaze.Blazor.Features.Akuntansi.Services;

public sealed class ChartOfAccountsApiClient(HttpClient httpClient)
{
    private const string Api = "/api/chart-of-accounts";
    private sealed record ErrorResponse(string Message);
    private sealed record Saved(string Kode);

    public async Task<List<AccountRow>> ListAsync() => await httpClient.GetFromJsonAsync<List<AccountRow>>(Api) ?? [];

    public async Task<AccountOptions> OptionsAsync() =>
        (await httpClient.GetFromJsonAsync<AccountOptions>($"{Api}/options"))!;

    public async Task<(StoredAccount? Item, string? Error)> LoadAsync(string kode) =>
        await ReadAsync<StoredAccount>(await httpClient.GetAsync($"{Api}/item?kode={Uri.EscapeDataString(kode)}"));

    public async Task<string?> SaveAsync(AccountDraft draft, string? lama, int? versi) =>
        (await ReadAsync<Saved>(await httpClient.PostAsJsonAsync(
            lama is null ? $"{Api}/save" : $"{Api}/save?lama={Uri.EscapeDataString(lama)}&versi={versi}", draft))).Error;

    public async Task<string?> DeleteAsync(string kode, int versi) =>
        (await ReadAsync<Saved>(await httpClient.PostAsync($"{Api}/delete?kode={Uri.EscapeDataString(kode)}&versi={versi}", null))).Error;

    public async Task<List<SubGroup>> SubGroupsAsync() => await httpClient.GetFromJsonAsync<List<SubGroup>>($"{Api}/sub-groups") ?? [];

    public async Task<string?> SaveSubGroupAsync(SubGroup draft, string? lama) =>
        (await ReadAsync<Saved>(await httpClient.PostAsJsonAsync(
            lama is null ? $"{Api}/sub-groups/save" : $"{Api}/sub-groups/save?lama={Uri.EscapeDataString(lama)}", draft))).Error;

    public async Task<string?> DeleteSubGroupAsync(string kode, int versi) =>
        (await ReadAsync<Saved>(await httpClient.PostAsync($"{Api}/sub-groups/delete?kode={Uri.EscapeDataString(kode)}&versi={versi}", null))).Error;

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

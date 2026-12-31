using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Inventori.Models;

namespace TokoProBlaze.Blazor.Features.Inventori.Services;

public sealed class AssemblingApiClient(HttpClient httpClient)
{
    private const string Base = "/api/assemblings";

    private sealed record NumberResponse(string Number);
    private sealed record ErrorResponse(string Message);
    private sealed record Written(string NoForm);

    public async Task<List<AssemblingRow>> ListAsync(DateTime from, DateTime to) =>
        await httpClient.GetFromJsonAsync<List<AssemblingRow>>($"{Base}?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}") ?? [];

    public async Task<AssemblingOptions> OptionsAsync() =>
        (await httpClient.GetFromJsonAsync<AssemblingOptions>($"{Base}/options"))!;

    public async Task<string> NextNumberAsync(DateTime date) =>
        (await httpClient.GetFromJsonAsync<NumberResponse>($"{Base}/next-number?date={date:yyyy-MM-dd}"))!.Number;

    public async Task<IEnumerable<TransferItemOption>> ItemsAsync(string? search, CancellationToken cancellationToken) =>
        await httpClient.GetFromJsonAsync<List<TransferItemOption>>($"{Base}/items?q={Uri.EscapeDataString(search ?? "")}", cancellationToken) ?? [];

    public async Task<List<TransferItemOption>> ItemUnitsAsync(IEnumerable<string> codes) =>
        await httpClient.GetFromJsonAsync<List<TransferItemOption>>($"{Base}/item-units?codes={Uri.EscapeDataString(string.Join('|', codes))}") ?? [];

    public async Task<(StoredAssembling? Assembling, string? Error)> LoadAsync(string noForm) =>
        await ReadAsync<StoredAssembling>(await httpClient.GetAsync($"{Base}/item?no={Uri.EscapeDataString(noForm)}"));

    public async Task<(AssemblingTotals? Totals, string? Error)> PreviewAsync(AssemblingDraft draft, int? versi) =>
        await ReadAsync<AssemblingTotals>(await httpClient.PostAsJsonAsync($"{Base}/preview{(versi is null ? "" : $"?versi={versi}")}", draft));

    public async Task<string?> SaveAsync(AssemblingDraft draft, int? versi) =>
        (await ReadAsync<AssemblingTotals>(await httpClient.PostAsJsonAsync(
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

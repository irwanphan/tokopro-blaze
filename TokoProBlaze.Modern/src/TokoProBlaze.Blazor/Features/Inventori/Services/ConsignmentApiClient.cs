using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Inventori.Models;

namespace TokoProBlaze.Blazor.Features.Inventori.Services;

public sealed class ConsignmentApiClient(HttpClient httpClient)
{
    private const string Base = "/api/consignments";

    private sealed record NumberResponse(string Number);
    private sealed record ErrorResponse(string Message);
    private sealed record Written(string NoForm);

    public async Task<List<ConsignmentRow>> ListAsync(DateTime from, DateTime to) =>
        await httpClient.GetFromJsonAsync<List<ConsignmentRow>>($"{Base}?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}") ?? [];

    public async Task<ConsignmentOptions> OptionsAsync() =>
        (await httpClient.GetFromJsonAsync<ConsignmentOptions>($"{Base}/options"))!;

    public async Task<string> NextNumberAsync(DateTime date) =>
        (await httpClient.GetFromJsonAsync<NumberResponse>($"{Base}/next-number?date={date:yyyy-MM-dd}"))!.Number;

    public async Task<IEnumerable<ConsignmentItemOption>> ItemsAsync(string? search, bool pemasok, string harga, CancellationToken cancellationToken) =>
        await httpClient.GetFromJsonAsync<List<ConsignmentItemOption>>(
            $"{Base}/items?q={Uri.EscapeDataString(search ?? "")}&pemasok={(pemasok ? "true" : "false")}&harga={Uri.EscapeDataString(harga)}", cancellationToken) ?? [];

    public async Task<List<ConsignmentItemOption>> ItemUnitsAsync(IEnumerable<string> codes, bool pemasok, string harga) =>
        await httpClient.GetFromJsonAsync<List<ConsignmentItemOption>>(
            $"{Base}/item-units?codes={Uri.EscapeDataString(string.Join('|', codes))}&pemasok={(pemasok ? "true" : "false")}&harga={Uri.EscapeDataString(harga)}") ?? [];

    public async Task<(StoredConsignment? Consignment, string? Error)> LoadAsync(string noForm) =>
        await ReadAsync<StoredConsignment>(await httpClient.GetAsync($"{Base}/item?no={Uri.EscapeDataString(noForm)}"));

    public async Task<(ConsignmentTotals? Totals, string? Error)> PreviewAsync(ConsignmentDraft draft, int? versi) =>
        await ReadAsync<ConsignmentTotals>(await httpClient.PostAsJsonAsync($"{Base}/preview{(versi is null ? "" : $"?versi={versi}")}", draft));

    public async Task<string?> SaveAsync(ConsignmentDraft draft, int? versi) =>
        (await ReadAsync<ConsignmentTotals>(await httpClient.PostAsJsonAsync(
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

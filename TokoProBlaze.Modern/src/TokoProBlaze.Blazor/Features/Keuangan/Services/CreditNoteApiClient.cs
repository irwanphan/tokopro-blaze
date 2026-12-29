using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Keuangan.Models;

namespace TokoProBlaze.Blazor.Features.Keuangan.Services;

public sealed class CreditNoteApiClient(HttpClient httpClient)
{
    private const string Api = "/api/credit-notes";
    private sealed record ErrorResponse(string Message);
    private sealed record Numbered(string NoForm);

    public async Task<List<CreditNoteRow>> ListAsync(DateTime from, DateTime to) =>
        await httpClient.GetFromJsonAsync<List<CreditNoteRow>>($"{Api}?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}") ?? [];

    public async Task<CreditNoteOptions> OptionsAsync() =>
        (await httpClient.GetFromJsonAsync<CreditNoteOptions>($"{Api}/options"))!;

    public async Task<string> NextNumberAsync(DateTime date) =>
        (await httpClient.GetFromJsonAsync<Numbered>($"{Api}/next-number?date={date:yyyy-MM-dd}"))!.NoForm;

    public async Task<(StoredCreditNote? Item, string? Error)> LoadAsync(string noForm) =>
        await ReadAsync<StoredCreditNote>(await httpClient.GetAsync($"{Api}/item?no={Uri.EscapeDataString(noForm)}"));

    public async Task<string?> SaveAsync(CreditNoteDraft draft, int? versi) =>
        (await ReadAsync<Numbered>(await httpClient.PostAsJsonAsync(versi is null ? $"{Api}/save" : $"{Api}/save?versi={versi}", draft))).Error;

    public async Task<string?> DeleteAsync(string noForm, int versi) =>
        (await ReadAsync<Numbered>(await httpClient.PostAsync($"{Api}/delete?no={Uri.EscapeDataString(noForm)}&versi={versi}", null))).Error;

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

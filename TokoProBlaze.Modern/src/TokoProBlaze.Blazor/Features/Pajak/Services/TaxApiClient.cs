using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Akuntansi.Models;
using TokoProBlaze.Blazor.Features.Pajak.Models;

namespace TokoProBlaze.Blazor.Features.Pajak.Services;

public sealed class TaxApiClient(HttpClient http)
{
    private const string Api = "api/tax";

    private sealed record ErrorResponse(string Message);

    public async Task<List<TaxPeriod>> PeriodsAsync() => await http.GetFromJsonAsync<List<TaxPeriod>>($"{Api}/periods") ?? [];

    public async Task<List<TaxRate>> RatesAsync(DateTime from) =>
        await http.GetFromJsonAsync<List<TaxRate>>($"{Api}/rates?from={from:yyyy-MM-dd}") ?? [];

    public async Task<string?> SaveRatesAsync(DateTime from, List<TaxRate> rates)
    {
        using var response = await http.PostAsJsonAsync($"{Api}/rates?from={from:yyyy-MM-dd}", rates);
        return await ErrorAsync(response);
    }

    public async Task<(JournalDraft? Draft, string? Error)> PaymentAsync(int year, int month)
    {
        using var response = await http.GetAsync($"{Api}/payment?year={year}&month={month}");
        var error = await ErrorAsync(response);
        return error is null ? (await response.Content.ReadFromJsonAsync<JournalDraft>(), null) : (null, error);
    }

    private static async Task<string?> ErrorAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode) return null;
        if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
        {
            return (await response.Content.ReadFromJsonAsync<ErrorResponse>())?.Message ?? "Permintaan ditolak.";
        }

        return $"Server menjawab {(int)response.StatusCode}.";
    }
}

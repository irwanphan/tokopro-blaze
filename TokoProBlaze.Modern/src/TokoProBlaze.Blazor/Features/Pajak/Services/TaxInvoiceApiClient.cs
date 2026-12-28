using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Pajak.Models;

namespace TokoProBlaze.Blazor.Features.Pajak.Services;

public sealed class TaxInvoiceApiClient(HttpClient httpClient)
{
    private const string Api = "api/tax-invoices";

    private sealed record ErrorResponse(string Message);
    private sealed record Saved(int Count);

    public async Task<(List<TaxInvoiceRow>? Rows, string? Error)> ListAsync(int year, int month, bool input) =>
        await ReadAsync<List<TaxInvoiceRow>>(await httpClient.GetAsync($"{Api}?year={year}&month={month}&input={(input ? "true" : "false")}"));

    public async Task<string?> SaveAsync(TaxInvoiceSave save) =>
        (await ReadAsync<Saved>(await httpClient.PostAsJsonAsync($"{Api}/save", save))).Error;

    public async Task<(TaxExportFile? File, string? Error)> ExportAsync(TaxExportRequest request) =>
        await ReadAsync<TaxExportFile>(await httpClient.PostAsJsonAsync($"{Api}/export", request));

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

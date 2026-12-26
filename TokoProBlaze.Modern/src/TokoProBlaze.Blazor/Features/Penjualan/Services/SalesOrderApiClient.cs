using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Penjualan.Models;

namespace TokoProBlaze.Blazor.Features.Penjualan.Services;

public sealed class SalesOrderApiClient(HttpClient httpClient)
{
    private sealed record NumberResponse(string Number);
    private sealed record ErrorResponse(string Message);
    private sealed record Deleted(string No);

    public async Task<List<SalesOrderRow>> ListAsync(DateTime from, DateTime to) =>
        await httpClient.GetFromJsonAsync<List<SalesOrderRow>>($"/api/sales-orders?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}") ?? [];

    public async Task<string> NextNumberAsync(DateTime date) =>
        (await httpClient.GetFromJsonAsync<NumberResponse>($"/api/sales-orders/next-number?date={date:yyyy-MM-dd}"))!.Number;

    public async Task<(StoredSalesOrder? Order, string? Error)> LoadAsync(string noForm) =>
        await ReadAsync<StoredSalesOrder>(await httpClient.GetAsync($"/api/sales-orders/item?no={Uri.EscapeDataString(noForm)}"));

    public async Task<(SalesOrderTotals? Totals, string? Error)> PreviewAsync(SalesDraft draft, string? versi) =>
        await ReadAsync<SalesOrderTotals>(await httpClient.PostAsJsonAsync(
            "/api/sales-orders/preview" + (versi is null ? "" : "?versi=" + versi), draft));

    public async Task<(SalesOrderTotals? Totals, string? Error)> SaveAsync(SalesDraft draft, string? versi) =>
        await ReadAsync<SalesOrderTotals>(await httpClient.PostAsJsonAsync(
            versi is null ? "/api/sales-orders/save" : "/api/sales-orders/update?versi=" + versi, draft));

    public async Task<string?> DeleteAsync(string noForm, string versi) =>
        (await ReadAsync<Deleted>(await httpClient.PostAsync(
            $"/api/sales-orders/delete?no={Uri.EscapeDataString(noForm)}&versi={versi}", null))).Error;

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

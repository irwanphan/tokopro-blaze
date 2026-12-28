using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Penjualan.Models;

namespace TokoProBlaze.Blazor.Features.Penjualan.Services;

public sealed class SalesReportApiClient(HttpClient httpClient)
{
    private sealed record ErrorResponse(string Message);

    public async Task<List<ReceivableRow>> ReceivablesAsync(DateTime asOf) =>
        await httpClient.GetFromJsonAsync<List<ReceivableRow>>($"api/sales-reports/receivables?asOf={asOf:yyyy-MM-dd}") ?? [];

    public async Task<List<ReportCustomer>> CustomersAsync() =>
        await httpClient.GetFromJsonAsync<List<ReportCustomer>>("api/sales-reports/customers") ?? [];

    public async Task<(List<ReceivableCardRow> Rows, string? Error)> ReceivableCardAsync(string customer, DateTime from, DateTime to)
    {
        using var response = await httpClient.GetAsync(
            $"api/sales-reports/receivable-card?customer={Uri.EscapeDataString(customer)}&from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");
        if (response.IsSuccessStatusCode) return (await response.Content.ReadFromJsonAsync<List<ReceivableCardRow>>() ?? [], null);
        if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
        {
            return ([], (await response.Content.ReadFromJsonAsync<ErrorResponse>())?.Message ?? "Permintaan ditolak.");
        }

        return ([], $"Server menjawab {(int)response.StatusCode}.");
    }

    public Task<(List<ProfitDocumentRow> Rows, string? Error)> ProfitByDocumentAsync(DateTime from, DateTime to) =>
        RangeAsync<ProfitDocumentRow>("profit-documents", from, to);

    public Task<(List<ProfitItemRow> Rows, string? Error)> ProfitByItemAsync(DateTime from, DateTime to) =>
        RangeAsync<ProfitItemRow>("profit-items", from, to);

    private async Task<(List<T> Rows, string? Error)> RangeAsync<T>(string report, DateTime from, DateTime to)
    {
        using var response = await httpClient.GetAsync($"api/sales-reports/{report}?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");
        if (response.IsSuccessStatusCode) return (await response.Content.ReadFromJsonAsync<List<T>>() ?? [], null);
        if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
        {
            return ([], (await response.Content.ReadFromJsonAsync<ErrorResponse>())?.Message ?? "Permintaan ditolak.");
        }

        return ([], $"Server menjawab {(int)response.StatusCode}.");
    }

    public async Task<(List<InvoiceItemRow> Rows, string? Error)> InvoiceItemsAsync(DateTime from, DateTime to)
    {
        using var response = await httpClient.GetAsync($"api/sales-reports/invoice-items?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");
        if (response.IsSuccessStatusCode) return (await response.Content.ReadFromJsonAsync<List<InvoiceItemRow>>() ?? [], null);
        if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
        {
            return ([], (await response.Content.ReadFromJsonAsync<ErrorResponse>())?.Message ?? "Permintaan ditolak.");
        }

        return ([], $"Server menjawab {(int)response.StatusCode}.");
    }
}

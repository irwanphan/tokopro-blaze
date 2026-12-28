using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Penjualan.Models;

namespace TokoProBlaze.Blazor.Features.Penjualan.Services;

public sealed class SalesReportApiClient(HttpClient httpClient)
{
    private sealed record ErrorResponse(string Message);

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

using TokoProBlaze.Blazor.Features.Penjualan.Models;

namespace TokoProBlaze.Blazor.Features.Penjualan.Services;

public sealed class SalesApiClient(HttpClient httpClient)
{
    public async Task<List<SalesInvoiceRow>> ListAsync(DateTime from, DateTime to) =>
        await httpClient.GetFromJsonAsync<List<SalesInvoiceRow>>($"/api/sales-invoices?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}") ?? [];
}

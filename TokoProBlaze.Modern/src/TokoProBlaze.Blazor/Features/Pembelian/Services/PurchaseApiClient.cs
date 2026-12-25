using TokoProBlaze.Blazor.Features.Pembelian.Models;

namespace TokoProBlaze.Blazor.Features.Pembelian.Services;

public sealed class PurchaseApiClient(HttpClient httpClient)
{
    public async Task<List<PurchaseInvoiceRow>> ListAsync(DateTime from, DateTime to) =>
        await httpClient.GetFromJsonAsync<List<PurchaseInvoiceRow>>($"/api/purchase-invoices?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}") ?? [];
}

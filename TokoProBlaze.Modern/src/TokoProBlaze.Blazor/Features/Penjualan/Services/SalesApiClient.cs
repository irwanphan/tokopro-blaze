using System.Net;
using TokoProBlaze.Blazor.Features.Penjualan.Models;

namespace TokoProBlaze.Blazor.Features.Penjualan.Services;

public sealed class SalesApiClient(HttpClient httpClient)
{
    public async Task<List<SalesInvoiceRow>> ListAsync(DateTime from, DateTime to) =>
        await httpClient.GetFromJsonAsync<List<SalesInvoiceRow>>($"/api/sales-invoices?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}") ?? [];

    public async Task<SalesOptions> OptionsAsync() =>
        (await httpClient.GetFromJsonAsync<SalesOptions>("/api/sales-input/options"))!;

    public async Task<string> NextNumberAsync(DateTime date) =>
        (await httpClient.GetFromJsonAsync<NumberReply>($"/api/sales-input/next-number?date={date:yyyy-MM-dd}"))!.Number;

    public async Task<IEnumerable<SalesItemOption>> ItemsAsync(string? search, string priceCode, CancellationToken cancellationToken) =>
        await httpClient.GetFromJsonAsync<List<SalesItemOption>>(
            $"/api/sales-input/items?q={Uri.EscapeDataString(search ?? "")}&harga={Uri.EscapeDataString(priceCode)}", cancellationToken) ?? [];

    public async Task<List<SalesOrder>> OpenOrdersAsync(string customer, string priceCode) =>
        await httpClient.GetFromJsonAsync<List<SalesOrder>>(
            $"/api/sales-input/orders?customer={Uri.EscapeDataString(customer)}&harga={Uri.EscapeDataString(priceCode)}") ?? [];

    public async Task<List<SalesDelivery>> OpenDeliveriesAsync(string customer, string priceCode, string noForm) =>
        await httpClient.GetFromJsonAsync<List<SalesDelivery>>(
            $"/api/sales-input/deliveries?customer={Uri.EscapeDataString(customer)}&harga={Uri.EscapeDataString(priceCode)}&no={Uri.EscapeDataString(noForm)}") ?? [];

    public async Task<SalesConsignments> OpenConsignmentsAsync(string customer, string priceCode, string noForm) =>
        (await httpClient.GetFromJsonAsync<SalesConsignments>(
            $"/api/sales-input/consignments?customer={Uri.EscapeDataString(customer)}&harga={Uri.EscapeDataString(priceCode)}&no={Uri.EscapeDataString(noForm)}"))!;

    public async Task<(StoredSales? Invoice, string? Error)> LoadAsync(string noForm) =>
        await ReadAsync<StoredSales>(await httpClient.GetAsync($"/api/sales-input/invoice?no={Uri.EscapeDataString(noForm)}"));

    public async Task<(SalesTotals? Totals, string? Error)> PreviewAsync(SalesDraft draft, int? versi) =>
        await ReadAsync<SalesTotals>(await httpClient.PostAsJsonAsync(versi is null ? "/api/sales-input/preview" : $"/api/sales-input/preview?versi={versi}", draft));

    public async Task<(SalesTotals? Totals, string? Error)> SaveAsync(SalesDraft draft, string? password, int? versi) =>
        await ReadAsync<SalesTotals>(await httpClient.PostAsJsonAsync(
            versi is null ? "/api/sales-input/save" : $"/api/sales-input/update?versi={versi}", new { Draft = draft, Password = password }));

    public async Task<string?> DeleteAsync(string noForm, int versi) =>
        (await ReadAsync<object>(await httpClient.PostAsync(
            $"/api/sales-input/delete?no={Uri.EscapeDataString(noForm)}&versi={versi}", null))).Error;

    private static async Task<(T? Value, string? Error)> ReadAsync<T>(HttpResponseMessage response) where T : class
    {
        using (response)
        {
            if (response.IsSuccessStatusCode) return (await response.Content.ReadFromJsonAsync<T>(), null);
            return (null, response.StatusCode == HttpStatusCode.BadRequest
                ? (await response.Content.ReadFromJsonAsync<ErrorReply>())?.Message ?? "Faktur ditolak."
                : $"Server menjawab {(int)response.StatusCode}.");
        }
    }

    private sealed record NumberReply(string Number);
    private sealed record ErrorReply(string Message);
}

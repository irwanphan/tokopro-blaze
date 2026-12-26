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

    public async Task<(SalesTotals? Totals, string? Error)> PreviewAsync(SalesDraft draft) =>
        await ReadAsync(await httpClient.PostAsJsonAsync("/api/sales-input/preview", draft));

    public async Task<(SalesTotals? Totals, string? Error)> SaveAsync(SalesDraft draft, string? password) =>
        await ReadAsync(await httpClient.PostAsJsonAsync("/api/sales-input/save", new { Draft = draft, Password = password }));

    private static async Task<(SalesTotals?, string?)> ReadAsync(HttpResponseMessage response)
    {
        using (response)
        {
            if (response.IsSuccessStatusCode) return (await response.Content.ReadFromJsonAsync<SalesTotals>(), null);
            return (null, response.StatusCode == HttpStatusCode.BadRequest
                ? (await response.Content.ReadFromJsonAsync<ErrorReply>())?.Message ?? "Faktur ditolak."
                : $"Server menjawab {(int)response.StatusCode}.");
        }
    }

    private sealed record NumberReply(string Number);
    private sealed record ErrorReply(string Message);
}

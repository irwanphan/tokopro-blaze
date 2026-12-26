using System.Net;
using TokoProBlaze.Blazor.Features.Pembelian.Models;

namespace TokoProBlaze.Blazor.Features.Pembelian.Services;

public sealed class PurchaseApiClient(HttpClient httpClient)
{
    public async Task<List<PurchaseInvoiceRow>> ListAsync(DateTime from, DateTime to) =>
        await httpClient.GetFromJsonAsync<List<PurchaseInvoiceRow>>($"/api/purchase-invoices?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}") ?? [];

    public async Task<PurchaseOptions> OptionsAsync() =>
        (await httpClient.GetFromJsonAsync<PurchaseOptions>("/api/purchase-input/options"))!;

    public async Task<string> NextNumberAsync(DateTime date) =>
        (await httpClient.GetFromJsonAsync<NumberReply>($"/api/purchase-input/next-number?date={date:yyyy-MM-dd}"))!.Number;

    public async Task<IEnumerable<PurchaseItemOption>> ItemsAsync(string? search, CancellationToken cancellationToken) =>
        await httpClient.GetFromJsonAsync<List<PurchaseItemOption>>(
            $"/api/purchase-input/items?q={Uri.EscapeDataString(search ?? "")}", cancellationToken) ?? [];

    public Task<(PurchaseTotals? Totals, string? Error)> PreviewAsync(PurchaseDraft draft) => SendAsync("preview", draft);

    public Task<(PurchaseTotals? Totals, string? Error)> SaveAsync(PurchaseDraft draft) => SendAsync("save", draft);

    private async Task<(PurchaseTotals?, string?)> SendAsync(string action, PurchaseDraft draft)
    {
        using var response = await httpClient.PostAsJsonAsync($"/api/purchase-input/{action}", draft);
        if (response.IsSuccessStatusCode) return (await response.Content.ReadFromJsonAsync<PurchaseTotals>(), null);
        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            return (null, (await response.Content.ReadFromJsonAsync<ErrorReply>())?.Message ?? "Faktur ditolak.");
        }

        return (null, $"Server menjawab {(int)response.StatusCode}.");
    }

    private sealed record NumberReply(string Number);
    private sealed record ErrorReply(string Message);
}

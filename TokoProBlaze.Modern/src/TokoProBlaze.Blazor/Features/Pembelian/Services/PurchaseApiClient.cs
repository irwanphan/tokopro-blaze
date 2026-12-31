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

    public async Task<List<PurchaseOrder>> OpenOrdersAsync(string supplier) =>
        await httpClient.GetFromJsonAsync<List<PurchaseOrder>>($"/api/purchase-input/orders?supplier={Uri.EscapeDataString(supplier)}") ?? [];

    public async Task<PurchaseConsignments> OpenConsignmentsAsync(string supplier, string noForm) =>
        (await httpClient.GetFromJsonAsync<PurchaseConsignments>(
            $"/api/purchase-input/consignments?supplier={Uri.EscapeDataString(supplier)}&no={Uri.EscapeDataString(noForm)}"))!;

    public async Task<List<PurchaseOrder>> OpenReceiptsAsync(string supplier, string noForm) =>
        await httpClient.GetFromJsonAsync<List<PurchaseOrder>>(
            $"/api/purchase-input/receipts?supplier={Uri.EscapeDataString(supplier)}&no={Uri.EscapeDataString(noForm)}") ?? [];

    public Task<(PurchaseTotals? Totals, string? Error)> PreviewAsync(PurchaseDraft draft, int? versi) =>
        SendAsync(versi is null ? "preview" : $"preview?versi={versi}", draft);

    public Task<(PurchaseTotals? Totals, string? Error)> SaveAsync(PurchaseDraft draft, int? versi) =>
        SendAsync(versi is null ? "save" : $"update?versi={versi}", draft);

    public async Task<(StoredPurchase? Invoice, string? Error)> LoadAsync(string no)
    {
        using var response = await httpClient.GetAsync($"/api/purchase-input/invoice?no={Uri.EscapeDataString(no)}");
        return response.IsSuccessStatusCode
            ? (await response.Content.ReadFromJsonAsync<StoredPurchase>(), null)
            : (null, await ErrorAsync(response));
    }

    public async Task<string?> DeleteAsync(string no, int versi)
    {
        using var response = await httpClient.PostAsync($"/api/purchase-input/delete?no={Uri.EscapeDataString(no)}&versi={versi}", null);
        return response.IsSuccessStatusCode ? null : await ErrorAsync(response);
    }

    private async Task<(PurchaseTotals?, string?)> SendAsync(string action, PurchaseDraft draft)
    {
        using var response = await httpClient.PostAsJsonAsync($"/api/purchase-input/{action}", draft);
        if (response.IsSuccessStatusCode) return (await response.Content.ReadFromJsonAsync<PurchaseTotals>(), null);
        return (null, await ErrorAsync(response));
    }

    private static async Task<string> ErrorAsync(HttpResponseMessage response) => response.StatusCode switch
    {
        HttpStatusCode.BadRequest => (await response.Content.ReadFromJsonAsync<ErrorReply>())?.Message ?? "Faktur ditolak.",
        HttpStatusCode.Forbidden => "Anda tidak punya hak melihat harga beli.",
        _ => $"Server menjawab {(int)response.StatusCode}.",
    };

    private sealed record NumberReply(string Number);
    private sealed record ErrorReply(string Message);
}

using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Pembelian.Models;

namespace TokoProBlaze.Blazor.Features.Pembelian.Services;

public sealed class PurchaseOrderApiClient(HttpClient httpClient)
{
    private sealed record NumberResponse(string Number);
    private sealed record ErrorResponse(string Message);
    private sealed record Deleted(string No);

    public async Task<List<PurchaseOrderRow>> ListAsync(DateTime from, DateTime to) =>
        await httpClient.GetFromJsonAsync<List<PurchaseOrderRow>>($"/api/purchase-orders?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}") ?? [];

    public async Task<string> NextNumberAsync(DateTime date) =>
        (await httpClient.GetFromJsonAsync<NumberResponse>($"/api/purchase-orders/next-number?date={date:yyyy-MM-dd}"))!.Number;

    public async Task<(StoredPurchaseOrder? Order, string? Error)> LoadAsync(string noForm) =>
        await ReadAsync<StoredPurchaseOrder>(await httpClient.GetAsync($"/api/purchase-orders/item?no={Uri.EscapeDataString(noForm)}"));

    public async Task<(PurchaseTotals? Totals, string? Error)> PreviewAsync(PurchaseDraft draft, string? versi) =>
        await ReadAsync<PurchaseTotals>(await httpClient.PostAsJsonAsync(
            "/api/purchase-orders/preview" + (versi is null ? "" : "?versi=" + versi), draft));

    public async Task<(PurchaseTotals? Totals, string? Error)> SaveAsync(PurchaseDraft draft, string? versi) =>
        await ReadAsync<PurchaseTotals>(await httpClient.PostAsJsonAsync(
            versi is null ? "/api/purchase-orders/save" : "/api/purchase-orders/update?versi=" + versi, draft));

    public async Task<string?> DeleteAsync(string noForm, string versi) =>
        (await ReadAsync<Deleted>(await httpClient.PostAsync(
            $"/api/purchase-orders/delete?no={Uri.EscapeDataString(noForm)}&versi={versi}", null))).Error;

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

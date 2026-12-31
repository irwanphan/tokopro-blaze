using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Inventori.Models;

namespace TokoProBlaze.Blazor.Features.Inventori.Services;

public sealed class InventoryReportApiClient(HttpClient httpClient)
{
    private sealed record ErrorResponse(string Message);

    public async Task<List<ReportItem>> ItemsAsync() =>
        await httpClient.GetFromJsonAsync<List<ReportItem>>("api/inventory-reports/items") ?? [];

    public async Task<List<ReportWarehouse>> WarehousesAsync() =>
        await httpClient.GetFromJsonAsync<List<ReportWarehouse>>("api/inventory-reports/warehouses") ?? [];

    public async Task<(List<StockCardRow> Rows, string? Error)> StockCardAsync(string item, string warehouse, DateTime from, DateTime to)
    {
        using var response = await httpClient.GetAsync(
            $"api/inventory-reports/stock-card?item={Uri.EscapeDataString(item)}&warehouse={Uri.EscapeDataString(warehouse)}&from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");
        if (response.IsSuccessStatusCode) return (await response.Content.ReadFromJsonAsync<List<StockCardRow>>() ?? [], null);
        if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
        {
            return ([], (await response.Content.ReadFromJsonAsync<ErrorResponse>())?.Message ?? "Permintaan ditolak.");
        }

        return ([], $"Server menjawab {(int)response.StatusCode}.");
    }

    public async Task<List<StockMovementRow>> StockMovementAsync(string warehouse, DateTime from, DateTime to) =>
        await httpClient.GetFromJsonAsync<List<StockMovementRow>>(
            $"api/inventory-reports/stock-movement?warehouse={Uri.EscapeDataString(warehouse)}&from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}") ?? [];

    public async Task<List<ExpiringRow>> ExpiringAsync(int days) =>
        await httpClient.GetFromJsonAsync<List<ExpiringRow>>($"api/inventory-reports/expiring?days={days}") ?? [];

    public async Task<List<BestSellerRow>> BestSellersAsync(string per, DateTime from, DateTime to, bool smallest) =>
        await httpClient.GetFromJsonAsync<List<BestSellerRow>>(
            $"api/inventory-reports/best-sellers?per={Uri.EscapeDataString(per)}&from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}&smallest={(smallest ? "true" : "false")}") ?? [];

    public async Task<List<UnsoldRow>> UnsoldAsync(DateTime from, DateTime to) =>
        await httpClient.GetFromJsonAsync<List<UnsoldRow>>($"api/inventory-reports/unsold?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}") ?? [];

    public async Task<List<TransferDetailRow>> TransferDetailAsync(DateTime from, DateTime to) =>
        await httpClient.GetFromJsonAsync<List<TransferDetailRow>>($"api/inventory-reports/transfer-detail?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}") ?? [];

    public async Task<List<AdjustmentDetailRow>> AdjustmentDetailAsync(DateTime from, DateTime to) =>
        await httpClient.GetFromJsonAsync<List<AdjustmentDetailRow>>($"api/inventory-reports/adjustment-detail?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}") ?? [];
}

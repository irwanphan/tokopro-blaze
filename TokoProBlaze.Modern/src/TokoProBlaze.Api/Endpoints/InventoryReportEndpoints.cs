using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class InventoryReportEndpoints
{
    public static void MapInventoryReports(this RouteGroupBuilder api)
    {
        api.MapGet("/inventory-reports/items", async (LegacyMySqlInventoryReports reports, CancellationToken cancellationToken) =>
            Results.Ok(await reports.ItemsAsync(cancellationToken)));
        api.MapGet("/inventory-reports/warehouses", async (LegacyMySqlInventoryReports reports, CancellationToken cancellationToken) =>
            Results.Ok(await reports.WarehousesAsync(cancellationToken)));
        api.MapGet("/inventory-reports/stock-card", async (string item, string? warehouse, DateTime from, DateTime to, LegacyMySqlInventoryReports reports, CancellationToken cancellationToken) =>
        {
            try
            {
                return Results.Ok(await reports.StockCardAsync(item, warehouse ?? "", from, to, cancellationToken));
            }
            catch (PurchaseRejectedException ex)
            {
                return Results.BadRequest(new { message = ex.Message });
            }
        });
        api.MapGet("/inventory-reports/stock-movement", async (string? warehouse, DateTime from, DateTime to, LegacyMySqlInventoryReports reports, CancellationToken cancellationToken) =>
        {
            try
            {
                return Results.Ok(await reports.StockMovementAsync(warehouse ?? "", from, to, cancellationToken));
            }
            catch (PurchaseRejectedException ex)
            {
                return Results.BadRequest(new { message = ex.Message });
            }
        });
        api.MapGet("/inventory-reports/best-sellers", async (string? per, DateTime from, DateTime to, bool? smallest, LegacyMySqlInventoryReports reports, CancellationToken cancellationToken) =>
        {
            try
            {
                return Results.Ok(await reports.BestSellersAsync(per ?? "", from, to, smallest ?? false, cancellationToken));
            }
            catch (PurchaseRejectedException ex)
            {
                return Results.BadRequest(new { message = ex.Message });
            }
        });
        api.MapGet("/inventory-reports/expiring", async (int days, LegacyMySqlInventoryReports reports, CancellationToken cancellationToken) =>
            Results.Ok(await reports.ExpiringAsync(days, cancellationToken)));
        api.MapGet("/inventory-reports/unsold", async (DateTime from, DateTime to, LegacyMySqlInventoryReports reports, CancellationToken cancellationToken) =>
        {
            try
            {
                return Results.Ok(await reports.UnsoldAsync(from, to, cancellationToken));
            }
            catch (PurchaseRejectedException ex)
            {
                return Results.BadRequest(new { message = ex.Message });
            }
        });
        api.MapGet("/inventory-reports/transfer-detail", async (DateTime from, DateTime to, LegacyMySqlInventoryReports reports, CancellationToken cancellationToken) =>
            Results.Ok(await reports.TransferDetailAsync(from, to, cancellationToken)));
        api.MapGet("/inventory-reports/adjustment-detail", async (DateTime from, DateTime to, LegacyMySqlInventoryReports reports, CancellationToken cancellationToken) =>
            Results.Ok(await reports.AdjustmentDetailAsync(from, to, cancellationToken)));
    }
}

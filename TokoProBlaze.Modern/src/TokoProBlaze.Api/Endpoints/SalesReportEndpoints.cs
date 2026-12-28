using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class SalesReportEndpoints
{
    public static void MapSalesReports(this RouteGroupBuilder api)
    {
        api.MapGet("/sales-reports/receivables", async (DateTime asOf, LegacyMySqlSalesReports reports, CancellationToken cancellationToken) =>
            Results.Ok(await reports.ReceivablesAsync(asOf, cancellationToken)));
        api.MapGet("/sales-reports/customers", async (LegacyMySqlSalesReports reports, CancellationToken cancellationToken) =>
            Results.Ok(await reports.CustomersAsync(cancellationToken)));
        api.MapGet("/sales-reports/receivable-card", async (string customer, DateTime from, DateTime to, LegacyMySqlSalesReports reports, CancellationToken cancellationToken) =>
        {
            try
            {
                return Results.Ok(await reports.ReceivableCardAsync(customer, from, to, cancellationToken));
            }
            catch (PurchaseRejectedException ex)
            {
                return Results.BadRequest(new { message = ex.Message });
            }
        });
        api.MapGet("/sales-reports/profit-documents", async (DateTime from, DateTime to, LegacyMySqlSalesReports reports, CancellationToken cancellationToken) =>
        {
            try
            {
                return Results.Ok(await reports.ProfitByDocumentAsync(from, to, cancellationToken));
            }
            catch (PurchaseRejectedException ex)
            {
                return Results.BadRequest(new { message = ex.Message });
            }
        });
        api.MapGet("/sales-reports/profit-items", async (DateTime from, DateTime to, LegacyMySqlSalesReports reports, CancellationToken cancellationToken) =>
        {
            try
            {
                return Results.Ok(await reports.ProfitByItemAsync(from, to, cancellationToken));
            }
            catch (PurchaseRejectedException ex)
            {
                return Results.BadRequest(new { message = ex.Message });
            }
        });
        api.MapGet("/sales-reports/invoice-items", async (DateTime from, DateTime to, LegacyMySqlSalesReports reports, CancellationToken cancellationToken) =>
        {
            try
            {
                return Results.Ok(await reports.InvoiceItemsAsync(from, to, cancellationToken));
            }
            catch (PurchaseRejectedException ex)
            {
                return Results.BadRequest(new { message = ex.Message });
            }
        });
    }
}

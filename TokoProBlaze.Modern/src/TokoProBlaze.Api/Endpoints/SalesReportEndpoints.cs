using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class SalesReportEndpoints
{
    public static void MapSalesReports(this RouteGroupBuilder api)
    {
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

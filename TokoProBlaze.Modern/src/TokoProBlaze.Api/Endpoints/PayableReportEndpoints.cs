using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class PayableReportEndpoints
{
    public static void MapPayableReports(this RouteGroupBuilder api)
    {
        api.MapGet("/purchase-reports/payables", async (DateTime asOf, LegacyMySqlPayableReports reports, CancellationToken cancellationToken) =>
            Results.Ok(await reports.PayablesAsync(asOf, cancellationToken)));
        api.MapGet("/purchase-reports/suppliers", async (LegacyMySqlPayableReports reports, CancellationToken cancellationToken) =>
            Results.Ok(await reports.SuppliersAsync(cancellationToken)));
        api.MapGet("/purchase-reports/payable-card", async (string supplier, DateTime from, DateTime to, LegacyMySqlPayableReports reports, CancellationToken cancellationToken) =>
        {
            try
            {
                return Results.Ok(await reports.PayableCardAsync(supplier, from, to, cancellationToken));
            }
            catch (PurchaseRejectedException ex)
            {
                return Results.BadRequest(new { message = ex.Message });
            }
        });
    }
}

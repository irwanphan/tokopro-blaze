using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class PurchaseSummaryEndpoints
{
    public static void MapPurchaseSummaries(this RouteGroupBuilder api)
    {
        api.MapGet("/purchase-summaries/{kind}", async (string kind, DateTime from, DateTime to, LegacyMySqlPurchaseSummaryReports reports, CancellationToken cancellationToken) =>
        {
            try
            {
                return Results.Ok(await reports.ReportAsync(kind, from, to, cancellationToken));
            }
            catch (PurchaseRejectedException ex)
            {
                return Results.BadRequest(new { message = ex.Message });
            }
        });
    }
}

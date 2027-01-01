using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class FinanceDetailEndpoints
{
    public static void MapFinanceDetails(this RouteGroupBuilder api)
    {
        api.MapGet("/finance-details/{kind}", async (string kind, DateTime from, DateTime to, bool? automatic, LegacyMySqlFinanceDetails details, CancellationToken cancellationToken) =>
        {
            try
            {
                return Results.Ok(await details.LinesAsync(kind, from, to, automatic ?? false, cancellationToken));
            }
            catch (PurchaseRejectedException ex)
            {
                return Results.BadRequest(new { message = ex.Message });
            }
        });
    }
}

using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class PurchaseDetailEndpoints
{
    public static void MapPurchaseDetails(this RouteGroupBuilder api)
    {
        api.MapGet("/purchase-details/{kind}", async (string kind, DateTime from, DateTime to, LegacyMySqlPurchaseDetails details, CancellationToken cancellationToken) =>
        {
            try
            {
                return Results.Ok(await details.LinesAsync(kind, from, to, cancellationToken));
            }
            catch (PurchaseRejectedException ex)
            {
                return Results.BadRequest(new { message = ex.Message });
            }
        });
    }
}

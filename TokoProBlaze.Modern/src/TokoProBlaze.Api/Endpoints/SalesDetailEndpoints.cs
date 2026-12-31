using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class SalesDetailEndpoints
{
    private static async Task<IResult> Guarded(Func<Task<object>> action)
    {
        try
        {
            return Results.Ok(await action());
        }
        catch (PurchaseRejectedException ex)
        {
            return Results.BadRequest(new { message = ex.Message });
        }
    }

    public static void MapSalesDetails(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/sales-details");
        group.MapGet("/penagihan", (DateTime from, DateTime to, LegacyMySqlSalesDetails details, CancellationToken cancellationToken) =>
            Guarded(async () => await details.CollectionLinesAsync(from, to, cancellationToken)));
        group.MapGet("/{kind}", (string kind, DateTime from, DateTime to, LegacyMySqlSalesDetails details, CancellationToken cancellationToken) =>
            Guarded(async () => await details.LinesAsync(kind, from, to, cancellationToken)));
    }
}

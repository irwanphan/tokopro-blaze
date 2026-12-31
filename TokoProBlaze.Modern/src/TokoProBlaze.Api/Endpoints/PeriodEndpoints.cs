using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class PeriodEndpoints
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

    public static void MapPeriod(this RouteGroupBuilder api)
    {
        var period = api.MapGroup("/period");
        period.MapGet("", (LegacyMySqlPeriodWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.ReadAsync(cancellationToken)));
        period.MapPost("", (PeriodSettings settings, bool confirmed, HttpContext http, LegacyMySqlPeriodWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.SaveAsync(settings, confirmed, http.UserId(), "BLAZE-WEB", cancellationToken)));
    }
}

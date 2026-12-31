using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class LogEndpoints
{
    public sealed record ItemRequest(string Awal);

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

    public static void MapLogEvents(this RouteGroupBuilder api)
    {
        var log = api.MapGroup("/log");
        log.MapGet("", (DateTime from, DateTime to, LegacyMySqlLogEvents events, CancellationToken cancellationToken) =>
            Guarded(async () => await events.ListAsync(from, to, cancellationToken)));
        log.MapPost("/items", (ItemRequest request, LegacyMySqlLogEvents events, CancellationToken cancellationToken) =>
            Guarded(async () => await events.ItemsAsync(request.Awal, cancellationToken)));
        log.MapDelete("", (DateTime from, DateTime to, HttpContext http, LegacyMySqlLogEvents events, CancellationToken cancellationToken) =>
            Guarded(async () => new { Deleted = await events.DeleteAsync(from, to, http.UserId(), "BLAZE-WEB", cancellationToken) }));
    }
}

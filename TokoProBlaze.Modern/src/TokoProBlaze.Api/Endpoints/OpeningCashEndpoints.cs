using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class OpeningCashEndpoints
{
    public static void MapOpeningCash(this IEndpointRouteBuilder api)
    {
        api.MapGet("/opening-cash", async (LegacyMySqlOpeningCashWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.CashAsync(cancellationToken)));
        api.MapPost("/opening-cash", (List<OpeningCash> changes, HttpContext http, LegacyMySqlOpeningCashWriter writer,
                CancellationToken cancellationToken) =>
            Guarded(() => writer.SaveCashAsync(changes, http.UserId(), "BLAZE-WEB", cancellationToken)));

        api.MapGet("/opening-giro", async (LegacyMySqlOpeningCashWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.GiroAsync(cancellationToken)));
        api.MapPost("/opening-giro", (string? asal, OpeningGiroDraft draft, HttpContext http, LegacyMySqlOpeningCashWriter writer,
                CancellationToken cancellationToken) =>
            Guarded(() => writer.SaveGiroAsync(draft, asal ?? "", http.UserId(), "BLAZE-WEB", cancellationToken)));
        api.MapDelete("/opening-giro", (string nomor, HttpContext http, LegacyMySqlOpeningCashWriter writer,
                CancellationToken cancellationToken) =>
            Guarded(() => writer.DeleteGiroAsync(nomor, http.UserId(), "BLAZE-WEB", cancellationToken)));
    }

    private static async Task<IResult> Guarded(Func<Task> action)
    {
        try
        {
            await action();
            return Results.NoContent();
        }
        catch (PurchaseRejectedException ex)
        {
            return Results.BadRequest(new { message = ex.Message });
        }
    }
}

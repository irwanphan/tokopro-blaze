using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class OpeningStockEndpoints
{
    public static void MapOpeningStock(this IEndpointRouteBuilder api)
    {
        api.MapGet("/opening-stock", async (string? gudang, string? cari, LegacyMySqlOpeningStockWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.ListAsync(gudang ?? "", cari ?? "", cancellationToken)));
        api.MapPost("/opening-stock", async (string gudang, List<OpeningStockLine> lines, HttpContext http,
            LegacyMySqlOpeningStockWriter writer, CancellationToken cancellationToken) =>
        {
            try
            {
                await writer.SaveAsync(gudang, lines, http.UserId(), "BLAZE-WEB", cancellationToken);
                return Results.NoContent();
            }
            catch (PurchaseRejectedException ex)
            {
                return Results.BadRequest(new { message = ex.Message });
            }
        });
    }
}

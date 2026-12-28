using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class WarehouseStockEndpoints
{
    public static void MapWarehouseStock(this RouteGroupBuilder api)
    {
        var stock = api.MapGroup("/warehouse-stock");
        stock.MapGet("", async (bool total, LegacyMySqlWarehouseStock reader, CancellationToken cancellationToken) =>
            Results.Ok(await reader.ListAsync(total, cancellationToken)));
        stock.MapPost("/racks", async (string code, List<WarehouseRack> racks, LegacyMySqlWarehouseStock reader, CancellationToken cancellationToken) =>
        {
            await reader.SaveRacksAsync(code, racks.Select(r => r with { Rak = r.Rak?.Trim() ?? "" }).ToList(), cancellationToken);
            return Results.Ok();
        });
    }
}

using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class AssetEndpoints
{
    public static void MapAssets(this RouteGroupBuilder api)
    {
        var assets = api.MapGroup("/assets");
        assets.MapGet("", async (DateTime tgl, LegacyMySqlAssets reader, CancellationToken cancellationToken) =>
            Results.Ok(await reader.ListAsync(tgl, cancellationToken)));
        assets.MapGet("/depreciation", async (int tahun, int bulan, LegacyMySqlAssets reader, CancellationToken cancellationToken) =>
            tahun is < 1 or > 9998 || bulan is < 1 or > 12
                ? Results.BadRequest(new { message = "Periode tidak benar." })
                : Results.Ok(await reader.MonthAsync(tahun, bulan, cancellationToken)));
        assets.MapGet("/detail", async (string kode, LegacyMySqlAssets reader, CancellationToken cancellationToken) =>
            await reader.DetailAsync(kode, cancellationToken) is { } detail ? Results.Ok(detail) : Results.NotFound());
    }
}

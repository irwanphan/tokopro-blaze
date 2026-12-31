using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

/// <summary>Generate PIN dan Import Master from Excel.</summary>
public static class ExtraEndpoints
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

    public static void MapExtras(this RouteGroupBuilder api)
    {
        api.MapGet("/item-warehouse-enabled", async (LegacyMySqlItemWarehouse warehouses, CancellationToken cancellationToken) =>
            Results.Ok(await warehouses.EnabledAsync(cancellationToken)));
        api.MapGet("/expiry-enabled", async (LegacyMySqlExpiry expiry, CancellationToken cancellationToken) =>
            Results.Ok(await expiry.EnabledAsync(cancellationToken)));

        var pin = api.MapGroup("/pin");
        pin.MapGet("", (HttpContext http, LegacyMySqlPins pins, CancellationToken cancellationToken) =>
            Guarded(async () => await pins.ReadAsync(http.UserId(), cancellationToken)));
        pin.MapPost("", (HttpContext http, LegacyMySqlPins pins, CancellationToken cancellationToken) =>
            Guarded(async () => await pins.GenerateAsync(http.UserId(), cancellationToken)));
        pin.MapDelete("", (HttpContext http, LegacyMySqlPins pins, CancellationToken cancellationToken) =>
            Guarded(async () => { await pins.ClearAsync(http.UserId(), cancellationToken); return new List<string>(); }));

        var import = api.MapGroup("/import");
        import.MapGet("/contoh", (string jenis, LegacyMySqlMasterImport master) =>
            Guarded(() => Task.FromResult<object>(master.Template(jenis))));
        import.MapPost("", (MasterImportRequest request, HttpContext http, LegacyMySqlMasterImport master, CancellationToken cancellationToken) =>
            Guarded(async () => await master.ImportAsync(request, http.UserId(), "BLAZE-WEB", cancellationToken)));
    }
}

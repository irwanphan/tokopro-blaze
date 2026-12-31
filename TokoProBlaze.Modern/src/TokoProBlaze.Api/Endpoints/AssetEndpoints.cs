using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class AssetEndpoints
{
    public static void MapAssets(this RouteGroupBuilder api)
    {
        var assets = api.MapGroup("/assets");
        assets.MapGet("", async (DateTime tgl, LegacyMySqlAssets reader, CancellationToken cancellationToken) =>
            Results.Ok(await reader.ListAsync(tgl, cancellationToken)));
        assets.MapGet("/card", async (string kode, DateTime dari, DateTime sampai, LegacyMySqlAssets reader, CancellationToken cancellationToken) =>
            Results.Ok(await reader.CardAsync(kode, dari, sampai, cancellationToken)));
        assets.MapGet("/depreciation", async (int tahun, int bulan, LegacyMySqlAssets reader, CancellationToken cancellationToken) =>
            tahun is < 1 or > 9998 || bulan is < 1 or > 12
                ? Results.BadRequest(new { message = "Periode tidak benar." })
                : Results.Ok(await reader.MonthAsync(tahun, bulan, cancellationToken)));
        assets.MapGet("/detail", async (string kode, LegacyMySqlAssets reader, CancellationToken cancellationToken) =>
            await reader.DetailAsync(kode, cancellationToken) is { } detail ? Results.Ok(detail) : Results.NotFound());

        assets.MapGet("/acquisition/options", async (LegacyMySqlAssetWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.OptionsAsync(cancellationToken)));
        assets.MapGet("/acquisition", async (string kode, LegacyMySqlAssetWriter writer, CancellationToken cancellationToken) =>
            await writer.ReadAsync(kode, cancellationToken) is { } stored ? Results.Ok(stored) : Results.NotFound());
        assets.MapPost("/acquisition", (AcquisitionDraft draft, HttpContext http, LegacyMySqlAssetWriter writer, CancellationToken cancellationToken) =>
            Guarded(() => writer.SaveNewAsync(draft, http.UserId(), "BLAZE-WEB", cancellationToken)));
        assets.MapDelete("/acquisition", (string kode, HttpContext http, LegacyMySqlAssetWriter writer, CancellationToken cancellationToken) =>
            Guarded(() => writer.DeleteAsync(kode, http.UserId(), "BLAZE-WEB", cancellationToken)));

        assets.MapGet("/disposal/options", async (LegacyMySqlAssetWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.DisposalOptionsAsync(cancellationToken)));
        assets.MapGet("/disposal", async (string kode, DateTime tgl, LegacyMySqlAssetWriter writer, CancellationToken cancellationToken) =>
            await writer.ViewDisposalAsync(kode, tgl, cancellationToken) is { } view ? Results.Ok(view) : Results.NotFound());
        assets.MapPost("/disposal", (DisposalDraft draft, HttpContext http, LegacyMySqlAssetWriter writer, CancellationToken cancellationToken) =>
            Guarded(() => writer.SaveDisposalAsync(draft, http.UserId(), "BLAZE-WEB", cancellationToken)));
        assets.MapDelete("/disposal", (string kode, HttpContext http, LegacyMySqlAssetWriter writer, CancellationToken cancellationToken) =>
            Guarded(() => writer.DeleteDisposalAsync(kode, http.UserId(), "BLAZE-WEB", cancellationToken)));

        assets.MapGet("/opening", async (LegacyMySqlAssetWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.OpeningListAsync(cancellationToken)));
        assets.MapPost("/opening", (string? asal, OpeningAssetDraft draft, HttpContext http, LegacyMySqlAssetWriter writer, CancellationToken cancellationToken) =>
            Guarded(() => writer.SaveOpeningAsync(draft, asal ?? "", http.UserId(), "BLAZE-WEB", cancellationToken)));
        assets.MapDelete("/opening", (string kode, HttpContext http, LegacyMySqlAssetWriter writer, CancellationToken cancellationToken) =>
            Guarded(() => writer.DeleteOpeningAsync(kode, http.UserId(), "BLAZE-WEB", cancellationToken)));
    }

    private static async Task<IResult> Guarded(Func<Task> action)
    {
        try
        {
            await action();
            return Results.Ok();
        }
        catch (PurchaseRejectedException ex)
        {
            return Results.BadRequest(new { message = ex.Message });
        }
    }
}

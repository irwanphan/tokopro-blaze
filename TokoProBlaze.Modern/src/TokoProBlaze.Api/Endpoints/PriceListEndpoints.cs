using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public sealed record PriceExportRequest(bool Aktif, List<string> TanpaKodeHarga, string Cari);

public static class PriceListEndpoints
{
    public static void MapPriceList(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/price-list");
        group.MapGet("", (bool aktif, string? gudang, HttpContext http, LegacyMySqlPriceList prices, CancellationToken cancellationToken) =>
            Guarded(async () => await prices.ListAsync(aktif, gudang ?? "", http.UserId(), cancellationToken)));
        group.MapPost("/print", (HttpContext http, LegacyMySqlPriceList prices, CancellationToken cancellationToken) =>
            Guarded(async () => await prices.PrintAsync(http.UserId(), "BLAZE-WEB", cancellationToken)));
        group.MapPost("/save", (List<PriceChange> changes, HttpContext http, LegacyMySqlPriceList prices, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await prices.SaveAsync(changes, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { Jumlah = changes.Count };
            }));
        group.MapPost("/export", (PriceExportRequest request, HttpContext http, LegacyMySqlPriceList prices, CancellationToken cancellationToken) =>
            Guarded(async () => await prices.ExportAsync(request.Aktif, request.TanpaKodeHarga, request.Cari, http.UserId(), cancellationToken)));
        group.MapPost("/import", (PriceImportRequest request, HttpContext http, LegacyMySqlPriceList prices, CancellationToken cancellationToken) =>
            Guarded(async () => await prices.ImportAsync(request, http.UserId(), cancellationToken)));
        group.MapGet("/set-price", (HttpContext http, LegacyMySqlPriceList prices, CancellationToken cancellationToken) =>
            Guarded(async () => await prices.SetPriceOptionsAsync(http.UserId(), cancellationToken)));
        group.MapPost("/set-price", (SetPriceRequest request, HttpContext http, LegacyMySqlPriceList prices, CancellationToken cancellationToken) =>
            Guarded(async () => await prices.SetPriceAsync(request, http.UserId(), "BLAZE-WEB", cancellationToken)));
        group.MapGet("/schedule", (HttpContext http, PriceScheduleStore schedules, CancellationToken cancellationToken) =>
            Guarded(async () => await schedules.ListAsync(http.UserId(), cancellationToken)));
        group.MapPost("/schedule", (PriceScheduleRequest request, HttpContext http, PriceScheduleStore schedules, CancellationToken cancellationToken) =>
            Guarded(async () => await schedules.AddAsync(request, http.UserId(), cancellationToken)));
        group.MapDelete("/schedule/{date}", (DateOnly date, HttpContext http, PriceScheduleStore schedules, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await schedules.DeleteAsync(date, http.UserId(), cancellationToken);
                return new { Tanggal = date };
            }));
    }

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
}

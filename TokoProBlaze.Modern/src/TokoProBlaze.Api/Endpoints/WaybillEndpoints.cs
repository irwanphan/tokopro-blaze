using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class WaybillEndpoints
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

    private static WaybillDraft Clean(WaybillDraft d) => d with
    {
        NoForm = d.NoForm?.Trim() ?? "",
        KodePelanggan = d.KodePelanggan ?? "",
        Alamat = d.Alamat ?? "",
        KodeJasaKirim = d.KodeJasaKirim ?? "",
        NoKB = d.NoKB ?? "",
        Catatan = d.Catatan ?? "",
        Sources = d.Sources ?? [],
        Lines = [.. (d.Lines ?? []).Select(l => new WaybillLine(l.NamaBarang?.Trim() ?? "", l.Qty?.Trim() ?? "", l.Catatan?.Trim() ?? ""))],
    };

    public static void MapWaybills(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/waybills");
        group.MapGet("", async (DateTime from, DateTime to, LegacyMySqlWaybillWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.ListAsync(from, to, cancellationToken)));
        group.MapGet("/options", async (HttpContext http, LegacyMySqlWaybillWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.OptionsAsync(http.UserId(), cancellationToken)));
        group.MapGet("/next-number", async (DateTime date, LegacyMySqlWaybillWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(new { number = await writer.NextNumberAsync(date, cancellationToken) }));
        group.MapGet("/sources", (string? customer, string? no, DateTime date, LegacyMySqlWaybillWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.SourcesAsync(customer ?? "", no ?? "", date, cancellationToken)));
        group.MapPost("/recap", (List<WaybillSourceRef> sources, LegacyMySqlWaybillWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.RecapAsync(sources, cancellationToken)));
        group.MapGet("/item", (string no, LegacyMySqlWaybillWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.LoadAsync(no, cancellationToken)));
        group.MapPost("/save", (WaybillDraft draft, string? versi, HttpContext http, LegacyMySqlWaybillWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.SaveAsync(Clean(draft), versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { draft.NoForm };
            }));
        group.MapPost("/delete", (string no, string versi, HttpContext http, LegacyMySqlWaybillWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.DeleteAsync(no, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { NoForm = no };
            }));
    }
}

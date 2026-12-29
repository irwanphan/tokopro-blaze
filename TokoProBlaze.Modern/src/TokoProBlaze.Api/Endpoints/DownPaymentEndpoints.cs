using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class DownPaymentEndpoints
{
    public static void MapDownPayments(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/down-payments");
        group.MapGet("", async (DateTime from, DateTime to, LegacyMySqlDownPaymentWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.ListAsync(from, to, cancellationToken)));
        group.MapGet("/options", async (LegacyMySqlDownPaymentWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.OptionsAsync(cancellationToken)));
        group.MapGet("/next-number", async (DateTime date, LegacyMySqlDownPaymentWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(new { NoForm = await writer.NextNumberAsync(date, cancellationToken) }));
        group.MapGet("/item", (string no, LegacyMySqlDownPaymentWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.LoadAsync(no, cancellationToken)));
        group.MapPost("/save", (DownPaymentDraft draft, int? versi, HttpContext http, LegacyMySqlDownPaymentWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.SaveAsync(Clean(draft), versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { draft.NoForm };
            }));
        group.MapPost("/delete", (string no, int versi, HttpContext http, LegacyMySqlDownPaymentWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.DeleteAsync(no, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { NoForm = no };
            }));
    }

    private static DownPaymentDraft Clean(DownPaymentDraft draft) => draft with
    {
        NoForm = draft.NoForm?.Trim() ?? "",
        TipeDP = draft.TipeDP ?? "",
        KodePihak = draft.KodePihak?.Trim() ?? "",
        KodeAkunVia = draft.KodeAkunVia?.Trim() ?? "",
        Catatan = draft.Catatan?.Trim() ?? "",
    };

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

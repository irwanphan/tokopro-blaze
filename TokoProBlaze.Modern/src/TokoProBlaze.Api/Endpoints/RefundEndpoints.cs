using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class RefundEndpoints
{
    public static void MapRefunds(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/refunds");
        group.MapGet("", async (DateTime from, DateTime to, LegacyMySqlRefundWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.ListAsync(from, to, cancellationToken)));
        group.MapGet("/options", async (LegacyMySqlRefundWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.OptionsAsync(cancellationToken)));
        group.MapGet("/next-number", async (DateTime date, LegacyMySqlRefundWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(new { NoForm = await writer.NextNumberAsync(date, cancellationToken) }));
        group.MapGet("/sources", async (string type, string party, string? no, LegacyMySqlRefundWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.SourcesAsync(type, party, no ?? "", cancellationToken)));
        group.MapGet("/item", (string no, LegacyMySqlRefundWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.LoadAsync(no, cancellationToken)));
        group.MapPost("/save", (RefundDraft draft, int? versi, HttpContext http, LegacyMySqlRefundWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.SaveAsync(Clean(draft), versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { draft.NoForm };
            }));
        group.MapPost("/delete", (string no, int versi, HttpContext http, LegacyMySqlRefundWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.DeleteAsync(no, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { NoForm = no };
            }));
    }

    private static RefundDraft Clean(RefundDraft draft) => draft with
    {
        NoForm = draft.NoForm?.Trim() ?? "",
        TipeRefund = draft.TipeRefund ?? "",
        KodePihak = draft.KodePihak?.Trim() ?? "",
        Sumber = draft.Sumber ?? "",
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

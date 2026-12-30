using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class DebitNoteEndpoints
{
    public static void MapDebitNotes(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/debit-notes");
        group.MapGet("", async (DateTime from, DateTime to, LegacyMySqlDebitNoteWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.ListAsync(from, to, cancellationToken)));
        group.MapGet("/options", async (LegacyMySqlDebitNoteWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.OptionsAsync(cancellationToken)));
        group.MapGet("/next-number", async (DateTime date, LegacyMySqlDebitNoteWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(new { NoForm = await writer.NextNumberAsync(date, cancellationToken) }));
        group.MapGet("/item", (string no, LegacyMySqlDebitNoteWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.LoadAsync(no, cancellationToken)));
        group.MapPost("/save", (DebitNoteDraft draft, int? versi, HttpContext http, LegacyMySqlDebitNoteWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.SaveAsync(Clean(draft), versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { draft.NoForm };
            }));
        group.MapPost("/delete", (string no, int versi, HttpContext http, LegacyMySqlDebitNoteWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.DeleteAsync(no, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { NoForm = no };
            }));
    }

    private static DebitNoteDraft Clean(DebitNoteDraft draft) => draft with
    {
        NoForm = draft.NoForm?.Trim() ?? "",
        KodePemasok = draft.KodePemasok?.Trim() ?? "",
        Items = draft.Items?.Where(i => i is not null).Select(i => i with { KodeBarang = i.KodeBarang?.Trim() ?? "" }).ToList() ?? [],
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

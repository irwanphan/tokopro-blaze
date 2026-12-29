using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class CreditNoteEndpoints
{
    public static void MapCreditNotes(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/credit-notes");
        group.MapGet("", async (DateTime from, DateTime to, LegacyMySqlCreditNoteWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.ListAsync(from, to, cancellationToken)));
        group.MapGet("/options", async (LegacyMySqlCreditNoteWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.OptionsAsync(cancellationToken)));
        group.MapGet("/next-number", async (DateTime date, LegacyMySqlCreditNoteWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(new { NoForm = await writer.NextNumberAsync(date, cancellationToken) }));
        group.MapGet("/item", (string no, LegacyMySqlCreditNoteWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.LoadAsync(no, cancellationToken)));
        group.MapPost("/save", (CreditNoteDraft draft, int? versi, HttpContext http, LegacyMySqlCreditNoteWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.SaveAsync(Clean(draft), versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { draft.NoForm };
            }));
        group.MapPost("/delete", (string no, int versi, HttpContext http, LegacyMySqlCreditNoteWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.DeleteAsync(no, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { NoForm = no };
            }));
    }

    private static CreditNoteDraft Clean(CreditNoteDraft draft) => draft with
    {
        NoForm = draft.NoForm?.Trim() ?? "",
        KodePelanggan = draft.KodePelanggan?.Trim() ?? "",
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

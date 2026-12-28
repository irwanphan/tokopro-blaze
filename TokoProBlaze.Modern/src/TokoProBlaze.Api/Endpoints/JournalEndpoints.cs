using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class JournalEndpoints
{
    private static JournalDraft Clean(JournalDraft draft) => draft with
    {
        NoForm = draft.NoForm?.Trim() ?? "",
        Catatan = draft.Catatan?.Trim() ?? "",
        Items = (draft.Items ?? []).Select(i => i with { KodeAkun = i.KodeAkun ?? "", Keterangan = i.Keterangan?.Trim() ?? "" }).ToList(),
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

    public static void MapJournal(this RouteGroupBuilder api)
    {
        var journal = api.MapGroup("/journal");
        journal.MapGet("", async (DateTime from, DateTime to, bool automatic, LegacyMySqlJournalWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.ListAsync(from, to, automatic, cancellationToken)));
        journal.MapGet("/accounts", async (LegacyMySqlJournalWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.AccountsAsync(cancellationToken)));
        journal.MapGet("/next-number", async (DateTime date, LegacyMySqlJournalWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(new { number = await writer.NextNumberAsync(date, cancellationToken) }));
        journal.MapGet("/item", (string no, LegacyMySqlJournalWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.LoadAsync(no, cancellationToken)));
        journal.MapPost("/save", (JournalDraft draft, int? versi, HttpContext http, LegacyMySqlJournalWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.SaveAsync(Clean(draft), versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { draft.NoForm };
            }));
        journal.MapPost("/delete", (string no, int versi, HttpContext http, LegacyMySqlJournalWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.DeleteAsync(no, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { NoForm = no };
            }));
    }
}

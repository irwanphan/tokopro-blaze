using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class CollectionEndpoints
{
    private static CollectionDraft Clean(CollectionDraft draft) => draft with
    {
        NoForm = draft.NoForm?.Trim() ?? "",
        KodeKolektor = draft.KodeKolektor ?? "",
        Catatan = draft.Catatan?.Trim() ?? "",
        Items = (draft.Items ?? []).Select(i => new CollectionRef(i.Tipe ?? "", i.NoForm ?? "")).ToList(),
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

    public static void MapCollections(this RouteGroupBuilder api)
    {
        var tg = api.MapGroup("/collections");
        tg.MapGet("", async (DateTime from, DateTime to, LegacyMySqlCollectionWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.ListAsync(from, to, cancellationToken)));
        tg.MapGet("/options", async (LegacyMySqlCollectionWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.OptionsAsync(cancellationToken)));
        tg.MapGet("/candidates", async (DateTime date, string? no, LegacyMySqlCollectionWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.CandidatesAsync(date, no ?? "", cancellationToken)));
        tg.MapGet("/next-number", async (DateTime date, LegacyMySqlCollectionWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(new { number = await writer.NextNumberAsync(date, cancellationToken) }));
        tg.MapGet("/item", (string no, LegacyMySqlCollectionWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.LoadAsync(no, cancellationToken)));
        tg.MapPost("/save", (CollectionDraft draft, HttpContext http, LegacyMySqlCollectionWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.SaveAsync(Clean(draft), http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { draft.NoForm };
            }));
        tg.MapPost("/update", (CollectionDraft draft, string versi, HttpContext http, LegacyMySqlCollectionWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.UpdateAsync(Clean(draft), versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { draft.NoForm };
            }));
        tg.MapPost("/returned", (string no, string versi, HttpContext http, LegacyMySqlCollectionWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.MarkReturnedAsync(no, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { NoForm = no };
            }));
        tg.MapPost("/deposit", (List<string> customers, string no, string versi, bool mark, HttpContext http, LegacyMySqlCollectionWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                if (mark) await writer.MarkDepositedAsync(no, versi, customers, http.UserId(), "BLAZE-WEB", cancellationToken);
                else await writer.CancelDepositAsync(no, versi, customers, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { NoForm = no };
            }));
        tg.MapPost("/delete", (string no, string versi, HttpContext http, LegacyMySqlCollectionWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.DeleteAsync(no, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { NoForm = no };
            }));
    }
}

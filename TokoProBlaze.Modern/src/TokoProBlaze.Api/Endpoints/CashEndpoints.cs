using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class CashEndpoints
{
    private static CashDraft Clean(CashDraft draft) => draft with
    {
        NoForm = draft.NoForm?.Trim() ?? "",
        Pihak = draft.Pihak?.Trim() ?? "",
        Catatan = draft.Catatan?.Trim() ?? "",
        KodeKas1 = draft.KodeKas1 ?? "",
        KodeKas2 = string.IsNullOrEmpty(draft.KodeKas2) ? null : draft.KodeKas2,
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

    public static void MapCash(this RouteGroupBuilder api)
    {
        MapKind(api.MapGroup("/cash-out"), isOut: true);
        MapKind(api.MapGroup("/cash-in"), isOut: false);
    }

    private static void MapKind(RouteGroupBuilder cash, bool isOut)
    {
        cash.MapGet("", async (DateTime from, DateTime to, LegacyMySqlCashWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.ListAsync(isOut, from, to, cancellationToken)));
        cash.MapGet("/accounts", async (LegacyMySqlCashWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.AccountsAsync(cancellationToken)));
        cash.MapGet("/next-number", async (DateTime date, LegacyMySqlCashWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(new { number = await writer.NextNumberAsync(isOut, date, cancellationToken) }));
        cash.MapGet("/item", (string no, LegacyMySqlCashWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.LoadAsync(isOut, no, cancellationToken)));
        cash.MapPost("/save", (CashDraft draft, HttpContext http, LegacyMySqlCashWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.SaveAsync(isOut, Clean(draft), http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { draft.NoForm };
            }));
        cash.MapPost("/update", (CashDraft draft, int versi, HttpContext http, LegacyMySqlCashWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.UpdateAsync(isOut, Clean(draft), versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { draft.NoForm };
            }));
        cash.MapPost("/delete", (string no, int versi, HttpContext http, LegacyMySqlCashWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.DeleteAsync(isOut, no, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { NoForm = no };
            }));
    }
}

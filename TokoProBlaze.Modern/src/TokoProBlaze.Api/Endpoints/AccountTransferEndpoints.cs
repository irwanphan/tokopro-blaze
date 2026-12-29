using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class AccountTransferEndpoints
{
    public static void MapAccountTransfers(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/account-transfers");
        group.MapGet("", async (DateTime from, DateTime to, LegacyMySqlAccountTransferWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.ListAsync(from, to, cancellationToken)));
        group.MapGet("/accounts", async (LegacyMySqlAccountTransferWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.AccountsAsync(cancellationToken)));
        group.MapGet("/next-number", async (DateTime date, LegacyMySqlAccountTransferWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(new { number = await writer.NextNumberAsync(date, cancellationToken) }));
        group.MapGet("/item", (string no, LegacyMySqlAccountTransferWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.LoadAsync(no, cancellationToken)));
        group.MapPost("/save", (AccountTransferDraft draft, HttpContext http, LegacyMySqlAccountTransferWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.SaveAsync(Clean(draft), http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { draft.NoForm };
            }));
        group.MapPost("/update", (AccountTransferDraft draft, int versi, HttpContext http, LegacyMySqlAccountTransferWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.UpdateAsync(Clean(draft), versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { draft.NoForm };
            }));
        group.MapPost("/delete", (string no, int versi, HttpContext http, LegacyMySqlAccountTransferWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.DeleteAsync(no, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { NoForm = no };
            }));
    }

    private static AccountTransferDraft Clean(AccountTransferDraft draft) => draft with
    {
        NoForm = draft.NoForm?.Trim() ?? "",
        Dari = draft.Dari ?? "",
        Tuju = draft.Tuju ?? "",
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

using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class PurchaseReturnEndpoints
{
    public static void MapPurchaseReturns(this RouteGroupBuilder api)
    {
        var returns = api.MapGroup("/purchase-returns");
        returns.MapGet("/options", async (LegacyMySqlPurchaseReturnWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.OptionsAsync(cancellationToken)));
        returns.MapGet("/next-number", async (DateTime date, LegacyMySqlPurchaseReturnWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(new { number = await writer.NextNumberAsync(date, cancellationToken) }));
        returns.MapGet("/invoices", async (string supplier, DateTime date, LegacyMySqlPurchaseReturnWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.InvoicesAsync(supplier, date, cancellationToken)));
        returns.MapGet("/invoice", (string no, LegacyMySqlPurchaseReturnWriter writer, CancellationToken cancellationToken) =>
            Guarded(() => writer.InvoiceAsync(no, cancellationToken)));
        returns.MapGet("", async (DateTime from, DateTime to, LegacyMySqlPurchaseReturnWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.ListAsync(from, to, cancellationToken)));
        returns.MapGet("/item", (string no, LegacyMySqlPurchaseReturnWriter writer, CancellationToken cancellationToken) =>
            Guarded(() => writer.LoadAsync(no, cancellationToken)));
        returns.MapPost("/preview", (PurchaseReturnDraft draft, string? versi, HttpContext http, LegacyMySqlPurchaseReturnWriter writer, CancellationToken cancellationToken) =>
            Guarded(() => writer.PreviewAsync(Clean(draft), http.UserId(), versi, cancellationToken)));
        returns.MapPost("/save", (PurchaseReturnDraft draft, HttpContext http, LegacyMySqlPurchaseReturnWriter writer, CancellationToken cancellationToken) =>
            Guarded(() => writer.SaveAsync(Clean(draft), http.UserId(), "BLAZE-WEB", cancellationToken)));
        returns.MapPost("/update", (PurchaseReturnDraft draft, string versi, HttpContext http, LegacyMySqlPurchaseReturnWriter writer, CancellationToken cancellationToken) =>
            Guarded(() => writer.UpdateAsync(Clean(draft), versi, http.UserId(), "BLAZE-WEB", cancellationToken)));
        returns.MapPost("/delete", (string no, string versi, HttpContext http, LegacyMySqlPurchaseReturnWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.DeleteAsync(no, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { no };
            }));
    }

    private static PurchaseReturnDraft Clean(PurchaseReturnDraft draft) => draft with
    {
        NoForm = draft.NoForm?.Trim() ?? "",
        Diskon = draft.Diskon?.Trim() ?? "",
        Catatan = draft.Catatan?.Trim() ?? "",
        Items = draft.Items ?? [],
    };

    private static async Task<IResult> Guarded<T>(Func<Task<T>> action)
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

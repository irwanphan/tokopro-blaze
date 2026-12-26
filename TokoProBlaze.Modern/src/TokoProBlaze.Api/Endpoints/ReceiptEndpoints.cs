using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class ReceiptEndpoints
{
    public static void MapReceipts(this RouteGroupBuilder api)
    {
        var receipts = api.MapGroup("/receipts");
        receipts.MapGet("/options", async (LegacyMySqlReceiptWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.OptionsAsync(cancellationToken)));
        receipts.MapGet("/next-number", async (DateTime date, LegacyMySqlReceiptWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(new { number = await writer.NextNumberAsync(date, cancellationToken) }));
        receipts.MapGet("/open-invoices", async (string customer, DateTime date, LegacyMySqlReceiptWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.OpenInvoicesAsync(customer, date, cancellationToken)));
        receipts.MapGet("", async (DateTime from, DateTime to, LegacyMySqlReceiptWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.ListAsync(from, to, cancellationToken)));
        receipts.MapGet("/item", (string no, LegacyMySqlReceiptWriter writer, CancellationToken cancellationToken) =>
            Guarded(() => writer.LoadAsync(no, cancellationToken)));
        receipts.MapPost("/save", (ReceiptDraft draft, HttpContext http, LegacyMySqlReceiptWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => new { total = await writer.SaveAsync(Clean(draft), http.UserId(), "BLAZE-WEB", cancellationToken) }));
        receipts.MapPost("/update", (ReceiptDraft draft, int versi, HttpContext http, LegacyMySqlReceiptWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => new { total = await writer.UpdateAsync(Clean(draft), versi, http.UserId(), "BLAZE-WEB", cancellationToken) }));
        receipts.MapPost("/delete", (string no, int versi, HttpContext http, LegacyMySqlReceiptWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.DeleteAsync(no, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { no };
            }));
    }

    private static ReceiptDraft Clean(ReceiptDraft draft) => draft with
    {
        NoForm = draft.NoForm?.Trim() ?? "",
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

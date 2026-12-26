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
        receipts.MapPost("/save", async (ReceiptDraft draft, HttpContext http, LegacyMySqlReceiptWriter writer, CancellationToken cancellationToken) =>
        {
            var clean = draft with
            {
                NoForm = draft.NoForm?.Trim() ?? "",
                Catatan = draft.Catatan?.Trim() ?? "",
                Items = draft.Items ?? [],
            };
            try
            {
                return Results.Ok(new { total = await writer.SaveAsync(clean, http.UserId(), "BLAZE-WEB", cancellationToken) });
            }
            catch (PurchaseRejectedException ex)
            {
                return Results.BadRequest(new { message = ex.Message });
            }
        });
    }
}

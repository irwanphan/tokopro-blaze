using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

/// <param name="Password">Password user berhak, hanya untuk diskon yang lebih besar dari bayarnya.</param>
public sealed record ReceiptSaveRequest(ReceiptDraft Draft, string? Password);

public static class ReceiptEndpoints
{
    private static async Task<string?> ApproverAsync(string? password, LegacyMySqlUserRepository users, CancellationToken cancellationToken) =>
        string.IsNullOrEmpty(password)
            ? null
            : await users.FindApproverAsync(password, "LL_PERIKSALUNAS", cancellationToken)
                ?? throw new PurchaseRejectedException("Password salah atau usernya tidak berhak.");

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
        receipts.MapPost("/save", (ReceiptSaveRequest request, HttpContext http, LegacyMySqlReceiptWriter writer, LegacyMySqlUserRepository users, CancellationToken cancellationToken) =>
            Guarded(async () => new
            {
                total = await writer.SaveAsync(Clean(request.Draft), http.UserId(), "BLAZE-WEB",
                    await ApproverAsync(request.Password, users, cancellationToken), cancellationToken),
            }));
        receipts.MapPost("/update", (ReceiptSaveRequest request, int versi, HttpContext http, LegacyMySqlReceiptWriter writer, LegacyMySqlUserRepository users, CancellationToken cancellationToken) =>
            Guarded(async () => new
            {
                total = await writer.UpdateAsync(Clean(request.Draft), versi, http.UserId(), "BLAZE-WEB",
                    await ApproverAsync(request.Password, users, cancellationToken), cancellationToken),
            }));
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

using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

/// <param name="Password">Password user berhak, hanya untuk diskon yang lebih besar dari bayarnya.</param>
public sealed record PaymentSaveRequest(PaymentDraft Draft, string? Password);

public static class PaymentEndpoints
{
    private static async Task<string?> ApproverAsync(string? password, LegacyMySqlUserRepository users, CancellationToken cancellationToken) =>
        string.IsNullOrEmpty(password)
            ? null
            : await users.FindApproverAsync(password, "LL_PERIKSALUNAS", cancellationToken)
                ?? throw new PurchaseRejectedException("Password salah atau usernya tidak berhak.");

    public static void MapPayments(this RouteGroupBuilder api)
    {
        var payments = api.MapGroup("/payments");
        payments.MapGet("/options", async (LegacyMySqlPaymentWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.OptionsAsync(cancellationToken)));
        payments.MapGet("/next-number", async (DateTime date, LegacyMySqlPaymentWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(new { number = await writer.NextNumberAsync(date, cancellationToken) }));
        payments.MapGet("/open-bills", async (string supplier, DateTime date, LegacyMySqlPaymentWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.OpenBillsAsync(supplier, date, cancellationToken)));
        payments.MapGet("", async (DateTime from, DateTime to, LegacyMySqlPaymentWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.ListAsync(from, to, cancellationToken)));
        payments.MapGet("/item", (string no, LegacyMySqlPaymentWriter writer, CancellationToken cancellationToken) =>
            Guarded(() => writer.LoadAsync(no, cancellationToken)));
        payments.MapPost("/save", (PaymentSaveRequest request, HttpContext http, LegacyMySqlPaymentWriter writer, LegacyMySqlUserRepository users, CancellationToken cancellationToken) =>
            Guarded(async () => new
            {
                total = await writer.SaveAsync(Clean(request.Draft), http.UserId(), "BLAZE-WEB",
                    await ApproverAsync(request.Password, users, cancellationToken), cancellationToken),
            }));
        payments.MapPost("/update", (PaymentSaveRequest request, int versi, HttpContext http, LegacyMySqlPaymentWriter writer, LegacyMySqlUserRepository users, CancellationToken cancellationToken) =>
            Guarded(async () => new
            {
                total = await writer.UpdateAsync(Clean(request.Draft), versi, http.UserId(), "BLAZE-WEB",
                    await ApproverAsync(request.Password, users, cancellationToken), cancellationToken),
            }));
        payments.MapPost("/delete", (string no, int versi, HttpContext http, LegacyMySqlPaymentWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.DeleteAsync(no, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { no };
            }));
    }

    private static PaymentDraft Clean(PaymentDraft draft) => draft with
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

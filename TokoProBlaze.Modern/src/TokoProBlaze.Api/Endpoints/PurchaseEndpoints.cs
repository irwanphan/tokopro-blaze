using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class PurchaseEndpoints
{
    private static PurchaseDraft Clean(PurchaseDraft draft) => draft with
    {
        NoForm = draft.NoForm?.Trim() ?? "",
        NotaPemasok = draft.NotaPemasok?.Trim() ?? "",
        Catatan = draft.Catatan?.Trim() ?? "",
        Items = draft.Items ?? [],
    };

    private static async Task<IResult> Guarded(Func<Task<PurchaseTotals>> action)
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

    public static void MapPurchase(this RouteGroupBuilder api)
    {
        api.MapGet("/purchase-invoices", async (DateTime from, DateTime to, HttpContext http, LegacyMySqlPurchaseRepository repository, CancellationToken cancellationToken) =>
            Results.Ok(await repository.ListAsync(from, to, http.CanSeePrices(), cancellationToken))).WithName("ListPurchaseInvoices");

        // Input faktur selalu menampilkan harga beli, jadi butuh hak yang sama.
        var input = api.MapGroup("/purchase-input").AddEndpointFilter(async (context, next) =>
            context.HttpContext.CanSeePrices() ? await next(context) : Results.StatusCode(StatusCodes.Status403Forbidden));

        input.MapGet("/options", async (LegacyMySqlPurchaseLookup lookup, CancellationToken cancellationToken) =>
            Results.Ok(await lookup.OptionsAsync(cancellationToken)));
        input.MapGet("/next-number", async (DateTime date, LegacyMySqlPurchaseLookup lookup, CancellationToken cancellationToken) =>
            Results.Ok(new { number = await lookup.NextNumberAsync(date, cancellationToken) }));
        input.MapGet("/items", async (string? q, LegacyMySqlPurchaseLookup lookup, CancellationToken cancellationToken) =>
            Results.Ok(await lookup.ItemsAsync(q ?? "", cancellationToken)));
        input.MapPost("/preview", (PurchaseDraft draft, LegacyMySqlPurchaseWriter writer, CancellationToken cancellationToken) =>
            Guarded(() => writer.PreviewAsync(Clean(draft), cancellationToken)));
        input.MapPost("/save", (PurchaseDraft draft, HttpContext http, LegacyMySqlPurchaseWriter writer, CancellationToken cancellationToken) =>
            Guarded(() => writer.SaveAsync(Clean(draft), http.UserId(), "BLAZE-WEB", cancellationToken)));
    }
}

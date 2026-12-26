using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class PurchaseOrderEndpoints
{
    private static PurchaseDraft Clean(PurchaseDraft draft) => draft with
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

    public static void MapPurchaseOrders(this RouteGroupBuilder api)
    {
        // Pesanan beli memuat harga beli, jadi hanya untuk yang berhak melihatnya.
        var orders = api.MapGroup("/purchase-orders").AddEndpointFilter(async (context, next) =>
            context.HttpContext.CanSeePrices() ? await next(context) : Results.StatusCode(StatusCodes.Status403Forbidden));
        orders.MapGet("", async (DateTime from, DateTime to, LegacyMySqlPurchaseOrderWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.ListAsync(from, to, cancellationToken)));
        orders.MapGet("/next-number", async (DateTime date, LegacyMySqlPurchaseOrderWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(new { number = await writer.NextNumberAsync(date, cancellationToken) }));
        orders.MapGet("/item", (string no, LegacyMySqlPurchaseOrderWriter writer, LegacyMySqlPurchaseLookup lookup, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                var stored = await writer.LoadAsync(no, cancellationToken);
                var items = await lookup.ItemsByCodeAsync(stored.Draft.Items.Select(i => i.KodeBarang).Distinct().ToList(), cancellationToken);
                return new { stored.Draft, stored.Versi, Items = items };
            }));
        orders.MapPost("/preview", (PurchaseDraft draft, string? versi, LegacyMySqlPurchaseOrderWriter writer, CancellationToken cancellationToken) =>
            Guarded(() => writer.PreviewAsync(Clean(draft), versi, cancellationToken)));
        orders.MapPost("/save", (PurchaseDraft draft, HttpContext http, LegacyMySqlPurchaseOrderWriter writer, CancellationToken cancellationToken) =>
            Guarded(() => writer.SaveAsync(Clean(draft), http.UserId(), "BLAZE-WEB", cancellationToken)));
        orders.MapPost("/update", (PurchaseDraft draft, string versi, HttpContext http, LegacyMySqlPurchaseOrderWriter writer, CancellationToken cancellationToken) =>
            Guarded(() => writer.UpdateAsync(Clean(draft), versi, http.UserId(), "BLAZE-WEB", cancellationToken)));
        orders.MapPost("/delete", (string no, string versi, HttpContext http, LegacyMySqlPurchaseOrderWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.DeleteAsync(no, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { no };
            }));
    }
}

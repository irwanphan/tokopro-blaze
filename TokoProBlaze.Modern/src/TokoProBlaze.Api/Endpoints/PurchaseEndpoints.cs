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
        NoFakturPajak = draft.NoFakturPajak?.Trim() ?? "",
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
        input.MapGet("/orders", async (string supplier, LegacyMySqlPurchaseLookup lookup, CancellationToken cancellationToken) =>
            Results.Ok(await lookup.OpenOrdersAsync(supplier, cancellationToken)));
        input.MapGet("/receipts", async (string supplier, string? no, LegacyMySqlPurchaseLookup lookup, CancellationToken cancellationToken) =>
            Results.Ok(await lookup.OpenReceiptsAsync(supplier, no ?? "", cancellationToken)));
        input.MapGet("/consignments", async (string supplier, string? no, LegacyMySqlPurchaseLookup lookup, LegacyMySqlConsignmentReturnWriter consignments, CancellationToken cancellationToken) =>
        {
            var lines = await consignments.OutstandingAsync(true, supplier, no ?? "", cancellationToken);
            var items = lines.Count == 0 ? [] : await lookup.ItemsByCodeAsync(lines.Select(l => l.KodeBarang).Distinct(), cancellationToken);
            return Results.Ok(new { Lines = lines, Items = items });
        });
        input.MapGet("/invoice", (string no, LegacyMySqlPurchaseWriter writer, LegacyMySqlPurchaseLookup lookup, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                var stored = await writer.LoadAsync(no, cancellationToken);
                var items = await lookup.ItemsByCodeAsync(stored.Draft.Items.Select(i => i.KodeBarang), cancellationToken);
                return new { stored.Draft, stored.Versi, Items = items };
            }));
        input.MapPost("/preview", (PurchaseDraft draft, int? versi, LegacyMySqlPurchaseWriter writer, CancellationToken cancellationToken) =>
            Guarded(() => writer.PreviewAsync(Clean(draft), versi, cancellationToken)));
        input.MapPost("/update", (PurchaseDraft draft, int versi, HttpContext http, LegacyMySqlPurchaseWriter writer, CancellationToken cancellationToken) =>
            Guarded(() => writer.UpdateAsync(Clean(draft), versi, http.UserId(), "BLAZE-WEB", cancellationToken)));
        input.MapPost("/delete", (string no, int versi, HttpContext http, LegacyMySqlPurchaseWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.DeleteAsync(no, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { no };
            }));
        input.MapPost("/save", (PurchaseDraft draft, HttpContext http, LegacyMySqlPurchaseWriter writer, CancellationToken cancellationToken) =>
            Guarded(() => writer.SaveAsync(Clean(draft), http.UserId(), "BLAZE-WEB", cancellationToken)));
    }
}

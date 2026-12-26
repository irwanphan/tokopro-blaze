using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class SalesOrderEndpoints
{
    private static SalesDraft Clean(SalesDraft draft) => draft with
    {
        NoForm = draft.NoForm?.Trim() ?? "",
        NoPO = draft.NoPO?.Trim() ?? "",
        Catatan = draft.Catatan?.Trim() ?? "",
        Items = (draft.Items ?? []).Select(i => i with { Diskon = i.Diskon?.Trim() ?? "" }).ToList(),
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

    public static void MapSalesOrders(this RouteGroupBuilder api)
    {
        var orders = api.MapGroup("/sales-orders");
        orders.MapGet("", async (DateTime from, DateTime to, LegacyMySqlSalesOrderWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.ListAsync(from, to, cancellationToken)));
        orders.MapGet("/next-number", async (DateTime date, LegacyMySqlSalesOrderWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(new { number = await writer.NextNumberAsync(date, cancellationToken) }));
        orders.MapGet("/item", (string no, LegacyMySqlSalesOrderWriter writer, LegacyMySqlSalesLookup lookup, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                var stored = await writer.LoadAsync(no, cancellationToken);
                var options = await lookup.OptionsAsync(cancellationToken);
                var price = options.Customers.FirstOrDefault(c => c.Kode == stored.Draft.KodePelanggan)?.KodeHarga ?? "";
                var items = await lookup.ItemsByCodeAsync(stored.Draft.Items.Select(i => i.KodeBarang).Distinct().ToList(), price, cancellationToken);
                return new { stored.Draft, stored.Versi, Items = items };
            }));
        orders.MapPost("/preview", (SalesDraft draft, string? versi, LegacyMySqlSalesOrderWriter writer, CancellationToken cancellationToken) =>
            Guarded(() => writer.PreviewAsync(Clean(draft), versi, cancellationToken)));
        orders.MapPost("/save", (SalesDraft draft, HttpContext http, LegacyMySqlSalesOrderWriter writer, CancellationToken cancellationToken) =>
            Guarded(() => writer.SaveAsync(Clean(draft), http.UserId(), "BLAZE-WEB", cancellationToken)));
        orders.MapPost("/update", (SalesDraft draft, string versi, HttpContext http, LegacyMySqlSalesOrderWriter writer, CancellationToken cancellationToken) =>
            Guarded(() => writer.UpdateAsync(Clean(draft), versi, http.UserId(), "BLAZE-WEB", cancellationToken)));
        orders.MapPost("/delete", (string no, string versi, HttpContext http, LegacyMySqlSalesOrderWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.DeleteAsync(no, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { no };
            }));
    }
}

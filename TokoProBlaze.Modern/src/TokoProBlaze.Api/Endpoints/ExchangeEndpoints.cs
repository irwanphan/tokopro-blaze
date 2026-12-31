using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class ExchangeEndpoints
{
    private static ExchangeDraft Clean(ExchangeDraft draft) => draft with
    {
        NoForm = draft.NoForm?.Trim() ?? "",
        KodePihak = draft.KodePihak ?? "",
        GudangMasuk = draft.GudangMasuk ?? "",
        GudangKeluar = draft.GudangKeluar ?? "",
        KodeAkun = draft.KodeAkun?.Trim() ?? "",
        Catatan = draft.Catatan?.Trim() ?? "",
        Items = (draft.Items ?? []).Select(i => i with { KodeBarang = i.KodeBarang ?? "", Satuan = i.Satuan ?? "", Catatan = i.Catatan?.Trim() ?? "" }).ToList(),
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

    public static void MapExchanges(this RouteGroupBuilder api)
    {
        var exchanges = api.MapGroup("/exchanges");
        exchanges.MapGet("", async (DateTime from, DateTime to, LegacyMySqlExchangeWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.ListAsync(from, to, cancellationToken)));
        exchanges.MapGet("/options", async (LegacyMySqlSalesLookup sales, LegacyMySqlPurchaseLookup purchases, LegacyMySqlExchangeWriter writer,
            LegacyMySqlItemWarehouse warehouses, LegacyMySqlExpiry expiry, CancellationToken cancellationToken) =>
        {
            var options = await sales.OptionsAsync(cancellationToken);
            var suppliers = (await purchases.OptionsAsync(cancellationToken)).Suppliers;
            return Results.Ok(new
            {
                Customers = options.Customers.Select(c => new { c.Kode, c.Nama }),
                Suppliers = suppliers.Select(s => new { s.Kode, s.Nama }),
                options.Warehouses,
                options.Warehouse,
                Accounts = await writer.AccountsAsync(cancellationToken),
                PerItem = await warehouses.EnabledAsync(cancellationToken),
                Expiry = await expiry.EnabledAsync(cancellationToken),
            });
        });
        exchanges.MapGet("/items", async (string? q, LegacyMySqlSalesLookup lookup, CancellationToken cancellationToken) =>
            Results.Ok((await lookup.ItemsAsync(q ?? "", "", cancellationToken))
                .Select(i => new { i.Kode, i.Nama, i.Satuan, Units = i.Units.Select(u => u.Satuan) })));
        exchanges.MapGet("/item-units", async (string codes, LegacyMySqlSalesLookup lookup, CancellationToken cancellationToken) =>
            Results.Ok((await lookup.ItemsByCodeAsync([.. codes.Split('|', StringSplitOptions.RemoveEmptyEntries)], "", cancellationToken))
                .Select(i => new { i.Kode, i.Nama, i.Satuan, Units = i.Units.Select(u => u.Satuan) })));
        exchanges.MapGet("/next-number", async (DateTime date, LegacyMySqlExchangeWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(new { number = await writer.NextNumberAsync(date, cancellationToken) }));
        exchanges.MapGet("/item", (string no, LegacyMySqlExchangeWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.LoadAsync(no, cancellationToken)));
        exchanges.MapPost("/preview", (ExchangeDraft draft, int? versi, LegacyMySqlExchangeWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.PreviewAsync(Clean(draft), versi, cancellationToken)));
        exchanges.MapPost("/save", (ExchangeDraft draft, HttpContext http, LegacyMySqlExchangeWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.SaveAsync(Clean(draft), http.UserId(), "BLAZE-WEB", cancellationToken)));
        exchanges.MapPost("/update", (ExchangeDraft draft, int versi, HttpContext http, LegacyMySqlExchangeWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.UpdateAsync(Clean(draft), versi, http.UserId(), "BLAZE-WEB", cancellationToken)));
        exchanges.MapPost("/delete", (string no, int versi, HttpContext http, LegacyMySqlExchangeWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.DeleteAsync(no, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { NoForm = no };
            }));
    }
}

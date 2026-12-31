using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class ConsignmentEndpoints
{
    private static ConsignmentDraft Clean(ConsignmentDraft draft) => draft with
    {
        NoForm = draft.NoForm?.Trim() ?? "",
        KodeGudang = draft.KodeGudang ?? "",
        KodePihak = draft.KodePihak ?? "",
        KodePajak = string.IsNullOrEmpty(draft.KodePajak) ? null : draft.KodePajak,
        Catatan = draft.Catatan?.Trim() ?? "",
        Items = (draft.Items ?? []).Select(i => i with { KodeBarang = i.KodeBarang ?? "", Satuan = i.Satuan ?? "", Diskon = i.Diskon ?? "", Catatan = i.Catatan?.Trim() ?? "" }).ToList(),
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

    private static object Option(SalesItemOption item) => new
    {
        item.Kode, item.Nama, item.Satuan, item.Pajak,
        Units = item.Units.Select(u => new { u.Satuan, u.Harga, u.Diskon, u.DiskonRp }),
    };

    private static object Option(PurchaseItemOption item) => new
    {
        item.Kode, item.Nama, item.Satuan, item.Pajak,
        Units = item.Units.Select(u => new { u.Satuan, u.Harga, Diskon = "", DiskonRp = 0m }),
    };

    public static void MapConsignments(this RouteGroupBuilder api)
    {
        var consignments = api.MapGroup("/consignments");
        consignments.MapGet("", async (DateTime from, DateTime to, LegacyMySqlConsignmentWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.ListAsync(from, to, cancellationToken)));
        consignments.MapGet("/options", async (LegacyMySqlSalesLookup sales, LegacyMySqlPurchaseLookup purchases,
            LegacyMySqlItemWarehouse warehouses, LegacyMySqlExpiry expiry, CancellationToken cancellationToken) =>
        {
            var options = await sales.OptionsAsync(cancellationToken);
            var suppliers = (await purchases.OptionsAsync(cancellationToken)).Suppliers;
            return Results.Ok(new
            {
                Customers = options.Customers.Select(c => new { c.Kode, c.Nama, c.KodePajak, c.KodeHarga }),
                Suppliers = suppliers.Select(s => new { s.Kode, s.Nama, s.KodePajak, KodeHarga = "" }),
                options.Warehouses,
                options.Warehouse,
                options.Taxes,
                PerItem = await warehouses.EnabledAsync(cancellationToken),
                Expiry = await expiry.EnabledAsync(cancellationToken),
            });
        });
        // Harga bawaan: harga jual pelanggan, atau harga beli terakhir untuk pemasok.
        consignments.MapGet("/items", async (string? q, bool pemasok, string? harga, LegacyMySqlSalesLookup sales, LegacyMySqlPurchaseLookup purchases,
            CancellationToken cancellationToken) => pemasok
                ? Results.Ok((await purchases.ItemsAsync(q ?? "", cancellationToken)).Select(Option))
                : Results.Ok((await sales.ItemsAsync(q ?? "", harga ?? "", cancellationToken)).Select(Option)));
        consignments.MapGet("/item-units", async (string codes, bool pemasok, string? harga, LegacyMySqlSalesLookup sales, LegacyMySqlPurchaseLookup purchases,
            CancellationToken cancellationToken) =>
        {
            string[] list = [.. codes.Split('|', StringSplitOptions.RemoveEmptyEntries)];
            return pemasok
                ? Results.Ok((await purchases.ItemsByCodeAsync(list, cancellationToken)).Select(Option))
                : Results.Ok((await sales.ItemsByCodeAsync([.. list], harga ?? "", cancellationToken)).Select(Option));
        });
        consignments.MapGet("/next-number", async (DateTime date, LegacyMySqlConsignmentWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(new { number = await writer.NextNumberAsync(date, cancellationToken) }));
        consignments.MapGet("/item", (string no, LegacyMySqlConsignmentWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.LoadAsync(no, cancellationToken)));
        consignments.MapPost("/preview", (ConsignmentDraft draft, int? versi, LegacyMySqlConsignmentWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.PreviewAsync(Clean(draft), versi, cancellationToken)));
        consignments.MapPost("/save", (ConsignmentDraft draft, HttpContext http, LegacyMySqlConsignmentWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.SaveAsync(Clean(draft), http.UserId(), "BLAZE-WEB", cancellationToken)));
        consignments.MapPost("/update", (ConsignmentDraft draft, int versi, HttpContext http, LegacyMySqlConsignmentWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.UpdateAsync(Clean(draft), versi, http.UserId(), "BLAZE-WEB", cancellationToken)));
        consignments.MapPost("/delete", (string no, int versi, HttpContext http, LegacyMySqlConsignmentWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.DeleteAsync(no, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { NoForm = no };
            }));
    }
}

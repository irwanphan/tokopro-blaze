using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class GoodsReceiptEndpoints
{
    private static GoodsReceiptDraft Clean(GoodsReceiptDraft draft) => draft with
    {
        NoForm = draft.NoForm?.Trim() ?? "",
        NotaPemasok = draft.NotaPemasok?.Trim() ?? "",
        Catatan = draft.Catatan?.Trim() ?? "",
        Items = draft.Items ?? [],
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

    public static void MapGoodsReceipts(this RouteGroupBuilder api)
    {
        // Layar penerimaan tidak menampilkan harga, jadi tidak butuh hak melihat harga beli.
        var receipts = api.MapGroup("/goods-receipts");
        receipts.MapGet("", async (DateTime from, DateTime to, LegacyMySqlGoodsReceiptWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.ListAsync(from, to, cancellationToken)));
        receipts.MapGet("/options", async (LegacyMySqlPurchaseLookup lookup, CancellationToken cancellationToken) =>
        {
            var options = await lookup.OptionsAsync(cancellationToken);
            return Results.Ok(new
            {
                Suppliers = options.Suppliers.Select(s => new { s.Kode, s.Nama, s.KodePajak, s.KodeJasaKirim }),
                options.Warehouses, options.Warehouse, options.Taxes,
                Couriers = await lookup.CouriersAsync(cancellationToken),
            });
        });
        // Untuk penerimaan tanpa pesanan: barang dan satuannya saja, tanpa harga.
        receipts.MapGet("/items", async (string? q, LegacyMySqlPurchaseLookup lookup, CancellationToken cancellationToken) =>
            Results.Ok((await lookup.ItemsAsync(q ?? "", cancellationToken))
                .Select(i => new { i.Kode, i.Nama, i.Satuan, Units = i.Units.Select(u => u.Satuan) })));
        receipts.MapGet("/item-units", async (string codes, LegacyMySqlPurchaseLookup lookup, CancellationToken cancellationToken) =>
            Results.Ok((await lookup.ItemsByCodeAsync(codes.Split('|', StringSplitOptions.RemoveEmptyEntries), cancellationToken))
                .Select(i => new { i.Kode, i.Nama, i.Satuan, Units = i.Units.Select(u => u.Satuan) })));
        receipts.MapGet("/next-number", async (DateTime date, LegacyMySqlGoodsReceiptWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(new { number = await writer.NextNumberAsync(date, cancellationToken) }));
        receipts.MapGet("/open-lines", async (string supplier, string? no, LegacyMySqlGoodsReceiptWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.OpenLinesAsync(supplier, no ?? "", cancellationToken)));
        receipts.MapGet("/invoice-lines", async (string supplier, string? no, LegacyMySqlGoodsReceiptWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.OpenInvoiceLinesAsync(supplier, no ?? "", cancellationToken)));
        receipts.MapGet("/item", (string no, LegacyMySqlGoodsReceiptWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.LoadAsync(no, cancellationToken)));
        receipts.MapPost("/save", (GoodsReceiptDraft draft, HttpContext http, LegacyMySqlGoodsReceiptWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.SaveAsync(Clean(draft), http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { draft.NoForm };
            }));
        receipts.MapPost("/update", (GoodsReceiptDraft draft, int versi, HttpContext http, LegacyMySqlGoodsReceiptWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.UpdateAsync(Clean(draft), versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { draft.NoForm };
            }));
        receipts.MapPost("/delete", (string no, int versi, HttpContext http, LegacyMySqlGoodsReceiptWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.DeleteAsync(no, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { NoForm = no };
            }));
    }
}

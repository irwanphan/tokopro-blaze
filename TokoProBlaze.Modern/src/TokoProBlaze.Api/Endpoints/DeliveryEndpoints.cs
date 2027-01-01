using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public sealed record DeliverySaveRequest(DeliveryDraft Draft, string? Password);

public static class DeliveryEndpoints
{
    private static DeliveryDraft Clean(DeliveryDraft draft) => draft with
    {
        NoForm = draft.NoForm?.Trim() ?? "",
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

    private static async Task<string?> ApproverAsync(string? password, LegacyMySqlUserRepository users, CancellationToken cancellationToken) =>
        string.IsNullOrEmpty(password)
            ? null
            : await users.FindApproverAsync(password, "LL_OVERPAYPIUTANG", cancellationToken)
                ?? throw new PurchaseRejectedException("Password salah atau usernya tidak berhak.");

    public static void MapDeliveries(this RouteGroupBuilder api)
    {
        // Layar pengiriman tidak menampilkan harga satuan, seperti penerimaan barang.
        var deliveries = api.MapGroup("/deliveries");
        deliveries.MapGet("", async (DateTime from, DateTime to, LegacyMySqlDeliveryWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.ListAsync(from, to, cancellationToken)));
        deliveries.MapGet("/options", async (LegacyMySqlSalesLookup lookup, CancellationToken cancellationToken) =>
        {
            var options = await lookup.OptionsAsync(cancellationToken);
            return Results.Ok(new
            {
                Customers = options.Customers.Select(c => new { c.Kode, c.Nama, c.Salesman, c.KodeJasaKirim, c.KodePajak }),
                options.Warehouses, options.Warehouse, options.Salesmen, options.Couriers, options.Taxes, options.Fitur,
            });
        });
        // Untuk pengiriman tanpa pesanan: barang dan satuannya saja, tanpa harga.
        deliveries.MapGet("/items", async (string? q, LegacyMySqlSalesLookup lookup, CancellationToken cancellationToken) =>
            Results.Ok((await lookup.ItemsAsync(q ?? "", "", cancellationToken))
                .Select(i => new { i.Kode, i.Nama, i.Satuan, Units = i.Units.Select(u => u.Satuan) })));
        deliveries.MapGet("/item-units", async (string codes, LegacyMySqlSalesLookup lookup, CancellationToken cancellationToken) =>
            Results.Ok((await lookup.ItemsByCodeAsync([.. codes.Split('|', StringSplitOptions.RemoveEmptyEntries)], "", cancellationToken))
                .Select(i => new { i.Kode, i.Nama, i.Satuan, Units = i.Units.Select(u => u.Satuan) })));
        deliveries.MapGet("/next-number", async (DateTime date, LegacyMySqlDeliveryWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(new { number = await writer.NextNumberAsync(date, cancellationToken) }));
        deliveries.MapGet("/open-lines", async (string customer, string? no, LegacyMySqlDeliveryWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.OpenLinesAsync(customer, no ?? "", cancellationToken)));
        deliveries.MapGet("/invoice-lines", async (string customer, string? no, LegacyMySqlDeliveryWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.OpenInvoiceLinesAsync(customer, no ?? "", cancellationToken)));
        deliveries.MapGet("/item", (string no, LegacyMySqlDeliveryWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.LoadAsync(no, cancellationToken)));
        deliveries.MapPost("/save", (DeliverySaveRequest request, HttpContext http, LegacyMySqlDeliveryWriter writer, LegacyMySqlUserRepository users, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.SaveAsync(Clean(request.Draft), http.UserId(), "BLAZE-WEB",
                    await ApproverAsync(request.Password, users, cancellationToken), cancellationToken);
                return new { request.Draft.NoForm };
            }));
        deliveries.MapPost("/update", (DeliverySaveRequest request, int versi, HttpContext http, LegacyMySqlDeliveryWriter writer, LegacyMySqlUserRepository users, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.UpdateAsync(Clean(request.Draft), versi, http.UserId(), "BLAZE-WEB",
                    await ApproverAsync(request.Password, users, cancellationToken), cancellationToken);
                return new { request.Draft.NoForm };
            }));
        deliveries.MapPost("/delete", (string no, int versi, HttpContext http, LegacyMySqlDeliveryWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.DeleteAsync(no, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { NoForm = no };
            }));
    }
}

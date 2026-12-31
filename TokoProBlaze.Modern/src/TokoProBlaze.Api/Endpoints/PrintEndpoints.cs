using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class PrintEndpoints
{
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

    public static void MapPrint(this RouteGroupBuilder api)
    {
        var print = api.MapGroup("/print");
        print.MapGet("/layout", (string name, LegacyMySqlPrinting printing, CancellationToken cancellationToken) =>
            Guarded(async () => await printing.LayoutAsync(name, cancellationToken)));
        print.MapGet("/settings", async (LegacyMySqlPrinting printing, CancellationToken cancellationToken) =>
            Results.Ok(await printing.SettingsAsync(cancellationToken)));
        print.MapPost("/settings", async (string harga, string? tipe, LegacyMySqlPrinting printing, CancellationToken cancellationToken) =>
        {
            await printing.SaveSettingsAsync(tipe, harga, cancellationToken);
            return Results.Ok();
        });
        print.MapGet("/products", async (string? q, LegacyMySqlPrinting printing, CancellationToken cancellationToken) =>
            Results.Ok(await printing.ProductsAsync(q?.Trim() ?? "", cancellationToken)));
        print.MapGet("/product", (string kode, string? harga, LegacyMySqlPrinting printing, CancellationToken cancellationToken) =>
            Guarded(async () => await printing.ProductAsync(kode, harga ?? "", cancellationToken)));
        print.MapGet("/partners", async (bool supplier, string? q, LegacyMySqlPrinting printing, CancellationToken cancellationToken) =>
            Results.Ok(await printing.PartnersAsync(supplier, q?.Trim() ?? "", cancellationToken)));
        print.MapGet("/addresses", async (string kode, LegacyMySqlPrinting printing, CancellationToken cancellationToken) =>
            Results.Ok(await printing.AddressesAsync(kode, cancellationToken)));
        print.MapGet("/receipt", (string no, LegacyMySqlPrinting printing, CancellationToken cancellationToken) =>
            Guarded(async () => await printing.ReceiptAsync(no.Trim(), cancellationToken)));
    }
}

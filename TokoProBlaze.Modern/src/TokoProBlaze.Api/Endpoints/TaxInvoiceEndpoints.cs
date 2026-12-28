using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class TaxInvoiceEndpoints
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

    public static void MapTaxInvoices(this RouteGroupBuilder api)
    {
        var tax = api.MapGroup("/tax-invoices");
        tax.MapGet("", (int year, int month, bool? input, LegacyMySqlTaxInvoiceWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.ListAsync(year, month, input ?? false, cancellationToken)));
        tax.MapPost("/save", (TaxInvoiceSave save, HttpContext http, LegacyMySqlTaxInvoiceWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => new { Count = await writer.SaveAsync(save with { Items = save.Items ?? [] }, http.UserId(), "BLAZE-WEB", cancellationToken) }));
        tax.MapPost("/export", (TaxExportRequest request, HttpContext http, LegacyMySqlTaxInvoiceWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.ExportAsync(request, http.UserId(), "BLAZE-WEB", cancellationToken)));
    }
}

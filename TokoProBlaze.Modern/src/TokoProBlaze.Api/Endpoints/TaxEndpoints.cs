using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class TaxEndpoints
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

    public static void MapTax(this RouteGroupBuilder api)
    {
        var tax = api.MapGroup("/tax");
        tax.MapGet("/periods", async (LegacyMySqlTaxWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.PeriodsAsync(cancellationToken)));
        tax.MapGet("/rates", async (DateTime from, LegacyMySqlTaxWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.RatesAsync(from, cancellationToken)));
        tax.MapPost("/rates", (DateTime from, List<TaxRate> rates, HttpContext http, LegacyMySqlTaxWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.SaveRatesAsync(from, rates, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { from };
            }));
        tax.MapGet("/payment", (int year, int month, LegacyMySqlTaxWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.PaymentAsync(year, month, cancellationToken)));
    }
}

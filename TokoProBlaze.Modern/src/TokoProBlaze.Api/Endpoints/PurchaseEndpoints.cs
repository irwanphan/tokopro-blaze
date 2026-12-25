using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class PurchaseEndpoints
{
    public static void MapPurchase(this RouteGroupBuilder api)
    {
        api.MapGet("/purchase-invoices", async (DateTime from, DateTime to, HttpContext http, LegacyMySqlPurchaseRepository repository, CancellationToken cancellationToken) =>
            Results.Ok(await repository.ListAsync(from, to, http.CanSeePrices(), cancellationToken))).WithName("ListPurchaseInvoices");
    }
}

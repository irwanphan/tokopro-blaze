using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class SalesEndpoints
{
    public static void MapSales(this RouteGroupBuilder api)
    {
        api.MapGet("/sales-invoices", async (DateTime from, DateTime to, LegacyMySqlSalesRepository repository, CancellationToken cancellationToken) =>
            Results.Ok(await repository.ListAsync(from, to, cancellationToken))).WithName("ListSalesInvoices");
    }
}

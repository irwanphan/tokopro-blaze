using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class CashBalanceEndpoints
{
    public static void MapCashBalance(this RouteGroupBuilder api) =>
        api.MapGet("/cash-balance", async (DateTime date, LegacyMySqlCashBalance report, CancellationToken cancellationToken) =>
            Results.Ok(await report.ListAsync(date, cancellationToken)));
}

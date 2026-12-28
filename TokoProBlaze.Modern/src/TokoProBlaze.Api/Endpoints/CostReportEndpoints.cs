using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class CostReportEndpoints
{
    public static void MapCostReports(this RouteGroupBuilder api)
    {
        api.MapGet("/cost-reports/cost", async (DateTime date, LegacyMySqlCostReports reports, CancellationToken cancellationToken) =>
            Results.Ok(await reports.CostAsync(date, cancellationToken)));
        api.MapGet("/cost-reports/cost-table", (string item, DateTime from, DateTime to, LegacyMySqlCostReports reports, CancellationToken cancellationToken) =>
            Guard(() => reports.CostTableAsync(item, from, to, cancellationToken)));
        api.MapGet("/cost-reports/stock-value", (DateTime date, string? warehouse, bool? matchAccount, LegacyMySqlCostReports reports, CancellationToken cancellationToken) =>
            Guard(() => reports.StockValueAsync(date, warehouse ?? "", matchAccount ?? false, cancellationToken)));
        api.MapGet("/cost-reports/stock-value-2", async (DateTime date, string? warehouse, LegacyMySqlCostReports reports, CancellationToken cancellationToken) =>
            Results.Ok(await reports.StockValue2Async(date, warehouse ?? "", cancellationToken)));
    }

    private static async Task<IResult> Guard<T>(Func<Task<T>> action)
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
}

using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class PostingCheckEndpoints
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

    public static void MapPostingChecks(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/posting-check");
        group.MapGet("/{check}", (string check, DateTime from, DateTime to, LegacyMySqlPostingCheck checks, CancellationToken cancellationToken) =>
            Guarded(async () => await checks.RunAsync(check, from, to, cancellationToken)));
        group.MapPost("/repair-stock", (LegacyMySqlPostingCheck checks, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await checks.RepairStockAsync(cancellationToken);
                return new { Done = true };
            }));
        group.MapGet("/recalculate-cost", (CostRecalculationJob job) => job.Status);
        group.MapPost("/recalculate-cost", (CostRecalculationJob job) => job.Start());
        group.MapPost("/recalculate-cost/pause", (CostRecalculationJob job) => job.Pause());
        group.MapPost("/recalculate-cost/resume", (CostRecalculationJob job) => job.Resume());
        group.MapPost("/recalculate-cost/stop", (CostRecalculationJob job) => job.Stop());
    }
}

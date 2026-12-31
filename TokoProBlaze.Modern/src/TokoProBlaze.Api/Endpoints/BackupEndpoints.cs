using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class BackupEndpoints
{
    public static void MapBackup(this RouteGroupBuilder api)
    {
        var backup = api.MapGroup("/backup");
        backup.MapGet("", async (BackupJob job, CancellationToken cancellationToken) =>
            Results.Ok(await job.StatusAsync(cancellationToken)));
        backup.MapPost("", async (HttpContext http, BackupJob job, CancellationToken cancellationToken) =>
        {
            try
            {
                await job.StartAsync(http.UserId(), "BLAZE-WEB", cancellationToken);
                return Results.Ok();
            }
            catch (PurchaseRejectedException ex)
            {
                return Results.BadRequest(new { message = ex.Message });
            }
        });
        backup.MapGet("/file", (string name, BackupJob job) =>
            job.PathOf(name) is { } path ? Results.File(path, "application/octet-stream", name) : Results.NotFound());
    }
}

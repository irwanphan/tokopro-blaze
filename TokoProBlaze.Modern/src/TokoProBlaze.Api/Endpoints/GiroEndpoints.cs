using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class GiroEndpoints
{
    public static void MapGiro(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/giro");
        group.MapGet("", async (bool byIssueDate, DateTime from, DateTime to, LegacyMySqlGiroWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.ListAsync(byIssueDate, from, to, cancellationToken)));
        group.MapGet("/accounts", async (LegacyMySqlGiroWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.AccountsAsync(cancellationToken)));
        group.MapGet("/item", (string no, LegacyMySqlGiroWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.LoadAsync(no, cancellationToken)));
        group.MapPost("/save", (GiroDraft draft, int? versi, HttpContext http, LegacyMySqlGiroWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => new { NoForm = await writer.SaveAsync(Clean(draft), versi, http.UserId(), "BLAZE-WEB", cancellationToken) }));
        group.MapPost("/delete", (string no, int versi, HttpContext http, LegacyMySqlGiroWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.DeleteAsync(no, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { NoForm = no };
            }));
    }

    private static GiroDraft Clean(GiroDraft draft) => draft with
    {
        NoForm = draft.NoForm?.Trim() ?? "",
        NamaBank = draft.NamaBank?.Trim() ?? "",
        NoBG = draft.NoBG?.Trim() ?? "",
        Catatan = draft.Catatan?.Trim() ?? "",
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
}

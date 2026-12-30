using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class PreferenceEndpoints
{
    public static void MapPreferences(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/preferences");
        group.MapGet("/posting", (HttpContext http, LegacyMySqlPreferences preferences, CancellationToken cancellationToken) =>
            Guarded(async () => await preferences.LoadPostingAsync(http.UserId(), cancellationToken)));
        group.MapPost("/posting", (PostingDraft draft, HttpContext http, LegacyMySqlPreferences preferences, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await preferences.SavePostingAsync(draft with { Values = draft.Values ?? [] }, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { Saved = true };
            }));
        group.MapGet("/defaults", (HttpContext http, LegacyMySqlPreferences preferences, CancellationToken cancellationToken) =>
            Guarded(async () => await preferences.LoadDefaultsAsync(http.UserId(), cancellationToken)));
        group.MapPost("/defaults", (PostingDraft draft, HttpContext http, LegacyMySqlPreferences preferences, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await preferences.SaveDefaultsAsync(draft with { Values = draft.Values ?? [] }, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { Saved = true };
            }));
    }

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

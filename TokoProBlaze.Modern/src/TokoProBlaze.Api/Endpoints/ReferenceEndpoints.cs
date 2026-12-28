using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class ReferenceEndpoints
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

    public static void MapReferenceData(this RouteGroupBuilder api)
    {
        var reference = api.MapGroup("/reference/{slug}");
        reference.MapGet("", (string slug, LegacyMySqlReferenceData data, CancellationToken cancellationToken) =>
            Guarded(async () => await data.ListAsync(slug, cancellationToken)));
        reference.MapPost("/save", (string slug, ReferenceSave request, HttpContext http, LegacyMySqlReferenceData data, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await data.SaveAsync(slug, request with { Values = request.Values ?? [] }, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { slug };
            }));
        reference.MapPost("/delete", (string slug, string code, HttpContext http, LegacyMySqlReferenceData data, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await data.DeleteAsync(slug, code, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { code };
            }));
    }
}

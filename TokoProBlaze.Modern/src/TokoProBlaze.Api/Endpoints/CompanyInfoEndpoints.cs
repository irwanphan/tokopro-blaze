using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class CompanyInfoEndpoints
{
    public static void MapCompanyInfo(this RouteGroupBuilder api)
    {
        api.MapGet("/company", (HttpContext http, LegacyMySqlCompanyInfo company, CancellationToken cancellationToken) =>
            Guarded(async () => await company.LoadAsync(http.UserId(), cancellationToken)));
        api.MapPost("/company", (PostingDraft draft, HttpContext http, LegacyMySqlCompanyInfo company, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await company.SaveAsync(draft with { Values = draft.Values ?? [] }, http.UserId(), "BLAZE-WEB", cancellationToken);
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

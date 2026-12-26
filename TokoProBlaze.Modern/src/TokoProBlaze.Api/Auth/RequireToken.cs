using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Auth;

public static class RequireTokenExtensions
{
    /// <summary>Semua endpoint di grup ini wajib membawa token dari login.</summary>
    public static RouteGroupBuilder RequireToken(this RouteGroupBuilder group) =>
        group.AddEndpointFilter(async (context, next) =>
        {
            var http = context.HttpContext;
            if (http.RequestServices.GetRequiredService<ApiToken>().Read(http.Request) is not { } user)
            {
                return Results.Unauthorized();
            }

            http.Items["user"] = user;
            return await next(context);
        });

    public static string UserId(this HttpContext http) => ((LegacyUser)http.Items["user"]!).UserId;

    public static bool CanSeePrices(this HttpContext http) =>
        ((LegacyUser)http.Items["user"]!).CanSeePurchasePrice;
}

using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuth(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/login", async (LoginRequest body, LegacyMySqlUserRepository users, ApiToken tokens, CancellationToken cancellationToken) =>
            await users.AuthenticateAsync(body.UserId, body.Password, cancellationToken) is { } user
                ? Results.Ok(new { user.UserId, user.Name, user.Level, user.CanSeePurchasePrice, token = tokens.Issue(user) })
                : Results.Unauthorized()).WithName("Login");
    }
}

public sealed record LoginRequest(string UserId, string Password);

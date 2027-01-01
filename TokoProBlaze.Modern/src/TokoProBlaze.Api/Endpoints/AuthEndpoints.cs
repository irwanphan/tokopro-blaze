using MySqlConnector;
using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuth(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/login", async (LoginRequest body, HttpContext http, ApiToken tokens, CancellationToken cancellationToken) =>
        {
            // Database dari header X-Database; repository di bawah mengikutinya.
            if (http.RequestServices.CurrentDatabase() is not { } database) return Results.NotFound();
            var users = http.RequestServices.GetRequiredService<LegacyMySqlUserRepository>();
            if (await users.AuthenticateAsync(body.UserId, body.Password, cancellationToken) is not { } user) return Results.Unauthorized();
            return Results.Ok(new
            {
                user.UserId, user.Name, user.Level, user.CanSeePurchasePrice,
                token = tokens.Issue(user with { DatabaseId = database.Id }),
                databaseId = database.Id, databaseName = database.Name,
                movedTo = await MovedToAsync(database.ConnectionString, cancellationToken),
            });
        }).WithName("Login");
    }

    // Desktop memperingatkan kalau database sudah ditandai pindah (tbumum.PindahDB_Tuju).
    private static async Task<string> MovedToAsync(string connectionString, CancellationToken cancellationToken)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new MySqlCommand("SELECT IFNULL(PindahDB_Tuju,'') FROM tbumum LIMIT 1", connection);
        return Convert.ToString(await command.ExecuteScalarAsync(cancellationToken)) ?? "";
    }
}

public sealed record LoginRequest(string UserId, string Password);

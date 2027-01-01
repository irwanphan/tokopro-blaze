using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace TokoProBlaze.Blazor.Features.Akun.Services;

/// <summary>Login dan keluar lewat form biasa, karena cookie hanya bisa dipasang lewat respons HTTP.</summary>
public static class AuthEndpoints
{
    private sealed record LoginResult(string UserId, string Name, string Level, string Token,
        string DatabaseId, string DatabaseName, string MovedTo);

    public static void MapAuthEndpoints(this WebApplication app)
    {
        app.MapPost("/auth/login", async (HttpContext http, IHttpClientFactory clients,
            [FromForm] string? userId, [FromForm] string? password, [FromForm] string? database, [FromForm] string? returnUrl) =>
        {
            var back = IsLocal(returnUrl) ? returnUrl! : "/";
            string Failed(string reason) => $"/login?gagal={reason}&returnUrl={Uri.EscapeDataString(back)}";

            LoginResult? user;
            try
            {
                var api = clients.CreateClient("api");
                if (!string.IsNullOrEmpty(database)) api.DefaultRequestHeaders.TryAddWithoutValidation("X-Database", database);
                var response = await api.PostAsJsonAsync("/api/auth/login", new { userId = userId ?? "", password = password ?? "" });
                if (response.StatusCode == HttpStatusCode.NotFound) return Results.LocalRedirect(Failed("database"));
                if (response.StatusCode == HttpStatusCode.Unauthorized) return Results.LocalRedirect(Failed("salah"));
                response.EnsureSuccessStatusCode();
                user = await response.Content.ReadFromJsonAsync<LoginResult>();
            }
            catch (HttpRequestException)
            {
                return Results.LocalRedirect(Failed("server"));
            }
            if (user is null) return Results.LocalRedirect(Failed("server"));

            var identity = new ClaimsIdentity(
            [
                new(ClaimTypes.Name, user.UserId),
                new(ClaimTypes.GivenName, user.Name),
                new(ClaimTypes.Role, user.Level),
                new(UserClaims.ApiToken, user.Token),
                new(UserClaims.DatabaseIdClaim, user.DatabaseId),
                new(UserClaims.DatabaseName, user.DatabaseName),
                new(UserClaims.MovedTo, user.MovedTo),
            ], CookieAuthenticationDefaults.AuthenticationScheme);
            await http.SignInAsync(new ClaimsPrincipal(identity));
            http.Response.Cookies.Append(DatabaseList.Cookie, user.DatabaseId,
                new CookieOptions { HttpOnly = true, SameSite = SameSiteMode.Lax, Expires = DateTimeOffset.UtcNow.AddYears(1), IsEssential = true });
            return Results.LocalRedirect(back);
        });

        // returnUrl tidak dipakai; parameter form membuat token antiforgery diperiksa.
        app.MapPost("/auth/logout", async (HttpContext http, [FromForm] string? returnUrl, [FromForm] string? database) =>
        {
            await http.SignOutAsync();
            return Results.LocalRedirect(string.IsNullOrEmpty(database) ? "/login" : $"/login?database={Uri.EscapeDataString(database)}");
        });
    }

    private static bool IsLocal(string? url) =>
        url is ['/', ..] && (url.Length == 1 || (url[1] != '/' && url[1] != '\\'));
}

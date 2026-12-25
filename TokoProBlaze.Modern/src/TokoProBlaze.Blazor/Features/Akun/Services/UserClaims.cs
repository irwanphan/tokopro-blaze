using System.Security.Claims;

namespace TokoProBlaze.Blazor.Features.Akun.Services;

public static class UserClaims
{
    public const string ApiToken = "api_token";

    /// <summary>Tingkat supervisor di tbuser; dipakai untuk hak mengubah layout bersama.</summary>
    public static bool IsSupervisor(this ClaimsPrincipal user) =>
        string.Equals(user.FindFirstValue(ClaimTypes.Role), "supervisor", StringComparison.OrdinalIgnoreCase);
}

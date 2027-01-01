using System.Security.Claims;

namespace TokoProBlaze.Blazor.Features.Akun.Services;

public static class UserClaims
{
    public const string ApiToken = "api_token";
    public const string DatabaseIdClaim = "db_id";
    public const string DatabaseName = "db_name";
    public const string MovedTo = "db_moved";

    /// <summary>Database tempat user ini login; "default" untuk sesi lama.</summary>
    public static string DatabaseId(this ClaimsPrincipal user) => user.FindFirstValue(DatabaseIdClaim) ?? "default";

    /// <summary>Tingkat supervisor di tbuser; dipakai untuk hak mengubah layout bersama.</summary>
    public static bool IsSupervisor(this ClaimsPrincipal user) =>
        string.Equals(user.FindFirstValue(ClaimTypes.Role), "supervisor", StringComparison.OrdinalIgnoreCase);
}

using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Auth;

/// <summary>Token bertanda tangan milik server, berlaku selama satu hari kerja.</summary>
public sealed class ApiToken(IDataProtectionProvider provider)
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(12);

    private readonly ITimeLimitedDataProtector protector =
        provider.CreateProtector("TokoProBlaze.ApiToken").ToTimeLimitedDataProtector();

    public string Issue(LegacyUser user) => protector.Protect(JsonSerializer.Serialize(user), Lifetime);

    public LegacyUser? Read(HttpRequest request)
    {
        var header = request.Headers.Authorization.ToString();
        if (!header.StartsWith("Bearer ", StringComparison.Ordinal)) return null;
        try
        {
            return JsonSerializer.Deserialize<LegacyUser>(protector.Unprotect(header["Bearer ".Length..]));
        }
        catch (CryptographicException)
        {
            return null;
        }
    }
}

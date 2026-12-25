namespace TokoProBlaze.Api;

public static class LegacyConnection
{
    public static string? Resolve(IConfiguration configuration)
    {
        var env = Environment.GetEnvironmentVariable("TOKOPRO_LEGACY_MYSQL");
        if (!string.IsNullOrWhiteSpace(env))
        {
            return env;
        }

        var config = configuration.GetConnectionString("LegacyMySql");
        if (string.IsNullOrWhiteSpace(config) || config.StartsWith("USE_ENV_", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return config;
    }
}

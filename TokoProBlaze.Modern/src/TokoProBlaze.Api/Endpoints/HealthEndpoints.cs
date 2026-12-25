using MySqlConnector;

namespace TokoProBlaze.Api.Endpoints;

public static class HealthEndpoints
{
    public static void MapHealth(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/health/legacy-db", (IConfiguration configuration) =>
        {
            var connectionString = LegacyConnection.Resolve(configuration);

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return Results.Ok(new
                {
                    isHealthy = false,
                    mode = "fallback",
                    message = "Connection string LegacyMySql belum diisi."
                });
            }

            try
            {
                using var connection = new MySqlConnection(connectionString);
                connection.Open();

                return Results.Ok(new
                {
                    isHealthy = true,
                    mode = "realtime",
                    message = "Koneksi ke legacy DB berhasil."
                });
            }
            catch (Exception ex)
            {
                return Results.Ok(new
                {
                    isHealthy = false,
                    mode = "fallback",
                    message = $"Koneksi legacy DB gagal: {ex.Message}"
                });
            }
        }).WithName("GetLegacyDbHealth");
    }
}

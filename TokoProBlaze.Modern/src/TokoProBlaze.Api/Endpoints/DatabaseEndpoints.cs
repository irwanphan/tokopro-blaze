using System.Security.Cryptography;
using System.Text;
using MySqlConnector;

namespace TokoProBlaze.Api.Endpoints;

public sealed record ServerRequest(string Server, uint Port, string User, string Password);
public sealed record RegisterRequest(ServerRequest Server, string Database, string Name);

public static class DatabaseEndpoints
{
    public static void MapDatabases(this IEndpointRouteBuilder app)
    {
        // Untuk halaman login: hanya id dan nama, tanpa alamat server.
        app.MapGet("/api/databases", (DatabaseRegistry registry) => registry.All().Select(d => new { d.Id, d.Name }));

        // Pendaftaran database dikunci dengan kunci tim pemasang, bukan login supervisor.
        var setup = app.MapGroup("/api/setup").AddEndpointFilter(async (context, next) =>
        {
            var http = context.HttpContext;
            var configuration = http.RequestServices.GetRequiredService<IConfiguration>();
            var key = configuration["TOKOPRO_SETUP_KEY"] ?? configuration["Setup:Key"];
            if (string.IsNullOrEmpty(key) || key.Length < 12) return Results.NotFound();
            var sent = Encoding.UTF8.GetBytes(http.Request.Headers["X-Setup-Key"].ToString());
            if (!CryptographicOperations.FixedTimeEquals(sent, Encoding.UTF8.GetBytes(key)))
            {
                await Task.Delay(TimeSpan.FromSeconds(1), http.RequestAborted);
                return Results.Unauthorized();
            }
            return await next(context);
        });

        setup.MapGet("/databases", (DatabaseRegistry registry) => registry.All().Select(d =>
        {
            var builder = new MySqlConnectionStringBuilder(d.ConnectionString);
            return new { d.Id, d.Name, builder.Server, builder.Database, Fixed = d.Id == DatabaseRegistry.DefaultId };
        }));

        setup.MapPost("/scan", async (ServerRequest request, CancellationToken cancellationToken) =>
        {
            try
            {
                await using var connection = new MySqlConnection(ConnectionString(request, "information_schema"));
                await connection.OpenAsync(cancellationToken);
                var names = new List<string>();
                // Sama dengan desktop: database TokoPro dikenali dari tabel penandanya.
                await using (var command = new MySqlCommand(
                    "SELECT DISTINCT TABLE_SCHEMA FROM TABLES WHERE TABLE_NAME='mkv696969ptu' ORDER BY TABLE_SCHEMA", connection))
                await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
                {
                    while (await reader.ReadAsync(cancellationToken)) names.Add(reader.GetString(0));
                }

                var found = new List<object>();
                foreach (var name in names)
                {
                    found.Add(new { Database = name, Company = await CompanyAsync(connection, name, cancellationToken) });
                }
                return Results.Ok(found);
            }
            catch (MySqlException ex)
            {
                return Results.BadRequest(new { message = ex.Message });
            }
        });

        setup.MapPost("/databases", async (RegisterRequest request, DatabaseRegistry registry, CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(request.Name)) return Results.BadRequest(new { message = "Nama wajib diisi." });
            var connectionString = ConnectionString(request.Server, request.Database);
            var builder = new MySqlConnectionStringBuilder(connectionString);
            if (registry.All().Select(d => new MySqlConnectionStringBuilder(d.ConnectionString))
                .Any(b => b.Server == builder.Server && b.Port == builder.Port && b.Database == builder.Database))
            {
                return Results.BadRequest(new { message = "Database ini sudah terdaftar." });
            }

            try
            {
                await using var connection = new MySqlConnection(connectionString);
                await connection.OpenAsync(cancellationToken);
                await using var command = new MySqlCommand(
                    "SELECT COUNT(*) FROM information_schema.TABLES WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME IN ('mkv696969ptu','tbumum')", connection);
                if (Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken)) != 2)
                {
                    return Results.BadRequest(new { message = "Ini bukan database TokoPro." });
                }
            }
            catch (MySqlException ex)
            {
                return Results.BadRequest(new { message = ex.Message });
            }

            var entry = registry.Add(request.Name, connectionString);
            return Results.Ok(new { entry.Id });
        });

        setup.MapDelete("/databases/{id}", (string id, DatabaseRegistry registry) =>
            registry.Remove(id) ? Results.NoContent() : Results.NotFound());
    }

    private static string ConnectionString(ServerRequest request, string database) => new MySqlConnectionStringBuilder
    {
        Server = request.Server.Trim(), Port = request.Port, UserID = request.User, Password = request.Password, Database = database,
        SslMode = MySqlSslMode.None, AllowUserVariables = true, ConvertZeroDateTime = true,
    }.ConnectionString;

    private static async Task<string> CompanyAsync(MySqlConnection connection, string database, CancellationToken cancellationToken)
    {
        try
        {
            await using var command = new MySqlCommand(
                $"SELECT IFNULL(NamaPerusahaan,'') FROM `{database.Replace("`", "``")}`.tbumum LIMIT 1", connection);
            return Convert.ToString(await command.ExecuteScalarAsync(cancellationToken)) ?? "";
        }
        catch (MySqlException)
        {
            return ""; // tidak berhak membaca atau tabelnya rusak
        }
    }
}

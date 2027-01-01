using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using MySqlConnector;
using TokoProBlaze.Api;
using TokoProBlaze.Api.Auth;

/// <summary>Satu database TokoPro yang boleh dipilih user.</summary>
public sealed record DatabaseEntry(string Id, string Name, string ConnectionString);

/// <summary>
/// Daftar database yang sudah dihubungkan, pengganti locnfo.dt desktop. Disimpan di server
/// (password terenkripsi) dan hanya diubah lewat halaman setup. Koneksi dari konfigurasi lama
/// (TOKOPRO_LEGACY_MYSQL) tetap ikut sebagai database "default".
/// </summary>
public sealed class DatabaseRegistry
{
    public const string DefaultId = "default";
    private sealed record Stored(string Id, string Name, string Secret);

    private readonly string file;
    private readonly IDataProtector protector;
    private readonly string? configured;
    private readonly object gate = new();
    private string? defaultName;

    public DatabaseRegistry(IConfiguration configuration, IDataProtectionProvider protection, DataFolder data)
    {
        file = Path.Combine(data.Root, "databases.json");
        protector = protection.CreateProtector("TokoProBlaze.Databases");
        configured = LegacyConnection.Resolve(configuration);
    }

    public IReadOnlyList<DatabaseEntry> All()
    {
        var list = new List<DatabaseEntry>();
        if (!string.IsNullOrWhiteSpace(configured)) list.Add(new(DefaultId, DefaultName(), configured));
        foreach (var item in Read()) list.Add(new(item.Id, item.Name, protector.Unprotect(item.Secret)));
        return list;
    }

    public DatabaseEntry? Find(string? id) => All().FirstOrDefault(d => d.Id == id);

    public DatabaseEntry Add(string name, string connectionString)
    {
        lock (gate)
        {
            var items = Read();
            var entry = new Stored(Guid.NewGuid().ToString("N"), name.Trim(), protector.Protect(connectionString));
            items.Add(entry);
            Write(items);
            return new(entry.Id, entry.Name, connectionString);
        }
    }

    public bool Remove(string id)
    {
        lock (gate)
        {
            var items = Read();
            if (items.RemoveAll(i => i.Id == id) == 0) return false;
            Write(items);
            return true;
        }
    }

    // Nama perusahaan dibaca sekali; kalau server belum bisa dihubungi, pakai nama database.
    private string DefaultName()
    {
        if (defaultName is not null) return defaultName;
        var builder = new MySqlConnectionStringBuilder(configured!) { ConnectionTimeout = 5 };
        try
        {
            using var connection = new MySqlConnection(builder.ConnectionString);
            connection.Open();
            using var command = new MySqlCommand("SELECT IFNULL(NamaPerusahaan,'') FROM tbumum LIMIT 1", connection);
            return defaultName = Convert.ToString(command.ExecuteScalar()) is { Length: > 0 } name ? name : builder.Database;
        }
        catch (MySqlException)
        {
            return builder.Database;
        }
    }

    private List<Stored> Read() =>
        File.Exists(file) ? JsonSerializer.Deserialize<List<Stored>>(File.ReadAllText(file)) ?? [] : [];

    private void Write(List<Stored> items)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file + ".tmp", JsonSerializer.Serialize(items));
        File.Move(file + ".tmp", file, overwrite: true);
    }
}

/// <summary>Folder data server, terpisah dari program lewat konfigurasi "DataFolder".</summary>
public sealed record DataFolder(string Root);

/// <summary>Objek berumur panjang (backup, posting ulang, jadwal harga) dibuat satu per database.</summary>
public sealed class PerDatabase<T>(Func<DatabaseEntry, T> create)
{
    private readonly ConcurrentDictionary<string, Lazy<T>> items = new();

    public T For(DatabaseEntry database) =>
        items.GetOrAdd(database.Id, _ => new Lazy<T>(() => create(database))).Value;
}

public static class CurrentDatabaseExtensions
{
    /// <summary>
    /// Database permintaan ini: dari token login. Tanpa token (login) dari header X-Database.
    /// </summary>
    public static DatabaseEntry? CurrentDatabase(this IServiceProvider services)
    {
        var registry = services.GetRequiredService<DatabaseRegistry>();
        var request = services.GetRequiredService<IHttpContextAccessor>().HttpContext?.Request;
        if (request is not null && services.GetRequiredService<ApiToken>().Read(request) is { } user)
        {
            return registry.Find(user.DatabaseId);
        }

        var requested = request?.Headers["X-Database"].ToString();
        return string.IsNullOrEmpty(requested) ? registry.All().FirstOrDefault() : registry.Find(requested);
    }

    public static string Connection(this IServiceProvider services) => services.CurrentDatabase()?.ConnectionString ?? "";
}

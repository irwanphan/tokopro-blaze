using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

/// <summary>Satu koneksi dan satu transaksi; tanpa commit, semuanya dibatalkan.</summary>
internal sealed class Work : IAsyncDisposable
{
    private readonly MySqlConnection connection;
    private readonly CancellationToken cancellationToken;
    private MySqlTransaction transaction = null!;

    private Work(MySqlConnection connection, string noForm, CancellationToken cancellationToken)
    {
        this.connection = connection;
        this.cancellationToken = cancellationToken;
        Parameters = new() { ["noForm"] = noForm };
    }

    public Dictionary<string, object?> Parameters { get; }

    public static async Task<Work> OpenAsync(string connectionString, string noForm, CancellationToken cancellationToken)
    {
        var builder = new MySqlConnectionStringBuilder(connectionString) { AllowUserVariables = true };
        var work = new Work(new MySqlConnection(builder.ConnectionString), noForm, cancellationToken);
        await work.connection.OpenAsync(cancellationToken);
        work.transaction = await work.connection.BeginTransactionAsync(cancellationToken);
        return work;
    }

    private MySqlCommand Command(string sql, Dictionary<string, object?>? values)
    {
        var command = new MySqlCommand(sql, connection, transaction) { CommandTimeout = 300 };
        foreach (var (name, value) in values ?? Parameters)
        {
            command.Parameters.AddWithValue("@" + name, value ?? DBNull.Value);
        }

        return command;
    }

    public async Task Run(string sql, Dictionary<string, object?>? values = null)
    {
        await using var command = Command(sql, values);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<List<Dictionary<string, object>>> Rows(string sql, Dictionary<string, object?>? values = null)
    {
        await using var command = Command(sql, values);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<Dictionary<string, object>>();
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(Enumerable.Range(0, reader.FieldCount).ToDictionary(reader.GetName, reader.GetValue, StringComparer.OrdinalIgnoreCase));
        }

        return rows;
    }

    /// <summary>Seperti Rows, tetapi untuk nama kolom kembar (dari "tbl.*") dipakai kolom pertama, seperti di desktop.</summary>
    public async Task<List<Dictionary<string, object>>> RowsFirstColumn(string sql, Dictionary<string, object?>? values = null)
    {
        await using var command = Command(sql, values);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<Dictionary<string, object>>();
        while (await reader.ReadAsync(cancellationToken))
        {
            var row = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < reader.FieldCount; i++) row.TryAdd(reader.GetName(i), reader.GetValue(i));
            rows.Add(row);
        }

        return rows;
    }

    public async Task<Dictionary<string, object>?> Row(string sql, Dictionary<string, object?>? values = null) =>
        (await Rows(sql, values)).FirstOrDefault();

    public Task CommitAsync() => transaction.CommitAsync(cancellationToken);

    public async ValueTask DisposeAsync()
    {
        await transaction.DisposeAsync();
        await connection.DisposeAsync();
    }
}

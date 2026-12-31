using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

/// <summary>
/// Preferensi "Gudang Per Item": tiap baris Faktur Jual dan Faktur Beli punya gudang sendiri.
/// Gudang di kepala faktur tetap tersimpan (gudang bawaan), seperti TokoPro lama.
/// </summary>
public sealed class LegacyMySqlItemWarehouse(string connectionString)
{
    public async Task<bool> EnabledAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new MySqlCommand("SELECT bGudangPerItem FROM tbumum LIMIT 1", connection);
        return Convert.ToString(await command.ExecuteScalarAsync(cancellationToken)) is "1" or "True";
    }

    internal static async Task<bool> ReadAsync(Work work) =>
        await work.Row("SELECT bGudangPerItem FROM tbumum LIMIT 1") is { } row
        && Convert.ToString(row["bGudangPerItem"]) is "1" or "True";
}

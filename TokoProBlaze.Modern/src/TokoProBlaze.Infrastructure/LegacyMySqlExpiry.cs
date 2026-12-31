using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

/// <summary>
/// Tanggal kadaluarsa per baris barang masuk, seperti TokoPro lama: tanpa tanggal disimpan sebagai 9999-12-31.
/// Stok tidak dipecah per tanggal; hanya laporan Barang Expired yang membacanya.
/// </summary>
public sealed class LegacyMySqlExpiry(string connectionString)
{
    /// <summary>Preferensi "Pakai Tanggal Kadaluarsa"; kolomnya hanya tampil kalau dicentang.</summary>
    public async Task<bool> EnabledAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new MySqlCommand("SELECT bPakaiTanggalKadaluarsa FROM tbumum LIMIT 1", connection);
        return Convert.ToString(await command.ExecuteScalarAsync(cancellationToken)) is "1" or "True";
    }

    internal static object ToDb(DateTime? date) => date is { Year: > 2000 } value ? value.Date : "9999-12-31";

    internal static DateTime? FromDb(object value) => value is DateTime { Year: > 2000 and < 9999 } date ? date : null;
}

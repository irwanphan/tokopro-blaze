using System.Security.Cryptography;
using System.Text;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

public sealed record LegacyUser(string UserId, string Name, string Level, bool CanSeePurchasePrice, string DatabaseId = "default");

/// <summary>
/// Login memakai tbuser milik TokoPro (kolom PasswdMD5). Hanya SELECT.
/// </summary>
public sealed class LegacyMySqlUserRepository(string connectionString)
{
    /// <summary>User aktif dengan password ini yang punya hak tertentu, seperti dialog akses TokoPro.</summary>
    public async Task<string?> FindApproverAsync(string password, string permission, CancellationToken cancellationToken)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new MySqlCommand(
            "SELECT IDUser FROM tbuser WHERE UPPER(PasswdMD5)=@hash AND HakAkses LIKE @hak AND IFNULL(bNonAktif,'0')<>'1' LIMIT 1", connection);
        command.Parameters.AddWithValue("@hash", Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(password))));
        command.Parameters.AddWithValue("@hak", $"%|{permission}|%");
        return await command.ExecuteScalarAsync(cancellationToken) as string;
    }

    public async Task<LegacyUser?> AuthenticateAsync(string userId, string password, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrEmpty(password)) return null;

        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new MySqlCommand(
            """
            SELECT IDUser, COALESCE(Nama, ''), COALESCE(Tingkat, ''), COALESCE(HakAkses, ''),
                   COALESCE(PasswdMD5, ''), COALESCE(bNonAktif, '0')
            FROM tbuser WHERE UPPER(IDUser) = UPPER(@id) LIMIT 1
            """, connection);
        command.Parameters.AddWithValue("@id", userId.Trim());
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;

        string Text(int i) => Convert.ToString(reader.GetValue(i)) ?? "";
        var hash = Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(password)));
        var active = Text(5) is "0" or "False" or "";
        if (!active || !hash.Equals(Text(4).Trim(), StringComparison.OrdinalIgnoreCase)) return null;

        return new LegacyUser(Text(0), Text(1), Text(2),
            Text(3).Contains("|LL_HARGABELI|", StringComparison.OrdinalIgnoreCase));
    }
}

using System.Security.Cryptography;
using System.Text;

namespace TokoProBlaze.Infrastructure;

/// <summary>
/// Enkripsi kolom tbuser.Passwd seperti fungsi Encrypt TokoPro lama. Kuncinya tidak ditulis di source; diambil dari
/// konfigurasi TOKOPRO_PASSWD_PASSPHRASE, TOKOPRO_PASSWD_SALT, dan TOKOPRO_PASSWD_IV.
/// </summary>
public sealed class LegacyPasswordCipher
{
    private readonly byte[] key;
    private readonly byte[] iv;

    private LegacyPasswordCipher(string passPhrase, string salt, string initVector)
    {
        // Turunan kunci lama (SHA1, 2 iterasi) dipertahankan supaya hasilnya sama dengan TokoPro.
        using var derive = new PasswordDeriveBytes(passPhrase, Encoding.ASCII.GetBytes(salt), "SHA1", 2);
#pragma warning disable CA1416, SYSLIB0041
        key = derive.GetBytes(32);
#pragma warning restore CA1416, SYSLIB0041
        iv = Encoding.ASCII.GetBytes(initVector);
    }

    /// <summary>Null kalau kuncinya tidak diisi lengkap.</summary>
    public static LegacyPasswordCipher? Create(string? passPhrase, string? salt, string? initVector) =>
        string.IsNullOrEmpty(passPhrase) || string.IsNullOrEmpty(salt) || initVector?.Length != 16
            ? null
            : new LegacyPasswordCipher(passPhrase, salt, initVector);

    public string Encrypt(string plainText)
    {
        using var aes = Aes.Create();
        aes.Key = key;
        return Convert.ToBase64String(aes.EncryptCbc(Encoding.UTF8.GetBytes(plainText), iv));
    }
}

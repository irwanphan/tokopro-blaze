using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace TokoProBlaze.Infrastructure;

/// <summary>Values memakai nama kolom tbumum; TglPKP berbentuk yyyy-MM-dd.</summary>
public sealed record CompanyInfo(Dictionary<string, string> Values, bool PakaiPajak, string Versi);

/// <summary>
/// Info Perusahaan, meniru frmInfoPerusahaan.vb, lihat docs/info-perusahaan.md. Pemberitahuan ke layanan B2B yang
/// dikirim desktop tidak ditiru.
/// </summary>
public sealed class LegacyMySqlCompanyInfo(string connectionString)
{
    private static readonly (string Column, string Label, int Max)[] Fields =
    [
        ("NamaPerusahaan", "Nama Perusahaan", 255), ("AlamatPerusahaan", "Alamat", 255), ("KotaPerusahaan", "Kota", 255),
        ("TelpPerusahaan", "Telp / No Hp", 255), ("FaxPerusahaan", "Fax", 255), ("EmailPerusahaan", "Email", 255),
        ("WebsitePerusahaan", "Website", 255), ("LogoPerusahaan", "Logo", 255), ("NamaPajak", "Nama (pajak)", 255),
        ("AlamatPajak", "Alamat (pajak)", 255), ("NPWP", "NPWP", 25), ("IDTKU", "ID TKU", 15),
        ("AkunCoretax", "Akun Login Coretax", 50), ("NamaCoretax", "Nama Coretax", 50), ("TglPKP", "Tgl Pengukuhan PKP", 10),
    ];

    public async Task<CompanyInfo> LoadAsync(string actorId, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        await RequireRightAsync(work, actorId);
        var (values, usesTax) = await ReadAsync(work, "");
        var version = Version(values);
        // Seperti desktop: NPWP 15 digit ditampilkan dengan awalan 0 (format 16 digit) dan tersimpan begitu saat Simpan.
        if (values["NPWP"].Length == "00.000.000.0-000.000".Length) values["NPWP"] = "0" + values["NPWP"];
        return new CompanyInfo(values, usesTax, version);
    }

    public async Task SaveAsync(PostingDraft draft, string actorId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        await RequireRightAsync(work, actorId);
        var (current, _) = await ReadAsync(work, " FOR UPDATE");
        Require(Version(current) == draft.Versi, "Info Perusahaan sudah diubah user lain. Buka ulang.");

        var next = Fields.ToDictionary(f => f.Column,
            f => draft.Values.TryGetValue(f.Column, out var value) && value is not null ? value : current[f.Column]);
        Require(next["NamaPerusahaan"].Length > 0, "Nama Perusahaan belum diisi.");
        if (next["IDTKU"].Length == 0) next["IDTKU"] = "000000";

        foreach (var (column, label, max) in Fields)
        {
            if (next[column] == current[column]) continue;
            Require(next[column].Length <= max, $"{label} paling panjang {max} karakter.");
            Require(column != "TglPKP" || DateOnly.TryParseExact(next[column], "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out _), $"{label} tidak valid.");
            await work.Run($"UPDATE tbumum SET {column}=@nilai", new() { ["nilai"] = next[column] });
        }

        // Seperti desktop: nama pajak ditambahkan ke daftar "atas nama" kalau belum ada.
        var taxName = next["NamaPajak"];
        if (await work.Row("SELECT AtasNama FROM tbmru WHERE INSTR(AtasNama, @nama)>0 LIMIT 1", new() { ["nama"] = taxName }) is null)
        {
            await work.Run("UPDATE tbmru SET AtasNama=CONCAT(IFNULL(AtasNama,''), '|', @nama)", new() { ["nama"] = taxName });
        }

        await work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, 'Info Perusahaan', '', 'PERSIAPAN', CURDATE(), CURTIME(), @awal, @akhir)
            """, new() { ["user"] = actorId, ["komputer"] = workstation, ["awal"] = current["NamaPerusahaan"], ["akhir"] = next["NamaPerusahaan"] });
        await work.CommitAsync();
    }

    private static async Task<(Dictionary<string, string> Values, bool UsesTax)> ReadAsync(Work work, string suffix)
    {
        var columns = string.Join(", ", Fields.Select(f => f.Column == "TglPKP" ? "DATE_FORMAT(TglPKP, '%Y-%m-%d') AS TglPKP" : f.Column));
        var row = await work.Row($"SELECT {columns}, bPakaiPajak FROM tbumum{suffix}");
        Require(row is not null, "Data perusahaan (tbumum) kosong.");
        return (Fields.ToDictionary(f => f.Column, f => Text(row![f.Column])), Text(row!["bPakaiPajak"]) == "1");
    }

    private static async Task RequireRightAsync(Work work, string actorId)
    {
        var actor = await work.Row("SELECT HakAkses FROM tbuser WHERE IDUser=@cari", new() { ["cari"] = actorId });
        Require(actor is not null && Text(actor["HakAkses"]).Contains("|INFOCORP|", StringComparison.OrdinalIgnoreCase),
            "User ini tidak berhak membuka Info Perusahaan.");
    }

    private static string Version(Dictionary<string, string> values) => Convert.ToHexString(
        SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\u001f", Fields.Select(f => values[f.Column])))))[..24];

    private static string Text(object? value) => value is null or DBNull ? "" : Convert.ToString(value) ?? "";

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new PurchaseRejectedException(message);
    }
}

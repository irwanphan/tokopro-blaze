using System.Text;
using System.Text.Json;

namespace TokoProBlaze.Blazor.Features.Umum.Services;

public sealed record GridSort(string Column, bool Descending);

/// <summary>Susunan satu grid: urutan kolom, yang disembunyikan, grup, dan sort.</summary>
public sealed record GridLayout(
    List<string> Order,
    Dictionary<string, bool> Hidden,
    List<string> Grouped,
    List<GridSort> Sorts);

/// <summary>
/// Susunan grid disimpan sebagai file di server aplikasi, bukan di database legacy. Tiga tingkat, yang
/// lebih khusus menang: bawaan program, standar toko (per database), lalu milik user.
/// </summary>
public sealed class GridLayoutStore(LayoutFolder folder)
{
    // Nama folder user berupa hex, jadi tidak mungkin bentrok dengan folder standar ini.
    private const string Standard = "_standar";

    // ID user di-hex supaya karakter apa pun aman dipakai sebagai nama folder.
    private static string UserFolder(string userId) => Convert.ToHexString(Encoding.UTF8.GetBytes(userId.ToUpperInvariant()));

    private async Task<string> PathAsync(string owner, string grid) =>
        Path.Combine(await folder.ForAsync("grids"), owner, $"{grid}.json");

    public async Task<GridLayout?> LoadAsync(string userId, string grid) =>
        await ReadAsync(await PathAsync(UserFolder(userId), grid)) ?? await ReadAsync(await PathAsync(Standard, grid));

    public async Task SaveAsync(string userId, string grid, GridLayout layout)
    {
        var path = await PathAsync(UserFolder(userId), grid);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path + ".tmp", JsonSerializer.Serialize(layout));
        File.Move(path + ".tmp", path, overwrite: true);
    }

    /// <summary>Menghapus susunan milik user; yang berlaku kembali standar toko, atau bawaan.</summary>
    public void Delete(string userId, string grid)
    {
        // Pemanggil langsung memuat ulang halaman, jadi harus selesai di sini. Status login sudah tersedia, tidak menunggu.
        var path = PathAsync(UserFolder(userId), grid).GetAwaiter().GetResult();
        if (File.Exists(path)) File.Delete(path);
    }

    /// <summary>Nama grid yang disimpan user ini dan yang sudah menjadi standar toko.</summary>
    public async Task<(List<string> Mine, List<string> Shop)> ListAsync(string userId) =>
        (await NamesAsync(UserFolder(userId)), await NamesAsync(Standard));

    public async Task MakeStandardAsync(string userId, string grid)
    {
        var target = await PathAsync(Standard, grid);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.Copy(await PathAsync(UserFolder(userId), grid), target, overwrite: true);
    }

    public async Task RemoveStandardAsync(string grid) => File.Delete(await PathAsync(Standard, grid));

    private async Task<List<string>> NamesAsync(string owner)
    {
        var path = Path.Combine(await folder.ForAsync("grids"), owner);
        return Directory.Exists(path)
            ? Directory.GetFiles(path, "*.json").Select(f => Path.GetFileNameWithoutExtension(f)).Order().ToList()
            : [];
    }

    private static async Task<GridLayout?> ReadAsync(string path)
    {
        if (!File.Exists(path)) return null;
        try
        {
            return JsonSerializer.Deserialize<GridLayout>(await File.ReadAllTextAsync(path));
        }
        catch (JsonException)
        {
            return null; // file rusak: pakai tingkat di bawahnya
        }
    }
}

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

/// <summary>Menyimpan susunan grid per user sebagai file di server aplikasi, bukan di database legacy.</summary>
public sealed class GridLayoutStore(IWebHostEnvironment environment)
{
    // ID user di-hex supaya karakter apa pun aman dipakai sebagai nama folder.
    private string PathFor(string userId, string grid) => Path.Combine(
        environment.ContentRootPath, "App_Data", "grids",
        Convert.ToHexString(Encoding.UTF8.GetBytes(userId.ToUpperInvariant())), $"{grid}.json");

    public async Task<GridLayout?> LoadAsync(string userId, string grid)
    {
        var path = PathFor(userId, grid);
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<GridLayout>(await File.ReadAllTextAsync(path));
        }
        catch (JsonException)
        {
            return null; // file rusak: pakai susunan bawaan
        }
    }

    public async Task SaveAsync(string userId, string grid, GridLayout layout)
    {
        var path = PathFor(userId, grid);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path + ".tmp", JsonSerializer.Serialize(layout));
        File.Move(path + ".tmp", path, overwrite: true);
    }

    public void Delete(string userId, string grid)
    {
        var path = PathFor(userId, grid);
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }
}

using TokoProBlaze.Blazor.Features.Umum.Services;

namespace TokoProBlaze.Blazor.Features.Laporan.Services;

/// <summary>Menyimpan layout sebagai file di server aplikasi, bukan di database legacy. Terpisah per database.</summary>
public sealed class ReportLayoutStore(LayoutFolder folder)
{
    private async Task<string> PathAsync(string report) =>
        Path.Combine(await folder.ForAsync("layouts"), $"{report}.json");

    public async Task<string?> LoadAsync(string report)
    {
        var path = await PathAsync(report);
        return File.Exists(path) ? await File.ReadAllTextAsync(path) : null;
    }

    public async Task SaveAsync(string report, string json)
    {
        var path = await PathAsync(report);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path + ".tmp", json);
        File.Move(path + ".tmp", path, overwrite: true);
    }

    // Status login sudah tersedia, jadi tidak menunggu apa pun.
    public void Delete(string report)
    {
        var path = PathAsync(report).GetAwaiter().GetResult();
        if (File.Exists(path)) File.Delete(path);
    }
}

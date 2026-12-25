namespace TokoProBlaze.Blazor.Features.Laporan.Services;

/// <summary>Menyimpan layout sebagai file di server aplikasi, bukan di database legacy.</summary>
public sealed class ReportLayoutStore(IWebHostEnvironment environment)
{
    private string PathFor(string report) =>
        Path.Combine(environment.ContentRootPath, "App_Data", "layouts", $"{report}.json");

    public async Task<string?> LoadAsync(string report) =>
        File.Exists(PathFor(report)) ? await File.ReadAllTextAsync(PathFor(report)) : null;

    public async Task SaveAsync(string report, string json)
    {
        var path = PathFor(report);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path + ".tmp", json);
        File.Move(path + ".tmp", path, overwrite: true);
    }

    public void Delete(string report) => File.Delete(PathFor(report));
}

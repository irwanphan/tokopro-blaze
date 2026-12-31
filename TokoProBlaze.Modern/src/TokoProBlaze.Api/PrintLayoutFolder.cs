/// <summary>
/// Folder Rancangan/Lainnya milik TokoPro. Diatur lewat "Rancangan:Folder" (folder Rancangan);
/// bila kosong dicari ke atas dari folder aplikasi.
/// </summary>
public static class PrintLayoutFolder
{
    public static string Resolve(IConfiguration configuration, string contentRoot)
    {
        var configured = configuration["Rancangan:Folder"];
        if (!string.IsNullOrWhiteSpace(configured)) return Path.Combine(configured, "Lainnya");
        for (var folder = new DirectoryInfo(contentRoot); folder is not null; folder = folder.Parent)
        {
            var candidate = Path.Combine(folder.FullName, "Rancangan", "Lainnya");
            if (Directory.Exists(candidate)) return candidate;
        }

        return Path.Combine(contentRoot, "Rancangan", "Lainnya");
    }
}

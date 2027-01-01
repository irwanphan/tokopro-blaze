using Microsoft.AspNetCore.Components.Authorization;
using TokoProBlaze.Blazor.Features.Akun.Services;

namespace TokoProBlaze.Blazor.Features.Umum.Services;

/// <summary>
/// Folder tampilan milik database yang sedang dipakai. Database "default" memakai folder lama;
/// yang lain punya subfolder sendiri. Lokasi folder data bisa diatur lewat "DataFolder".
/// </summary>
public sealed class LayoutFolder(IConfiguration configuration, IWebHostEnvironment environment, AuthenticationStateProvider auth)
{
    public async Task<string> ForAsync(string kind)
    {
        var root = configuration["DataFolder"] is { Length: > 0 } configured
            ? Path.GetFullPath(configured)
            : Path.Combine(environment.ContentRootPath, "App_Data");
        var database = (await auth.GetAuthenticationStateAsync()).User.DatabaseId();
        // Id dibuat server (guid) dan dibawa cookie bertanda tangan, jadi aman sebagai nama folder.
        return database == "default" ? Path.Combine(root, kind) : Path.Combine(root, kind, database);
    }
}

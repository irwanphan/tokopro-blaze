using System.Net.Http.Json;

namespace TokoProBlaze.Blazor.Features.Pengaturan.Services;

public sealed record BackupFile(string Name, long Size, DateTime Time);

public sealed record BackupStatus(bool Running, string File, long Size, string Result, string Error, bool DesktopEncrypts, List<BackupFile> Files);

public sealed class BackupApiClient(HttpClient http)
{
    private const string Api = "api/backup";

    private sealed record ErrorResponse(string Message);

    public async Task<BackupStatus> StatusAsync() => (await http.GetFromJsonAsync<BackupStatus>(Api))!;

    public async Task<string?> StartAsync()
    {
        using var response = await http.PostAsync(Api, null);
        if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
        {
            return (await response.Content.ReadFromJsonAsync<ErrorResponse>())?.Message ?? "Permintaan ditolak.";
        }

        return response.IsSuccessStatusCode ? null : $"Server menjawab {(int)response.StatusCode}.";
    }
}

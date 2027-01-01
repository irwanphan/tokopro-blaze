namespace TokoProBlaze.Blazor.Features.Akun.Services;

public sealed record DatabaseChoice(string Id, string Name);

public static class DatabaseList
{
    /// <summary>Nama cookie pilihan database terakhir di browser ini.</summary>
    public const string Cookie = "tpb_db";

    public static async Task<List<DatabaseChoice>> LoadAsync(IHttpClientFactory clients)
    {
        try
        {
            return await clients.CreateClient("api").GetFromJsonAsync<List<DatabaseChoice>>("/api/databases") ?? [];
        }
        catch (HttpRequestException)
        {
            return [];
        }
    }
}

using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Pengaturan.Models;

namespace TokoProBlaze.Blazor.Features.Pengaturan.Services;

public sealed class UserAdminApiClient(HttpClient httpClient)
{
    private const string Api = "/api/users";
    private sealed record ErrorResponse(string Message);
    private sealed record Saved(string IdUser);

    public async Task<(UserAdminOptions? Item, string? Error)> OptionsAsync() =>
        await ReadAsync<UserAdminOptions>(await httpClient.GetAsync($"{Api}/options"));

    public async Task<(StoredUser? Item, string? Error)> LoadAsync(string id) =>
        await ReadAsync<StoredUser>(await httpClient.GetAsync($"{Api}/item?id={Uri.EscapeDataString(id)}"));

    public async Task<string?> SaveAsync(UserDraft draft, string? versi) =>
        (await ReadAsync<Saved>(await httpClient.PostAsJsonAsync(versi is null ? $"{Api}/save" : $"{Api}/save?versi={versi}", draft))).Error;

    public async Task<string?> ChangePasswordAsync(string lama, string baru, string konfirmasi) =>
        (await ReadAsync<Saved>(await httpClient.PostAsJsonAsync($"{Api}/password", new { lama, baru, konfirmasi }))).Error;

    public async Task<string?> DeleteAsync(string id, string versi) =>
        (await ReadAsync<Saved>(await httpClient.PostAsync($"{Api}/delete?id={Uri.EscapeDataString(id)}&versi={versi}", null))).Error;

    private static async Task<(T? Value, string? Error)> ReadAsync<T>(HttpResponseMessage response) where T : class
    {
        using (response)
        {
            if (response.IsSuccessStatusCode) return (await response.Content.ReadFromJsonAsync<T>(), null);
            if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
            {
                return (null, (await response.Content.ReadFromJsonAsync<ErrorResponse>())?.Message ?? "Permintaan ditolak.");
            }

            return (null, $"Server menjawab {(int)response.StatusCode}.");
        }
    }
}

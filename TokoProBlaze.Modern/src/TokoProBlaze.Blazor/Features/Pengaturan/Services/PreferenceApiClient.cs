using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Pengaturan.Models;

namespace TokoProBlaze.Blazor.Features.Pengaturan.Services;

public sealed class PreferenceApiClient(HttpClient httpClient)
{
    private const string Api = "/api/preferences/posting";
    private const string Pages = "/api/preferences/page/";
    private sealed record ErrorResponse(string Message);

    public async Task<(PostingSettings? Item, string? Error)> LoadPostingAsync()
    {
        using var response = await httpClient.GetAsync(Api);
        return response.IsSuccessStatusCode
            ? (await response.Content.ReadFromJsonAsync<PostingSettings>(), null)
            : (null, await ErrorAsync(response));
    }

    public async Task<string?> SavePostingAsync(PostingDraft draft)
    {
        using var response = await httpClient.PostAsJsonAsync(Api, draft);
        return response.IsSuccessStatusCode ? null : await ErrorAsync(response);
    }

    public async Task<(DefaultSettings? Item, string? Error)> LoadPageAsync(string page)
    {
        using var response = await httpClient.GetAsync(Pages + page);
        return response.IsSuccessStatusCode
            ? (await response.Content.ReadFromJsonAsync<DefaultSettings>(), null)
            : (null, await ErrorAsync(response));
    }

    public async Task<string?> SavePageAsync(string page, PostingDraft draft)
    {
        using var response = await httpClient.PostAsJsonAsync(Pages + page, draft);
        return response.IsSuccessStatusCode ? null : await ErrorAsync(response);
    }

    private static async Task<string> ErrorAsync(HttpResponseMessage response) =>
        response.StatusCode == System.Net.HttpStatusCode.BadRequest
            ? (await response.Content.ReadFromJsonAsync<ErrorResponse>())?.Message ?? "Permintaan ditolak."
            : $"Server menjawab {(int)response.StatusCode}.";
}

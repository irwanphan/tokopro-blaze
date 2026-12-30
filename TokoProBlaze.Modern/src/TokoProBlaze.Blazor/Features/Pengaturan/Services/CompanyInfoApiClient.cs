using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Pengaturan.Models;

namespace TokoProBlaze.Blazor.Features.Pengaturan.Services;

public sealed class CompanyInfoApiClient(HttpClient httpClient)
{
    private const string Api = "/api/company";
    private sealed record ErrorResponse(string Message);

    public async Task<(CompanyInfo? Item, string? Error)> LoadAsync()
    {
        using var response = await httpClient.GetAsync(Api);
        return response.IsSuccessStatusCode
            ? (await response.Content.ReadFromJsonAsync<CompanyInfo>(), null)
            : (null, await ErrorAsync(response));
    }

    public async Task<string?> SaveAsync(PostingDraft draft)
    {
        using var response = await httpClient.PostAsJsonAsync(Api, draft);
        return response.IsSuccessStatusCode ? null : await ErrorAsync(response);
    }

    private static async Task<string> ErrorAsync(HttpResponseMessage response) =>
        response.StatusCode == System.Net.HttpStatusCode.BadRequest
            ? (await response.Content.ReadFromJsonAsync<ErrorResponse>())?.Message ?? "Permintaan ditolak."
            : $"Server menjawab {(int)response.StatusCode}.";
}

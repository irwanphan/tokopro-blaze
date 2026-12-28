using System.Net.Http.Json;

namespace TokoProBlaze.Blazor.Features.Umum.Services;

public sealed class ReferenceApiClient(HttpClient httpClient)
{
    private sealed record ErrorResponse(string Message);

    public async Task<ReferenceList> ListAsync(string slug) =>
        (await httpClient.GetFromJsonAsync<ReferenceList>($"/api/reference/{Uri.EscapeDataString(slug)}"))!;

    public async Task<string?> SaveAsync(string slug, ReferenceSave request) =>
        await ErrorAsync(await httpClient.PostAsJsonAsync($"/api/reference/{Uri.EscapeDataString(slug)}/save", request));

    public async Task<string?> DeleteAsync(string slug, string code) =>
        await ErrorAsync(await httpClient.PostAsync($"/api/reference/{Uri.EscapeDataString(slug)}/delete?code={Uri.EscapeDataString(code)}", null));

    private static async Task<string?> ErrorAsync(HttpResponseMessage response)
    {
        using (response)
        {
            if (response.IsSuccessStatusCode) return null;
            if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
            {
                return (await response.Content.ReadFromJsonAsync<ErrorResponse>())?.Message ?? "Permintaan ditolak.";
            }

            return $"Server menjawab {(int)response.StatusCode}.";
        }
    }
}

using System.Net;
using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.SaldoAwal.Models;

namespace TokoProBlaze.Blazor.Features.SaldoAwal.Services;

public sealed class OpeningCashApiClient(HttpClient http)
{
    public async Task<List<OpeningCash>> CashAsync() => await http.GetFromJsonAsync<List<OpeningCash>>("api/opening-cash") ?? [];

    public async Task<string?> SaveCashAsync(List<OpeningCash> changes) =>
        await Problem(await http.PostAsJsonAsync("api/opening-cash", changes));

    public async Task<OpeningGiroList?> GiroAsync() => await http.GetFromJsonAsync<OpeningGiroList>("api/opening-giro");

    public async Task<string?> SaveGiroAsync(OpeningGiroDraft draft, string original) =>
        await Problem(await http.PostAsJsonAsync($"api/opening-giro?asal={Uri.EscapeDataString(original)}", draft));

    public async Task<string?> DeleteGiroAsync(string noForm) =>
        await Problem(await http.DeleteAsync($"api/opening-giro?nomor={Uri.EscapeDataString(noForm)}"));

    private static async Task<string?> Problem(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode) return null;
        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            var body = await response.Content.ReadFromJsonAsync<Message>();
            return body?.Text ?? "Data ditolak.";
        }

        response.EnsureSuccessStatusCode();
        return null;
    }

    private sealed record Message([property: System.Text.Json.Serialization.JsonPropertyName("message")] string Text);
}

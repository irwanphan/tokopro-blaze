using System.Net;
using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.SaldoAwal.Models;

namespace TokoProBlaze.Blazor.Features.SaldoAwal.Services;

public sealed class OpeningInvoiceApiClient(HttpClient http)
{
    private const string Api = "api/opening-invoices";

    public async Task<OpeningInvoiceList?> ListAsync(string kind, string party) =>
        await http.GetFromJsonAsync<OpeningInvoiceList>($"{Api}/{kind}?pihak={Uri.EscapeDataString(party)}");

    public async Task<string?> SaveAsync(string kind, string party, OpeningInvoiceDraft draft, string original) =>
        await Problem(await http.PostAsJsonAsync($"{Api}/{kind}?pihak={Uri.EscapeDataString(party)}&asal={Uri.EscapeDataString(original)}", draft));

    public async Task<string?> DeleteAsync(string kind, string party, string noForm) =>
        await Problem(await http.DeleteAsync($"{Api}/{kind}?pihak={Uri.EscapeDataString(party)}&faktur={Uri.EscapeDataString(noForm)}"));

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

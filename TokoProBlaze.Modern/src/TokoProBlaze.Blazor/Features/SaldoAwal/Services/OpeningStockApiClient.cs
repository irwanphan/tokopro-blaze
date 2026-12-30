using System.Net;
using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.SaldoAwal.Models;

namespace TokoProBlaze.Blazor.Features.SaldoAwal.Services;

public sealed class OpeningStockApiClient(HttpClient http)
{
    public async Task<OpeningStockList?> ListAsync(string warehouse, string search) =>
        await http.GetFromJsonAsync<OpeningStockList>(
            $"api/opening-stock?gudang={Uri.EscapeDataString(warehouse)}&cari={Uri.EscapeDataString(search)}");

    public async Task<string?> SaveAsync(string warehouse, List<OpeningStockLine> lines)
    {
        var response = await http.PostAsJsonAsync($"api/opening-stock?gudang={Uri.EscapeDataString(warehouse)}", lines);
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

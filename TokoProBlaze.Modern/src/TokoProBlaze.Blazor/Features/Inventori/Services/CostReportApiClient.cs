using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Inventori.Models;

namespace TokoProBlaze.Blazor.Features.Inventori.Services;

public sealed class CostReportApiClient(HttpClient httpClient)
{
    private sealed record ErrorResponse(string Message);

    public async Task<List<CostRow>> CostAsync(DateTime date) =>
        await httpClient.GetFromJsonAsync<List<CostRow>>($"api/cost-reports/cost?date={date:yyyy-MM-dd}") ?? [];

    public Task<(List<CostTableRow> Rows, string? Error)> CostTableAsync(string item, DateTime from, DateTime to) =>
        TryGetAsync<CostTableRow>($"api/cost-reports/cost-table?item={Uri.EscapeDataString(item)}&from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");

    public Task<(List<StockValueRow> Rows, string? Error)> StockValueAsync(DateTime date, string warehouse, bool matchAccount) =>
        TryGetAsync<StockValueRow>($"api/cost-reports/stock-value?date={date:yyyy-MM-dd}&warehouse={Uri.EscapeDataString(warehouse)}&matchAccount={matchAccount}");

    public async Task<List<StockValue2Row>> StockValue2Async(DateTime date, string warehouse) =>
        await httpClient.GetFromJsonAsync<List<StockValue2Row>>($"api/cost-reports/stock-value-2?date={date:yyyy-MM-dd}&warehouse={Uri.EscapeDataString(warehouse)}") ?? [];

    // Penolakan (400) membawa pesan yang ditampilkan ke pengguna.
    private async Task<(List<T> Rows, string? Error)> TryGetAsync<T>(string url)
    {
        using var response = await httpClient.GetAsync(url);
        if (response.IsSuccessStatusCode) return (await response.Content.ReadFromJsonAsync<List<T>>() ?? [], null);
        if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
        {
            return ([], (await response.Content.ReadFromJsonAsync<ErrorResponse>())?.Message ?? "Permintaan ditolak.");
        }

        return ([], $"Server menjawab {(int)response.StatusCode}.");
    }
}

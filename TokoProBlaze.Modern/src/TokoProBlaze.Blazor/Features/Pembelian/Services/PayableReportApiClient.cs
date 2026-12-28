using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Pembelian.Models;

namespace TokoProBlaze.Blazor.Features.Pembelian.Services;

public sealed class PayableReportApiClient(HttpClient httpClient)
{
    private sealed record ErrorResponse(string Message);

    public async Task<List<PayableRow>> PayablesAsync(DateTime asOf) =>
        await httpClient.GetFromJsonAsync<List<PayableRow>>($"api/purchase-reports/payables?asOf={asOf:yyyy-MM-dd}") ?? [];

    public async Task<List<ReportSupplier>> SuppliersAsync() =>
        await httpClient.GetFromJsonAsync<List<ReportSupplier>>("api/purchase-reports/suppliers") ?? [];

    public async Task<(List<PayableCardRow> Rows, string? Error)> PayableCardAsync(string supplier, DateTime from, DateTime to)
    {
        using var response = await httpClient.GetAsync(
            $"api/purchase-reports/payable-card?supplier={Uri.EscapeDataString(supplier)}&from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");
        if (response.IsSuccessStatusCode) return (await response.Content.ReadFromJsonAsync<List<PayableCardRow>>() ?? [], null);
        if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
        {
            return ([], (await response.Content.ReadFromJsonAsync<ErrorResponse>())?.Message ?? "Permintaan ditolak.");
        }

        return ([], $"Server menjawab {(int)response.StatusCode}.");
    }
}

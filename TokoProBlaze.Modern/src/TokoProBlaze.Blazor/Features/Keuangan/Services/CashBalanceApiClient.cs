using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Keuangan.Models;

namespace TokoProBlaze.Blazor.Features.Keuangan.Services;

public sealed class CashBalanceApiClient(HttpClient httpClient)
{
    public async Task<List<CashBalanceRow>> ListAsync(DateTime date) =>
        await httpClient.GetFromJsonAsync<List<CashBalanceRow>>($"/api/cash-balance?date={date:yyyy-MM-dd}") ?? [];
}

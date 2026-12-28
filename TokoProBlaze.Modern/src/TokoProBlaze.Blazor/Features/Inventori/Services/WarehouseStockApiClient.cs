using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Inventori.Models;

namespace TokoProBlaze.Blazor.Features.Inventori.Services;

public sealed class WarehouseStockApiClient(HttpClient httpClient)
{
    private const string Base = "/api/warehouse-stock";

    public async Task<WarehouseStock> ListAsync(bool total) =>
        (await httpClient.GetFromJsonAsync<WarehouseStock>($"{Base}?total={(total ? "true" : "false")}"))!;

    public async Task SaveRacksAsync(string code, List<WarehouseRack> racks)
    {
        using var response = await httpClient.PostAsJsonAsync($"{Base}/racks?code={Uri.EscapeDataString(code)}", racks);
        response.EnsureSuccessStatusCode();
    }
}

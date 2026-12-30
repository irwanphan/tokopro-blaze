using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Aset.Models;

namespace TokoProBlaze.Blazor.Features.Aset.Services;

public sealed class AssetApiClient(HttpClient http)
{
    private const string Api = "api/assets";

    public async Task<List<AssetRow>> ListAsync(DateTime tgl) =>
        await http.GetFromJsonAsync<List<AssetRow>>($"{Api}?tgl={tgl:yyyy-MM-dd}") ?? [];

    public async Task<List<DepreciationRow>> MonthAsync(int tahun, int bulan) =>
        await http.GetFromJsonAsync<List<DepreciationRow>>($"{Api}/depreciation?tahun={tahun}&bulan={bulan}") ?? [];

    public async Task<AssetDepreciation?> DetailAsync(string kode) =>
        await http.GetFromJsonAsync<AssetDepreciation>($"{Api}/detail?kode={Uri.EscapeDataString(kode)}");
}

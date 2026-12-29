using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Inventori.Models;

namespace TokoProBlaze.Blazor.Features.Inventori.Services;

public sealed class PriceListApiClient(HttpClient httpClient)
{
    private const string Api = "/api/price-list";
    private sealed record ErrorResponse(string Message);

    public async Task<PriceListData> ListAsync(bool aktif, string gudang) =>
        (await httpClient.GetFromJsonAsync<PriceListData>($"{Api}?aktif={aktif}&gudang={Uri.EscapeDataString(gudang)}"))!;

    public async Task<string?> SaveAsync(List<PriceChange> changes)
    {
        using var response = await httpClient.PostAsJsonAsync($"{Api}/save", changes);
        if (response.IsSuccessStatusCode) return null;
        if (response.StatusCode != System.Net.HttpStatusCode.BadRequest) return $"Server menjawab {(int)response.StatusCode}.";
        return (await response.Content.ReadFromJsonAsync<ErrorResponse>())?.Message ?? "Permintaan ditolak.";
    }

    public Task<(PrintHeader? Data, string? Error)> PrintAsync() => PostAsync<PrintHeader>($"{Api}/print", new { });
    public Task<(ExcelFile? Data, string? Error)> ExportAsync(PriceExportRequest request) => PostAsync<ExcelFile>($"{Api}/export", request);
    public Task<(PriceImportResult? Data, string? Error)> ImportAsync(PriceImportRequest request) => PostAsync<PriceImportResult>($"{Api}/import", request);

    public async Task<SetPriceOptions?> SetPriceOptionsAsync() => await httpClient.GetFromJsonAsync<SetPriceOptions>($"{Api}/set-price");
    public Task<(SetPriceResult? Data, string? Error)> SetPriceAsync(SetPriceRequest request) => PostAsync<SetPriceResult>($"{Api}/set-price", request);

    public async Task<PriceScheduleList> SchedulesAsync() => (await httpClient.GetFromJsonAsync<PriceScheduleList>($"{Api}/schedule"))!;
    public Task<(PriceImportResult? Data, string? Error)> ScheduleAsync(PriceScheduleRequest request) => PostAsync<PriceImportResult>($"{Api}/schedule", request);

    public async Task<string?> DeleteScheduleAsync(DateOnly date)
    {
        using var response = await httpClient.DeleteAsync($"{Api}/schedule/{date:yyyy-MM-dd}");
        if (response.IsSuccessStatusCode) return null;
        if (response.StatusCode != System.Net.HttpStatusCode.BadRequest) return $"Server menjawab {(int)response.StatusCode}.";
        return (await response.Content.ReadFromJsonAsync<ErrorResponse>())?.Message ?? "Permintaan ditolak.";
    }

    private async Task<(T? Data, string? Error)> PostAsync<T>(string url, object request) where T : class
    {
        using var response = await httpClient.PostAsJsonAsync(url, request);
        if (response.IsSuccessStatusCode) return (await response.Content.ReadFromJsonAsync<T>(), null);
        if (response.StatusCode != System.Net.HttpStatusCode.BadRequest) return (null, $"Server menjawab {(int)response.StatusCode}.");
        return (null, (await response.Content.ReadFromJsonAsync<ErrorResponse>())?.Message ?? "Permintaan ditolak.");
    }
}

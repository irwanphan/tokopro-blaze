using System.Net.Http.Json;

namespace TokoProBlaze.Blazor.Features.Pengaturan.Services;

public sealed record LogEntry(DateTime TglLog, TimeSpan WktLog, string TipeLog, string Workstation, string IdUser,
    string TipeForm, string NoForm, string TglForm, string Awal, string Akhir);

public sealed record LogItem(string Kode, string Nama, string Qty, string Satuan);

public sealed class LogApiClient(HttpClient http)
{
    private const string Api = "api/log";

    private sealed record Deletion(int Deleted);

    public async Task<List<LogEntry>> ListAsync(DateTime from, DateTime to) =>
        await http.GetFromJsonAsync<List<LogEntry>>($"{Api}?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}") ?? [];

    public async Task<List<LogItem>> ItemsAsync(string awal)
    {
        using var response = await http.PostAsJsonAsync($"{Api}/items", new { awal });
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<LogItem>>() ?? [];
    }

    public async Task<int> DeleteAsync(DateTime from, DateTime to)
    {
        using var response = await http.DeleteAsync($"{Api}?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<Deletion>())!.Deleted;
    }
}

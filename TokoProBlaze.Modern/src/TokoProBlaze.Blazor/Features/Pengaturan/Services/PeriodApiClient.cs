using System.Net.Http.Json;

namespace TokoProBlaze.Blazor.Features.Pengaturan.Services;

public sealed class PeriodSettings
{
    public DateTime StartingPeriod { get; set; }
    public DateTime Dari { get; set; }
    public DateTime Sampai { get; set; }
    public bool Otomatis { get; set; }
    public int Mundur { get; set; }
    public int Maju { get; set; }
    public bool StartingLocked { get; set; }
}

public sealed class PeriodApiClient(HttpClient http)
{
    private const string Api = "api/period";

    private sealed record ErrorResponse(string Message);
    private sealed record Saved(DateTime? TransaksiSebelumnya);

    public async Task<PeriodSettings> ReadAsync() => (await http.GetFromJsonAsync<PeriodSettings>(Api))!;

    public async Task<(DateTime? Earlier, string? Error)> SaveAsync(PeriodSettings settings, bool confirmed)
    {
        using var response = await http.PostAsJsonAsync($"{Api}?confirmed={confirmed}", settings);
        if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
        {
            return (null, (await response.Content.ReadFromJsonAsync<ErrorResponse>())?.Message ?? "Permintaan ditolak.");
        }

        if (!response.IsSuccessStatusCode) return (null, $"Server menjawab {(int)response.StatusCode}.");
        return ((await response.Content.ReadFromJsonAsync<Saved>())!.TransaksiSebelumnya, null);
    }
}

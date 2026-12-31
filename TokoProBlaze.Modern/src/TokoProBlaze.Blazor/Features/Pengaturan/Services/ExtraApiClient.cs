using System.Collections.Concurrent;
using System.Net.Http.Json;

namespace TokoProBlaze.Blazor.Features.Pengaturan.Services;

public sealed record ImportFile(string Nama, byte[] Isi);
public sealed record MasterImportRow(int Baris, string Kode, string Nama, string Status, string? Masalah);
public sealed record MasterImportResult(List<string> Sheets, string Sheet, List<MasterImportRow> Baris, List<string> Referensi, bool Tersimpan);

/// <summary>Kode barang hasil import yang menunggu dimasukkan ke Faktur Pembelian baru.</summary>
public sealed class ImportedItems
{
    private readonly ConcurrentDictionary<Guid, List<string>> waiting = new();

    public Guid Add(List<string> codes)
    {
        var key = Guid.NewGuid();
        waiting[key] = codes;
        return key;
    }

    public List<string> Take(Guid key) => waiting.TryRemove(key, out var codes) ? codes : [];
}

public sealed class ExtraApiClient(HttpClient http)
{
    private sealed record Failure(string Message);

    public Task<bool> ItemWarehouseEnabledAsync() => http.GetFromJsonAsync<bool>("api/item-warehouse-enabled");
    public Task<bool> ExpiryEnabledAsync() => http.GetFromJsonAsync<bool>("api/expiry-enabled");

    public async Task<List<string>> PinsAsync() => await http.GetFromJsonAsync<List<string>>("api/pin") ?? [];

    public async Task<List<string>> GeneratePinsAsync()
    {
        using var response = await http.PostAsync("api/pin", null);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<string>>() ?? [];
    }

    public async Task ClearPinsAsync()
    {
        using var response = await http.DeleteAsync("api/pin");
        response.EnsureSuccessStatusCode();
    }

    public async Task<ImportFile> TemplateAsync(string kind) =>
        (await http.GetFromJsonAsync<ImportFile>($"api/import/contoh?jenis={kind}"))!;

    public async Task<(MasterImportResult? Data, string? Error)> ImportAsync(string kind, byte[] file, string? sheet, bool save)
    {
        using var response = await http.PostAsJsonAsync("api/import", new { Jenis = kind, Isi = file, Sheet = sheet, Simpan = save });
        if (response.IsSuccessStatusCode) return (await response.Content.ReadFromJsonAsync<MasterImportResult>(), null);
        return response.StatusCode == System.Net.HttpStatusCode.BadRequest
            ? (null, (await response.Content.ReadFromJsonAsync<Failure>())?.Message)
            : (null, $"Server menjawab {(int)response.StatusCode}.");
    }
}

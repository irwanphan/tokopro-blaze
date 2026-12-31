using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Cetak.Models;

namespace TokoProBlaze.Blazor.Features.Cetak.Services;

public sealed class PrintApiClient(HttpClient http)
{
    private const string Api = "api/print";

    private sealed record ErrorResponse(string Message);

    public Task<PrintLayout> LayoutAsync(string name) => GetAsync<PrintLayout>($"layout?name={name}");

    public Task<PrintSettings> SettingsAsync() => GetAsync<PrintSettings>("settings");

    public async Task SaveSettingsAsync(string? tipe, string harga)
    {
        var url = $"{Api}/settings?harga={Uri.EscapeDataString(harga)}{(tipe is null ? "" : $"&tipe={Uri.EscapeDataString(tipe)}")}";
        using var response = await http.PostAsync(url, null);
        response.EnsureSuccessStatusCode();
    }

    public Task<List<PrintProduct>> ProductsAsync(string q) => GetAsync<List<PrintProduct>>($"products?q={Uri.EscapeDataString(q)}");

    public Task<PrintProductDetail> ProductAsync(string kode, string harga) =>
        GetAsync<PrintProductDetail>($"product?kode={Uri.EscapeDataString(kode)}&harga={Uri.EscapeDataString(harga)}");

    public Task<List<PrintPartner>> PartnersAsync(bool supplier, string q) =>
        GetAsync<List<PrintPartner>>($"partners?supplier={(supplier ? "true" : "false")}&q={Uri.EscapeDataString(q)}");

    public Task<List<string>> AddressesAsync(string kode) => GetAsync<List<string>>($"addresses?kode={Uri.EscapeDataString(kode)}");

    public Task<PrintReceipt> ReceiptAsync(string no) => GetAsync<PrintReceipt>($"receipt?no={Uri.EscapeDataString(no)}");

    /// <summary>Pesan penolakan dari server dilempar sebagai HttpRequestException.</summary>
    private async Task<T> GetAsync<T>(string path)
    {
        using var response = await http.GetAsync($"{Api}/{path}");
        if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
        {
            throw new HttpRequestException((await response.Content.ReadFromJsonAsync<ErrorResponse>())?.Message ?? "Permintaan ditolak.");
        }

        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }
}

using System.Text.Json;
using TokoProBlaze.Blazor.Features.Cetak.Models;
using TokoProBlaze.Blazor.Features.Laporan.Services;

namespace TokoProBlaze.Blazor.Features.Cetak.Services;

/// <summary>Layout yang dirancang di web didahulukan; file .repx milik desktop tidak pernah diubah.</summary>
public sealed class PrintLayouts(PrintApiClient api, ReportLayoutStore store)
{
    public static readonly Dictionary<string, string> Names = new()
    {
        ["CetakKwitansiK"] = "Kwitansi 7,5 x 21,5", ["CetakKwitansi"] = "Kwitansi 9 x 28,5", ["CetakKwitansiB"] = "Kwitansi 10 x 32",
        ["CetakBarcode"] = "Barcode", ["CetakLabelHarga"] = "Label Harga", ["CetakAlamatKirim"] = "Alamat Kirim",
    };

    private static string Key(string name) => Names.ContainsKey(name) ? "cetak-" + name : throw new ArgumentException("Layout tidak dikenal.");

    public async Task<(PrintLayout Layout, bool Custom)> LoadAsync(string name)
    {
        var saved = await store.LoadAsync(Key(name));
        return saved is null ? (await api.LayoutAsync(name), false) : (JsonSerializer.Deserialize<PrintLayout>(saved)!, true);
    }

    public Task SaveAsync(string name, PrintLayout layout) => store.SaveAsync(Key(name), JsonSerializer.Serialize(layout));

    public void Reset(string name) => store.Delete(Key(name));
}

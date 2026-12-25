using TokoProBlaze.Blazor.Features.Laporan.Models;

namespace TokoProBlaze.Blazor.Features.Laporan.Services;

/// <summary>
/// Satu jenis dokumen yang bisa dirancang. Untuk menambah jenis baru: daftarkan di sini,
/// di designer template.js, dan di LegacyMySqlDocumentRepository.
/// </summary>
public sealed record ReportDefinition(
    string Id,
    string Title,
    IReadOnlyList<ReportField> Fields,
    Func<int, ReportData> Sample);

public static class ReportDefinitions
{
    private static readonly ReportDefinition FakturJual =
        new("faktur-jual", "Faktur Jual", FakturJualSample.Fields, FakturJualSample.Create);

    private static readonly ReportDefinition FakturBeli =
        new("faktur-beli", "Faktur Beli", PurchaseFields(), PurchaseSample);

    public static ReportDefinition? Find(string id) =>
        new[] { FakturJual, FakturBeli }.FirstOrDefault(d => d.Id == id);

    private static List<ReportField> PurchaseFields()
    {
        string[] salesOnly = ["NamaPelanggan", "AlamatTujuan", "NamaSalesman"];
        return
        [
            new("NamaPemasok", "Nama pemasok", false),
            new("KotaPemasok", "Kota pemasok", false),
            .. FakturJualSample.Fields.Where(f => !salesOnly.Contains(f.Tag)),
            new("TglExpired", "Tanggal kedaluwarsa", true),
        ];
    }

    private static ReportData PurchaseSample(int count)
    {
        var data = FakturJualSample.Create(count);
        data.Header["NoForm"] = "FB-0001";
        data.Header["NamaPemasok"] = "Pemasok Contoh";
        data.Header["KotaPemasok"] = "Kota Contoh";
        return data;
    }
}

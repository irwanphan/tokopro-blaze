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

    private static readonly ReportDefinition DaftarTagihan =
        new("daftar-tagihan", "Daftar Penagihan",
        [
            new("NamaPerusahaan", "Nama perusahaan", false),
            new("AlamatPerusahaan", "Alamat perusahaan", false),
            new("NoForm", "No. daftar", false),
            new("TglForm", "Tanggal", false),
            new("NamaKolektor", "Kolektor", false),
            new("NamaSalesman", "Salesman", false),
            new("JumlahNota", "Jumlah nota", false),
            new("TotalNET", "Total ditagih", false),
            new("Terbilang", "Terbilang", false),
            new("Catatan", "Catatan", false),
            new("DicetakOleh", "Dicetak oleh", false),
            new("HariCetak", "Hari cetak", false),
            new("WaktuCetak", "Waktu cetak", false),
            new("NoItem", "No.", true),
            new("NoDokumen", "No. faktur", true),
            new("TipeForm", "Jenis", true),
            new("TglDokumen", "Tanggal faktur", true),
            new("JatuhTempo", "Jatuh tempo", true),
            new("KodePelanggan", "Kode pelanggan", true),
            new("NamaPelanggan", "Pelanggan", true),
            new("JumlahPiutang", "Piutang", true),
            new("JumlahBayar", "Jumlah bayar (kosong)", true),
        ], CollectionSample);

    // Satu lembar per pelanggan; datanya sama dengan daftar penagihan.
    private static readonly ReportDefinition BuktiTitip = new("bukti-titip", "Bukti Penitipan Faktur",
        [.. DaftarTagihan.Fields, new("AlamatPelanggan", "Alamat pelanggan", false)], CollectionSample);

    public static ReportDefinition? Find(string id) =>
        new[] { FakturJual, FakturBeli, DaftarTagihan, BuktiTitip }.FirstOrDefault(d => d.Id == id);

    private static ReportData CollectionSample(int count)
    {
        var id = System.Globalization.CultureInfo.GetCultureInfo("id-ID");
        var items = Enumerable.Range(0, count).Select(i => new Dictionary<string, string>
        {
            ["NoItem"] = $"{i + 1}",
            ["NoDokumen"] = $"FJ-{i + 1:0000}",
            ["TipeForm"] = "FJ",
            ["TglDokumen"] = "01/12/2026",
            ["JatuhTempo"] = "31/12/2026",
            ["KodePelanggan"] = "PLG",
            ["NamaPelanggan"] = $"Pelanggan Contoh {i / 3 + 1}",
            ["AlamatPelanggan"] = "Jl. Percobaan No. 2",
            ["JumlahPiutang"] = (125_000 * (i % 7 + 1)).ToString("N0", id),
            ["JumlahBayar"] = "",
        }).ToList();
        var total = Enumerable.Range(0, count).Sum(i => 125_000L * (i % 7 + 1));
        var header = new Dictionary<string, string>
        {
            ["NamaPerusahaan"] = "Toko Contoh",
            ["AlamatPerusahaan"] = "Jl. Contoh No. 1, Kota Contoh",
            ["NoForm"] = "TG-0001",
            ["TglForm"] = "25/12/2026",
            ["NamaKolektor"] = "Kolektor Contoh",
            ["NamaSalesman"] = "",
            ["JumlahNota"] = $"{count}",
            ["TotalNET"] = total.ToString("N0", id),
            ["Terbilang"] = FakturJualSample.SpellOut(total),
            ["Catatan"] = "",
        };
        return new ReportData(header, items);
    }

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

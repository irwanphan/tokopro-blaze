using System.Globalization;
using TokoProBlaze.Blazor.Features.Laporan.Models;

namespace TokoProBlaze.Blazor.Features.Laporan.Services;

/// <summary>Daftar field dan data contoh faktur jual. Nama tag mengikuti notaFakturJual.vb.</summary>
public static class FakturJualSample
{
    private static readonly CultureInfo Id = CultureInfo.GetCultureInfo("id-ID");

    public static readonly IReadOnlyList<ReportField> Fields =
    [
        new("NamaPerusahaan", "Nama perusahaan", false),
        new("AlamatPerusahaan", "Alamat perusahaan", false),
        new("NoForm", "No. faktur", false),
        new("TglForm", "Tanggal", false),
        new("JatuhTempo", "Jatuh tempo", false),
        new("NamaPelanggan", "Nama pelanggan", false),
        new("AlamatTujuan", "Alamat tujuan", false),
        new("NamaSalesman", "Salesman", false),
        new("KodeGudang", "Gudang", false),
        new("Catatan", "Catatan", false),
        new("MemprosesPO", "No. PO / pesanan", false),
        new("SubTotal", "Sub total", false),
        new("TotalDiskon2", "Diskon faktur", false),
        new("DPP", "DPP", false),
        new("TotalPajak", "Pajak", false),
        new("BiayaKirim", "Biaya kirim", false),
        new("TotalNET", "Total nett", false),
        new("Terbilang", "Terbilang", false),
        new("DicetakOleh", "Dicetak oleh", false),
        new("HariCetak", "Hari cetak", false),
        new("WaktuCetak", "Waktu cetak", false),
        new("NoItem", "No.", true),
        new("KodeBarang", "Kode barang", true),
        new("NamaBarang", "Nama barang", true),
        new("Qty", "Qty", true),
        new("Satuan", "Satuan", true),
        new("HargaSatuan", "Harga satuan", true),
        new("Diskon", "Diskon %", true),
        new("JumlahHarga", "Jumlah harga", true),
        new("KodeMerk", "Merk", true),
        new("KodeGrup", "Grup", true),
        new("NoPacking", "No. packing", true),
    ];

    // Total daftar penagihan bisa negatif bila isinya lebih banyak retur.
    public static string SpellOut(long amount) =>
        amount < 0 ? $"minus {SpellOut(-amount)}" : $"{Terbilang(amount).Trim()} rupiah";

    /// <summary>Mengisi keterangan "dicetak oleh" pada saat hasil dibuat.</summary>
    public static void StampPrint(ReportData data, string printedBy, DateTime now)
    {
        data.Header["DicetakOleh"] = string.IsNullOrWhiteSpace(printedBy) ? "-" : printedBy.Trim();
        data.Header["HariCetak"] = now.ToString("dddd", Id);
        data.Header["WaktuCetak"] = now.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
    }

    public static ReportData Create(int count)
    {
        string[] names =
        [
            "Semen Contoh 40 kg", "Cat Tembok Putih 5 kg", "Pipa PVC 3/4 inci", "Paku Kayu 5 cm",
            "Kabel Listrik 2x1,5 mm dengan nama panjang untuk menguji teks yang turun baris", "Lampu LED 12 W",
        ];
        var total = 0L;
        var items = Enumerable.Range(0, count).Select(i =>
        {
            var qty = i % 5 + 1;
            var price = 7500L * (i % 7 + 1);
            var discount = i % 4 == 0 ? 5 : 0;
            var sum = qty * price * (100 - discount) / 100;
            total += sum;
            return new Dictionary<string, string>
            {
                ["NoItem"] = $"{i + 1}",
                ["KodeBarang"] = $"BRG-{i + 1:000}",
                ["NamaBarang"] = names[i % names.Length],
                ["Qty"] = $"{qty}",
                ["Satuan"] = "PCS",
                ["HargaSatuan"] = price.ToString("N0", Id),
                ["Diskon"] = $"{discount}",
                ["JumlahHarga"] = sum.ToString("N0", Id),
                ["KodeMerk"] = "MRK",
                ["KodeGrup"] = "GRP",
                ["NoPacking"] = $"P-{i + 1:00}",
            };
        }).ToList();

        var discountTotal = total * 2 / 100;
        var taxBase = total - discountTotal;
        var tax = taxBase * 11 / 100;
        const long shipping = 25_000;
        var net = taxBase + tax + shipping;

        var header = new Dictionary<string, string>
        {
            ["NamaPerusahaan"] = "Toko Contoh",
            ["AlamatPerusahaan"] = "Jl. Contoh No. 1, Kota Contoh",
            ["NoForm"] = "FJ-0001",
            ["TglForm"] = "25/12/2026",
            ["JatuhTempo"] = "24/01/2027",
            ["NamaPelanggan"] = "Pelanggan Contoh",
            ["AlamatTujuan"] = "Jl. Percobaan No. 2",
            ["NamaSalesman"] = "Sales Contoh",
            ["KodeGudang"] = "UTAMA",
            ["Catatan"] = "Data contoh",
            ["MemprosesPO"] = "PO-0001",
            ["SubTotal"] = total.ToString("N0", Id),
            ["TotalDiskon2"] = discountTotal.ToString("N0", Id),
            ["DPP"] = taxBase.ToString("N0", Id),
            ["TotalPajak"] = tax.ToString("N0", Id),
            ["BiayaKirim"] = shipping.ToString("N0", Id),
            ["TotalNET"] = net.ToString("N0", Id),
            ["Terbilang"] = SpellOut(net),
        };
        return new ReportData(header, items);
    }

    private static string Terbilang(long n)
    {
        string[] digits = ["", "satu", "dua", "tiga", "empat", "lima", "enam", "tujuh", "delapan", "sembilan", "sepuluh", "sebelas"];
        return n switch
        {
            0 => "",
            < 12 => $" {digits[n]}",
            < 20 => $"{Terbilang(n - 10)} belas",
            < 100 => $"{Terbilang(n / 10)} puluh{Terbilang(n % 10)}",
            < 200 => $" seratus{Terbilang(n - 100)}",
            < 1000 => $"{Terbilang(n / 100)} ratus{Terbilang(n % 100)}",
            < 2000 => $" seribu{Terbilang(n - 1000)}",
            < 1_000_000 => $"{Terbilang(n / 1000)} ribu{Terbilang(n % 1000)}",
            < 1_000_000_000 => $"{Terbilang(n / 1_000_000)} juta{Terbilang(n % 1_000_000)}",
            _ => $"{Terbilang(n / 1_000_000_000)} miliar{Terbilang(n % 1_000_000_000)}",
        };
    }
}

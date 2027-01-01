using System.Globalization;

namespace TokoProBlaze.Infrastructure;

/// <summary>Fitur penjualan di Preferensi: Biaya-Biaya, No Packing, dan No PO manual.</summary>
public sealed record SalesExtras(bool Biaya, bool Packing, bool NoPO)
{
    internal static async Task<SalesExtras> ReadAsync(Work work)
    {
        var row = await work.Row("SELECT bJual_PakaiBiayaKirim, bJual_PakaiNoPacking, SettingLain FROM tbumum LIMIT 1")
            ?? throw new PurchaseRejectedException("Data perusahaan (tbumum) kosong.");
        bool On(string column) => Convert.ToString(row[column], CultureInfo.InvariantCulture) is "1" or "True";
        return new SalesExtras(On("bJual_PakaiBiayaKirim"), On("bJual_PakaiNoPacking"),
            (Convert.ToString(row["SettingLain"], CultureInfo.InvariantCulture) ?? "").Contains("|PakaiNoPOManual|", StringComparison.OrdinalIgnoreCase));
    }
}

/// <summary>Satu baris Biaya-Biaya faktur (tbfjbiaya). Pajaknya hanya dibawa ulang saat faktur diubah.</summary>
public sealed record SalesCharge(string KodeAkun, decimal Jumlah, string Catatan = "", string? KodePajak = null, string PersenPajak = "");

public sealed record ChargeAccount(string Kode, string Nama);

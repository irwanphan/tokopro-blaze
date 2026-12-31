using System.Globalization;

namespace TokoProBlaze.Infrastructure;

/// <summary>
/// Bagian "Periode Transaksi" dari ValidasiTanggal desktop. Tutup buku dan Starting Period diperiksa di writer.
/// User boleh melanjutkan setelah konfirmasi, seperti pemegang hak SETPERIOD.
/// </summary>
public static class TransactionPeriod
{
    public sealed class Request(bool allow)
    {
        public bool Allow { get; } = allow;

        /// <summary>Permintaan ditolak hanya karena periode transaksi, jadi boleh diulang dengan persetujuan.</summary>
        public bool Blocked { get; set; }
    }

    private static readonly AsyncLocal<Request?> Active = new();

    public static Request Begin(bool allow) => Active.Value = new Request(allow);

    internal static async Task RequireAsync(Work work, DateTime date)
    {
        if (Active.Value is { Allow: true }) return;

        var company = (await work.Row("SELECT * FROM tbumum LIMIT 1"))!;
        var from = Day(company["dtTransaksiDari"]);
        var to = Day(company["dtTransaksiSampai"]);
        if (Convert.ToString(company["bPeriodeTransaksiOtomatis"], CultureInfo.InvariantCulture) is "1" or "True")
        {
            var last = await LegacyMySqlPeriodWriter.LastTransactionAsync(work);
            from = last.AddDays(-Convert.ToInt32(company["PeriodeTransaksiOtomatis_MundurHari"], CultureInfo.InvariantCulture));
            to = last.AddDays(Convert.ToInt32(company["PeriodeTransaksiOtomatis_MajuHari"], CultureInfo.InvariantCulture));
        }
        if (date.Date >= from && date.Date <= to) return;

        if (Active.Value is { } request) request.Blocked = true;
        throw new PurchaseRejectedException(string.Create(CultureInfo.InvariantCulture,
            $"Periode transaksi tidak valid. Tanggal {date:dd'/'MM'/'yyyy} di luar periode berjalan {from:dd'/'MM'/'yyyy} - {to:dd'/'MM'/'yyyy}."));
    }

    private static DateTime Day(object value) => Convert.ToDateTime(value, CultureInfo.InvariantCulture).Date;
}

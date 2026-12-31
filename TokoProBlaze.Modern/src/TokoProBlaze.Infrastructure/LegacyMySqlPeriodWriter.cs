using System.Globalization;

namespace TokoProBlaze.Infrastructure;

public sealed record PeriodSettings(DateTime StartingPeriod, DateTime Dari, DateTime Sampai, bool Otomatis, int Mundur, int Maju, bool StartingLocked = false);

/// <summary>Perlu konfirmasi bila terisi: tanggal transaksi yang sudah ada sebelum Starting Period baru.</summary>
public sealed record PeriodResult(DateTime? TransaksiSebelumnya);

/// <summary>Menu "Setting Periode" TokoPro (frmSettingPeriod).</summary>
public sealed class LegacyMySqlPeriodWriter(string connectionString)
{
    private static readonly string[] TransactionTables =
    [
        "tbterimabarang", "tbfakturbeli", "tbkonsinyasi", "tbrepacking", "tbkirimbarang", "tbfakturjual", "tbreturjual", "tbreturbeli",
        "tbkoreksistok", "tbitemused", "tbreturkonsinyasi", "tbsampelproduk", "tbtukarbarang", "tbtukarpoin", "tblunasjual",
        "tblunasbeli", "tbdp", "tbservispelanggan", "tbservispemasok",
    ];

    internal static async Task<DateTime> LastTransactionAsync(Work work)
    {
        var union = string.Join(" UNION ALL ", TransactionTables.Select(t => $"SELECT MAX(TglForm) TglForm FROM {t}"));
        var last = (await work.Row($"SELECT MAX(TglForm) TglForm FROM ({union}) t"))!["TglForm"];
        return last is DBNull ? DateTime.Today : Date(last);
    }

    public async Task<PeriodSettings> ReadAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var c = await work.Row("SELECT * FROM tbumum LIMIT 1") ?? throw new PurchaseRejectedException("Pengaturan perusahaan tidak ditemukan.");
        return new(Date(c["dtStartingPeriod"]), Date(c["dtTransaksiDari"]), Date(c["dtTransaksiSampai"]),
            Text(c["bPeriodeTransaksiOtomatis"]) is "1" or "True",
            Whole(c["PeriodeTransaksiOtomatis_MundurHari"]), Whole(c["PeriodeTransaksiOtomatis_MajuHari"]), Text(c["PindahDB_Dari"]) != "");
    }

    public async Task<PeriodResult> SaveAsync(PeriodSettings settings, bool confirmed, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var company = await work.Row("SELECT * FROM tbumum LIMIT 1 FOR UPDATE") ?? throw new PurchaseRejectedException("Pengaturan perusahaan tidak ditemukan.");
        var moved = Text(company["PindahDB_Dari"]) != "";
        var previous = Date(company["dtStartingPeriod"]);
        var start = moved ? previous : settings.StartingPeriod.Date;
        var (from, to) = (settings.Dari.Date, settings.Sampai.Date);
        if (settings.Mundur is < 0 or > 36500 || settings.Maju is < 0 or > 36500) throw new PurchaseRejectedException("Jumlah hari tidak wajar.");
        if (start.Year is < 1990 or > 2100) throw new PurchaseRejectedException("Starting Period tidak wajar.");
        if (!moved && Text(company["SettingLain"]).Contains("|bPakaiCabang|"))
            throw new PurchaseRejectedException("Setting Periode untuk perusahaan bercabang belum didukung di web.");

        if (!moved && !confirmed)
        {
            var earlier = await work.Row("""
                SELECT MIN(TglForm) TglForm FROM tbju
                WHERE NoForm NOT LIKE '%HISTBALANCE--' AND TglForm<@mulai AND MID(NoForm,1,3)<>'SA/'
                """, new() { ["mulai"] = start });
            if (earlier!["TglForm"] is not DBNull) return new(Date(earlier["TglForm"]));
        }

        if (settings.Otomatis)
        {
            var lastDate = await LastTransactionAsync(work);
            (from, to) = (lastDate.AddDays(-settings.Mundur), lastDate.AddDays(settings.Maju));
        }
        if (to < from) throw new PurchaseRejectedException("Periode transaksi: tanggal sampai sebelum tanggal dari.");

        await work.Run("""
            UPDATE tbumum SET bPeriodeTransaksiOtomatis=@otomatis, PeriodeTransaksiOtomatis_MundurHari=@mundur,
                   PeriodeTransaksiOtomatis_MajuHari=@maju, dtStartingPeriod=@mulai, dtTransaksiDari=@dari, dtTransaksiSampai=@sampai
            """,
            new() { ["otomatis"] = settings.Otomatis ? "1" : "0", ["mundur"] = settings.Mundur, ["maju"] = settings.Maju, ["mulai"] = start, ["dari"] = from, ["sampai"] = to });

        static string Day(DateTime value) => value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        await work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, 'Setting Periode', '', 'PERSIAPAN', CURDATE(), CURTIME(), @awal, @akhir)
            """,
            new()
            {
                ["user"] = userId, ["komputer"] = workstation,
                ["awal"] = $"{Day(previous)}|{Day(Date(company["dtTransaksiDari"]))}|{Day(Date(company["dtTransaksiSampai"]))}",
                ["akhir"] = $"{Day(start)}|{Day(from)}|{Day(to)}",
            });

        if (!moved)
        {
            if (start != previous)
            {
                await work.Run("UPDATE tbju SET TglForm=@mulai WHERE NoForm LIKE '%HISTBALANCE--'", new() { ["mulai"] = start });
                await LegacyMySqlAssetWriter.RepostDepreciationAsync(work, start);
            }

            company["dtStartingPeriod"] = start;
            await LegacyMySqlAssetWriter.OpeningJournalAsync(work, company);
        }

        await work.CommitAsync();
        return new((DateTime?)null);
    }

    private static DateTime Date(object value) => value is DBNull ? DateTime.Today : Convert.ToDateTime(value, CultureInfo.InvariantCulture).Date;
    private static string Text(object value) => value is DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    private static int Whole(object value) => value is DBNull ? 0 : Convert.ToInt32(value, CultureInfo.InvariantCulture);
}

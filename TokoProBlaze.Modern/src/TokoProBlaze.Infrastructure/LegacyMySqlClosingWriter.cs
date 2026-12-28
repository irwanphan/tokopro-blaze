using System.Globalization;
using TokoProBlaze.Posting;

namespace TokoProBlaze.Infrastructure;

/// <summary>
/// Posting Tutup Buku seperti frmTutupBuku TokoPro: periksa, posting ulang satu bulan, lalu kunci.
/// Posting ulang tidak satu transaksi (tiap dokumen di-commit sendiri, sama dengan desktop); kalau gagal di tengah,
/// bulan tetap terbuka dan tutup bukunya diulang.
/// </summary>
public sealed class LegacyMySqlClosingWriter(string connectionString)
{
    private static readonly SemaphoreSlim Running = new(1, 1);

    public async Task CloseAsync(int year, int month, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        Require(await Running.WaitAsync(0, cancellationToken), "Tutup buku lain sedang berjalan.");
        try
        {
            await RunAsync(year, month, userId, workstation, cancellationToken);
        }
        finally
        {
            Running.Release();
        }
    }

    /// <summary>Buka kembali bulan yang sudah tutup. Hanya mencabut kunci; jurnal dan HPP tidak diubah.</summary>
    public async Task CancelAsync(int year, int month, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        var first = new DateOnly(year, month, 1);
        var name = first.ToString("MMMM yyyy", CultureInfo.GetCultureInfo("id-ID"));
        var args = new Dictionary<string, object?>
        {
            ["periode"] = first.ToString("yyyyMM", CultureInfo.InvariantCulture),
            ["dari"] = first.ToDateTime(TimeOnly.MinValue),
        };
        Require(await Running.WaitAsync(0, cancellationToken), "Tutup buku lain sedang berjalan.");
        try
        {
            await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
            var company = (await work.Rows("SELECT dtStartingPeriod FROM tbumum")).Single();
            var start = Convert.ToDateTime(company["dtStartingPeriod"], CultureInfo.InvariantCulture);
            Require(first >= new DateOnly(start.Year, start.Month, 1), "Periode sebelum awal pembukuan.");
            Require((await work.Rows("SELECT 1 FROM tbtutupbuku WHERE ThnBln=@periode AND TingkatTutup<>'0'", args)).Count == 1,
                $"{name} belum tutup buku.");
            Require((await work.Rows("SELECT 1 FROM tbtutupbuku WHERE ThnBln>@periode AND TingkatTutup<>'0' LIMIT 1", args)).Count == 0,
                $"Tidak dapat membatalkan {name}. Ada periode sesudahnya yang sudah tutup buku.");

            await work.Run("UPDATE tbtutupbuku SET TingkatTutup='0' WHERE ThnBln=@periode", args);
            await work.Run("""
                INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
                VALUES (@user, @komputer, 'Batal (Tutup Buku)', '', 'POSTING', CURDATE(), CURTIME(), @awal, '')
                """, new() { ["user"] = userId, ["komputer"] = workstation, ["awal"] = name });
            for (var day = first; day.Month == month; day = day.AddDays(1))
            {
                await work.Run("INSERT INTO tbtutupharian (Tgl, TingkatTutup) VALUES (@tgl,'0') ON DUPLICATE KEY UPDATE TingkatTutup='0'",
                    new() { ["tgl"] = day.ToDateTime(TimeOnly.MinValue) });
            }
            // TokoPro juga membuka semua hari sesudah bulan itu.
            await work.Run("UPDATE tbtutupharian SET TingkatTutup='0' WHERE Tgl>=@dari", args);
            await work.CommitAsync();
        }
        finally
        {
            Running.Release();
        }
    }

    public Task<int> CountNewAsync(CancellationToken cancellationToken = default) =>
        Posting(poster => poster.CountNew(connectionString), cancellationToken);

    /// <summary>Posting Transaksi Baru seperti frmPostingHarian TokoPro: menjurnal dokumen bulan terbuka yang belum berjurnal.</summary>
    public async Task<int> PostNewAsync(string userId, string workstation, CancellationToken cancellationToken = default)
    {
        Require(await Running.WaitAsync(0, cancellationToken), "Posting atau tutup buku lain sedang berjalan.");
        try
        {
            var count = await Posting(poster => poster.PostNew(connectionString), CancellationToken.None);
            if (count == 0) return 0;
            await using var work = await Work.OpenAsync(connectionString, "", CancellationToken.None);
            await work.Run("""
                INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
                VALUES (@user, @komputer, 'Posting Transaksi Baru', '', 'POSTING', CURDATE(), CURTIME(), '', '')
                """, new() { ["user"] = userId, ["komputer"] = workstation });
            await work.CommitAsync();
            return count;
        }
        finally
        {
            Running.Release();
        }
    }

    private static async Task<int> Posting(Func<PeriodPoster, int> action, CancellationToken cancellationToken)
    {
        try
        {
            return await Task.Run(() => action(new PeriodPoster()), cancellationToken);
        }
        catch (PostingException ex)
        {
            throw new PurchaseRejectedException(ex.Message);
        }
    }

    private async Task RunAsync(int year, int month, string userId, string workstation, CancellationToken cancellationToken)
    {
        var first = new DateOnly(year, month, 1);
        var period = first.ToString("yyyyMM", CultureInfo.InvariantCulture);
        var name = first.ToString("MMMM yyyy", CultureInfo.GetCultureInfo("id-ID"));
        var args = new Dictionary<string, object?>
        {
            ["periode"] = period, ["dari"] = first.ToDateTime(TimeOnly.MinValue),
            ["sampai"] = first.AddMonths(1).AddDays(-1).ToDateTime(TimeOnly.MinValue),
        };

        await using (var work = await Work.OpenAsync(connectionString, "", cancellationToken))
        {
            var company = (await work.Rows("SELECT dtStartingPeriod FROM tbumum")).Single();
            var start = Convert.ToDateTime(company["dtStartingPeriod"], CultureInfo.InvariantCulture);
            Require(first >= new DateOnly(start.Year, start.Month, 1), "Periode sebelum awal pembukuan.");
            Require((await work.Rows("SELECT 1 FROM tbtutupbuku WHERE ThnBln=@periode AND TingkatTutup<>'0'", args)).Count == 0,
                $"{name} sudah tutup buku.");
            Require((await work.Rows("SELECT 1 FROM tbtutupbuku WHERE ThnBln<@periode AND TingkatTutup='0' LIMIT 1", args)).Count == 0,
                $"Tidak dapat tutup buku {name}. Ada periode sebelumnya yang belum tutup buku.");

            // TokoPro membuang faktur POS pending yang kosong sebelum memeriksa.
            await work.Run("""
                DELETE FROM tbfakturjual WHERE Catatan='PENDING' AND TglForm<CURDATE()
                  AND NoForm NOT IN (SELECT i.NoForm FROM tbfakturjual_item i WHERE i.NoForm=tbfakturjual.NoForm)
                """);
            Require((await work.Rows("""
                SELECT NoForm FROM tbfakturjual WHERE Catatan='PENDING' AND TglForm BETWEEN @dari AND @sampai
                UNION ALL SELECT NoForm FROM tbreturjual WHERE Catatan='PENDING' AND TglForm BETWEEN @dari AND @sampai
                LIMIT 1
                """, args)).Count == 0, "Ada transaksi POS yang masih pending.");
            Require((await work.Rows("SELECT NoForm FROM tbterimabarang WHERE Status<>'P' AND TglForm BETWEEN @dari AND @sampai LIMIT 1", args)).Count == 0,
                "Ada transaksi Penerimaan Barang yang masih Menunggu.");
            await work.CommitAsync();
        }

        // Sesudah posting mulai, tidak dibatalkan walau browser ditutup.
        try
        {
            await Task.Run(() => new PeriodPoster().Repost(connectionString, year, month), CancellationToken.None);
        }
        catch (PostingException ex)
        {
            throw new PurchaseRejectedException(ex.Message);
        }

        await using (var work = await Work.OpenAsync(connectionString, "", CancellationToken.None))
        {
            await work.Run("INSERT INTO tbtutupbuku (ThnBln, TingkatTutup) VALUES (@periode,'1') ON DUPLICATE KEY UPDATE TingkatTutup='1'", args);
            foreach (var text in new[] { $"Posting Bulanan per {name}", name })
            {
                await work.Run("""
                    INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
                    VALUES (@user, @komputer, 'Posting Tutup Buku', '', 'POSTING', CURDATE(), CURTIME(), @awal, '')
                    """, new() { ["user"] = userId, ["komputer"] = workstation, ["awal"] = text });
            }
            for (var day = first; day.Month == month; day = day.AddDays(1))
            {
                await work.Run("INSERT INTO tbtutupharian (Tgl, TingkatTutup) VALUES (@tgl,'1') ON DUPLICATE KEY UPDATE TingkatTutup='1'",
                    new() { ["tgl"] = day.ToDateTime(TimeOnly.MinValue) });
            }
            await work.CommitAsync();
        }
    }

    private static void Require(bool ok, string message)
    {
        if (!ok) throw new PurchaseRejectedException(message);
    }
}

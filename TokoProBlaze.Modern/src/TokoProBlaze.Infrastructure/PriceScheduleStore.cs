using System.Globalization;
using System.Text.Json;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

/// <param name="Hasil">Ringkasan penerapan, atau pesan gagal yang akan dicoba lagi.</param>
public sealed record PriceScheduleEntry(DateOnly Tanggal, string Oleh, DateTime Diunggah, DateTime? Diterapkan, string Hasil);
public sealed record PriceScheduleList(DateOnly HariIni, bool BolehUbah, List<PriceScheduleEntry> Jadwal);
public sealed record PriceScheduleRequest(DateOnly Tanggal, byte[] Isi, bool Simpan);

/// <summary>
/// Update Harga Terjadwal. Desktop menyimpan file {database}_{tanggal}.xlsx di komputer masing-masing
/// dan menerapkannya saat aplikasi dibuka; di web file disimpan di server dan diterapkan oleh server.
/// </summary>
public sealed class PriceScheduleStore(string folder, string connectionString)
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private string Prefix => new MySqlConnectionStringBuilder(connectionString).Database + "_";
    private string FilePath(DateOnly date) => Path.Combine(folder, $"{Prefix}{date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}.xlsx");
    private static string MetaPath(string file) => Path.ChangeExtension(file, ".json");

    public async Task<PriceScheduleList> ListAsync(string userId, CancellationToken cancellationToken = default)
    {
        var (today, canEdit) = await ContextAsync(userId, cancellationToken);
        var entries = Entries().OrderByDescending(e => e.Tanggal).Take(50).ToList();
        return new PriceScheduleList(today, canEdit, entries);
    }

    /// <summary>Selalu diperiksa dulu lewat pratinjau import; hanya disimpan kalau <c>Simpan</c>.</summary>
    public async Task<PriceImportResult> AddAsync(PriceScheduleRequest request, string userId, CancellationToken cancellationToken = default)
    {
        var (today, _) = await ContextAsync(userId, cancellationToken);
        if (request.Tanggal < today) throw new PurchaseRejectedException("Tanggal sudah lewat.");
        var preview = await new LegacyMySqlPriceList(connectionString)
            .ImportAsync(new PriceImportRequest(request.Isi, "Sheet1", false), userId, cancellationToken);
        if (!preview.Baris.Any(r => r.Masalah is null)) throw new PurchaseRejectedException("Tidak ada satu pun baris yang bisa diterapkan.");
        if (!request.Simpan) return preview;

        await gate.WaitAsync(cancellationToken);
        try
        {
            Directory.CreateDirectory(folder);
            var file = FilePath(request.Tanggal);
            await File.WriteAllBytesAsync(file, request.Isi, cancellationToken);
            Write(file, new PriceScheduleEntry(request.Tanggal, userId, DateTime.Now, null, ""));
        }
        finally
        {
            gate.Release();
        }
        return preview with { Tersimpan = true };
    }

    public async Task DeleteAsync(DateOnly date, string userId, CancellationToken cancellationToken = default)
    {
        var (_, canEdit) = await ContextAsync(userId, cancellationToken);
        if (!canEdit) throw new PurchaseRejectedException("User ini tidak berhak mengubah harga jual.");
        await gate.WaitAsync(cancellationToken);
        try
        {
            var file = FilePath(date);
            File.Delete(MetaPath(file));
            File.Delete(file);
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>Menerapkan file yang jatuh tempo, urut tanggal. Berhenti di yang gagal supaya urutannya terjaga.</summary>
    public async Task<int> RunDueAsync(CancellationToken cancellationToken = default)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            var pending = Entries().Where(e => e.Diterapkan is null).OrderBy(e => e.Tanggal).ToList();
            if (pending.Count == 0) return 0;
            var today = await TodayAsync(cancellationToken);
            var applied = 0;
            foreach (var entry in pending.Where(e => e.Tanggal <= today))
            {
                var file = FilePath(entry.Tanggal);
                try
                {
                    var bytes = await File.ReadAllBytesAsync(file, cancellationToken);
                    var result = await new LegacyMySqlPriceList(connectionString).ImportScheduledAsync(bytes, cancellationToken);
                    var skipped = result.Baris.Count(r => r.Masalah is not null);
                    Write(file, entry with { Diterapkan = DateTime.Now, Hasil = $"{result.Baris.Count - skipped} baris diterapkan, {skipped} dilewati" });
                    applied++;
                }
                catch (Exception ex) when (ex is PurchaseRejectedException or MySqlException or IOException)
                {
                    Write(file, entry with { Hasil = $"Gagal: {ex.Message}" });
                    break;
                }
            }
            return applied;
        }
        finally
        {
            gate.Release();
        }
    }

    private IEnumerable<PriceScheduleEntry> Entries()
    {
        if (!Directory.Exists(folder)) yield break;
        foreach (var file in Directory.GetFiles(folder, Prefix + "*.xlsx"))
        {
            // Nama harus persis {database}_{tanggal}, supaya database lain yang namanya mirip tidak ikut.
            if (!DateOnly.TryParseExact(Path.GetFileNameWithoutExtension(file)[Prefix.Length..], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)) continue;
            if (!File.Exists(MetaPath(file))) continue;
            if (JsonSerializer.Deserialize<PriceScheduleEntry>(File.ReadAllText(MetaPath(file))) is { } entry) yield return entry;
        }
    }

    private static void Write(string file, PriceScheduleEntry entry) => File.WriteAllText(MetaPath(file), JsonSerializer.Serialize(entry));

    private async Task<DateOnly> TodayAsync(CancellationToken cancellationToken)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var row = await work.Row("SELECT DATE_FORMAT(CURDATE(), '%Y-%m-%d') Hari");
        return DateOnly.ParseExact(Convert.ToString(row!["Hari"], CultureInfo.InvariantCulture)!, "yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    private async Task<(DateOnly Today, bool CanEdit)> ContextAsync(string userId, CancellationToken cancellationToken)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var user = await work.Row("SELECT IFNULL(HakAkses,'') Hak FROM tbuser WHERE IDUser=@user", new() { ["user"] = userId })
            ?? throw new PurchaseRejectedException("User tidak ditemukan.");
        return (await TodayAsync(cancellationToken), Convert.ToString(user["Hak"], CultureInfo.InvariantCulture)!.Contains("|LL_SETHARGAJUAL|"));
    }
}

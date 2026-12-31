using System.Diagnostics;
using System.Globalization;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

public sealed record BackupFile(string Name, long Size, DateTime Time);

public sealed record BackupStatus(bool Running, string File, long Size, string Result, string Error, bool DesktopEncrypts, List<BackupFile> Files);

/// <summary>Menu Database → Backup TokoPro: mysqldump --routines ke folder di server API. Hanya satu proses sekaligus.</summary>
public sealed class BackupJob(string connectionString, string folder, string? dumpPath)
{
    private readonly object gate = new();
    private bool running;
    private string file = "", result = "", error = "";

    public async Task<BackupStatus> StatusAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var company = await Company(work);
        var files = Directory.Exists(folder)
            ? new DirectoryInfo(folder).GetFiles().Where(f => !f.Name.EndsWith(".tmp"))
                .OrderByDescending(f => f.LastWriteTime).Select(f => new BackupFile(f.Name, f.Length, f.LastWriteTime)).ToList()
            : [];
        lock (gate)
        {
            var partial = new FileInfo(Path.Combine(folder, file + ".tmp"));
            return new(running, file, running && partial.Exists ? partial.Length : 0, result, error,
                company.Setting.Contains("|EnkripBackup|", StringComparison.Ordinal), files);
        }
    }

    public async Task StartAsync(string userId, string workstation, CancellationToken cancellationToken = default)
    {
        lock (gate)
        {
            if (running) throw new PurchaseRejectedException("Backup sedang berjalan.");
            (running, file, result, error) = (true, "", "", "");
        }

        try
        {
            await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
            var (name, _) = await Company(work);
            var tool = Tool();
            // Dicatat sebelum dump, seperti desktop, supaya catatannya ikut di file backup.
            await work.Run("""
                INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
                VALUES (@user, @komputer, 'Backup Database', '', 'BACKUP', CURDATE(), CURTIME(), @awal, '')
                """, new() { ["user"] = userId, ["komputer"] = workstation, ["awal"] = name });
            // Tanpa mengunci tabel hanya aman bila semuanya InnoDB.
            var others = Convert.ToInt32((await work.Row(
                "SELECT COUNT(*) n FROM information_schema.tables WHERE table_schema=DATABASE() AND table_type='BASE TABLE' AND engine<>'InnoDB'"))!["n"],
                CultureInfo.InvariantCulture);
            await work.CommitAsync();

            lock (gate) file = name;
            _ = Task.Run(() => Run(tool, name, others == 0), CancellationToken.None);
        }
        catch
        {
            lock (gate) running = false;
            throw;
        }
    }

    /// <summary>Path file backup untuk diunduh; hanya nama yang ada di daftar.</summary>
    public string? PathOf(string name)
    {
        var path = Path.Combine(folder, Path.GetFileName(name));
        return name == Path.GetFileName(name) && !name.EndsWith(".tmp") && File.Exists(path) ? Path.GetFullPath(path) : null;
    }

    private static async Task<(string Name, string Setting)> Company(Work work)
    {
        var row = await work.Row("SELECT NamaPerusahaan, EkstensiBackup, SettingLain FROM tbumum LIMIT 1");
        var company = (Convert.ToString(row!["NamaPerusahaan"], CultureInfo.InvariantCulture) ?? "").Replace("/", "").Replace("  ", " ");
        var extension = Convert.ToString(row["EkstensiBackup"], CultureInfo.InvariantCulture) ?? "";
        var name = $"{company} [{DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}]{(extension == "" ? ".sql" : extension)}";
        name = string.Concat(name.Split(Path.GetInvalidFileNameChars()));
        return (name, Convert.ToString(row["SettingLain"], CultureInfo.InvariantCulture) ?? "");
    }

    private string Tool()
    {
        if (!string.IsNullOrWhiteSpace(dumpPath)) return dumpPath;
        // mysqldump 9 tidak bisa membaca MySQL 5.5; yang 5.7 bawaan MAMP didahulukan bila ada.
        const string mamp = "/Applications/MAMP/Library/bin/mysql57/bin/mysqldump";
        return File.Exists(mamp) ? mamp : "mysqldump";
    }

    private async Task Run(string tool, string name, bool singleTransaction)
    {
        var target = Path.Combine(folder, name);
        var partial = target + ".tmp";
        try
        {
            Directory.CreateDirectory(folder);
            var builder = new MySqlConnectionStringBuilder(connectionString);
            var start = new ProcessStartInfo(tool) { RedirectStandardError = true, UseShellExecute = false };
            foreach (var argument in new[]
            {
                $"--host={builder.Server}", $"--port={builder.Port}", $"--user={builder.UserID}",
                "--routines", $"--result-file={partial}",
            }) start.ArgumentList.Add(argument);
            if (singleTransaction) start.ArgumentList.Add("--single-transaction");
            start.ArgumentList.Add(builder.Database);
            // Lewat environment supaya password tidak terlihat di daftar proses.
            start.Environment["MYSQL_PWD"] = builder.Password;

            using var process = Process.Start(start)!;
            var messages = await process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();
            if (process.ExitCode != 0)
                throw new InvalidOperationException($"mysqldump gagal (kode {process.ExitCode}). {messages.Trim()}");

            File.Move(partial, target, overwrite: true);
            lock (gate) result = $"Backup selesai: {name}";
        }
        catch (Exception ex)
        {
            File.Delete(partial);
            lock (gate) error = $"{ex.Message} Lokasi mysqldump bisa diatur di Backup:MysqlDump pada konfigurasi API.";
        }
        finally
        {
            lock (gate) running = false;
        }
    }
}

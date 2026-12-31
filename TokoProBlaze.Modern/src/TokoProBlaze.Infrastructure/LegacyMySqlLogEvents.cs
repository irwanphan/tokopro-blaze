using System.Globalization;

namespace TokoProBlaze.Infrastructure;

public sealed record LogEntry(DateTime TglLog, TimeSpan WktLog, string TipeLog, string Workstation, string IdUser,
    string TipeForm, string NoForm, string TglForm, string Awal, string Akhir);

public sealed record LogItem(string Kode, string Nama, string Qty, string Satuan);

/// <summary>Menu "Log Events" TokoPro; query dari Lap_LogEvents bawaan.</summary>
public sealed class LegacyMySqlLogEvents(string connectionString)
{
    public const int MaxRows = 5000;

    public async Task<List<LogEntry>> ListAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.RowsFirstColumn($"""
            SELECT IF(INSTR(NoForm,' [20')>0, TRIM(MID(NoForm,1,INSTR(NoForm,' [20'))), NoForm) NoForm,
                   IF(INSTR(NoForm,' [20')>0, TRIM(CONCAT(
                       MID(MID(NoForm,INSTR(NoForm,' [20')+2),9,2),'/',
                       MID(MID(NoForm,INSTR(NoForm,' [20')+2),6,2),'/',
                       MID(MID(NoForm,INSTR(NoForm,' [20')+2),1,4))), '') TglForm,
                   tblog.*
            FROM tblog
            WHERE TglLog>=@dari AND TglLog<=@sampai AND TipeLog<>'PERIKSA'
            ORDER BY TglLog DESC, WktLog DESC
            LIMIT {MaxRows}
            """, Range(from, to));

        static string Text(object value) => value is DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
        return rows.Select(r => new LogEntry(
            Convert.ToDateTime(r["TglLog"], CultureInfo.InvariantCulture), r["WktLog"] is TimeSpan time ? time : default,
            Text(r["TipeLog"]), Text(r["Workstation"]), Text(r["IDUser"]), Text(r["TipeForm"]), Text(r["NoForm"]),
            Text(r["TglForm"]), Text(r["Awal"]), Text(r["Akhir"]))).ToList();
    }

    /// <summary>Isi "&lt;item&gt;KODE=QTY SATUAN;...&lt;/item&gt;" dari log faktur yang dihapus.</summary>
    public async Task<List<LogItem>> ItemsAsync(string awal, CancellationToken cancellationToken = default)
    {
        var start = awal.IndexOf("<item>", StringComparison.Ordinal);
        var end = awal.IndexOf("</item>", StringComparison.Ordinal);
        var items = new List<LogItem>();
        if (start < 0 || end < start) return items;

        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        foreach (var part in awal[(start + 6)..end].Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var equals = part.IndexOf('=');
            if (equals < 0) continue;
            var code = part[..equals];
            var amount = part[(equals + 1)..].Split(' ', 2);
            var product = await work.Row("SELECT Nama FROM tbbarang WHERE Kode=@kode", new() { ["kode"] = code });
            items.Add(new LogItem(code, product?["Nama"] as string ?? "", amount[0], amount.Length > 1 ? amount[1] : ""));
        }

        return items;
    }

    /// <summary>Seperti tombol "Hapus Log": baris PERIKSA dibiarkan, dan penghapusannya sendiri dicatat.</summary>
    public async Task<int> DeleteAsync(DateTime from, DateTime to, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        var values = Range(from, to);
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var count = Convert.ToInt32((await work.Row(
            "SELECT COUNT(*) n FROM tblog WHERE TglLog>=@dari AND TglLog<=@sampai AND TipeLog<>'PERIKSA'", values))!["n"], CultureInfo.InvariantCulture);
        await work.Run("DELETE FROM tblog WHERE TglLog>=@dari AND TglLog<=@sampai AND TipeLog<>'PERIKSA'", values);
        await work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, 'Log Events', '', 'HAPUS', CURDATE(), CURTIME(), @awal, '')
            """, new() { ["user"] = userId, ["komputer"] = workstation, ["awal"] = $"Hapus Log {values["dari"]} sd {values["sampai"]}" });
        await work.CommitAsync();
        return count;
    }

    private static Dictionary<string, object?> Range(DateTime from, DateTime to)
    {
        if (to.Date < from.Date) throw new PurchaseRejectedException("Tanggal sampai sebelum tanggal dari.");
        static string Day(DateTime value) => value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return new() { ["dari"] = Day(from), ["sampai"] = Day(to) };
    }
}

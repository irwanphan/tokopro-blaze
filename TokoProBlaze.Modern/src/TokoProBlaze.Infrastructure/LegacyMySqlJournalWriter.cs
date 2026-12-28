using System.Globalization;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

public sealed record JournalLine(string KodeAkun, string Keterangan, decimal Debet, decimal Kredit);
public sealed record JournalDraft(string NoForm, DateTime TglForm, string Catatan, List<JournalLine> Items);
/// <param name="Otomatis">Jurnal hasil transaksi; hanya bisa dilihat.</param>
public sealed record StoredJournal(JournalDraft Draft, bool Otomatis, int Versi);
public sealed record JournalRow(string NoForm, DateTime TglForm, decimal Total, string Catatan, bool Otomatis);
public sealed record JournalAccount(string Kode, string Nama);

/// <summary>
/// Jurnal Umum manual seperti frmJurnalUmum TokoPro. Seperti desktop, jurnal manual satu mata uang hanya mengisi DebetIDR/KreditIDR;
/// kolom Debet/Kredit (mata uang asing) tetap nol. Awalan nomor tambahan, cabang, dan divisi belum didukung.
/// </summary>
public sealed class LegacyMySqlJournalWriter(string connectionString)
{
    private const string ChangedByOther = "Jurnal sudah diubah atau dihapus user lain. Buka ulang.";
    private const string LogType = "Jurnal Umum";

    public async Task<string> NextNumberAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var prefix = "JU/" + date.ToString("yy/MM/", CultureInfo.InvariantCulture);
        await using var work = await Work.OpenAsync(connectionString, prefix, cancellationToken);
        var row = await work.Row("SELECT IFNULL(MAX(CAST(SUBSTRING(NoForm, 10) AS UNSIGNED)), 0) N FROM tbju WHERE NoForm LIKE CONCAT(@noForm,'%')");
        return prefix + (Number(row!["N"]) + 1).ToString("000000", CultureInfo.InvariantCulture);
    }

    public async Task<List<JournalAccount>> AccountsAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        return (await work.Rows("SELECT Kode, Nama FROM tbakun WHERE IFNULL(bMaster,'0')='0' ORDER BY Kode"))
            .Select(r => new JournalAccount(Text(r["Kode"]), Text(r["Nama"]))).ToList();
    }

    public async Task<List<JournalRow>> ListAsync(DateTime from, DateTime to, bool automatic, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var filter = automatic ? "" : "AND IFNULL(bAuto,'0')='0'";
        var rows = await work.Rows($"""
            SELECT NoForm, TglForm, IFNULL(TotalDebetIDR,0) Total, IFNULL(Catatan,'') Catatan, IFNULL(bAuto,'0') Otomatis
            FROM tbju WHERE TglForm BETWEEN @from AND @to {filter} ORDER BY TglForm DESC, NoForm DESC LIMIT 5000
            """, new() { ["from"] = from.Date, ["to"] = to.Date });
        return rows.Select(r => new JournalRow(Text(r["NoForm"]), Date(r["TglForm"]), Number(r["Total"]), Text(r["Catatan"]), Text(r["Otomatis"]) == "1")).ToList();
    }

    public async Task<StoredJournal> LoadAsync(string noForm, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var header = await work.Row("SELECT * FROM tbju WHERE NoForm=@noForm")
            ?? throw new PurchaseRejectedException("Jurnal tidak ditemukan.");
        var automatic = Text(header["bAuto"]) == "1";
        // Keterangan jurnal otomatis disusun oleh fungsi database, seperti di TokoPro.
        var note = automatic ? "JU_KET(NoForm, Keterangan)" : "IFNULL(Keterangan,'')";
        var items = await work.Rows($"SELECT KodeAkun, {note} Keterangan, DebetIDR, KreditIDR FROM tbju_item WHERE NoForm=@noForm ORDER BY NoItem");
        return new StoredJournal(new JournalDraft(noForm, Date(header["TglForm"]), Text(header["Catatan"]),
            items.Select(i => new JournalLine(Text(i["KodeAkun"]), Text(i["Keterangan"]), Number(i["DebetIDR"]), Number(i["KreditIDR"]))).ToList()),
            automatic, await VersionAsync(work));
    }

    /// <param name="versi">Null untuk jurnal baru.</param>
    public async Task SaveAsync(JournalDraft draft, int? versi, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var work = await Work.OpenAsync(connectionString, draft.NoForm, cancellationToken);
            await RunAsync(work, draft, versi, userId, workstation);
            await work.CommitAsync();
        }
        catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            throw new PurchaseRejectedException($"No Form '{draft.NoForm}' sudah digunakan.");
        }
    }

    public async Task DeleteAsync(string noForm, int versi, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var header = await ReadManualAsync(work);
        Require(await VersionAsync(work) == versi, ChangedByOther);
        var date = Date(header["TglForm"]);
        await RequireOpenPeriodAsync(work, date);

        await work.Run("DELETE FROM tbju_item WHERE NoForm=@noForm");
        await work.Run("DELETE FROM tbju WHERE NoForm=@noForm");
        // Versi negatif menandai transaksi yang sudah dihapus.
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('JU', @noForm, -1) ON DUPLICATE KEY UPDATE Versi=-(ABS(Versi)+1)");
        await LogAsync(work, userId, workstation, "HAPUS", date, Totals(header), "");
        await work.CommitAsync();
    }

    private static async Task RunAsync(Work work, JournalDraft draft, int? versi, string userId, string workstation)
    {
        var date = draft.TglForm.Date;
        Require(draft.NoForm.StartsWith("JU/", StringComparison.Ordinal) && draft.NoForm.Length is > 3 and <= 100, "No Form harus diawali JU/.");
        Require(draft.Catatan.Length <= 255, "Catatan paling banyak 255 huruf.");
        Require(draft.Items.Count > 0, "Kode Akun belum diisi.");
        foreach (var item in draft.Items)
        {
            Require(await work.Row("SELECT Kode FROM tbakun WHERE Kode=@kode AND IFNULL(bMaster,'0')='0'", new() { ["kode"] = item.KodeAkun }) is not null,
                $"Akun '{item.KodeAkun}' tidak bisa dipakai.");
            Require(item.Debet >= 0 && item.Kredit >= 0 && item.Debet == Math.Round(item.Debet, 2) && item.Kredit == Math.Round(item.Kredit, 2),
                "Debet dan kredit tidak boleh minus, paling banyak 2 desimal.");
            Require(item.Keterangan.Length <= 255, "Keterangan paling banyak 255 huruf.");
        }
        var debit = draft.Items.Sum(i => i.Debet);
        var credit = draft.Items.Sum(i => i.Kredit);
        Require(debit == credit, "Total Debet dan Kredit tidak seimbang.");
        Require(debit > 0, "Jumlah debet dan kredit belum diisi.");
        await RequireOpenPeriodAsync(work, date);

        var before = "";
        var previous = date;
        if (versi is null)
        {
            Require(await work.Row("SELECT NoForm FROM tbju WHERE NoForm=@noForm") is null, $"No Form '{draft.NoForm}' sudah digunakan.");
            await work.Run("INSERT INTO tbju (NoForm, TglForm, bCetak, bAuto) VALUES (@noForm, @tgl, '0', '0')",
                new() { ["noForm"] = draft.NoForm, ["tgl"] = date });
        }
        else
        {
            var header = await ReadManualAsync(work);
            Require(await VersionAsync(work) == versi, ChangedByOther);
            previous = Date(header["TglForm"]);
            await RequireOpenPeriodAsync(work, previous);
            // TokoPro menomori ulang jurnal yang dipindah bulan; di web belum didukung.
            Require(previous.Year == date.Year && previous.Month == date.Month, "Tanggal tidak bisa dipindah ke bulan lain. Hapus lalu buat jurnal baru.");
            before = Totals(header);
            await work.Run("DELETE FROM tbju_item WHERE NoForm=@noForm");
        }

        await work.Run("""
            UPDATE tbju SET TglForm=@tgl, NoPrefix='', TotalDebet=0, TotalKredit=0, TotalDebetIDR=@debet, TotalKreditIDR=@kredit,
              Catatan=@catatan, KursInfo='', bBedaMU='0'
            WHERE NoForm=@noForm
            """, new() { ["noForm"] = draft.NoForm, ["tgl"] = date, ["debet"] = debit, ["kredit"] = credit, ["catatan"] = draft.Catatan });
        for (var i = 0; i < draft.Items.Count; i++)
        {
            var item = draft.Items[i];
            await work.Run("""
                INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR)
                VALUES (@noForm, @no, @akun, @keterangan, 0, 0, @debet, @kredit)
                """,
                new()
                {
                    ["noForm"] = draft.NoForm, ["no"] = i + 1, ["akun"] = item.KodeAkun, ["keterangan"] = item.Keterangan,
                    ["debet"] = item.Debet, ["kredit"] = item.Kredit,
                });
        }
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('JU', @noForm, 1) ON DUPLICATE KEY UPDATE Versi=ABS(Versi)+1");

        var summary = $"{Amount(debit)}|{Amount(credit)}";
        if (versi is null) await LogAsync(work, userId, workstation, "BARU", date, summary, "");
        else await LogAsync(work, userId, workstation, "UBAH", date, $"{draft.NoForm} [{Day(previous)}]|{before}", $"{draft.NoForm} [{Day(date)}]|{summary}");
    }

    private static async Task<Dictionary<string, object>> ReadManualAsync(Work work)
    {
        var header = await work.Row("SELECT * FROM tbju WHERE NoForm=@noForm FOR UPDATE")
            ?? throw new PurchaseRejectedException("Jurnal tidak ditemukan.");
        Require(Text(header["bAuto"]) != "1", "Jurnal otomatis tidak bisa diubah atau dihapus.");
        Require(Text(header["NoForm"]).StartsWith("JU/", StringComparison.OrdinalIgnoreCase) && Text(header["NoPrefix"]) == "" && Text(header["bBedaMU"]) != "1",
            "Jurnal ini memakai fitur yang belum didukung; ubah atau hapus lewat TokoPro lama.");
        return header;
    }

    private static async Task<int> VersionAsync(Work work)
    {
        var row = await work.Row("SELECT Versi FROM tbversiform WHERE TipeForm='JU' AND NoForm=@noForm");
        return row is null ? 0 : (int)Number(row["Versi"]);
    }

    private static async Task RequireOpenPeriodAsync(Work work, DateTime date)
    {
        var company = await work.Row("SELECT dtStartingPeriod FROM tbumum LIMIT 1")
            ?? throw new PurchaseRejectedException("Pengaturan perusahaan tidak ditemukan.");
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, date);
    }

    private static string Totals(Dictionary<string, object> header) => $"{Amount(Number(header["TotalDebetIDR"]))}|{Amount(Number(header["TotalKreditIDR"]))}";

    private static Task LogAsync(Work work, string userId, string workstation, string type, DateTime date, string before, string after) =>
        work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, @form, CONCAT(@noForm,' [',DATE_FORMAT(@tanggal,'%Y-%m-%d'),']'), @tipe, CURDATE(), CURTIME(), @awal, @akhir)
            """,
            new() { ["user"] = userId, ["komputer"] = workstation, ["form"] = LogType, ["noForm"] = work.Parameters["noForm"], ["tanggal"] = date, ["tipe"] = type, ["awal"] = before, ["akhir"] = after });

    private static string Amount(decimal value) => value.ToString("#,##0", CultureInfo.GetCultureInfo("id-ID"));
    private static string Day(DateTime date) => date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
    private static string Text(object value) => value is DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    private static decimal Number(object value) => value is DBNull || Text(value) == "" ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
    private static DateTime Date(object value) => Convert.ToDateTime(value, CultureInfo.InvariantCulture).Date;

    private static void Require(bool ok, string message)
    {
        if (!ok) throw new PurchaseRejectedException(message);
    }
}

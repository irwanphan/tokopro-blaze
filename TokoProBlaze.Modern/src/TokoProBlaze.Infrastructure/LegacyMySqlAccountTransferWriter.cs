using System.Globalization;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

/// <param name="BiayaKirim">Biaya transfer di sisi pengirim, dibayar lewat <paramref name="ViaBiayaKirim"/>.</param>
/// <param name="BiayaTerima">Biaya di sisi penerima, dibayar lewat <paramref name="ViaBiayaTerima"/>.</param>
public sealed record AccountTransferDraft(
    string NoForm, DateTime TglForm, string Dari, string Tuju, decimal JumlahTransfer, decimal JumlahDiterima, string Catatan,
    decimal BiayaKirim = 0, string? AkunBiayaKirim = null, string? ViaBiayaKirim = null,
    string? AkunSelisih = null,
    decimal BiayaTerima = 0, string? AkunBiayaTerima = null, string? ViaBiayaTerima = null);
public sealed record StoredAccountTransfer(AccountTransferDraft Draft, int Versi);
public sealed record AccountTransferRow(string NoForm, DateTime TglForm, string Dari, string Tuju, decimal Transfer, decimal Diterima, decimal Biaya, string Catatan);
public sealed record AccountTransferAccounts(List<CashAccount> Kas, List<CashAccount> Biaya);

/// <summary>
/// Transfer Rekening (TR) antar rekening kas, termasuk jurnalnya seperti yang ditulis TokoPro saat simpan.
/// Mata uang asing dan pemisahan cabang (jurnal afiliasi) belum didukung.
/// </summary>
public sealed class LegacyMySqlAccountTransferWriter(string connectionString)
{
    private const string ChangedByOther = "Transaksi sudah diubah atau dihapus user lain. Buka ulang.";
    private const string LogType = "Transfer Rekening";
    private sealed record Posting(string Account, string Note, decimal Debit, decimal Credit);

    public async Task<AccountTransferAccounts> AccountsAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows("""
            SELECT Kode, Nama, IFNULL(bRekeningKas,'0') Kas, IF(KodeTipeAkun>='06','1','0') Biaya
            FROM tbakun WHERE IFNULL(bMaster,'0')='0' ORDER BY Kode
            """);
        static CashAccount Account(Dictionary<string, object> r) => new(Text(r["Kode"]), Text(r["Nama"]));
        return new AccountTransferAccounts(
            rows.Where(r => Flag(r["Kas"])).Select(Account).ToList(), rows.Where(r => Flag(r["Biaya"])).Select(Account).ToList());
    }

    public async Task<string> NextNumberAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var prefix = "TR/" + date.ToString("yy/MM/", CultureInfo.InvariantCulture);
        await using var work = await Work.OpenAsync(connectionString, prefix, cancellationToken);
        var row = await work.Row("SELECT IFNULL(MAX(CAST(SUBSTRING(NoForm, 10) AS UNSIGNED)), 0) N FROM tbtransferrek WHERE NoForm LIKE CONCAT(@noForm,'%')");
        return prefix + (Number(row!["N"]) + 1).ToString("000000", CultureInfo.InvariantCulture);
    }

    public async Task<List<AccountTransferRow>> ListAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        work.Parameters["from"] = from.Date;
        work.Parameters["to"] = to.Date;
        var rows = await work.Rows("""
            SELECT t.NoForm, t.TglForm, IFNULL(a.Nama, t.KodeAkunDari) Dari, IFNULL(b.Nama, t.KodeAkunTuju) Tuju,
              t.JumlahTransfer, t.JumlahDiterima, IFNULL(t.BiayaTransfer,0)+IFNULL(t.BiayaDiterima,0) Biaya, IFNULL(t.Catatan,'') Catatan
            FROM tbtransferrek t LEFT JOIN tbakun a ON a.Kode=t.KodeAkunDari LEFT JOIN tbakun b ON b.Kode=t.KodeAkunTuju
            WHERE t.TglForm BETWEEN @from AND @to ORDER BY t.TglForm DESC, t.NoForm DESC LIMIT 5000
            """);
        return rows.Select(r => new AccountTransferRow(Text(r["NoForm"]), Date(r["TglForm"]), Text(r["Dari"]), Text(r["Tuju"]),
            Number(r["JumlahTransfer"]), Number(r["JumlahDiterima"]), Number(r["Biaya"]), Text(r["Catatan"]))).ToList();
    }

    public async Task<StoredAccountTransfer> LoadAsync(string noForm, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (h, versi) = await ReadEditableAsync(work);
        static string? Optional(object value) => Text(value) == "" ? null : Text(value);
        return new StoredAccountTransfer(new AccountTransferDraft(
            noForm, Date(h["TglForm"]), Text(h["KodeAkunDari"]), Text(h["KodeAkunTuju"]),
            Number(h["JumlahTransfer"]), Number(h["JumlahDiterima"]), Text(h["Catatan"]),
            Number(h["BiayaTransfer"]), Optional(h["KodeAkunBiayaTransfer"]), Optional(h["KodeAkunVia_BiayaTransfer"]),
            Optional(h["KodeAkunPotongDiterima"]),
            Number(h["BiayaDiterima"]), Optional(h["KodeAkunBiayaDiterima"]), Optional(h["KodeAkunVia_BiayaDiterima"])), versi);
    }

    public Task SaveAsync(AccountTransferDraft draft, string userId, string workstation, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, null, cancellationToken);

    public Task UpdateAsync(AccountTransferDraft draft, int versi, string userId, string workstation, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, versi, cancellationToken);

    public async Task DeleteAsync(string noForm, int versi, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, stored) = await ReadEditableAsync(work);
        Require(stored == versi, ChangedByOther);
        var date = Date(header["TglForm"]);
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, await ReadCompanyAsync(work), date);

        var log = Summary(header);
        await DeleteJournalAsync(work);
        await work.Run("DELETE FROM tbtransferrek WHERE NoForm=@noForm");
        // Versi negatif menandai transaksi yang sudah dihapus.
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('TR', @noForm, -1) ON DUPLICATE KEY UPDATE Versi=-(ABS(Versi)+1)");
        await LogAsync(work, userId, workstation, "HAPUS", date, log, "");
        await work.CommitAsync();
    }

    private async Task WriteAsync(AccountTransferDraft draft, string userId, string workstation, int? versi, CancellationToken cancellationToken)
    {
        try
        {
            await using var work = await Work.OpenAsync(connectionString, draft.NoForm, cancellationToken);
            await RunAsync(work, draft, userId, workstation, versi);
            await work.CommitAsync();
        }
        catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            throw new PurchaseRejectedException($"No Form '{draft.NoForm}' sudah digunakan.");
        }
    }

    private static async Task RunAsync(Work work, AccountTransferDraft draft, string userId, string workstation, int? versi)
    {
        var date = draft.TglForm.Date;
        Require(draft.NoForm.Length > 0, "No Form belum diisi.");
        Require(draft.Dari.Length > 0, "Rekening Asal belum diisi.");
        Require(draft.Tuju.Length > 0, "Rekening Tujuan belum diisi.");
        Require(Valid(draft.JumlahTransfer) && draft.JumlahTransfer > 0, "Jumlah Transfer belum diisi.");
        Require(Valid(draft.JumlahDiterima) && draft.JumlahDiterima > 0, "Jumlah Diterima belum diisi.");
        Require(Valid(draft.BiayaKirim) && Valid(draft.BiayaTerima), "Biaya tidak boleh minus, paling banyak 2 desimal.");

        var difference = draft.JumlahTransfer - draft.JumlahDiterima;
        if (draft.BiayaKirim != 0)
        {
            Require(!string.IsNullOrEmpty(draft.AkunBiayaKirim), "Akun Biaya belum diisi.");
            Require(!string.IsNullOrEmpty(draft.ViaBiayaKirim), "Bayar Via belum diisi.");
        }
        Require(difference == 0 || !string.IsNullOrEmpty(draft.AkunSelisih), "Akun Pemotongan belum diisi.");
        if (draft.BiayaTerima != 0)
        {
            Require(!string.IsNullOrEmpty(draft.AkunBiayaTerima), "Akun Biaya belum diisi.");
            Require(!string.IsNullOrEmpty(draft.ViaBiayaTerima), "Bayar Via belum diisi.");
        }

        var company = await ReadCompanyAsync(work);
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, date);
        Require(!Text(company["SettingLain"]).Contains("|bPakaiCabang|"), "Pemisahan cabang belum didukung; simpan lewat TokoPro lama.");

        var names = new Dictionary<string, string>();
        foreach (var cash in new[] { draft.Dari, draft.Tuju, draft.ViaBiayaKirim, draft.ViaBiayaTerima })
        {
            if (string.IsNullOrEmpty(cash)) continue;
            var account = await work.Row("SELECT Nama, Init_KodeMU FROM tbakun WHERE Kode=@kode AND IFNULL(bMaster,'0')='0' AND bRekeningKas='1'", new() { ["kode"] = cash });
            Require(account is not null, $"Rekening '{cash}' tidak bisa dipakai.");
            Require(Text(account!["Init_KodeMU"]) == Text(company["KodeMU"]), "Rekening mata uang asing belum didukung.");
            names[cash] = Text(account["Nama"]);
        }
        foreach (var expense in new[] { draft.AkunBiayaKirim, draft.AkunSelisih, draft.AkunBiayaTerima })
        {
            if (string.IsNullOrEmpty(expense)) continue;
            Require(await work.Row("SELECT Kode FROM tbakun WHERE Kode=@kode AND IFNULL(bMaster,'0')='0' AND KodeTipeAkun>='06'", new() { ["kode"] = expense }) is not null,
                $"Akun '{expense}' tidak bisa dipakai.");
        }

        var beforeLog = "";
        if (versi is not null)
        {
            var (header, current) = await ReadEditableAsync(work);
            Require(current == versi, ChangedByOther);
            await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, Date(header["TglForm"]));
            beforeLog = $"{draft.NoForm} [{Day(Date(header["TglForm"]))}]|{Summary(header)}";
        }
        else
        {
            Require(await work.Row("SELECT NoForm FROM tbtransferrek WHERE NoForm=@noForm") is null, $"No Form '{draft.NoForm}' sudah digunakan.");
            await work.Run("INSERT INTO tbtransferrek (NoForm, TglForm, bCetak) VALUES (@noForm, @tgl, '0')",
                new() { ["noForm"] = draft.NoForm, ["tgl"] = date });
        }

        static string? Optional(string? value) => string.IsNullOrEmpty(value) ? null : value;
        await work.Run("""
            UPDATE tbtransferrek SET TglForm=@tgl, NoPrefix='', KodeAkunDari=@dari, JumlahTransfer=@transfer, Kurs=1,
              KodeAkunTuju=@tuju, JumlahDiterima=@diterima, KodeAkunBiayaTransfer=@akunKirim, BiayaTransfer=@biayaKirim,
              KodeAkunVia_BiayaTransfer=@viaKirim, KodeAkunPotongDiterima=@akunSelisih, PotongDiterima=@selisih,
              KodeAkunBiayaDiterima=@akunTerima, BiayaDiterima=@biayaTerima, KodeAkunVia_BiayaDiterima=@viaTerima,
              bTerimaLebih=@lebih, Catatan=@catatan
            WHERE NoForm=@noForm
            """,
            new()
            {
                ["noForm"] = draft.NoForm, ["tgl"] = date, ["dari"] = draft.Dari, ["transfer"] = draft.JumlahTransfer,
                ["tuju"] = draft.Tuju, ["diterima"] = draft.JumlahDiterima,
                ["akunKirim"] = Optional(draft.AkunBiayaKirim), ["biayaKirim"] = draft.BiayaKirim, ["viaKirim"] = Optional(draft.ViaBiayaKirim),
                ["akunSelisih"] = Optional(draft.AkunSelisih), ["selisih"] = Math.Abs(difference),
                ["akunTerima"] = Optional(draft.AkunBiayaTerima), ["biayaTerima"] = draft.BiayaTerima, ["viaTerima"] = Optional(draft.ViaBiayaTerima),
                ["lebih"] = difference >= 0 ? "0" : "1", ["catatan"] = draft.Catatan,
            });

        await WriteJournalAsync(work, draft, date, names);
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('TR', @noForm, 1) ON DUPLICATE KEY UPDATE Versi=ABS(Versi)+1");

        var summary = Summary((await work.Row("SELECT * FROM tbtransferrek WHERE NoForm=@noForm"))!);
        if (versi is null)
        {
            await LogAsync(work, userId, workstation, "BARU", date, summary, "");
            return;
        }

        // TokoPro membatalkan tanda Diperiksa setiap transfer diubah.
        await work.Run("DELETE FROM tblog WHERE TipeLog='PERIKSA' AND TipeForm='TR' AND NoForm=@noForm");
        await work.Run("DELETE FROM tbperiksa WHERE NoFormTR=@noForm");
        await LogAsync(work, userId, workstation, "UBAH", date, beforeLog, $"{draft.NoForm} [{Day(date)}]|{summary}");
    }

    /// <summary>Debet rekening tujuan, kredit rekening asal; selisih dan biaya masuk akun biaya masing-masing.</summary>
    private static async Task WriteJournalAsync(Work work, AccountTransferDraft draft, DateTime date, Dictionary<string, string> names)
    {
        await DeleteJournalAsync(work);
        var from = names[draft.Dari];
        var to = names[draft.Tuju];
        var difference = draft.JumlahTransfer - draft.JumlahDiterima;

        var lines = new List<Posting> { new(draft.Tuju, $"Transfer dari {from}", draft.JumlahDiterima, 0) };
        if (difference > 0) lines.Add(new(draft.AkunSelisih!, $"Pemotongan Transfer dari {from} ke {to}", difference, 0));
        if (difference < 0) lines.Add(new(draft.AkunSelisih!, $"Transfer Lebih dari {from} ke {to}", 0, -difference));
        lines.Add(new(draft.Dari, $"Transfer ke {to}", 0, draft.JumlahTransfer));

        var fee = $"Biaya Transfer dari {from} ke {to}";
        if (draft.BiayaKirim != 0)
        {
            lines.Add(new(draft.AkunBiayaKirim!, fee, draft.BiayaKirim, 0));
            lines.Add(new(draft.ViaBiayaKirim!, fee, 0, draft.BiayaKirim));
        }
        if (draft.BiayaTerima != 0)
        {
            lines.Add(new(draft.AkunBiayaTerima!, fee, draft.BiayaTerima, 0));
            lines.Add(new(draft.ViaBiayaTerima!, fee, 0, draft.BiayaTerima));
        }

        var journal = $"TR/{draft.NoForm}";
        var debit = lines.Sum(l => l.Debit);
        var credit = lines.Sum(l => l.Credit);
        await work.Run("""
            INSERT INTO tbju (NoForm, TglForm, TotalDebet, TotalKredit, TotalDebetIDR, TotalKreditIDR, bAuto)
            VALUES (@jurnal, @tglJurnal, @debet, @kredit, @debet, @kredit, '1')
            """, new() { ["jurnal"] = journal, ["tglJurnal"] = date, ["debet"] = debit, ["kredit"] = credit });
        for (var i = 0; i < lines.Count; i++)
        {
            await work.Run("""
                INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR)
                VALUES (@jurnal, @no, @akun, @keterangan, @debet, @kredit, @debet, @kredit)
                """,
                new()
                {
                    ["jurnal"] = journal, ["no"] = i + 1, ["akun"] = lines[i].Account, ["keterangan"] = lines[i].Note,
                    ["debet"] = lines[i].Debit, ["kredit"] = lines[i].Credit,
                });
        }
    }

    private static Task DeleteJournalAsync(Work work) => work.Run(
        "DELETE FROM tbju WHERE NoForm IN (@jurnal, CONCAT(@jurnal,'/K'), CONCAT(@jurnal,'/T'))",
        new() { ["jurnal"] = $"TR/{work.Parameters["noForm"]}" });

    private static async Task<(Dictionary<string, object> Header, int Versi)> ReadEditableAsync(Work work)
    {
        var header = await work.Row("SELECT * FROM tbtransferrek WHERE NoForm=@noForm FOR UPDATE")
            ?? throw new PurchaseRejectedException("Transaksi tidak ditemukan.");
        Require(Text(header["NoPrefix"]) == "" && Number(header["Kurs"]) == 1,
            "Transaksi ini memakai fitur yang belum didukung; ubah atau hapus lewat TokoPro lama.");

        var version = await work.Row("SELECT Versi FROM tbversiform WHERE TipeForm='TR' AND NoForm=@noForm");
        return (header, version is null ? 0 : (int)Number(version["Versi"]));
    }

    private static async Task<Dictionary<string, object>> ReadCompanyAsync(Work work) =>
        await work.Row("SELECT * FROM tbumum LIMIT 1") ?? throw new PurchaseRejectedException("Pengaturan perusahaan tidak ditemukan.");

    /// <summary>"asal to tujuan|dikirim|diterima" seperti yang dicatat TokoPro.</summary>
    private static string Summary(Dictionary<string, object> header)
    {
        var id = CultureInfo.GetCultureInfo("id-ID");
        return $"{Text(header["KodeAkunDari"])} to {Text(header["KodeAkunTuju"])}|{Number(header["JumlahTransfer"]).ToString("#,##0", id)}|{Number(header["JumlahDiterima"]).ToString("#,##0", id)}";
    }

    private static Task LogAsync(Work work, string userId, string workstation, string type, DateTime date, string before, string after) =>
        work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, @form, CONCAT(@noForm,' [',DATE_FORMAT(@tanggal,'%Y-%m-%d'),']'), @tipe, CURDATE(), CURTIME(), @awal, @akhir)
            """,
            new() { ["user"] = userId, ["komputer"] = workstation, ["form"] = LogType, ["noForm"] = work.Parameters["noForm"], ["tanggal"] = date, ["tipe"] = type, ["awal"] = before, ["akhir"] = after });

    private static bool Valid(decimal amount) => amount >= 0 && amount == Math.Round(amount, 2);
    private static string Day(DateTime date) => date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
    private static string Text(object value) => value is null or DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    private static decimal Number(object value) => value is null or DBNull ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
    private static DateTime Date(object value) => Convert.ToDateTime(value, CultureInfo.InvariantCulture);
    private static bool Flag(object value) => Text(value) == "1";
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new PurchaseRejectedException(message);
    }
}

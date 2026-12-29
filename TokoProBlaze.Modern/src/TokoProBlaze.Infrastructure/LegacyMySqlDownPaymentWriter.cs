using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

/// <param name="TipeDP">"C" uang muka dari pelanggan, "S" ke pemasok.</param>
public sealed record DownPaymentDraft(
    string NoForm, DateTime TglForm, string TipeDP, string KodePihak, string KodeAkunVia, decimal Jumlah, string Catatan);
/// <param name="Dipakai">Transaksi yang sudah memakai uang muka ini.</param>
/// <param name="Pesanan">Nomor pesanan asal uang muka.</param>
public sealed record StoredDownPayment(DownPaymentDraft Draft, string Dipakai, string Pesanan, bool LewatGiro, int Versi);
public sealed record DownPaymentRow(
    string NoForm, DateTime TglForm, string Tipe, string KodePihak, string NamaPihak, string Rekening, decimal Jumlah, string Dipakai, string Catatan);
public sealed record DownPaymentOptions(List<CashAccount> Kas, List<CashAccount> Pelanggan, List<CashAccount> Pemasok);

/// <summary>
/// Down Payment (DP) beserta jurnalnya seperti yang ditulis TokoPro saat simpan.
/// Pembayaran lewat giro, mata uang asing, proyek, dan cabang belum didukung.
/// </summary>
public sealed class LegacyMySqlDownPaymentWriter(string connectionString)
{
    private const string ChangedByOther = "Transaksi sudah diubah atau dihapus user lain. Buka ulang.";
    private const string LogType = "Down Payment";

    public async Task<DownPaymentOptions> OptionsAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        async Task<List<CashAccount>> Read(string sql) =>
            (await work.Rows(sql)).Select(r => new CashAccount(Text(r["Kode"]), Text(r["Nama"]))).ToList();
        return new DownPaymentOptions(
            await Read("SELECT Kode, Nama FROM tbakun WHERE IFNULL(bMaster,'0')='0' AND bRekeningKas='1' ORDER BY Kode"),
            await Read("SELECT Kode, Nama FROM tbpelanggan ORDER BY Nama"),
            await Read("SELECT Kode, Nama FROM tbpemasok ORDER BY Nama"));
    }

    public async Task<string> NextNumberAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var prefix = "DP/" + date.ToString("yy/MM/", CultureInfo.InvariantCulture);
        await using var work = await Work.OpenAsync(connectionString, prefix, cancellationToken);
        var row = await work.Row("SELECT IFNULL(MAX(CAST(SUBSTRING(NoForm, 10) AS UNSIGNED)), 0) N FROM tbdp WHERE NoForm LIKE CONCAT(@noForm,'%')");
        return prefix + (Number(row!["N"]) + 1).ToString("000000", CultureInfo.InvariantCulture);
    }

    public async Task<List<DownPaymentRow>> ListAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        work.Parameters["from"] = from.Date;
        work.Parameters["to"] = to.Date;
        var rows = await work.Rows("""
            SELECT d.NoForm, d.TglForm, IF(d.TipeDP='C','Pelanggan','Pemasok') Tipe,
              IFNULL(IF(d.TipeDP='C',d.KodePelanggan,d.KodePemasok),'') KodePihak,
              IFNULL(IF(d.TipeDP='C',c.Nama,s.Nama),'') NamaPihak, IFNULL(a.Nama,d.KodeAkunVia) Rekening,
              d.Jumlah, IFNULL(d.NoFormUseDP,'') Dipakai, IFNULL(d.Catatan,'') Catatan
            FROM tbdp d LEFT JOIN tbpelanggan c ON c.Kode=d.KodePelanggan LEFT JOIN tbpemasok s ON s.Kode=d.KodePemasok
              LEFT JOIN tbakun a ON a.Kode=d.KodeAkunVia
            WHERE d.TglForm BETWEEN @from AND @to ORDER BY d.TglForm DESC, d.NoForm DESC LIMIT 5000
            """);
        return rows.Select(r => new DownPaymentRow(Text(r["NoForm"]), Date(r["TglForm"]), Text(r["Tipe"]), Text(r["KodePihak"]),
            Text(r["NamaPihak"]), Text(r["Rekening"]), Number(r["Jumlah"]), Text(r["Dipakai"]), Text(r["Catatan"]))).ToList();
    }

    public async Task<StoredDownPayment> LoadAsync(string noForm, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (h, versi) = await ReadAsync(work);
        var type = Text(h["TipeDP"]);
        return new StoredDownPayment(
            new DownPaymentDraft(noForm, Date(h["TglForm"]), type, Text(type == "C" ? h["KodePelanggan"] : h["KodePemasok"]),
                Text(h["KodeAkunVia"]), Number(h["Jumlah"]), Text(h["Catatan"])),
            Text(h["NoFormUseDP"]), Text(type == "C" ? h["PJ_NoForm"] : h["PB_NoForm"]), await UsesGiroAsync(work, h), versi);
    }

    public Task SaveAsync(DownPaymentDraft draft, int? versi, string userId, string workstation, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, versi, userId, workstation, cancellationToken);

    private async Task WriteAsync(DownPaymentDraft draft, int? versi, string userId, string workstation, CancellationToken cancellationToken)
    {
        var date = draft.TglForm.Date;
        var customer = draft.TipeDP == "C";
        var party = customer ? "Pelanggan" : "Pemasok";
        Require(draft.NoForm.Length > 0, "No Form belum diisi.");
        Require(draft.TipeDP is "C" or "S", "Pilih pelanggan atau pemasok.");
        Require(draft.KodePihak.Length > 0, $"{party} belum diisi.");
        Require(draft.KodeAkunVia.Length > 0, "Rekening belum diisi.");
        Require(draft.Jumlah > 0 && draft.Jumlah == Math.Round(draft.Jumlah, 2), "Jumlah belum diisi.");

        await using var work = await Work.OpenAsync(connectionString, draft.NoForm, cancellationToken);
        var company = await ReadCompanyAsync(work);
        Require(!Text(company["SettingLain"]).Contains("|bPakaiCabang|") && !Text(company["SettingLain"]).Contains("|Proyek|"),
            "Pemisahan cabang / proyek belum didukung; simpan lewat TokoPro lama.");
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, date);

        var table = customer ? "tbpelanggan" : "tbpemasok";
        var who = await work.Row($"SELECT Nama, KodeAkunUangMuka FROM {table} WHERE Kode=@kode", new() { ["kode"] = draft.KodePihak })
            ?? throw new PurchaseRejectedException($"{party} tidak ditemukan.");
        var advance = Text(who["KodeAkunUangMuka"]);
        Require(advance != "", $"Akun uang muka {party.ToLowerInvariant()} ini belum diisi di data induk.");
        var account = await work.Row("SELECT Init_KodeMU FROM tbakun WHERE Kode=@kode AND IFNULL(bMaster,'0')='0' AND bRekeningKas='1'", new() { ["kode"] = draft.KodeAkunVia });
        Require(account is not null, $"Rekening '{draft.KodeAkunVia}' tidak bisa dipakai.");
        Require(Text(account!["Init_KodeMU"]) == Text(company["KodeMU"]), "Rekening mata uang asing belum didukung.");

        var before = "";
        if (versi is not null)
        {
            var (header, current) = await ReadAsync(work);
            Require(current == versi, ChangedByOther);
            await RequireEditableAsync(work, company, header, "ubah");
            var order = Text(header["TipeDP"] is var t && Text(t) == "C" ? header["PJ_NoForm"] : header["PB_NoForm"]);
            var oldParty = Text(Text(header["TipeDP"]) == "C" ? header["KodePelanggan"] : header["KodePemasok"]);
            Require(order == "" || (Text(header["TipeDP"]) == draft.TipeDP && oldParty == draft.KodePihak),
                $"Uang muka ini berasal dari pesanan {order}; {party.ToLowerInvariant()} tidak bisa diganti.");
            before = $"{draft.NoForm} [{Day(Date(header["TglForm"]))}]|{await SummaryAsync(work, header)}";
        }
        else
        {
            Require(await work.Row("SELECT NoForm FROM tbdp WHERE NoForm=@noForm") is null, $"No Form '{draft.NoForm}' sudah digunakan.");
            await work.Run("INSERT INTO tbdp (NoForm, TglForm, NoPrefix, bCetak, TipeFormUseDP, NoFormUseDP) VALUES (@noForm, @tgl, '', '0', '', '')",
                new() { ["noForm"] = draft.NoForm, ["tgl"] = date });
        }

        await work.Run("""
            UPDATE tbdp SET TglForm=@tgl, TipeDP=@tipe, KodePelanggan=@pelanggan, KodePemasok=@pemasok,
              KodeAkunVia=@via, KodeMU=@mu, Jumlah=@jumlah, Kurs=1, Catatan=@catatan
            WHERE NoForm=@noForm
            """,
            new()
            {
                ["noForm"] = draft.NoForm, ["tgl"] = date, ["tipe"] = draft.TipeDP,
                ["pelanggan"] = customer ? draft.KodePihak : null, ["pemasok"] = customer ? null : draft.KodePihak,
                ["via"] = draft.KodeAkunVia, ["mu"] = company["KodeMU"], ["jumlah"] = draft.Jumlah, ["catatan"] = draft.Catatan,
            });

        await WriteJournalAsync(work, draft, date, advance);

        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('DP', @noForm, 1) ON DUPLICATE KEY UPDATE Versi=ABS(Versi)+1");

        var summary = await SummaryAsync(work, (await work.Row("SELECT * FROM tbdp WHERE NoForm=@noForm"))!);
        await LogAsync(work, userId, workstation, versi is null ? "BARU" : "UBAH", date,
            versi is null ? summary : before, versi is null ? "" : $"{draft.NoForm} [{Day(date)}]|{summary}");

        try
        {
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
        var (header, stored) = await ReadAsync(work);
        Require(stored == versi, ChangedByOther);
        await RequireEditableAsync(work, await ReadCompanyAsync(work), header, "hapus");

        var log = await SummaryAsync(work, header);
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('DP/',@noForm)");
        await work.Run("DELETE FROM tbdp WHERE NoForm=@noForm");
        // Versi negatif menandai transaksi yang sudah dihapus.
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('DP', @noForm, -1) ON DUPLICATE KEY UPDATE Versi=-(ABS(Versi)+1)");
        await LogAsync(work, userId, workstation, "HAPUS", Date(header["TglForm"]), log, "");
        await work.CommitAsync();
    }

    private static async Task RequireEditableAsync(Work work, Dictionary<string, object> company, Dictionary<string, object> header, string action)
    {
        var used = Text(header["NoFormUseDP"]);
        Require(used == "", $"Tidak dapat {action} DP, sudah digunakan transaksi {used}.");
        Require(!await UsesGiroAsync(work, header), $"Uang muka lewat giro; {action} lewat TokoPro lama.");
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, Date(header["TglForm"]));
    }

    private static async Task<bool> UsesGiroAsync(Work work, Dictionary<string, object> header) =>
        await work.Row("SELECT NoForm FROM tbbg WHERE (TipeFormIN='DP' AND NoFormIN=@noForm) OR (TipeFormOUT='DP' AND NoFormOUT=@noForm) LIMIT 1") is not null
        || await work.Row("SELECT Kode FROM tbakun WHERE Kode=@kode AND bRekeningKas='1'", new() { ["kode"] = Text(header["KodeAkunVia"]) }) is null
        || Number(header["Kurs"]) != 1;

    /// <summary>Uang masuk dari pelanggan: kas pada uang muka. Ke pemasok: uang muka pada kas.</summary>
    private static async Task WriteJournalAsync(Work work, DownPaymentDraft draft, DateTime date, string advance)
    {
        var journal = $"DP/{draft.NoForm}";
        var customer = draft.TipeDP == "C";
        await work.Run("DELETE FROM tbju WHERE NoForm=@jurnal", new() { ["jurnal"] = journal });
        await work.Run("""
            INSERT INTO tbju (NoForm, TglForm, TotalDebet, TotalKredit, TotalDebetIDR, TotalKreditIDR, bAuto)
            VALUES (@jurnal, @tglJurnal, @jumlahJurnal, @jumlahJurnal, @jumlahJurnal, @jumlahJurnal, '1')
            """, new() { ["jurnal"] = journal, ["tglJurnal"] = date, ["jumlahJurnal"] = draft.Jumlah });
        const string item = """
            INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR)
            VALUES (@jurnal, @no, @akun, '', @debet, @kredit, @debet, @kredit)
            """;
        await work.Run(item, new() { ["jurnal"] = journal, ["no"] = 1, ["akun"] = customer ? draft.KodeAkunVia : advance, ["debet"] = draft.Jumlah, ["kredit"] = 0m });
        await work.Run(item, new() { ["jurnal"] = journal, ["no"] = 2, ["akun"] = customer ? advance : draft.KodeAkunVia, ["debet"] = 0m, ["kredit"] = draft.Jumlah });
    }

    private static async Task<(Dictionary<string, object> Header, int Versi)> ReadAsync(Work work)
    {
        var header = await work.Row("SELECT * FROM tbdp WHERE NoForm=@noForm FOR UPDATE")
            ?? throw new PurchaseRejectedException("Transaksi tidak ditemukan.");
        // Perubahan user lain dikenali dari isi barisnya, tidak bergantung pada tbversiform.
        var content = string.Join('\u001f', header.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => Convert.ToString(p.Value, CultureInfo.InvariantCulture)));
        return (header, BitConverter.ToInt32(SHA256.HashData(Encoding.UTF8.GetBytes(content))) & int.MaxValue);
    }

    private static async Task<Dictionary<string, object>> ReadCompanyAsync(Work work) =>
        await work.Row("SELECT * FROM tbumum LIMIT 1") ?? throw new PurchaseRejectedException("Pengaturan perusahaan tidak ditemukan.");

    /// <summary>"Pelanggan|nama|jumlah" seperti yang dicatat TokoPro.</summary>
    private static async Task<string> SummaryAsync(Work work, Dictionary<string, object> h)
    {
        var customer = Text(h["TipeDP"]) == "C";
        var row = await work.Row($"SELECT Nama FROM {(customer ? "tbpelanggan" : "tbpemasok")} WHERE Kode=@kode",
            new() { ["kode"] = Text(customer ? h["KodePelanggan"] : h["KodePemasok"]) });
        return $"{(customer ? "Pelanggan" : "Pemasok")}|{(row is null ? "" : Text(row["Nama"]))}|{Number(h["Jumlah"]).ToString("#,##0", CultureInfo.GetCultureInfo("id-ID"))}";
    }

    private static Task LogAsync(Work work, string userId, string workstation, string type, DateTime date, string before, string after) =>
        work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, @form, CONCAT(@noForm,' [',DATE_FORMAT(@tanggal,'%Y-%m-%d'),']'), @tipe, CURDATE(), CURTIME(), @awal, @akhir)
            """,
            new() { ["user"] = userId, ["komputer"] = workstation, ["form"] = LogType, ["noForm"] = work.Parameters["noForm"], ["tanggal"] = date, ["tipe"] = type, ["awal"] = before, ["akhir"] = after });

    private static string Day(DateTime date) => date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
    private static string Text(object value) => value is null or DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    private static decimal Number(object value) => value is null or DBNull ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
    private static DateTime Date(object value) => Convert.ToDateTime(value, CultureInfo.InvariantCulture);
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new PurchaseRejectedException(message);
    }
}

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

/// <param name="NoForm">Kosong untuk giro baru.</param>
/// <param name="KodeAkunDari">Rekening asal, kalau giro diterbitkan sendiri.</param>
/// <param name="KodeAkunTuju">Rekening tujuan pencairan.</param>
public sealed record GiroDraft(
    string NoForm, string NamaBank, string NoBG, decimal Jumlah, DateTime JatuhTempo, DateTime TglTerbit,
    string? KodeAkunDari, string? KodeAkunTuju, bool Kliring, DateTime TglKliring, bool Cair, DateTime TglCair, bool Tolak, string Catatan);
/// <param name="Asal">Transaksi yang menerima giro ini, mis. "LJ/26/000001"; kalau terisi, asal dan jumlah terkunci.</param>
/// <param name="Pakai">Transaksi yang mengeluarkan giro ini.</param>
public sealed record StoredGiro(GiroDraft Draft, string Dari, string Kepada, string Asal, string Pakai, bool GiroAwal, string Dilunasi, int Versi);
public sealed record GiroRow(
    string NoForm, string NamaBank, string NoBG, decimal Jumlah, DateTime JatuhTempo, DateTime TglTerbit, string Status, string Pemilik,
    string Dari, string Kepada, DateTime? TglKliring, DateTime? TglCair, string Ditolak, string Catatan, string Kliring, string Cair)
{
    public string BankGiro => $"{NamaBank} {NoBG}";
}

/// <summary>
/// Giro / Cek (tbbg) beserta jurnalnya seperti yang ditulis TokoPro dari Daftar Giro Cek.
/// Mata uang asing, cabang, dan Giro Awal belum didukung.
/// </summary>
public sealed class LegacyMySqlGiroWriter(string connectionString)
{
    private const string ChangedByOther = "Giro sudah diubah atau dihapus user lain. Buka ulang.";
    private const string LogType = "Giro Cek";

    public async Task<List<GiroRow>> ListAsync(bool byIssueDate, DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        work.Parameters["from"] = from.Date;
        work.Parameters["to"] = to.Date;
        var column = byIssueDate ? "TglTerbit" : "JatuhTempo";
        var rows = await work.Rows($"""
            SELECT NoForm, NamaBank, NoBG, Jumlah, JatuhTempo, TglTerbit,
              IF(TipeFormOUT<>'' OR KodeAkunTuju IS NOT NULL OR Kepada<>'','Giro Keluar','Giro Masuk') Status,
              IF(KodeAkunDari IS NOT NULL,'SENDIRI','CUSTOMER') Pemilik,
              REPLACE(IFNULL(Dari,''),'\r\n',': ') Dari, REPLACE(IFNULL(Kepada,''),'\r\n',': ') Kepada,
              IF(bKliring='1',TglKliring,NULL) TanggalKliring, IF(bCair='1',TglCair,NULL) TanggalCair, IF(bTolak='1','Ya','Tidak') Ditolak, IF(bKliring='1','Ya','Tidak') Kliring, IF(bCair='1','Ya','Tidak') Cair,
              IFNULL(Catatan,'') Catatan
            FROM tbbg WHERE {column} BETWEEN @from AND @to ORDER BY NamaBank, NoBG LIMIT 5000
            """);
        static DateTime? Optional(object value) => value is null or DBNull ? null : Date(value);
        return rows.Select(r => new GiroRow(Text(r["NoForm"]), Text(r["NamaBank"]), Text(r["NoBG"]), Number(r["Jumlah"]),
            Date(r["JatuhTempo"]), Date(r["TglTerbit"]), Text(r["Status"]), Text(r["Pemilik"]), Text(r["Dari"]), Text(r["Kepada"]),
            Optional(r["TanggalKliring"]), Optional(r["TanggalCair"]), Text(r["Ditolak"]), Text(r["Catatan"]), Text(r["Kliring"]), Text(r["Cair"]))).ToList();
    }

    public async Task<List<CashAccount>> AccountsAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows("SELECT Kode, Nama FROM tbakun WHERE IFNULL(bMaster,'0')='0' AND bRekeningKas='1' ORDER BY Kode");
        return rows.Select(r => new CashAccount(Text(r["Kode"]), Text(r["Nama"]))).ToList();
    }

    public async Task<StoredGiro> LoadAsync(string noForm, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (h, versi) = await ReadAsync(work);
        static string? Optional(object value) => Text(value) == "" ? null : Text(value);
        static string Link(object type, object number) => Text(type) == "" ? "" : $"{Text(type)}/{Text(number)}";
        static string Line(object value) => Text(value).Replace("\r\n", ": ");
        return new StoredGiro(
            new GiroDraft(noForm, Text(h["NamaBank"]), Text(h["NoBG"]), Number(h["Jumlah"]), Date(h["JatuhTempo"]), Date(h["TglTerbit"]),
                Optional(h["KodeAkunDari"]), Optional(h["KodeAkunTuju"]), Flag(h["bKliring"]), Date(h["TglKliring"]),
                Flag(h["bCair"]), Date(h["TglCair"]), Flag(h["bTolak"]), Text(h["Catatan"])),
            Line(h["Dari"]), Line(h["Kepada"]), Link(h["TipeFormIN"], h["NoFormIN"]), Link(h["TipeFormOUT"], h["NoFormOUT"]),
            Flag(h["bGiroAwal"]), await PaidByAsync(work), versi);
    }

    public Task<string> SaveAsync(GiroDraft draft, int? versi, string userId, string workstation, CancellationToken cancellationToken = default) =>
        RunSaveAsync(draft, versi, userId, workstation, cancellationToken);

    private async Task<string> RunSaveAsync(GiroDraft draft, int? versi, string userId, string workstation, CancellationToken cancellationToken)
    {
        var adding = draft.NoForm.Length == 0;
        Require(adding || versi is not null, ChangedByOther);
        await using var work = await Work.OpenAsync(connectionString, draft.NoForm, cancellationToken);
        var company = await ReadCompanyAsync(work);
        Require(!Text(company["SettingLain"]).Contains("|bPakaiCabang|"), "Pemisahan cabang belum didukung; simpan lewat TokoPro lama.");

        Require(draft.NamaBank.Length > 0, "Nama Bank belum diisi.");
        Require(draft.NoBG.Length > 0, "No Giro belum diisi.");
        Require(draft.Jumlah > 0 && draft.Jumlah == Math.Round(draft.Jumlah, 2), "Jumlah belum diisi.");
        Require(!(draft.Cair && draft.Tolak), "Giro tidak bisa cair sekaligus ditolak.");

        Dictionary<string, object>? before = null;
        if (!adding)
        {
            var (header, current) = await ReadAsync(work);
            Require(current == versi, ChangedByOther);
            before = header;
            Require(Number(header["KursIN"]) is 0 or 1 && Number(header["KursOUT"]) is 0 or 1 && Text(header["KodeMU"]) == Text(company["KodeMU"]),
                "Giro mata uang asing belum didukung; ubah lewat TokoPro lama.");
            Require(!Flag(header["bGiroAwal"]), "Giro awal belum didukung; ubah lewat TokoPro lama.");
            var paid = await PaidByAsync(work);
            Require(paid == "", $"Tidak dapat simpan Giro Cek, sudah dilunasi {paid}.");
        }

        var received = before is null ? "" : Text(before["TipeFormIN"]);
        var issued = before is null ? "" : Text(before["TipeFormOUT"]);
        if (received != "")
        {
            Require(draft.Jumlah == Number(before!["Jumlah"]) && string.IsNullOrEmpty(draft.KodeAkunDari),
                "Giro dari transaksi: jumlah dan asalnya tidak bisa diubah di sini.");
        }
        if (issued != "")
        {
            Require(draft.Jumlah == Number(before!["Jumlah"]) && string.IsNullOrEmpty(draft.KodeAkunTuju),
                "Giro yang sudah dipakai: jumlah dan tujuannya tidak bisa diubah di sini.");
        }

        var names = new Dictionary<string, string>();
        foreach (var code in new[] { draft.KodeAkunDari, draft.KodeAkunTuju })
        {
            if (string.IsNullOrEmpty(code)) continue;
            var account = await work.Row("SELECT Nama, Init_KodeMU FROM tbakun WHERE Kode=@kode AND IFNULL(bMaster,'0')='0' AND bRekeningKas='1'", new() { ["kode"] = code });
            Require(account is not null, $"Rekening '{code}' tidak bisa dipakai.");
            Require(Text(account!["Init_KodeMU"]) == Text(company["KodeMU"]), "Rekening mata uang asing belum didukung.");
            names[code] = Text(account["Nama"]);
        }

        // TokoPro tidak mengunci periode di sini; web menolak supaya jurnal periode yang sudah ditutup tidak berubah.
        async Task OpenPeriod(DateTime date) => await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, date);
        var own = !string.IsNullOrEmpty(draft.KodeAkunDari);
        var wasOwn = before is not null && Text(before["KodeAkunDari"]) != "";
        var wasSettled = before is not null && (Flag(before["bCair"]) || Flag(before["bTolak"]));
        var settled = draft.Cair || draft.Tolak;
        var sameIssue = before is not null && own && wasOwn && Date(before["TglTerbit"]) == draft.TglTerbit.Date && Number(before["Jumlah"]) == draft.Jumlah;
        var sameSettlement = wasSettled && settled && Flag(before!["bCair"]) == draft.Cair && Date(before["TglCair"]) == draft.TglCair.Date
            && Number(before["Jumlah"]) == draft.Jumlah && Text(before["KodeAkunDari"]) == (draft.KodeAkunDari ?? "")
            && Text(before["KodeAkunTuju"]) == (draft.KodeAkunTuju ?? "");
        if (own && !sameIssue) await OpenPeriod(draft.TglTerbit.Date);
        if (wasOwn && !sameIssue) await OpenPeriod(Date(before!["TglTerbit"]));
        if (settled && !sameSettlement) await OpenPeriod(draft.TglCair.Date);
        if (wasSettled && !sameSettlement) await OpenPeriod(Date(before!["TglCair"]));

        var noForm = draft.NoForm;
        if (adding)
        {
            Require(await work.Row("SELECT NoForm FROM tbbg WHERE NamaBank=@bank AND NoBG=@nobg", new() { ["bank"] = draft.NamaBank, ["nobg"] = draft.NoBG }) is null,
                "Tidak boleh duplikat, sudah ada Nomor Giro dan Bank ini.");
            var last = await work.Row("SELECT IFNULL(MAX(CAST(NoForm AS UNSIGNED)),0) N FROM tbbg");
            noForm = (Number(last!["N"]) + 1).ToString("0000000000000", CultureInfo.InvariantCulture);
            work.Parameters["noForm"] = noForm;
            await work.Run("""
                INSERT INTO tbbg (NoForm, NamaBank, NoBG, JatuhTempo, TglTerbit, TglKliring, TglCair, TipeFormIN, NoFormIN, TipeFormOUT, NoFormOUT, bCetak, bLunasIN, bLunasOUT)
                VALUES (@noForm, @bank, @nobg, @jt, @terbit, @kliringTgl, @cairTgl, '', '', '', '', '0', '0', '0')
                """,
                new() { ["noForm"] = noForm, ["bank"] = draft.NamaBank, ["nobg"] = draft.NoBG, ["jt"] = draft.JatuhTempo.Date, ["terbit"] = draft.TglTerbit.Date, ["kliringTgl"] = draft.TglKliring.Date, ["cairTgl"] = draft.TglCair.Date });
        }

        static string? Null(string? value) => string.IsNullOrEmpty(value) ? null : value;
        // Keterangan asal/tujuan milik transaksi dibiarkan; selain itu mengikuti rekening yang dipilih.
        var from = own ? $"{draft.KodeAkunDari}\r\n{names[draft.KodeAkunDari!]}" : received == "" ? "" : Text(before!["Dari"]);
        var to = !string.IsNullOrEmpty(draft.KodeAkunTuju) ? $"{draft.KodeAkunTuju}\r\n{names[draft.KodeAkunTuju]}" : issued == "" ? "" : Text(before!["Kepada"]);
        await work.Run("""
            UPDATE tbbg SET NamaBank=@bank, NoBG=@nobg, KodeMU=@mu, Jumlah=@jumlah, JatuhTempo=@jt, TglTerbit=@terbit,
              KodeAkunDari=@dariAkun, KodeAkunTuju=@tujuAkun, bKliring=@kliring, TglKliring=@kliringTgl, bTolak=@tolak,
              bCair=@cair, TglCair=@cairTgl, KursIN=1, KursOUT=1, Dari=@dari, Kepada=@kepada, Catatan=@catatan,
              KodePelanggan=NULL, KodePemasok=NULL
            WHERE NoForm=@noForm
            """,
            new()
            {
                ["noForm"] = noForm, ["bank"] = draft.NamaBank, ["nobg"] = draft.NoBG, ["mu"] = company["KodeMU"], ["jumlah"] = draft.Jumlah,
                ["jt"] = draft.JatuhTempo.Date, ["terbit"] = draft.TglTerbit.Date,
                ["dariAkun"] = Null(draft.KodeAkunDari), ["tujuAkun"] = Null(draft.KodeAkunTuju),
                ["kliring"] = draft.Kliring ? "1" : "0", ["kliringTgl"] = draft.TglKliring.Date,
                ["tolak"] = draft.Tolak ? "1" : "0", ["cair"] = draft.Cair ? "1" : "0", ["cairTgl"] = draft.TglCair.Date,
                ["dari"] = from, ["kepada"] = to, ["catatan"] = draft.Catatan,
            });

        await DeleteJournalsAsync(work);
        var giro = Text(company["KodeAkunBG"]);
        var debt = Text(company["KodeAkunHutangBG"]);
        var journal = $"BG/BG/{noForm}";
        if (own) await JournalAsync(work, journal, draft.TglTerbit.Date, giro, debt, draft.Jumlah);

        if (draft.Tolak)
        {
            var (debit, credit) = await RejectionAccountsAsync(work, received, issued, own, giro, debt);
            Require(debit != "" && credit != "", "Akun jurnal giro ditolak tidak ditemukan. Isi rekening asal, atau cek akun pelanggan/pemasoknya.");
            await JournalAsync(work, $"BG/BG/DT/{noForm}", draft.TglCair.Date, debit, credit, draft.Jumlah);
            // Pelanggan / pemasok dicatat supaya giro yang ditolak bisa ditagih ulang.
            await work.Run("UPDATE tbbg b, tblunasjual l SET b.KodePelanggan=l.KodePelanggan WHERE b.NoForm=@noForm AND b.TipeFormIN='LJ' AND b.NoFormIN=l.NoForm");
            await work.Run("UPDATE tbbg b, tblunasbeli l SET b.KodePemasok=l.KodePemasok WHERE b.NoForm=@noForm AND b.TipeFormOUT='LB' AND b.NoFormOUT=l.NoForm");
        }
        if (draft.Cair)
        {
            if (own) await JournalAsync(work, $"BG/BG/DT/{noForm}", draft.TglCair.Date, debt, draft.KodeAkunDari!, draft.Jumlah);
            if (!string.IsNullOrEmpty(draft.KodeAkunTuju))
                await JournalAsync(work, $"BG/BG/KT/{noForm}", draft.TglCair.Date, draft.KodeAkunTuju, giro, draft.Jumlah);
        }

        var after = Summary((await work.Row("SELECT * FROM tbbg WHERE NoForm=@noForm"))!);
        await LogAsync(work, userId, workstation, adding ? "BARU" : "UBAH", draft.NoBG, before is null ? after : Summary(before), before is null ? "" : after);

        try
        {
            await work.CommitAsync();
        }
        catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            throw new PurchaseRejectedException("Nomor giro bentrok dengan user lain. Simpan lagi.");
        }
        return noForm;
    }

    public async Task DeleteAsync(string noForm, int versi, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, stored) = await ReadAsync(work);
        Require(stored == versi, ChangedByOther);
        var paid = await PaidByAsync(work);
        Require(paid == "", $"Tidak dapat hapus Giro Cek, sudah dilunasi {paid}.");
        Require(!Flag(header["bGiroAwal"]), "Tidak dapat menghapus giro awal.");
        Require(!Flag(header["bCair"]), "Tidak dapat menghapus, giro sudah diuangkan.");
        Require(Text(header["NoFormIN"]) == "" && Text(header["NoFormOUT"]) == "", "Tidak dapat menghapus, giro sudah digunakan dalam transaksi.");
        var company = await ReadCompanyAsync(work);
        if (Text(header["KodeAkunDari"]) != "") await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, Date(header["TglTerbit"]));
        if (Flag(header["bTolak"])) await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, Date(header["TglCair"]));

        await DeleteJournalsAsync(work);
        await work.Run("DELETE FROM tbbg WHERE NoForm=@noForm");
        await LogAsync(work, userId, workstation, "HAPUS", Text(header["NoBG"]), $"{Text(header["NamaBank"])} {Text(header["NoBG"])}", "");
        await work.CommitAsync();
    }

    /// <summary>Akun jurnal balik saat giro ditolak, tergantung dari mana giro itu berasal.</summary>
    private static async Task<(string Debit, string Credit)> RejectionAccountsAsync(Work work, string received, string issued, bool own, string giro, string debt)
    {
        async Task<string> One(string sql) => await work.Row(sql) is { } row ? Text(row["Akun"]) : "";
        const string receivable = "SELECT p.KodeAkunPiutang Akun FROM tbbg b, tblunasjual l, tbpelanggan p WHERE b.NoForm=@noForm AND b.TipeFormIN='LJ' AND b.NoFormIN=l.NoForm AND l.KodePelanggan=p.Kode";
        const string payable = "SELECT p.KodeAkunHutang Akun FROM tbbg b, tblunasbeli l, tbpemasok p WHERE b.NoForm=@noForm AND b.TipeFormOUT='LB' AND b.NoFormOUT=l.NoForm AND l.KodePemasok=p.Kode";

        if (received != "" && issued != "") return (await One(receivable), await One(payable));
        if (issued != "")
        {
            var advance = await One("SELECT p.KodeAkunUangMuka Akun FROM tbbg b, tbdp d, tbpemasok p WHERE b.NoForm=@noForm AND b.TipeFormOUT='DP' AND b.NoFormOUT=d.NoForm AND d.KodePemasok=p.Kode AND d.TipeDP='S'");
            return (debt, advance != "" ? advance : await One(payable));
        }
        if (received != "")
        {
            var advance = await One("SELECT p.KodeAkunUangMuka Akun FROM tbbg b, tbdp d, tbpelanggan p WHERE b.NoForm=@noForm AND b.TipeFormIN='DP' AND b.NoFormIN=d.NoForm AND d.KodePelanggan=p.Kode AND d.TipeDP='C'");
            return (advance != "" ? advance : await One(receivable), giro);
        }
        return own ? (debt, giro) : ("", "");
    }

    private static async Task JournalAsync(Work work, string journal, DateTime date, string debit, string credit, decimal amount)
    {
        await work.Run("""
            INSERT INTO tbju (NoForm, TglForm, TotalDebet, TotalKredit, TotalDebetIDR, TotalKreditIDR, bAuto)
            VALUES (@jurnal, @tglJurnal, @jumlahJurnal, @jumlahJurnal, @jumlahJurnal, @jumlahJurnal, '1')
            """, new() { ["jurnal"] = journal, ["tglJurnal"] = date, ["jumlahJurnal"] = amount });
        const string item = """
            INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR)
            VALUES (@jurnal, @no, @akun, '', @debet, @kredit, @debet, @kredit)
            """;
        await work.Run(item, new() { ["jurnal"] = journal, ["no"] = 1, ["akun"] = debit, ["debet"] = amount, ["kredit"] = 0m });
        await work.Run(item, new() { ["jurnal"] = journal, ["no"] = 2, ["akun"] = credit, ["debet"] = 0m, ["kredit"] = amount });
    }

    private static Task DeleteJournalsAsync(Work work) => work.Run(
        "DELETE FROM tbju WHERE NoForm IN (CONCAT('BG/BG/',@noForm), CONCAT('BG/BG/KT/',@noForm), CONCAT('BG/BG/DT/',@noForm)) AND bAuto='1'");

    /// <summary>Nomor pelunasan yang sudah memakai giro ini.</summary>
    private static async Task<string> PaidByAsync(Work work)
    {
        var row = await work.Row("""
            SELECT IFNULL(GROUP_CONCAT(DISTINCT NoForm SEPARATOR ', '),'') N FROM (
              (SELECT i.NoForm FROM tbbg b, tblunasjual_item i WHERE b.NoForm=@noForm AND b.bLunasIN='1' AND b.NoForm=i.NoGiro)
              UNION ALL
              (SELECT i.NoForm FROM tbbg b, tblunasbeli_item i WHERE b.NoForm=@noForm AND b.bLunasOUT='1' AND b.NoForm=i.NoGiro)) t
            """);
        return Text(row!["N"]);
    }

    private static async Task<(Dictionary<string, object> Header, int Versi)> ReadAsync(Work work)
    {
        var header = await work.Row("SELECT * FROM tbbg WHERE NoForm=@noForm FOR UPDATE")
            ?? throw new PurchaseRejectedException("Giro tidak ditemukan.");
        return (header, Stamp(header));
    }

    /// <summary>TokoPro tidak mencatat versi giro, jadi perubahan user lain dikenali dari isi barisnya.</summary>
    private static int Stamp(Dictionary<string, object> header)
    {
        var content = string.Join('\u001f', header.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => Convert.ToString(p.Value, CultureInfo.InvariantCulture)));
        return BitConverter.ToInt32(SHA256.HashData(Encoding.UTF8.GetBytes(content))) & int.MaxValue;
    }

    private static async Task<Dictionary<string, object>> ReadCompanyAsync(Work work) =>
        await work.Row("SELECT * FROM tbumum LIMIT 1") ?? throw new PurchaseRejectedException("Pengaturan perusahaan tidak ditemukan.");

    /// <summary>"bank|no|jumlah|jatuh tempo[|CAIR]" seperti yang dicatat TokoPro.</summary>
    private static string Summary(Dictionary<string, object> h) =>
        $"{Text(h["NamaBank"])}|{Text(h["NoBG"])}|{Number(h["Jumlah"]).ToString("#,##0", CultureInfo.GetCultureInfo("id-ID"))}|{Date(h["JatuhTempo"]).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}{(Flag(h["bCair"]) ? "|CAIR" : "")}";

    private static Task LogAsync(Work work, string userId, string workstation, string type, string number, string before, string after) =>
        work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, @form, @nomor, @tipe, CURDATE(), CURTIME(), @awal, @akhir)
            """,
            new() { ["user"] = userId, ["komputer"] = workstation, ["form"] = LogType, ["nomor"] = number, ["tipe"] = type, ["awal"] = before, ["akhir"] = after });

    private static string Text(object value) => value is null or DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    private static decimal Number(object value) => value is null or DBNull ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
    private static DateTime Date(object value) => value is null or DBNull ? DateTime.Today : Convert.ToDateTime(value, CultureInfo.InvariantCulture);
    private static bool Flag(object value) => Text(value) == "1";
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new PurchaseRejectedException(message);
    }
}

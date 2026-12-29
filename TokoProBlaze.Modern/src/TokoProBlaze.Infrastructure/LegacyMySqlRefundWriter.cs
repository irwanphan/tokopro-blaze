using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

/// <param name="TipeRefund">"C" dikembalikan ke pelanggan, "S" diterima kembali dari pemasok.</param>
/// <param name="Sumber">Transaksi yang lebih bayar, mis. "LJ|LJ/26/12/000001".</param>
public sealed record RefundDraft(
    string NoForm, DateTime TglForm, string TipeRefund, string KodePihak, string Sumber, string KodeAkunVia, decimal Jumlah, string Catatan);
public sealed record StoredRefund(RefundDraft Draft, bool Terbatas, int Versi);
public sealed record RefundSource(string Sumber, string NoForm, DateTime TglForm, decimal Jumlah);
public sealed record RefundRow(
    string NoForm, DateTime TglForm, string Tipe, string KodePihak, string NamaPihak, string Sumber, string Rekening, decimal Jumlah, string Catatan);
public sealed record RefundOptions(List<CashAccount> Kas, List<CashAccount> Pelanggan, List<CashAccount> Pemasok);

/// <summary>
/// Refund Overpay (ROV): mengembalikan lebih bayar dari pelunasan / faktur, beserta jurnalnya seperti TokoPro.
/// Sumber dari servis dan aset, mata uang asing, dan cabang belum didukung.
/// </summary>
public sealed class LegacyMySqlRefundWriter(string connectionString)
{
    private const string ChangedByOther = "Transaksi sudah diubah atau dihapus user lain. Buka ulang.";
    private const string LogType = "Refund Overpay";
    private static readonly Dictionary<string, string> Customer = new() { ["LJ"] = "tblunasjual", ["FJ"] = "tbfakturjual" };
    private static readonly Dictionary<string, string> Supplier = new() { ["LB"] = "tblunasbeli", ["FB"] = "tbfakturbeli" };

    public async Task<RefundOptions> OptionsAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        async Task<List<CashAccount>> Read(string sql) =>
            (await work.Rows(sql)).Select(r => new CashAccount(Text(r["Kode"]), Text(r["Nama"]))).ToList();
        return new RefundOptions(
            await Read($"SELECT Kode, Nama FROM tbakun WHERE {CashFilter} ORDER BY Kode"),
            await Read("SELECT Kode, Nama FROM tbpelanggan ORDER BY Nama"),
            await Read("SELECT Kode, Nama FROM tbpemasok ORDER BY Nama"));
    }

    private const string CashFilter = "IFNULL(bMaster,'0')='0' AND bRekeningKas='1' AND IFNULL(bGiro,'0')<>'1' AND IFNULL(bDownPayment,'0')<>'1' AND IFNULL(bOverpay,'0')<>'1'";

    /// <summary>Lebih bayar yang belum dipakai, ditambah yang dipakai refund <paramref name="noForm"/> sendiri.</summary>
    public async Task<List<RefundSource>> SourcesAsync(string type, string party, string noForm, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var company = await ReadCompanyAsync(work);
        work.Parameters["pihak"] = party;
        work.Parameters["mu"] = company["KodeMU"];
        var column = type == "C" ? "KodePelanggan" : "KodePemasok";
        var sql = string.Join(" UNION ALL ", (type == "C" ? Customer : Supplier).Select(t => $"""
            SELECT '{t.Key}' Tipe, NoForm, TglForm, JumlahOverpay FROM {t.Value}
            WHERE JumlahOverpay>0 AND {column}=@pihak AND KodeMU=@mu
              AND (IFNULL(NoFormUseOverpay,'')='' OR (TipeFormUseOverpay='ROV' AND NoFormUseOverpay=@noForm))
            """));
        return (await work.Rows(sql + " ORDER BY NoForm")).Select(r => new RefundSource(
            $"{Text(r["Tipe"])}|{Text(r["NoForm"])}", Text(r["NoForm"]), Date(r["TglForm"]), Number(r["JumlahOverpay"]))).ToList();
    }

    public async Task<string> NextNumberAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var prefix = "ROV/" + date.ToString("yy/MM/", CultureInfo.InvariantCulture);
        await using var work = await Work.OpenAsync(connectionString, prefix, cancellationToken);
        var row = await work.Row("SELECT IFNULL(MAX(CAST(SUBSTRING(NoForm, 11) AS UNSIGNED)), 0) N FROM tbrefundoverpay WHERE NoForm LIKE CONCAT(@noForm,'%')");
        return prefix + (Number(row!["N"]) + 1).ToString("000000", CultureInfo.InvariantCulture);
    }

    public async Task<List<RefundRow>> ListAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        work.Parameters["from"] = from.Date;
        work.Parameters["to"] = to.Date;
        var rows = await work.Rows("""
            SELECT d.NoForm, d.TglForm, IF(d.TipeRefund='C','Pelanggan','Pemasok') Tipe,
              IFNULL(IF(d.TipeRefund='C',d.KodePelanggan,d.KodePemasok),'') KodePihak,
              IFNULL(IF(d.TipeRefund='C',c.Nama,s.Nama),'') NamaPihak, IFNULL(d.NoFormOverpay,'') Sumber,
              IFNULL(a.Nama,d.KodeAkunVia) Rekening, d.Jumlah, IFNULL(d.Catatan,'') Catatan
            FROM tbrefundoverpay d LEFT JOIN tbpelanggan c ON c.Kode=d.KodePelanggan LEFT JOIN tbpemasok s ON s.Kode=d.KodePemasok
              LEFT JOIN tbakun a ON a.Kode=d.KodeAkunVia
            WHERE d.TglForm BETWEEN @from AND @to ORDER BY d.TglForm DESC, d.NoForm DESC LIMIT 5000
            """);
        return rows.Select(r => new RefundRow(Text(r["NoForm"]), Date(r["TglForm"]), Text(r["Tipe"]), Text(r["KodePihak"]),
            Text(r["NamaPihak"]), Text(r["Sumber"]), Text(r["Rekening"]), Number(r["Jumlah"]), Text(r["Catatan"]))).ToList();
    }

    public async Task<StoredRefund> LoadAsync(string noForm, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (h, versi) = await ReadAsync(work);
        var type = Text(h["TipeRefund"]);
        var source = Text(h["TipeFormOverpay"]).Trim();
        return new StoredRefund(
            new RefundDraft(noForm, Date(h["TglForm"]), type, Text(type == "C" ? h["KodePelanggan"] : h["KodePemasok"]),
                $"{source}|{Text(h["NoFormOverpay"])}", Text(h["KodeAkunVia"]), Number(h["Jumlah"]), Text(h["Catatan"])),
            !(type == "C" ? Customer : Supplier).ContainsKey(source) || Number(h["Kurs"]) != 1, versi);
    }

    public async Task SaveAsync(RefundDraft draft, int? versi, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        var date = draft.TglForm.Date;
        var customer = draft.TipeRefund == "C";
        var party = customer ? "Pelanggan" : "Pemasok";
        Require(draft.NoForm.Length > 0, "No Form belum diisi.");
        Require(draft.TipeRefund is "C" or "S", "Pilih pelanggan atau pemasok.");
        Require(draft.KodePihak.Length > 0, $"{party} belum diisi.");
        var parts = draft.Sumber.Split('|', 2);
        var tables = customer ? Customer : Supplier;
        Require(parts.Length == 2 && tables.ContainsKey(parts[0]), "Transaksi yang lebih bayar belum dipilih.");
        Require(draft.KodeAkunVia.Length > 0, "Rekening belum diisi.");
        Require(draft.Jumlah > 0 && draft.Jumlah == Math.Round(draft.Jumlah, 2), "Jumlah belum diisi.");

        await using var work = await Work.OpenAsync(connectionString, draft.NoForm, cancellationToken);
        var company = await ReadCompanyAsync(work);
        Require(!Text(company["SettingLain"]).Contains("|bPakaiCabang|"), "Pemisahan cabang belum didukung; simpan lewat TokoPro lama.");
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, date);
        Require(await work.Row($"SELECT Kode FROM {(customer ? "tbpelanggan" : "tbpemasok")} WHERE Kode=@kode", new() { ["kode"] = draft.KodePihak }) is not null,
            $"{party} tidak ditemukan.");
        var account = await work.Row($"SELECT Init_KodeMU FROM tbakun WHERE Kode=@kode AND {CashFilter}", new() { ["kode"] = draft.KodeAkunVia });
        Require(account is not null, $"Rekening '{draft.KodeAkunVia}' tidak bisa dipakai.");
        Require(Text(account!["Init_KodeMU"]) == Text(company["KodeMU"]), "Rekening mata uang asing belum didukung.");
        var overpay = Text(company[customer ? "KodeAkunOverpayPelanggan" : "KodeAkunOverpayPemasok"]);
        Require(overpay != "", "Akun lebih bayar belum diatur di pengaturan perusahaan.");

        var before = "";
        if (versi is not null)
        {
            var (header, current) = await ReadAsync(work);
            Require(current == versi, ChangedByOther);
            await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, Date(header["TglForm"]));
            before = $"{draft.NoForm}|{await SummaryAsync(work, header)}";
        }
        else
        {
            // Tabel ini tanpa primary key, jadi nomor dobel harus dicegah di sini.
            Require(await work.Row("SELECT NoForm FROM tbrefundoverpay WHERE NoForm=@noForm FOR UPDATE") is null, $"No Form '{draft.NoForm}' sudah digunakan.");
            await work.Run("INSERT INTO tbrefundoverpay (NoForm, TglForm, NoPrefix, bCetak) VALUES (@noForm, @tgl, '', '0')",
                new() { ["noForm"] = draft.NoForm, ["tgl"] = date });
        }

        await ReleaseAsync(work);
        var source = await work.Row(
            $"SELECT JumlahOverpay, KodeMU, IFNULL(NoFormUseOverpay,'') Dipakai, {(customer ? "KodePelanggan" : "KodePemasok")} Pihak FROM {tables[parts[0]]} WHERE NoForm=@sumber FOR UPDATE",
            new() { ["sumber"] = parts[1] });
        Require(source is not null && Number(source["JumlahOverpay"]) > 0 && Text(source["Pihak"]) == draft.KodePihak && Text(source["KodeMU"]) == Text(company["KodeMU"]),
            $"{parts[1]} tidak punya lebih bayar untuk {party.ToLowerInvariant()} ini.");
        // Di TokoPro jumlahnya terkunci: lebih bayar direfund seluruhnya.
        Require(draft.Jumlah == Number(source!["JumlahOverpay"]), "Jumlah refund harus sama dengan lebih bayarnya.");
        Require(Text(source["Dipakai"]) == "", $"Lebih bayar {parts[1]} sudah dipakai {Text(source["Dipakai"])}.");
        await work.Run($"UPDATE {tables[parts[0]]} SET TipeFormUseOverpay='ROV', NoFormUseOverpay=@noForm WHERE NoForm=@sumber", new() { ["noForm"] = draft.NoForm, ["sumber"] = parts[1] });

        await work.Run("""
            UPDATE tbrefundoverpay SET TglForm=@tgl, TipeRefund=@tipe, KodePelanggan=@pelanggan, KodePemasok=@pemasok,
              KodeAkunVia=@via, KodeMU=@mu, Jumlah=@jumlah, Kurs=1, Catatan=@catatan, TipeFormOverpay=@tipeSumber, NoFormOverpay=@noSumber
            WHERE NoForm=@noForm
            """,
            new()
            {
                ["noForm"] = draft.NoForm, ["tgl"] = date, ["tipe"] = draft.TipeRefund,
                ["pelanggan"] = customer ? draft.KodePihak : null, ["pemasok"] = customer ? null : draft.KodePihak,
                ["via"] = draft.KodeAkunVia, ["mu"] = company["KodeMU"], ["jumlah"] = draft.Jumlah, ["catatan"] = draft.Catatan,
                ["tipeSumber"] = parts[0], ["noSumber"] = parts[1],
            });

        await WriteJournalAsync(work, draft, date, overpay);
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('ROV', @noForm, 1) ON DUPLICATE KEY UPDATE Versi=ABS(Versi)+1");

        var summary = await SummaryAsync(work, (await work.Row("SELECT * FROM tbrefundoverpay WHERE NoForm=@noForm"))!);
        await LogAsync(work, userId, workstation, versi is null ? "BARU" : "UBAH",
            versi is null ? summary : before, versi is null ? "" : $"{draft.NoForm}|{summary}");
        await work.CommitAsync();
    }

    public async Task DeleteAsync(string noForm, int versi, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, stored) = await ReadAsync(work);
        Require(stored == versi, ChangedByOther);
        var source = Text(header["TipeFormOverpay"]).Trim();
        Require(Customer.ContainsKey(source) || Supplier.ContainsKey(source), "Refund dari servis / aset; hapus lewat TokoPro lama.");
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, await ReadCompanyAsync(work), Date(header["TglForm"]));

        var log = await SummaryAsync(work, header);
        await ReleaseAsync(work);
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('ROV/',@noForm)");
        await work.Run("DELETE FROM tbrefundoverpay WHERE NoForm=@noForm");
        // Versi negatif menandai transaksi yang sudah dihapus.
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('ROV', @noForm, -1) ON DUPLICATE KEY UPDATE Versi=-(ABS(Versi)+1)");
        await LogAsync(work, userId, workstation, "HAPUS", log, "");
        await work.CommitAsync();
    }

    /// <summary>Lebih bayar yang dipakai refund ini kembali tersedia.</summary>
    private static async Task ReleaseAsync(Work work)
    {
        foreach (var table in Customer.Values.Concat(Supplier.Values))
        {
            await work.Run($"UPDATE {table} SET TipeFormUseOverpay='', NoFormUseOverpay='' WHERE TipeFormUseOverpay='ROV' AND NoFormUseOverpay=@noForm");
        }
    }

    /// <summary>Ke pelanggan: akun lebih bayar pada kas. Dari pemasok: kas pada akun lebih bayar.</summary>
    private static async Task WriteJournalAsync(Work work, RefundDraft draft, DateTime date, string overpay)
    {
        var journal = $"ROV/{draft.NoForm}";
        var customer = draft.TipeRefund == "C";
        await work.Run("DELETE FROM tbju WHERE NoForm=@jurnal", new() { ["jurnal"] = journal });
        await work.Run("""
            INSERT INTO tbju (NoForm, TglForm, TotalDebet, TotalKredit, TotalDebetIDR, TotalKreditIDR, bAuto)
            VALUES (@jurnal, @tglJurnal, @jumlahJurnal, @jumlahJurnal, @jumlahJurnal, @jumlahJurnal, '1')
            """, new() { ["jurnal"] = journal, ["tglJurnal"] = date, ["jumlahJurnal"] = draft.Jumlah });
        const string item = """
            INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR)
            VALUES (@jurnal, @no, @akun, '', @debet, @kredit, @debet, @kredit)
            """;
        await work.Run(item, new() { ["jurnal"] = journal, ["no"] = 1, ["akun"] = customer ? overpay : draft.KodeAkunVia, ["debet"] = draft.Jumlah, ["kredit"] = 0m });
        await work.Run(item, new() { ["jurnal"] = journal, ["no"] = 2, ["akun"] = customer ? draft.KodeAkunVia : overpay, ["debet"] = 0m, ["kredit"] = draft.Jumlah });
    }

    private static async Task<(Dictionary<string, object> Header, int Versi)> ReadAsync(Work work)
    {
        var header = await work.Row("SELECT * FROM tbrefundoverpay WHERE NoForm=@noForm FOR UPDATE")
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
        var customer = Text(h["TipeRefund"]) == "C";
        var row = await work.Row($"SELECT Nama FROM {(customer ? "tbpelanggan" : "tbpemasok")} WHERE Kode=@kode",
            new() { ["kode"] = Text(customer ? h["KodePelanggan"] : h["KodePemasok"]) });
        return $"{(customer ? "Pelanggan" : "Pemasok")}|{(row is null ? "" : Text(row["Nama"]))}|{Number(h["Jumlah"]).ToString("#,##0", CultureInfo.GetCultureInfo("id-ID"))}";
    }

    private static Task LogAsync(Work work, string userId, string workstation, string type, string before, string after) =>
        work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, @form, @noForm, @tipe, CURDATE(), CURTIME(), @awal, @akhir)
            """,
            new() { ["user"] = userId, ["komputer"] = workstation, ["form"] = LogType, ["noForm"] = work.Parameters["noForm"], ["tipe"] = type, ["awal"] = before, ["akhir"] = after });

    private static string Text(object value) => value is null or DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    private static decimal Number(object value) => value is null or DBNull ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
    private static DateTime Date(object value) => Convert.ToDateTime(value, CultureInfo.InvariantCulture);
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new PurchaseRejectedException(message);
    }
}

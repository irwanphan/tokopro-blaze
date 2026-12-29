using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

public sealed record AccountDraft(string Kode, string Nama, string Kelompok, string SubKelompok, string Normal, bool RekeningKas, bool MesinEdc, string MataUang);
public sealed record AccountBalance(decimal SaldoAwal, decimal Debet, decimal Kredit, decimal SaldoAkhir);
public sealed record StoredAccount(AccountDraft Draft, AccountBalance Saldo, int Versi);
public sealed record AccountRow(string Kode, string Nama, int Tingkat, string Kelompok, string SubKelompok, string Normal, string RekeningKas, string MesinEdc, string Induk);
public sealed record SubGroup(string Kode, string Nama, string Label, int Versi);
public sealed record AccountOptions(List<CashAccount> Kelompok, List<CashAccount> SubKelompok, List<CashAccount> MataUang, string MataUangUtama, bool PakaiMataUang);

/// <summary>Kode Akun, meniru fInput_Akun.vb dan frmDaftarAkun.vb, lihat docs/kode-akun.md.</summary>
public sealed class LegacyMySqlAccountWriter(string connectionString)
{
    private const string ChangedByOther = "Akun sudah diubah atau dihapus user lain. Buka ulang.";

    /// <summary>Akun posting bawaan (tbumum) yang di TokoPro tidak boleh dijadikan akun induk.</summary>
    private static readonly string[] DefaultPostings =
    [
        "BarangKonsinyasiDariPemasok", "BarangKonsinyasiKePelanggan", "BG", "BiayaKirim", "BiayaServis", "CN", "DiskonPembelian",
        "DiskonPenjualan", "DN", "DPPelanggan", "DPPemasok", "HistoricalBalance", "HPP", "HutangBG", "HutangTemp", "LRKurs",
        "LRPembulatan", "LabaBerjalan", "OverpayPelanggan", "OverpayPemasok", "PendapatanKirim", "PendapatanParts",
        "PendapatanServis", "PendapatanTemp", "PiutangTemp", "Inventori", "Penjualan", "ReturItem", "DiskonItem", "Piutang", "Hutang",
    ];

    public async Task<List<AccountRow>> ListAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows("""
            SELECT a.Kode, a.Nama, t.Nama Kelompok, IFNULL(l.Nama,'') SubKelompok, a.KolomNormal, a.bRekeningKas, a.bMesinEDC, a.bMaster
            FROM tbakun a JOIN tbtipeakun t ON t.Kode=a.KodeTipeAkun LEFT JOIN tbtipelr l ON l.Kode=a.KodeTipeLR ORDER BY a.Kode
            """);
        return rows.Select(r => new AccountRow(Text(r["Kode"]), Text(r["Nama"]), Text(r["Kode"]).Count(c => c == '.'), Text(r["Kelompok"]), Text(r["SubKelompok"]),
            Text(r["KolomNormal"]), Flag(r["bRekeningKas"]) ? "Ya" : "", Flag(r["bMesinEDC"]) ? "Ya" : "",
            Text(r["bMaster"]) is "" or "0" ? "" : "Ya")).ToList();
    }

    public async Task<AccountOptions> OptionsAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var company = await LegacyMySqlSalesWriter.ReadCompanyAsync(work);
        static List<CashAccount> Pairs(List<Dictionary<string, object>> rows) => rows.Select(r => new CashAccount(Text(r["Kode"]), Text(r["Nama"]))).ToList();
        return new AccountOptions(
            Pairs(await work.Rows("SELECT Kode, Nama FROM tbtipeakun ORDER BY Kode")),
            Pairs(await work.Rows("SELECT Kode, Nama FROM tbtipelr ORDER BY Kode")),
            Pairs(await work.Rows("SELECT Kode, Negara Nama FROM tbmu ORDER BY Kode")),
            Text(company["KodeMU"]),
            Flag((await work.Row("SELECT bPakaiMataUang FROM tbumum LIMIT 1"))!["bPakaiMataUang"]));
    }

    public async Task<StoredAccount> LoadAsync(string kode, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, kode, cancellationToken);
        var (row, versi) = await ReadAsync(work, kode);
        var company = await LegacyMySqlSalesWriter.ReadCompanyAsync(work);
        var draft = new AccountDraft(Text(row["Kode"]), Text(row["Nama"]), Text(row["KodeTipeAkun"]), Text(row["KodeTipeLR"]), Text(row["KolomNormal"]),
            Flag(row["bRekeningKas"]), Flag(row["bMesinEDC"]), Text(row["Init_KodeMU"]));

        // Seperti desktop: yang dihitung hanya jurnal saldo awal; akun induk menjumlahkan anaknya.
        var master = Text(row["bMaster"]) is not ("" or "0");
        var sum = (await work.Row($"""
            SELECT IFNULL(SUM(Debet),0) Debet, IFNULL(SUM(Kredit),0) Kredit, IFNULL(SUM(DebetIDR),0) DebetIDR, IFNULL(SUM(KreditIDR),0) KreditIDR
            FROM tbju_item WHERE {(master ? "KodeAkun LIKE @kode" : "KodeAkun=@kode")} AND (NoForm LIKE '%HISTBALANCE--' OR NoForm LIKE '%DBLAMA--')
            """, new() { ["kode"] = master ? Children(draft.Kode) : draft.Kode }))!;
        var suffix = draft.MataUang == Text(company["KodeMU"]) ? "IDR" : "";
        decimal debet = Number(sum["Debet" + suffix]), kredit = Number(sum["Kredit" + suffix]);
        var balance = draft.Normal == "K" ? kredit - debet : debet - kredit;
        return new StoredAccount(draft, new AccountBalance(balance, debet, kredit, balance), versi);
    }

    /// <param name="kodeLama">Kosong untuk akun baru.</param>
    public async Task SaveAsync(AccountDraft draft, string? kodeLama, int? versi, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        var old = kodeLama ?? "";
        var code = draft.Kode;
        var isNew = old == "";
        Require(code.Length > 0, "Kode belum diisi.");
        Require(code.Length <= 100, "Kode terlalu panjang.");
        Require(code.Count(c => c == '.') <= 2 && !code.StartsWith('.') && !code.EndsWith('.') && !code.Contains(".."), "Penulisan kode salah.");
        Require(draft.Nama.Length > 0, "Nama belum diisi.");
        Require(draft.Nama.Length <= 255, "Nama terlalu panjang.");
        Require(draft.Kelompok.Length > 0, "Kelompok belum diisi.");
        Require(draft.Normal is "D" or "K", "Kolom Normal belum diisi.");
        var cash = draft.RekeningKas || draft.MesinEdc;

        await using var work = await Work.OpenAsync(connectionString, code, cancellationToken);
        var company = await LegacyMySqlSalesWriter.ReadCompanyAsync(work);
        RequireSupported(company);
        await RequireRightAsync(work, userId, isNew ? "HakBaru" : "HakUbah", isNew ? "menambah" : "mengubah");

        Require(await work.Row("SELECT Kode FROM tbtipeakun WHERE Kode=@k", new() { ["k"] = draft.Kelompok }) is not null, "Kelompok tidak ditemukan.");
        // Sub kelompok hanya untuk pendapatan dan biaya.
        var subGroup = string.CompareOrdinal(draft.Kelompok, "06") < 0 ? "" : draft.SubKelompok;
        Require(subGroup == "" || await work.Row("SELECT Kode FROM tbtipelr WHERE Kode=@k", new() { ["k"] = subGroup }) is not null, "Sub kelompok tidak ditemukan.");
        var currency = cash ? draft.MataUang : Text(company["KodeMU"]);
        Require(currency != "" && await work.Row("SELECT Kode FROM tbmu WHERE Kode=@k", new() { ["k"] = currency }) is not null, "Mata Uang belum diisi.");

        var before = "";
        if (!isNew)
        {
            var (row, current) = await ReadAsync(work, old);
            Require(current == versi, ChangedByOther);
            old = Text(row["Kode"]);
            before = $"{old}|{Text(row["Nama"])}";
            Require(!cash || !(Flag(row["bGiro"]) || Flag(row["bDownPayment"]) || Flag(row["bOverpay"])), "Akun Giro / Down Payment / Overpay sudah Rekening Kas.");
        }

        var renamed = !isNew && !string.Equals(code, old, StringComparison.OrdinalIgnoreCase);
        if (isNew || renamed)
        {
            Require(await work.Row("SELECT Kode FROM tbakun WHERE Kode=@k", new() { ["k"] = code }) is null, "Kode ini sudah digunakan.");
        }

        var parent = Parent(code);
        if (parent != "")
        {
            var head = await work.Row("SELECT Kode FROM tbakun WHERE Kode=@k AND Kode<>@lama FOR UPDATE", new() { ["k"] = parent, ["lama"] = old });
            var reason = $"Tidak dapat membuat Akun Master '{parent}': ";
            Require(head is not null, reason + $"akun {parent} tidak ditemukan.");
            Require(await work.Row("SELECT KodeAkun FROM tbju_item WHERE KodeAkun=@k LIMIT 1", new() { ["k"] = parent }) is null, reason + "sudah digunakan dalam transaksi.");
            var defaults = (await work.Row("SELECT * FROM tbumum LIMIT 1"))!;
            Require(!DefaultPostings.Any(name => string.Equals(Text(defaults["KodeAkun" + name]), parent, StringComparison.OrdinalIgnoreCase)),
                reason + "sudah digunakan dalam Posting Akun Default (Preferensi).");
        }

        var values = new Dictionary<string, object?>
        {
            ["kode"] = code, ["lama"] = old, ["nama"] = draft.Nama, ["kelompok"] = draft.Kelompok, ["sub"] = subGroup == "" ? null : subGroup,
            ["normal"] = draft.Normal, ["kas"] = cash ? "1" : "0", ["edc"] = draft.MesinEdc ? "1" : "0", ["mu"] = currency,
        };
        if (isNew)
        {
            await work.Run("""
                INSERT INTO tbakun (Kode, Nama, KodeTipeAkun, KodeTipeLR, KolomNormal, bRekeningKas, bGiro, bOverpay, bDownPayment, bMaster, Init_KodeMU, Init_Kurs, Init_SaldoAwal, Init_SaldoAwalIDR, bMesinEDC)
                VALUES (@kode, @nama, @kelompok, @sub, @normal, @kas, '0', '0', '0', '0', @mu, '1', '0', '0', @edc)
                """, values);
        }
        else
        {
            var children = renamed
                ? (await work.Rows("SELECT Kode FROM tbakun WHERE Kode LIKE @k ORDER BY Kode", new() { ["k"] = Children(old) })).Select(r => Text(r["Kode"])).ToList()
                : [];
            Require(children.All(c => (code + c[old.Length..]).Count(x => x == '.') <= 2), "Kode baru membuat akun anaknya lebih dari tiga tingkat.");

            // Semua transaksi ikut berganti kode lewat foreign key (ON UPDATE CASCADE).
            await work.Run("""
                UPDATE tbakun SET Kode=@kode, Nama=@nama, KodeTipeAkun=@kelompok, KodeTipeLR=@sub, KolomNormal=@normal,
                  bRekeningKas=@kas, bMesinEDC=@edc, Init_KodeMU=@mu WHERE Kode=@lama
                """, values);
            foreach (var child in children)
            {
                await work.Run("UPDATE tbakun SET Kode=@baru WHERE Kode=@anak", new() { ["baru"] = code + child[old.Length..], ["anak"] = child });
            }

            await work.Run("UPDATE tbextra SET _value=@kode WHERE _key IN ('KodeAkunHutangEkspedisi','KodeAkunBiayaEkspedisi') AND _value=@lama", values);
            await work.Run("UPDATE tbuser_aksesbatas SET KodeAkun=REPLACE(KodeAkun, CONCAT('|',@lama,'|'), CONCAT('|',@kode,'|')) WHERE INSTR(KodeAkun, CONCAT('|',@lama,'|'))>0", values);
        }

        if (parent != "")
        {
            await work.Run("UPDATE tbakun SET bMaster=@tingkat WHERE Kode=@k", new() { ["k"] = parent, ["tingkat"] = parent.Contains('.') ? "2" : "1" });
        }

        await UnflagAsync(work, Parent(old));

        var summary = $"{code}|{draft.Nama}";
        await LogAsync(work, userId, workstation, isNew ? "BARU" : "UBAH", isNew ? summary : before, isNew ? "" : summary);
        try
        {
            await work.CommitAsync();
        }
        catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            throw new PurchaseRejectedException("Kode ini sudah digunakan.");
        }
    }

    public async Task DeleteAsync(string kode, int versi, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, kode, cancellationToken);
        var (row, current) = await ReadAsync(work, kode);
        Require(current == versi, ChangedByOther);
        RequireSupported(await LegacyMySqlSalesWriter.ReadCompanyAsync(work));
        await RequireRightAsync(work, userId, "HakHapus", "menghapus");
        var code = Text(row["Kode"]);
        Require(await work.Row("SELECT Kode FROM tbakun WHERE Kode LIKE @k LIMIT 1", new() { ["k"] = Children(code) }) is null, "Tidak dapat menghapus Akun Master.");

        try
        {
            await work.Run("DELETE FROM tbakun WHERE Kode=@k", new() { ["k"] = code });
        }
        catch (MySqlException ex) when (ex.ErrorCode is MySqlErrorCode.RowIsReferenced or MySqlErrorCode.RowIsReferenced2)
        {
            throw new PurchaseRejectedException($"Tidak dapat menghapus {code}: sudah ada data yang menggunakan Kode Akun ini.");
        }

        await UnflagAsync(work, Parent(code));
        await LogAsync(work, userId, workstation, "HAPUS", $"{code}|{Text(row["Nama"])}", "");
        await work.CommitAsync();
    }

    // Sub Kelompok Pendapatan & Biaya (frmTipeLR / fInput_TipeLR).
    private const string SubGroupLog = "Sub Kelompok Pendapatan & Biaya";

    public async Task<List<SubGroup>> SubGroupsAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows("SELECT Kode, Nama, Label FROM tbtipelr ORDER BY Kode");
        return rows.Select(r => new SubGroup(Text(r["Kode"]), Text(r["Nama"]), Text(r["Label"]), Stamp(r))).ToList();
    }

    /// <param name="kodeLama">Kosong untuk sub kelompok baru.</param>
    public async Task SaveSubGroupAsync(SubGroup draft, string? kodeLama, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        var isNew = string.IsNullOrEmpty(kodeLama);
        Require(draft.Kode.Length > 0, "Kode belum diisi.");
        Require(draft.Nama.Length > 0, "Nama belum diisi.");
        Require(draft.Label.Length > 0, "Label Jumlah belum diisi.");
        Require(draft.Kode.Length <= 100 && draft.Nama.Length <= 255 && draft.Label.Length <= 255, "Isian terlalu panjang.");

        await using var work = await Work.OpenAsync(connectionString, draft.Kode, cancellationToken);
        var before = isNew ? "" : await ReadSubGroupAsync(work, kodeLama!, draft.Versi);
        if (isNew || !string.Equals(draft.Kode, kodeLama, StringComparison.OrdinalIgnoreCase))
        {
            Require(await work.Row("SELECT Kode FROM tbtipelr WHERE Kode=@k", new() { ["k"] = draft.Kode }) is null, "Kode ini sudah digunakan.");
        }

        // Akun yang memakai kode ini ikut berganti lewat foreign key.
        await work.Run(isNew
                ? "INSERT INTO tbtipelr (Kode, Nama, Label) VALUES (@kode, @nama, @label)"
                : "UPDATE tbtipelr SET Kode=@kode, Nama=@nama, Label=@label WHERE Kode=@lama",
            new() { ["kode"] = draft.Kode, ["nama"] = draft.Nama, ["label"] = draft.Label, ["lama"] = kodeLama });
        var summary = $"{draft.Nama}|{draft.Label}";
        await LogAsync(work, userId, workstation, isNew ? "BARU" : "UBAH", isNew ? summary : before, isNew ? "" : summary, SubGroupLog);
        await work.CommitAsync();
    }

    public async Task DeleteSubGroupAsync(string kode, int versi, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, kode, cancellationToken);
        var before = await ReadSubGroupAsync(work, kode, versi);
        try
        {
            await work.Run("DELETE FROM tbtipelr WHERE Kode=@noForm");
        }
        catch (MySqlException ex) when (ex.ErrorCode is MySqlErrorCode.RowIsReferenced or MySqlErrorCode.RowIsReferenced2)
        {
            throw new PurchaseRejectedException($"Tidak dapat menghapus {kode}: sudah dipakai Kode Akun.");
        }

        await LogAsync(work, userId, workstation, "HAPUS", before[..Math.Min(before.Length, 255)], "", SubGroupLog);
        await work.CommitAsync();
    }

    /// <summary>"Nama|Label" yang tersimpan; ditolak kalau sudah diubah user lain.</summary>
    private static async Task<string> ReadSubGroupAsync(Work work, string kode, int versi)
    {
        var row = await work.Row("SELECT Kode, Nama, Label FROM tbtipelr WHERE Kode=@k FOR UPDATE", new() { ["k"] = kode })
            ?? throw new PurchaseRejectedException("Sub kelompok tidak ditemukan.");
        Require(Stamp(row) == versi, "Sub kelompok sudah diubah user lain. Muat ulang.");
        return $"{Text(row["Nama"])}|{Text(row["Label"])}";
    }

    private static void RequireSupported(Dictionary<string, object> company)
    {
        var settings = Text(company["SettingLain"]);
        var duplicates = settings.Split('|').Any(x => x.StartsWith("DatabaseTargetDuplikasi=", StringComparison.Ordinal) && x.Split('=', 2)[1].Trim() != "");
        Require(!settings.Contains("|bPakaiCabang|") && !duplicates,
            "Pemisahan cabang / duplikasi data ke database lain belum didukung; ubah lewat TokoPro lama.");
    }

    private static async Task RequireRightAsync(Work work, string userId, string column, string action)
    {
        var user = await work.Row($"SELECT IFNULL({column},'') Hak FROM tbuser WHERE IDUser=@user", new() { ["user"] = userId })
            ?? throw new PurchaseRejectedException("User tidak ditemukan.");
        Require(Text(user["Hak"]).Contains("|KODEAKUN|"), $"User ini tidak berhak {action} Kode Akun.");
    }

    /// <summary>Induk yang sudah tidak punya anak kembali jadi akun biasa.</summary>
    private static async Task UnflagAsync(Work work, string parent)
    {
        if (parent == "") return;
        if (await work.Row("SELECT Kode FROM tbakun WHERE Kode LIKE @k LIMIT 1", new() { ["k"] = Children(parent) }) is null)
        {
            await work.Run("UPDATE tbakun SET bMaster='0' WHERE Kode=@k", new() { ["k"] = parent });
        }
    }

    private static async Task<(Dictionary<string, object> Row, int Versi)> ReadAsync(Work work, string kode)
    {
        var row = await work.Row("SELECT * FROM tbakun WHERE Kode=@k FOR UPDATE", new() { ["k"] = kode })
            ?? throw new PurchaseRejectedException("Akun tidak ditemukan.");
        return (row, Stamp(row));
    }

    private static int Stamp(Dictionary<string, object> row)
    {
        var content = string.Join('\u001f', row.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => Convert.ToString(p.Value, CultureInfo.InvariantCulture)));
        return BitConverter.ToInt32(SHA256.HashData(Encoding.UTF8.GetBytes(content))) & int.MaxValue;
    }

    private static Task LogAsync(Work work, string userId, string workstation, string type, string before, string after, string form = "Kode Akun") =>
        work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, @form, @noForm, @tipe, CURDATE(), CURTIME(), @awal, @akhir)
            """,
            new() { ["user"] = userId, ["form"] = form, ["komputer"] = workstation, ["noForm"] = work.Parameters["noForm"], ["tipe"] = type, ["awal"] = before, ["akhir"] = after });

    private static string Parent(string code) => code.LastIndexOf('.') is var dot && dot > 0 ? code[..dot] : "";
    private static string Children(string code) => code.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + ".%";
    private static bool Flag(object value) => Text(value) is "1" or "True";
    private static string Text(object value) => value is null or DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    private static decimal Number(object value) => value is null or DBNull ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new PurchaseRejectedException(message);
    }
}

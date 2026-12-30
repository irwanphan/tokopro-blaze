using System.Globalization;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

/// <param name="Tipe">"FB" faktur pembelian atau "RB" retur pembelian. Retur bernilai minus, seperti di TokoPro lama.</param>
public sealed record PaymentItem(string Tipe, string NoFaktur, decimal Bayar, decimal Diskon = 0);

/// <summary>Pelunasan hutang: faktur dan retur satu pemasok, mata uang utama, satu akun kas/bank.</summary>
/// <param name="KodeAkun">Boleh kosong kalau retur menutup seluruh faktur, sehingga tidak ada uang keluar.</param>
public sealed record PaymentDraft(
    string NoForm, DateTime TglForm, DateTime TglSetor, string KodePemasok, string KodeAkun, string Catatan, List<PaymentItem> Items);

/// <summary>Faktur atau retur yang belum lunas; <paramref name="Halangan"/> berisi alasan kalau belum bisa dilunasi di sini.</summary>
public sealed record OpenBill(string Tipe, string NoFaktur, DateTime TglForm, DateTime? JatuhTempo, string NotaPemasok, decimal Total, decimal Sisa, string? Halangan);

public sealed record PaymentSupplier(string Kode, string Nama);
public sealed record PaymentOptions(List<PaymentSupplier> Suppliers, List<ReceiptAccount> Accounts);
public sealed record PaymentRow(string NoForm, DateTime TglForm, DateTime TglSetor, string Pemasok, string Akun, decimal Total, decimal Diskon, string Catatan);

/// <param name="Bills">Faktur dan retur dalam pelunasan ini dan yang lain yang belum lunas.</param>
public sealed record StoredPayment(PaymentDraft Draft, int Versi, List<OpenBill> Bills);

/// <summary>
/// Menyimpan pelunasan hutang ke database legacy, meniru <c>SIMPAN</c> di frmLunasBeli.vb, lihat docs/input-pelunasan-hutang.md.
/// </summary>
public sealed class LegacyMySqlPaymentWriter(string connectionString)
{
    // Sisa faktur positif, sisa retur dan Debit Note minus, seperti daftar di TokoPro lama.
    private const string OpenBillTemplate = """
        SELECT * FROM (
          SELECT 'FB' Tipe, t.NoForm, t.TglForm, t.JatuhTempo, IFNULL(t.NotaPemasok,'') Nota, t.TotalNET Total,
            t.TotalNET-(t.JumlahVia1+t.JumlahVia2)-FB_JUMLUNAS(t.NoForm,@kecuali) Sisa,
            IFNULL(t.DiskonSB,0) DiskonSB, t.TglDiskonSB, IFNULL(t.JumlahSaldo,0) JumlahSaldo
          FROM tbfakturbeli t
          WHERE t.TipeForm='FB' AND t.KodePemasok=@pemasok AND t.KodeMU=(SELECT KodeMU FROM tbumum LIMIT 1) AND t.SubTotal<>0
            AND (t.bLunas='0' OR t.NoForm IN (SELECT NoFaktur FROM tblunasbeli_item WHERE NoForm=@kecuali AND TipeForm='FB'))
          UNION ALL
          SELECT 'RB', t.NoForm, t.TglForm, NULL, IFNULL(f.NotaPemasok,''), -t.TotalNET,
            -(t.TotalNET-(t.JumlahVia1+t.JumlahVia2))-RB_JUMLUNAS_SISA,
            0, NULL, IFNULL(t.JumlahSaldo,0)
          FROM tbreturbeli t LEFT JOIN tbfakturbeli f ON f.NoForm=t.FB_Teretur
          WHERE t.KodePemasok=@pemasok AND t.KodeMU=(SELECT KodeMU FROM tbumum LIMIT 1) AND t.SubTotal<>0
            AND t.NoForm NOT IN (SELECT NoFormRB FROM tbfbdn WHERE NoFormRB IS NOT NULL)
            AND (t.bLunas='0' OR t.NoForm IN (SELECT NoRetur FROM tblunasbeli_item WHERE NoForm=@kecuali AND TipeForm='RB'))
          UNION ALL
          SELECT 'DN', t.NoForm, t.TglForm, NULL, '', -t.TotalNET,
            -(t.TotalNET-(t.JumlahVia1+t.JumlahVia2))-FB_JUMLUNAS(t.NoForm,@kecuali),
            0, NULL, IFNULL(t.JumlahSaldo,0)
          FROM tbfakturbeli t
          WHERE t.TipeForm='DN' AND t.KodePemasok=@pemasok AND t.KodeMU=(SELECT KodeMU FROM tbumum LIMIT 1) AND t.SubTotal<>0
            AND t.NoForm NOT IN (SELECT NoFormDN FROM tbfbdn WHERE NoFormDN IS NOT NULL)
            AND (t.bLunas='0' OR t.NoForm IN (SELECT NoFaktur FROM tblunasbeli_item WHERE NoForm=@kecuali AND TipeForm='DN'))
        ) x
        """;

    // RB_JUMLUNAS menjumlah bayar retur, yang sudah minus.
    private static readonly string BillSql = OpenBillTemplate.Replace("RB_JUMLUNAS_SISA", "RB_JUMLUNAS(t.NoForm,@kecuali)");

    /// <summary>Kas dan bank biasa; giro, uang muka, lebih bayar, dan mesin EDC belum didukung.</summary>
    private const string CashAccount =
        "bMaster='0' AND bRekeningKas='1' AND KodeTipeAkun='01' AND IFNULL(bGiro,'0')<>'1' AND IFNULL(bOverpay,'0')<>'1' " +
        "AND IFNULL(bDownPayment,'0')<>'1' AND IFNULL(bMesinEDC,'0')<>'1'";

    public async Task<PaymentOptions> OptionsAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var suppliers = await work.Rows("SELECT Kode, Nama FROM tbpemasok WHERE IFNULL(bNonAktif,'0')<>'1' ORDER BY Nama");
        var accounts = await work.Rows($"SELECT Kode, Nama FROM tbakun WHERE {CashAccount} ORDER BY Kode");
        return new PaymentOptions(
            suppliers.Select(r => new PaymentSupplier(Text(r["Kode"]), Text(r["Nama"]))).ToList(),
            accounts.Select(r => new ReceiptAccount(Text(r["Kode"]), Text(r["Nama"]))).ToList());
    }

    /// <summary>Usulan nomor berikutnya; user boleh menggantinya.</summary>
    public async Task<string> NextNumberAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var prefix = "LB/" + date.ToString("yy/MM/", CultureInfo.InvariantCulture);
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var last = await work.Row(
            "SELECT IFNULL(MAX(CAST(SUBSTRING(NoForm, 10) AS UNSIGNED)), 0) Nomor FROM tblunasbeli WHERE NoForm LIKE @prefix",
            new() { ["prefix"] = prefix + "%" });
        return prefix + (Number(last!["Nomor"]) + 1).ToString("000000", CultureInfo.InvariantCulture);
    }

    public async Task<List<OpenBill>> OpenBillsAsync(string supplier, DateTime date, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        return await ReadBillsAsync(work, supplier, date, "");
    }

    /// <summary>Yang bisa diisi; untuk ubah, baris pelunasan itu sendiri memakai sisa yang tersimpan.</summary>
    private static async Task<List<OpenBill>> ReadBillsAsync(Work work, string supplier, DateTime date, string editing)
    {
        var values = new Dictionary<string, object?> { ["pemasok"] = supplier, ["tgl"] = date.Date, ["kecuali"] = editing };
        var stored = await StoredDueAsync(work, editing);
        var rows = await work.Rows(BillSql + """
             WHERE x.TglForm<=@tgl OR x.NoForm IN (SELECT IFNULL(NoFaktur, NoRetur) FROM tblunasbeli_item WHERE NoForm=@kecuali)
            ORDER BY x.Tipe, x.NoForm
            """, values);
        return rows.Select(r => ToBill(r, date))
            // Pakai sisa yang tersimpan kalau lebih kecil nilainya daripada sisa sekarang.
            .Select(b => stored.TryGetValue(b.NoFaktur, out var due) && Math.Abs(due) < Math.Abs(b.Sisa) ? b with { Sisa = due } : b)
            .Where(b => b.Tipe == "FB" ? b.Sisa > 0 : b.Sisa < 0).ToList();
    }

    private static async Task<Dictionary<string, decimal>> StoredDueAsync(Work work, string noForm) =>
        (await work.Rows("SELECT IFNULL(NoFaktur, NoRetur) Nomor, JumlahHutang FROM tblunasbeli_item WHERE NoForm=@nomor AND TipeForm IN ('FB','RB','DN')",
            new() { ["nomor"] = noForm }))
        .ToDictionary(r => Text(r["Nomor"]), r => Number(r["JumlahHutang"]), StringComparer.OrdinalIgnoreCase);

    public async Task<List<PaymentRow>> ListAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows("""
            SELECT l.NoForm, l.TglForm, l.TglEfektif, IFNULL(p.Nama,'') Pemasok,
              CONCAT_WS(', ', a.Nama, b.Nama) Akun, IFNULL(l.TotalNET,0) Total, IFNULL(l.TotalDiskon,0) Diskon, IFNULL(l.Catatan,'') Catatan
            FROM tblunasbeli l LEFT JOIN tbpemasok p ON p.Kode=l.KodePemasok
              LEFT JOIN tbakun a ON a.Kode=l.KodeAkunVia1 LEFT JOIN tbakun b ON b.Kode=l.KodeAkunVia2
            WHERE l.TglForm BETWEEN @dari AND @sampai ORDER BY l.TglForm DESC, l.NoForm DESC LIMIT 5000
            """, new() { ["dari"] = from.Date, ["sampai"] = to.Date });
        return rows.Select(r => new PaymentRow(Text(r["NoForm"]), Date(r["TglForm"]), Date(r["TglEfektif"]), Text(r["Pemasok"]),
            Text(r["Akun"]), Number(r["Total"]), Number(r["Diskon"]), Text(r["Catatan"]))).ToList();
    }

    /// <summary>Membaca pelunasan untuk diubah atau dihapus; ditolak kalau tidak boleh.</summary>
    public async Task<StoredPayment> LoadAsync(string noForm, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, versi) = await ReadEditableAsync(work);
        var items = await work.Rows(
            "SELECT TipeForm, IFNULL(NoFaktur, NoRetur) Nomor, JumlahBayar, JumlahDiskon FROM tblunasbeli_item WHERE NoForm=@noForm ORDER BY NoItem");
        var draft = new PaymentDraft(noForm, Date(header["TglForm"]), Date(header["TglEfektif"]), Text(header["KodePemasok"]),
            Text(header["KodeAkunVia1"]), Text(header["Catatan"]),
            items.Select(i => new PaymentItem(Text(i["TipeForm"]), Text(i["Nomor"]), Number(i["JumlahBayar"]), Number(i["JumlahDiskon"]))).ToList());
        return new StoredPayment(draft, versi, await ReadBillsAsync(work, draft.KodePemasok, draft.TglForm, noForm));
    }

    /// <summary>
    /// Pelunasan yang sudah dipakai transaksi lain ditolak seperti di TokoPro lama. Pelunasan yang memakai fitur di luar
    /// layar ini juga ditolak, supaya isinya tidak hilang saat disimpan ulang.
    /// </summary>
    private static async Task<(Dictionary<string, object> Header, int Versi)> ReadEditableAsync(Work work)
    {
        var header = await work.Row("SELECT * FROM tblunasbeli WHERE NoForm=@noForm FOR UPDATE")
            ?? throw new PurchaseRejectedException("Pelunasan tidak ditemukan.");
        Require(Text(header["NoFormUseOverpay"]) == "", $"Lebih bayarnya sudah dipakai {Text(header["NoFormUseOverpay"])}.");

        var company = await LegacyMySqlSalesWriter.ReadCompanyAsync(work);
        var via1 = Number(header["JumlahVia1"]);
        var plain = Text(header["KodePemasok"]) != "" && Text(header["KodeMU"]) == Text(company["KodeMU"]) && Text(header["NoPrefix"]) == ""
            && new[] { "JumlahVia2", "JumlahSaldo", "JumlahOverpay" }.All(column => Number(header[column]) == 0)
            && (via1 == 0 || await work.Row($"SELECT Kode FROM tbakun WHERE Kode=@akun AND {CashAccount}", new() { ["akun"] = Text(header["KodeAkunVia1"]) }) is not null);
        Require(plain && await work.Row("""
            SELECT 1 FROM tblunasbeli_item WHERE NoForm=@noForm
              AND (TipeForm NOT IN ('FB','RB','DN') OR IFNULL(NoFaktur, NoRetur) IS NULL OR DiskonSB<>0 OR DiskonSBMU<>0
                OR DiskonPlus<>JumlahDiskon OR IFNULL(DiskonPersen,'') NOT IN ('','0') OR IFNULL(DasarDiskon,'') NOT IN ('','0'))
            UNION ALL SELECT 1 FROM tblbbiaya WHERE NoForm=@noForm
            UNION ALL SELECT 1 FROM tbbg WHERE TipeFormOUT='LB' AND NoFormOUT=@noForm
            UNION ALL SELECT 1 FROM tbdp WHERE TipeFormUseDP='LB' AND NoFormUseDP=@noForm
            UNION ALL SELECT 1 FROM tblunasbeli WHERE TipeFormUseOverpay='LB' AND NoFormUseOverpay=@noForm
            UNION ALL SELECT 1 FROM tbfakturbeli WHERE TipeFormUseOverpay='LB' AND NoFormUseOverpay=@noForm
            LIMIT 1
            """) is null
            && via1 == Number((await work.Row("SELECT IFNULL(SUM(JumlahBayar),0) Total FROM tblunasbeli_item WHERE NoForm=@noForm"))!["Total"]),
            "Pelunasan ini memakai fitur yang belum didukung (mis. diskon persen, giro, atau dua akun); ubah atau hapus lewat TokoPro lama.");

        var version = await work.Row("SELECT Versi FROM tbversiform WHERE TipeForm='LB' AND NoForm=@noForm");
        return (header, version is null ? 0 : (int)Number(version["Versi"]));
    }

    /// <summary>Hak ubah/hapus pelunasan; yang sudah dicetak atau diperiksa butuh LL_UBAHCETAK.</summary>
    private static async Task RequireRightAsync(Work work, string userId, string column, Dictionary<string, object> header)
    {
        var user = await work.Row($"SELECT IFNULL({column},'') Hak, IFNULL(HakAkses,'') Akses FROM tbuser WHERE IDUser=@user", new() { ["user"] = userId })
            ?? throw new PurchaseRejectedException("User tidak ditemukan.");
        Require(Text(user["Hak"]).Contains("|LB|"), "User ini tidak berhak mengubah atau menghapus pelunasan hutang.");
        var locked = Number(header["bCetak"]) > 0 || await work.Row("SELECT NoFormLB FROM tbperiksa WHERE NoFormLB=@noForm LIMIT 1") is not null;
        Require(!locked || Text(user["Akses"]).Contains("|LL_UBAHCETAK|"),
            "Pelunasan sudah dicetak atau diperiksa; user ini tidak berhak mengubah atau menghapusnya.");
    }

    public async Task DeleteAsync(string noForm, int versi, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, stored) = await ReadEditableAsync(work);
        Require(stored == versi, ChangedByOther);
        await RequireRightAsync(work, userId, "HakHapus", header);
        var date = Date(header["TglForm"]);
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, await LegacyMySqlSalesWriter.ReadCompanyAsync(work), date);
        var summary = await SummaryAsync(work, header);

        await work.Run("""
            UPDATE tbfakturbeli t JOIN tblunasbeli_item i ON i.NoFaktur=t.NoForm
            SET t.bLunas=IF(t.TotalNET-t.JumlahVia1-t.JumlahVia2-FB_JUMLUNAS(t.NoForm,@noForm)<=0,'1','0')
            WHERE i.NoForm=@noForm AND t.TipeForm='FB'
            """);
        await work.Run("""
            UPDATE tbfakturbeli t JOIN tblunasbeli_item i ON i.NoFaktur=t.NoForm
            SET t.bLunas=IF(t.TotalNET-t.JumlahVia1-t.JumlahVia2+FB_JUMLUNAS(t.NoForm,@noForm)<=0,'1','0')
            WHERE i.NoForm=@noForm AND t.TipeForm='DN'
            """);
        await work.Run("""
            UPDATE tbreturbeli t JOIN tblunasbeli_item i ON i.NoRetur=t.NoForm
            SET t.bLunas=IF(t.TotalNET-t.JumlahVia1-t.JumlahVia2+RB_JUMLUNAS(t.NoForm,@noForm)<=0,'1','0')
            WHERE i.NoForm=@noForm
            """);
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('LB/',@noForm)");
        await work.Run("DELETE FROM tblunasbeli WHERE NoForm=@noForm");
        // Versi negatif menandai pelunasan yang sudah dihapus.
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('LB', @noForm, -1) ON DUPLICATE KEY UPDATE Versi=-(ABS(Versi)+1)");
        await LogAsync(work, userId, workstation, "HAPUS", date, summary, "");
        await work.CommitAsync();
    }

    private const string ChangedByOther = "Pelunasan sudah diubah user lain; buka ulang lalu ulangi.";

    /// <summary>"Nama pemasok|total|diskon" seperti yang dicatat TokoPro.</summary>
    private static async Task<string> SummaryAsync(Work work, Dictionary<string, object> header)
    {
        var supplier = await work.Row("SELECT Nama FROM tbpemasok WHERE Kode=@kode", new() { ["kode"] = Text(header["KodePemasok"]) });
        return $"{(supplier is null ? "" : Text(supplier["Nama"]))}|{Amount(Number(header["TotalNET"]))}|{Amount(Number(header["TotalDiskon"]))}";
    }

    private static string Amount(decimal value) => value.ToString("#,##0", CultureInfo.GetCultureInfo("id-ID"));

    private static Task LogAsync(Work work, string userId, string workstation, string type, DateTime date, string before, string after) =>
        work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, 'Pelunasan Hutang', CONCAT(@noForm,' [',DATE_FORMAT(@tanggal,'%Y-%m-%d'),']'), @tipe, CURDATE(), CURTIME(), @awal, @akhir)
            """,
            new() { ["user"] = userId, ["komputer"] = workstation, ["noForm"] = work.Parameters["noForm"], ["tanggal"] = date, ["tipe"] = type, ["awal"] = before, ["akhir"] = after });

    private static OpenBill ToBill(Dictionary<string, object> row, DateTime date)
    {
        var earlyDiscount = Number(row["DiskonSB"]) != 0 && row["TglDiskonSB"] is not DBNull && Date(row["TglDiskonSB"]) >= date.Date;
        var blocked =
            earlyDiscount ? "Masih dapat diskon pelunasan cepat; lunasi lewat TokoPro lama."
            : Number(row["JumlahSaldo"]) != 0 ? "Punya kembalian; lunasi lewat TokoPro lama."
            : null;
        return new OpenBill(Text(row["Tipe"]), Text(row["NoForm"]), Date(row["TglForm"]),
            row["JatuhTempo"] is DBNull ? null : Date(row["JatuhTempo"]), Text(row["Nota"]),
            Number(row["Total"]), Number(row["Sisa"]), blocked);
    }

    /// <param name="approver">User yang sudah diverifikasi berhak meloloskan diskon yang lebih besar dari bayarnya.</param>
    public Task<decimal> SaveAsync(PaymentDraft draft, string userId, string workstation, string? approver = null, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, approver, null, cancellationToken);

    public Task<decimal> UpdateAsync(PaymentDraft draft, int versi, string userId, string workstation, string? approver = null, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, approver, versi, cancellationToken);

    private async Task<decimal> WriteAsync(PaymentDraft draft, string userId, string workstation, string? approver, int? versi, CancellationToken cancellationToken)
    {
        try
        {
            await using var work = await Work.OpenAsync(connectionString, draft.NoForm, cancellationToken);
            var total = await RunAsync(work, draft, userId, workstation, approver, versi);
            await work.CommitAsync();
            return total;
        }
        catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            throw new PurchaseRejectedException($"No Form '{draft.NoForm}' sudah digunakan.");
        }
    }

    private static async Task<decimal> RunAsync(Work work, PaymentDraft draft, string userId, string workstation, string? approver, int? versi)
    {
        var date = draft.TglForm.Date;
        Require(draft.NoForm != "", "No Form belum diisi.");
        Require(draft.NoForm.Length <= 30, "No Form terlalu panjang.");
        var items = draft.Items.Where(i => i.Bayar != 0 || i.Diskon != 0).ToList();
        Require(items.Count > 0, "Pelunasan belum diisi.");
        Require(items.All(i => i.Tipe is "FB" or "RB" or "DN"), "Jenis baris tidak dikenal.");
        Require(items.All(i => i.Tipe == "FB" ? i.Bayar >= 0 && i.Diskon >= 0 : i.Bayar <= 0 && i.Diskon == 0),
            "Faktur diisi positif, retur dan Debit Note diisi minus tanpa diskon.");
        var total = items.Sum(i => i.Bayar);
        var discount = items.Sum(i => i.Diskon);
        Require(total >= 0, "Retur / Debit Note lebih besar dari faktur yang dibayar.");
        var overDiscount = items.Any(i => i.Diskon > i.Bayar && i.Tipe == "FB");
        Require(!overDiscount || approver is not null,
            "Diskon lebih besar dari jumlah bayar; perlu password user yang berhak memeriksa pelunasan.");
        Require(items.Select(i => i.NoFaktur.ToUpperInvariant()).Distinct().Count() == items.Count, "Faktur yang sama diisi dua kali.");

        var company = await LegacyMySqlSalesWriter.ReadCompanyAsync(work);
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, date);
        var settings = Text(company["SettingLain"]);
        var values = new Dictionary<string, object?>
        {
            ["noForm"] = draft.NoForm, ["tgl"] = date, ["setor"] = draft.TglSetor.Date, ["pemasok"] = draft.KodePemasok,
            ["akun"] = total == 0 ? null : draft.KodeAkun, ["catatan"] = draft.Catatan, ["total"] = total, ["diskon"] = discount,
            ["jurnal"] = "LB/" + draft.NoForm, ["kecuali"] = versi is null ? "" : draft.NoForm,
        };

        // Untuk ubah: isi lama dibaca dulu, dan baris yang sudah ada memakai sisa hutang yang tersimpan.
        var stored = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        var beforeLog = "";
        if (versi is null)
        {
            Require(await work.Row("SELECT NoForm FROM tblunasbeli WHERE NoForm=@noForm", values) is null, $"No Form '{draft.NoForm}' sudah digunakan.");
        }
        else
        {
            var (before, current) = await ReadEditableAsync(work);
            Require(current == versi, ChangedByOther);
            await RequireRightAsync(work, userId, "HakUbah", before);
            Require(Text(before["KodePemasok"]).Equals(draft.KodePemasok, StringComparison.OrdinalIgnoreCase), "Pemasok pelunasan tidak bisa diganti.");
            var beforeDate = Date(before["TglForm"]);
            await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, beforeDate);
            beforeLog = $"{draft.NoForm} [{beforeDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}]|{await SummaryAsync(work, before)}";
            stored = await StoredDueAsync(work, draft.NoForm);
        }

        var supplier = await work.Row(
            "SELECT p.Nama, IFNULL(p.KodeAkunHutang, u.KodeAkunHutang) Hutang FROM tbpemasok p, tbumum u WHERE p.Kode=@pemasok", values)
            ?? throw new PurchaseRejectedException("Pemasok tidak ditemukan.");
        Require(total == 0 || await work.Row($"SELECT Kode FROM tbakun WHERE Kode=@akun AND {CashAccount}", values) is not null,
            "Akun kas/bank belum dipilih atau belum didukung.");

        // Faktur dan retur dikunci supaya sisanya tidak berubah oleh penyimpanan lain.
        var bills = new List<(OpenBill Bill, decimal Bayar, decimal Diskon)>();
        foreach (var item in items)
        {
            var table = item.Tipe == "RB" ? "tbreturbeli" : "tbfakturbeli";
            await work.Row($"SELECT NoForm FROM {table} WHERE NoForm=@faktur FOR UPDATE", new() { ["faktur"] = item.NoFaktur });
            var row = await work.Row(BillSql + " WHERE x.NoForm=@faktur AND x.Tipe=@tipe",
                new() { ["pemasok"] = draft.KodePemasok, ["faktur"] = item.NoFaktur, ["tipe"] = item.Tipe, ["kecuali"] = values["kecuali"] })
                ?? throw new PurchaseRejectedException($"{item.NoFaktur} tidak ditemukan, sudah lunas, atau bukan milik pemasok ini.");
            var bill = ToBill(row, draft.TglSetor);
            Require(bill.Halangan is null, $"{bill.NoFaktur}: {bill.Halangan}");
            var currentDue = bill.Sisa;
            if (stored.TryGetValue(bill.NoFaktur, out var due))
            {
                var paidByOthers = Number((await work.Row($"SELECT {(item.Tipe == "RB" ? "RB" : "FB")}_JUMLUNAS(@faktur,@kecuali) Jumlah",
                    new() { ["faktur"] = bill.NoFaktur, ["kecuali"] = values["kecuali"] }))!["Jumlah"]);
                Require(paidByOthers != 0 || due == bill.Sisa, $"Sisa hutang {bill.NoFaktur} tidak sesuai lagi; ubah lewat TokoPro lama.");
                bill = bill with { Sisa = due };
            }

            var amount = Math.Abs(item.Bayar + item.Diskon);
            Require(amount <= Math.Abs(bill.Sisa) && amount <= Math.Abs(currentDue),
                $"Jumlah bayar dan diskon {bill.NoFaktur} lebih besar dari sisa ({bill.Sisa.ToString("#,##0.##", CultureInfo.GetCultureInfo("id-ID"))}).");
            Require(settings.Contains("|PelunasanSebelumTglFormFaktur|") || bill.TglForm <= date,
                $"Tidak dapat melunasi {bill.NoFaktur} yang bertanggal sesudah pelunasan.");
            Require(versi is not null || await work.Row("""
                SELECT NoForm FROM tblunasbeli_item WHERE (NoFaktur=@faktur OR NoRetur=@faktur) AND JumlahHutang0=@sisa LIMIT 1
                """, new() { ["faktur"] = bill.NoFaktur, ["sisa"] = bill.Sisa }) is null,
                $"Pelunasan {bill.NoFaktur} terduplikasi (sudah dibuat).");
            bills.Add((bill, item.Bayar, item.Diskon));
        }

        if (versi is null)
        {
            await work.Run("""
                INSERT INTO tblunasbeli (NoForm, TglForm, TglEfektif, bCetak, TipeFormUseOverpay, NoFormUseOverpay)
                VALUES (@noForm, @tgl, @setor, '0', '', '')
                """, values);
        }
        else
        {
            // Yang dikeluarkan dari pelunasan ikut jadi belum lunas, seperti di TokoPro lama.
            await work.Run("UPDATE tbfakturbeli t JOIN tblunasbeli_item i ON i.NoFaktur=t.NoForm SET t.bLunas='0' WHERE i.NoForm=@noForm", values);
            await work.Run("UPDATE tbreturbeli t JOIN tblunasbeli_item i ON i.NoRetur=t.NoForm SET t.bLunas='0' WHERE i.NoForm=@noForm", values);
        }

        await work.Run("""
            UPDATE tblunasbeli SET TglForm=@tgl, TglEfektif=@setor, NoPrefix='', KodePemasok=@pemasok,
              KodeMU=(SELECT KodeMU FROM tbumum LIMIT 1), KursMU='1', KursInfo='', TotalNET=@total, TotalDiskon=@diskon, Catatan=@catatan,
              bHanyaFaktur_JatuhTempo='0', bHanyaFaktur_MataUang='0', KodeAkunVia1=@akun, KodeAkunVia2=NULL, KodeAkunSaldo=NULL,
              JumlahVia1=@total, JumlahVia2='0', JumlahSaldo='0', JumlahOverpay='0'
            WHERE NoForm=@noForm
            """, values);

        await work.Run("DELETE FROM tblunasbeli_item WHERE NoForm=@noForm", values);
        var number = 0;
        // Urutan TokoPro: faktur dulu lalu retur, masing-masing menurut nomor.
        foreach (var (bill, bayar, potongan) in bills.OrderBy(b => b.Bill.Tipe).ThenBy(b => b.Bill.NoFaktur, StringComparer.OrdinalIgnoreCase))
        {
            await work.Run("""
                INSERT INTO tblunasbeli_item VALUES (@noForm, @no, @tipe, @faktur, @retur, NULL, NULL, NULL,
                  @sisa, @bayar, @potongan, '0', '0', @sisa, @bayar, @potongan, '0', '0', @potongan, '0')
                """, new()
                {
                    ["noForm"] = draft.NoForm, ["no"] = ++number, ["tipe"] = bill.Tipe,
                    ["faktur"] = bill.Tipe != "RB" ? bill.NoFaktur : null, ["retur"] = bill.Tipe == "RB" ? bill.NoFaktur : null,
                    ["sisa"] = bill.Sisa, ["bayar"] = bayar, ["potongan"] = potongan,
                });
        }

        await work.Run("""
            UPDATE tbfakturbeli t JOIN tblunasbeli_item i ON i.NoFaktur=t.NoForm
            SET t.bLunas=IF(t.TotalNET-t.JumlahVia1-t.JumlahVia2-FB_JUMLUNAS(t.NoForm,'')<=0,'1','0')
            WHERE i.NoForm=@noForm AND t.TipeForm='FB'
            """, values);
        await work.Run("""
            UPDATE tbfakturbeli t JOIN tblunasbeli_item i ON i.NoFaktur=t.NoForm
            SET t.bLunas=IF(t.TotalNET-t.JumlahVia1-t.JumlahVia2+FB_JUMLUNAS(t.NoForm,'')<=0,'1','0')
            WHERE i.NoForm=@noForm AND t.TipeForm='DN'
            """, values);
        await work.Run("""
            UPDATE tbreturbeli t JOIN tblunasbeli_item i ON i.NoRetur=t.NoForm
            SET t.bLunas=IF(t.TotalNET-t.JumlahVia1-t.JumlahVia2+RB_JUMLUNAS(t.NoForm,'')<=0,'1','0')
            WHERE i.NoForm=@noForm
            """, values);

        // Jurnal: hutang pada kas/bank dan diskon. TokoPro menyisipkan baris laba rugi kurs sesudah hutang, yang nol di
        // mata uang utama lalu dihapus, sehingga nomornya loncat satu. Baris bernilai nol tidak disimpan.
        await work.Run("DELETE FROM tbju WHERE NoForm=@jurnal", values);
        await work.Run("INSERT INTO tbju (NoForm, TglForm, bAuto) VALUES (@jurnal, @tgl, '1')", values);
        values["debet"] = total + discount;
        const string Line = """
            INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR)
            VALUES (@jurnal, @no, @kode, @ket, @d, @k, @d, @k)
            """;
        Task AddLine(int no, string account, string note, decimal debit, decimal credit) => work.Run(Line,
            new() { ["jurnal"] = values["jurnal"], ["no"] = no, ["kode"] = account, ["ket"] = note, ["d"] = debit, ["k"] = credit });

        if (total + discount != 0) await AddLine(1, Text(supplier["Hutang"]), "", total + discount, 0);
        var line = 2;
        if (total != 0) await AddLine(++line, draft.KodeAkun, "", 0, total);
        if (discount != 0)
        {
            var account = Text((await work.Row("SELECT KodeAkunDiskonLunasHutang Akun FROM tbumum LIMIT 1"))!["Akun"]);
            Require(account != "", "Akun diskon pelunasan hutang belum diisi di pengaturan.");
            await AddLine(++line, account, "Diskon Pelunasan Hutang ", 0, discount);
        }

        await work.Run("UPDATE tbju SET TotalDebet=@debet, TotalKredit=@debet, TotalDebetIDR=@debet, TotalKreditIDR=@debet WHERE NoForm=@jurnal", values);

        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('LB', @noForm, 1) ON DUPLICATE KEY UPDATE Versi=ABS(Versi)+1", values);
        if (overDiscount)
        {
            await work.Run(
                "INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir) VALUES (@user, @komputer, '', '', 'PERMIT', CURDATE(), CURTIME(), @awal, '')",
                new() { ["user"] = userId, ["komputer"] = workstation, ["awal"] = $"LAINNYA: Password dari {approver}" });
        }

        var summary = $"{Text(supplier["Nama"])}|{Amount(total)}|{Amount(discount)}";
        if (versi is null)
        {
            await LogAsync(work, userId, workstation, "BARU", date, summary, "");
        }
        else
        {
            await LogAsync(work, userId, workstation, "UBAH", date, beforeLog, $"{draft.NoForm} [{date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}]|{summary}");
            // Ubah membatalkan status sudah diperiksa.
            await work.Run("DELETE FROM tblog WHERE TipeLog='PERIKSA' AND TipeForm='LB' AND NoForm=@noForm", values);
            await work.Run("DELETE FROM tbperiksa WHERE NoFormLB=@noForm", values);
        }

        return total;
    }

    private static string Text(object value) => value is DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    private static decimal Number(object value) => value is DBNull || Text(value) == "" ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
    private static DateTime Date(object value) => Convert.ToDateTime(value, CultureInfo.InvariantCulture).Date;

    private static void Require(bool ok, string message)
    {
        if (!ok) throw new PurchaseRejectedException(message);
    }
}

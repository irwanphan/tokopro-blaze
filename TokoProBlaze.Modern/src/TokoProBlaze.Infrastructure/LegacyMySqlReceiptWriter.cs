using System.Globalization;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

public sealed record ReceiptItem(string NoFaktur, decimal Bayar, decimal Diskon = 0);

/// <summary>Pelunasan piutang: faktur satu pelanggan, mata uang utama, satu akun kas/bank.</summary>
public sealed record ReceiptDraft(
    string NoForm, DateTime TglForm, DateTime TglSetor, string KodePelanggan, string? KodeKolektor, string KodeAkun, string Catatan, List<ReceiptItem> Items, decimal LebihBayar = 0);

/// <summary>Faktur yang belum lunas; <paramref name="Halangan"/> berisi alasan kalau belum bisa dilunasi di sini.</summary>
public sealed record OpenInvoice(string NoFaktur, DateTime TglForm, DateTime JatuhTempo, string Salesman, decimal Total, decimal Sisa, string? Halangan);

public sealed record ReceiptCustomer(string Kode, string Nama);
public sealed record ReceiptAccount(string Kode, string Nama);
public sealed record ReceiptOptions(List<ReceiptCustomer> Customers, List<ReceiptAccount> Accounts, List<string> Collectors, bool WajibKolektor);
public sealed record ReceiptRow(string NoForm, DateTime TglForm, DateTime TglSetor, string Pelanggan, string Kolektor, string Akun, decimal Total, decimal Diskon, string Catatan);

/// <param name="Invoices">Faktur dalam pelunasan ini dan faktur lain yang belum lunas.</param>
public sealed record StoredReceipt(ReceiptDraft Draft, int Versi, List<OpenInvoice> Invoices);

/// <summary>
/// Menyimpan pelunasan piutang ke database legacy, meniru <c>SIMPAN</c> di frmLunasJual.vb, lihat docs/input-pelunasan-piutang.md.
/// </summary>
public sealed class LegacyMySqlReceiptWriter(string connectionString)
{
    // Sisa tagihan seperti yang dihitung TokoPro lama: pajak tidak ikut ditagih untuk pelanggan tipe pajak 02/03.
    private const string OpenInvoiceSql = """
        SELECT t.NoForm, t.TglForm, t.JatuhTempo, t.KodeSalesman, t.TotalNET,
          t.TotalNET-(t.JumlahVia1+t.JumlahVia2)-FJ_JUMLUNAS(t.NoForm,@kecuali) Sisa,
          IFNULL(p.KodeTipePajak,'') TipePajak, IFNULL(t.DiskonSB,0) DiskonSB, t.TglDiskonSB, IFNULL(t.JumlahSaldo,0) JumlahSaldo
        FROM tbfakturjual t JOIN tbpelanggan p ON p.Kode=t.KodePelanggan
        WHERE t.TipeForm='FJ' AND t.KodePelanggan=@pelanggan AND t.KodeMU=(SELECT KodeMU FROM tbumum LIMIT 1)
          AND (t.bLunas='0' OR t.NoForm IN (SELECT NoFaktur FROM tblunasjual_item WHERE NoForm=@kecuali AND TipeForm='FJ'))
        """;

    // Credit Note ikut pelunasan sebagai nilai minus, seperti di TokoPro lama.
    private const string OpenCreditNoteSql = """
        SELECT t.NoForm, t.TglForm, t.TglForm JatuhTempo, 'Credit Note' KodeSalesman, -t.TotalNET TotalNET,
          -(t.TotalNET-(t.JumlahVia1+t.JumlahVia2))-FJ_JUMLUNAS(t.NoForm,@kecuali) Sisa,
          '' TipePajak, 0 DiskonSB, NULL TglDiskonSB, 0 JumlahSaldo
        FROM tbfakturjual t
        WHERE t.TipeForm='CN' AND t.KodePelanggan=@pelanggan AND t.KodeMU=(SELECT KodeMU FROM tbumum LIMIT 1) AND t.SubTotal<>0
          AND NOT EXISTS (SELECT 1 FROM tbfjcn f WHERE f.NoFormCN=t.NoForm)
          AND (t.bLunas='0' OR t.NoForm IN (SELECT NoFaktur FROM tblunasjual_item WHERE NoForm=@kecuali AND TipeForm='CN'))
        """;

    /// <summary>Jumlah harus searah dengan sisanya (Credit Note minus) dan tidak melebihinya.</summary>
    private static bool Within(decimal amount, decimal left) => left < 0 ? amount <= 0 && amount >= left : amount >= 0 && amount <= left;

    public async Task<ReceiptOptions> OptionsAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var customers = await work.Rows("SELECT Kode, Nama FROM tbpelanggan WHERE IFNULL(bNonAktif,'0')<>'1' ORDER BY Nama");
        var accounts = await work.Rows($"SELECT Kode, Nama FROM tbakun WHERE {CashAccount} ORDER BY Kode");
        var collectors = await work.Rows("SELECT Kode FROM tbkolektor WHERE bNonAktif='0' ORDER BY Kode");
        var company = await work.Row("SELECT bPakaiKolektor FROM tbumum LIMIT 1");
        return new ReceiptOptions(
            customers.Select(r => new ReceiptCustomer(Text(r["Kode"]), Text(r["Nama"]))).ToList(),
            accounts.Select(r => new ReceiptAccount(Text(r["Kode"]), Text(r["Nama"]))).ToList(),
            collectors.Select(r => Text(r["Kode"])).ToList(),
            company is not null && Flag(company["bPakaiKolektor"]));
    }

    /// <summary>Kas dan bank biasa; giro, uang muka, lebih bayar, dan mesin EDC belum didukung.</summary>
    private const string CashAccount =
        "bMaster='0' AND bRekeningKas='1' AND KodeTipeAkun='01' AND IFNULL(bGiro,'0')<>'1' AND IFNULL(bOverpay,'0')<>'1' " +
        "AND IFNULL(bDownPayment,'0')<>'1' AND IFNULL(bMesinEDC,'0')<>'1'";

    /// <summary>Usulan nomor berikutnya; user boleh menggantinya.</summary>
    public async Task<string> NextNumberAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var prefix = "LJ/" + date.ToString("yy/MM/", CultureInfo.InvariantCulture);
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var last = await work.Row(
            "SELECT IFNULL(MAX(CAST(SUBSTRING(NoForm, 10) AS UNSIGNED)), 0) Nomor FROM tblunasjual WHERE NoForm LIKE @prefix",
            new() { ["prefix"] = prefix + "%" });
        return prefix + (Number(last!["Nomor"]) + 1).ToString("000000", CultureInfo.InvariantCulture);
    }

    public async Task<List<OpenInvoice>> OpenInvoicesAsync(string customer, DateTime date, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        return await ReadInvoicesAsync(work, customer, date, "");
    }

    /// <summary>Faktur yang bisa diisi; untuk ubah, faktur pelunasan itu sendiri memakai sisa yang tersimpan.</summary>
    private static async Task<List<OpenInvoice>> ReadInvoicesAsync(Work work, string customer, DateTime date, string editing)
    {
        var values = new Dictionary<string, object?> { ["pelanggan"] = customer, ["tgl"] = date.Date, ["kecuali"] = editing };
        var stored = (await work.Rows("SELECT NoFaktur, JumlahPiutang FROM tblunasjual_item WHERE NoForm=@kecuali AND TipeForm IN ('FJ','CN')", values))
            .ToDictionary(r => Text(r["NoFaktur"]), r => Number(r["JumlahPiutang"]), StringComparer.OrdinalIgnoreCase);
        var rows = await work.Rows(OpenInvoiceSql + " AND (t.TglForm<=@tgl OR t.NoForm IN (SELECT NoFaktur FROM tblunasjual_item WHERE NoForm=@kecuali)) ORDER BY t.TglForm, t.NoForm", values);
        var notes = await work.Rows(OpenCreditNoteSql + " AND (t.TglForm<=@tgl OR t.NoForm IN (SELECT NoFaktur FROM tblunasjual_item WHERE NoForm=@kecuali)) ORDER BY t.TglForm, t.NoForm", values);
        return rows.Concat(notes).Select(r => ToInvoice(r, date))
            .Select(i => stored.TryGetValue(i.NoFaktur, out var piutang) ? i with { Sisa = i.Total < 0 ? Math.Max(piutang, i.Sisa) : Math.Min(piutang, i.Sisa) } : i)
            .Where(i => i.Total < 0 ? i.Sisa < 0 : i.Sisa > 0).ToList();
    }

    public async Task<List<ReceiptRow>> ListAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows("""
            SELECT l.NoForm, l.TglForm, l.TglEfektif, IFNULL(p.Nama,'') Pelanggan, IFNULL(l.KodeKolektor,'') Kolektor,
              CONCAT_WS(', ', a.Nama, b.Nama) Akun, IFNULL(l.TotalNET,0) Total, IFNULL(l.TotalDiskon,0) Diskon, IFNULL(l.Catatan,'') Catatan
            FROM tblunasjual l LEFT JOIN tbpelanggan p ON p.Kode=l.KodePelanggan
              LEFT JOIN tbakun a ON a.Kode=l.KodeAkunVia1 LEFT JOIN tbakun b ON b.Kode=l.KodeAkunVia2
            WHERE l.TglForm BETWEEN @dari AND @sampai ORDER BY l.TglForm DESC, l.NoForm DESC LIMIT 5000
            """, new() { ["dari"] = from.Date, ["sampai"] = to.Date });
        return rows.Select(r => new ReceiptRow(Text(r["NoForm"]), Date(r["TglForm"]), Date(r["TglEfektif"]), Text(r["Pelanggan"]),
            Text(r["Kolektor"]), Text(r["Akun"]), Number(r["Total"]), Number(r["Diskon"]), Text(r["Catatan"]))).ToList();
    }

    /// <summary>Membaca pelunasan untuk diubah atau dihapus; ditolak kalau tidak boleh.</summary>
    public async Task<StoredReceipt> LoadAsync(string noForm, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, versi) = await ReadEditableAsync(work);
        var items = await work.Rows("SELECT NoFaktur, JumlahBayar, JumlahDiskon FROM tblunasjual_item WHERE NoForm=@noForm ORDER BY NoItem");
        var draft = new ReceiptDraft(noForm, Date(header["TglForm"]), Date(header["TglEfektif"]), Text(header["KodePelanggan"]),
            Text(header["KodeKolektor"]), Text(header["KodeAkunVia1"]), Text(header["Catatan"]),
            items.Select(i => new ReceiptItem(Text(i["NoFaktur"]), Number(i["JumlahBayar"]), Number(i["JumlahDiskon"]))).ToList(),
            Number(header["JumlahSaldo"]));
        return new StoredReceipt(draft, versi, await ReadInvoicesAsync(work, draft.KodePelanggan, draft.TglForm, noForm));
    }

    /// <summary>
    /// Pelunasan yang sudah dipakai transaksi lain ditolak seperti di TokoPro lama. Pelunasan yang memakai fitur di luar
    /// layar ini juga ditolak, supaya isinya tidak hilang saat disimpan ulang.
    /// </summary>
    private static async Task<(Dictionary<string, object> Header, int Versi)> ReadEditableAsync(Work work)
    {
        var header = await work.Row("SELECT * FROM tblunasjual WHERE NoForm=@noForm FOR UPDATE")
            ?? throw new PurchaseRejectedException("Pelunasan tidak ditemukan.");
        Require(Text(header["NoFormUseOverpay"]) == "", $"Lebih bayarnya sudah dipakai {Text(header["NoFormUseOverpay"])}.");

        var company = await LegacyMySqlSalesWriter.ReadCompanyAsync(work);
        // Kembalian hanya didukung yang disimpan sebagai lebih bayar pelanggan, bukan uang kembali dari kas.
        var excess = Number(header["JumlahSaldo"]);
        var plain = Text(header["KodePelanggan"]) != "" && Text(header["KodeMU"]) == Text(company["KodeMU"]) && Text(header["NoPrefix"]) == ""
            && Number(header["JumlahVia2"]) == 0 && excess >= 0 && excess == Number(header["JumlahOverpay"])
            && (excess == 0 || await work.Row("SELECT 1 FROM tbumum WHERE KodeAkunOverpayPelanggan=@akun", new() { ["akun"] = Text(header["KodeAkunSaldo"]) }) is not null)
            && await work.Row($"SELECT Kode FROM tbakun WHERE Kode=@akun AND {CashAccount}", new() { ["akun"] = Text(header["KodeAkunVia1"]) }) is not null;
        Require(plain && await work.Row("""
            SELECT 1 FROM tblunasjual_item WHERE NoForm=@noForm
              AND (TipeForm NOT IN ('FJ','CN') OR NoFaktur IS NULL OR (TipeForm='FJ' AND JumlahBayar<0) OR (TipeForm='CN' AND (JumlahBayar>0 OR JumlahDiskon<>0))
                OR JumlahDiskon<0 OR DiskonSB<>0 OR DiskonSBMU<>0
                OR DiskonPlus<>JumlahDiskon OR IFNULL(DiskonPersen,'') NOT IN ('','0') OR IFNULL(DasarDiskon,'') NOT IN ('','0'))
            UNION ALL SELECT 1 FROM tbbg WHERE TipeFormIN='LJ' AND NoFormIN=@noForm
            UNION ALL SELECT 1 FROM tbdp WHERE TipeFormUseDP='LJ' AND NoFormUseDP=@noForm
            UNION ALL SELECT 1 FROM tbbayaredc WHERE TipeForm='LJ' AND NoForm=@noForm
            UNION ALL SELECT 1 FROM tblunasjual WHERE TipeFormUseOverpay='LJ' AND NoFormUseOverpay=@noForm
            UNION ALL SELECT 1 FROM tbfakturjual WHERE TipeFormUseOverpay='LJ' AND NoFormUseOverpay=@noForm
            LIMIT 1
            """) is null
            && Number(header["JumlahVia1"]) - excess == Number((await work.Row("SELECT IFNULL(SUM(JumlahBayar),0) Total FROM tblunasjual_item WHERE NoForm=@noForm"))!["Total"]),
            "Pelunasan ini memakai fitur yang belum didukung (mis. diskon persen, giro, atau dua akun); ubah atau hapus lewat TokoPro lama.");

        var version = await work.Row("SELECT Versi FROM tbversiform WHERE TipeForm='LJ' AND NoForm=@noForm");
        return (header, version is null ? 0 : (int)Number(version["Versi"]));
    }

    /// <summary>Hak ubah/hapus pelunasan; yang sudah dicetak atau diperiksa butuh LL_UBAHCETAK.</summary>
    private static async Task RequireRightAsync(Work work, string userId, string column, Dictionary<string, object> header)
    {
        var user = await work.Row($"SELECT IFNULL({column},'') Hak, IFNULL(HakAkses,'') Akses FROM tbuser WHERE IDUser=@user", new() { ["user"] = userId })
            ?? throw new PurchaseRejectedException("User tidak ditemukan.");
        Require(Text(user["Hak"]).Contains("|LJ|"), "User ini tidak berhak mengubah atau menghapus pelunasan piutang.");
        var locked = Number(header["bCetak"]) > 0 || await work.Row("SELECT NoFormLJ FROM tbperiksa WHERE NoFormLJ=@noForm LIMIT 1") is not null;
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
            UPDATE tbfakturjual t JOIN tblunasjual_item i ON i.NoFaktur=t.NoForm
            SET t.bLunas=IF(IF(t.TipeForm='CN', t.TotalNET-t.JumlahVia1-t.JumlahVia2+FJ_JUMLUNAS(t.NoForm,@noForm), t.TotalNET-t.JumlahVia1-t.JumlahVia2-FJ_JUMLUNAS(t.NoForm,@noForm))<=0,'1','0')
            WHERE i.NoForm=@noForm AND t.TipeForm IN ('FJ','CN')
            """);
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('LJ/',@noForm)");
        await work.Run("DELETE FROM tblunasjual WHERE NoForm=@noForm");
        // Versi negatif menandai pelunasan yang sudah dihapus.
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('LJ', @noForm, -1) ON DUPLICATE KEY UPDATE Versi=-(ABS(Versi)+1)");
        await LogAsync(work, userId, workstation, "HAPUS", date, summary, "");
        await work.CommitAsync();
    }

    private const string ChangedByOther = "Pelunasan sudah diubah user lain; buka ulang lalu ulangi.";

    /// <summary>"Nama pelanggan|total|diskon" seperti yang dicatat TokoPro.</summary>
    private static async Task<string> SummaryAsync(Work work, Dictionary<string, object> header)
    {
        var customer = await work.Row("SELECT Nama FROM tbpelanggan WHERE Kode=@kode", new() { ["kode"] = Text(header["KodePelanggan"]) });
        return $"{(customer is null ? "" : Text(customer["Nama"]))}|{Amount(Number(header["TotalNET"]))}|{Amount(Number(header["TotalDiskon"]))}";
    }

    private static string Amount(decimal value) => value.ToString("#,##0", CultureInfo.GetCultureInfo("id-ID"));

    private static Task LogAsync(Work work, string userId, string workstation, string type, DateTime date, string before, string after) =>
        work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, 'Pelunasan Piutang', CONCAT(@noForm,' [',DATE_FORMAT(@tanggal,'%Y-%m-%d'),']'), @tipe, CURDATE(), CURTIME(), @awal, @akhir)
            """,
            new() { ["user"] = userId, ["komputer"] = workstation, ["noForm"] = work.Parameters["noForm"], ["tanggal"] = date, ["tipe"] = type, ["awal"] = before, ["akhir"] = after });

    private static OpenInvoice ToInvoice(Dictionary<string, object> row, DateTime date)
    {
        var earlyDiscount = Number(row["DiskonSB"]) != 0 && row["TglDiskonSB"] is not DBNull && Date(row["TglDiskonSB"]) >= date.Date;
        var blocked =
            Text(row["TipePajak"]) is "02" or "03" ? "Pajaknya dipungut pelanggan; lunasi lewat TokoPro lama."
            : earlyDiscount ? "Masih dapat diskon pelunasan cepat; lunasi lewat TokoPro lama."
            : Number(row["JumlahSaldo"]) != 0 ? "Faktur punya kembalian; lunasi lewat TokoPro lama."
            : null;
        return new OpenInvoice(Text(row["NoForm"]), Date(row["TglForm"]), Date(row["JatuhTempo"]), Text(row["KodeSalesman"]),
            Number(row["TotalNET"]), Number(row["Sisa"]), blocked);
    }

    /// <param name="approver">User yang sudah diverifikasi berhak meloloskan diskon yang lebih besar dari bayarnya.</param>
    public Task<decimal> SaveAsync(ReceiptDraft draft, string userId, string workstation, string? approver = null, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, approver, null, cancellationToken);

    public Task<decimal> UpdateAsync(ReceiptDraft draft, int versi, string userId, string workstation, string? approver = null, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, approver, versi, cancellationToken);

    private async Task<decimal> WriteAsync(ReceiptDraft draft, string userId, string workstation, string? approver, int? versi, CancellationToken cancellationToken)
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

    private static async Task<decimal> RunAsync(Work work, ReceiptDraft draft, string userId, string workstation, string? approver, int? versi)
    {
        var date = draft.TglForm.Date;
        Require(draft.NoForm != "", "No Form belum diisi.");
        Require(draft.NoForm.Length <= 30, "No Form terlalu panjang.");
        var items = draft.Items.Where(i => i.Bayar != 0 || i.Diskon != 0).ToList();
        Require(items.All(i => i.Diskon >= 0), "Diskon tidak boleh minus.");
        var total = items.Sum(i => i.Bayar);
        var discount = items.Sum(i => i.Diskon);
        Require(total > 0, items.Any(i => i.Bayar < 0)
            ? "Potongan Credit Note menghabiskan seluruh tagihan; pelunasan tanpa uang masuk dibuat lewat TokoPro lama."
            : "Pelunasan belum diisi.");
        var excess = draft.LebihBayar;
        Require(excess >= 0, "Total bayar kurang dari jumlah yang dilunasi.");
        var overDiscount = items.Any(i => i.Diskon > 0 && i.Diskon > i.Bayar);
        Require(!overDiscount || approver is not null,
            "Diskon lebih besar dari jumlah bayar; perlu password user yang berhak memeriksa pelunasan.");
        Require(items.Select(i => i.NoFaktur.ToUpperInvariant()).Distinct().Count() == items.Count, "Faktur yang sama diisi dua kali.");

        var company = await LegacyMySqlSalesWriter.ReadCompanyAsync(work);
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, date);
        var settings = Text(company["SettingLain"]);
        var values = new Dictionary<string, object?>
        {
            ["noForm"] = draft.NoForm, ["tgl"] = date, ["setor"] = draft.TglSetor.Date, ["pelanggan"] = draft.KodePelanggan,
            ["kolektor"] = draft.KodeKolektor, ["akun"] = draft.KodeAkun, ["catatan"] = draft.Catatan, ["total"] = total, ["diskon"] = discount,
            ["lebih"] = excess, ["diterima"] = total + excess, ["akunLebih"] = "",
            ["jurnal"] = "LJ/" + draft.NoForm, ["kecuali"] = versi is null ? "" : draft.NoForm,
        };

        // Untuk ubah: isi lama dibaca dulu, dan baris yang sudah ada memakai sisa piutang yang tersimpan.
        var stored = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        var beforeLog = "";
        if (versi is null)
        {
            Require(await work.Row("SELECT NoForm FROM tblunasjual WHERE NoForm=@noForm", values) is null, $"No Form '{draft.NoForm}' sudah digunakan.");
        }
        else
        {
            var (before, current) = await ReadEditableAsync(work);
            Require(current == versi, ChangedByOther);
            await RequireRightAsync(work, userId, "HakUbah", before);
            Require(Text(before["KodePelanggan"]).Equals(draft.KodePelanggan, StringComparison.OrdinalIgnoreCase), "Pelanggan pelunasan tidak bisa diganti.");
            var beforeDate = Date(before["TglForm"]);
            await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, beforeDate);
            beforeLog = $"{draft.NoForm} [{beforeDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}]|{await SummaryAsync(work, before)}";
            foreach (var row in await work.Rows("SELECT NoFaktur, JumlahPiutang FROM tblunasjual_item WHERE NoForm=@noForm"))
            {
                stored[Text(row["NoFaktur"])] = Number(row["JumlahPiutang"]);
            }
        }
        var customer = await work.Row(
            "SELECT p.Nama, p.Alamat, p.Kota, p.NoHP, IFNULL(p.KodeAkunPiutang, u.KodeAkunPiutang) Piutang FROM tbpelanggan p, tbumum u WHERE p.Kode=@pelanggan", values)
            ?? throw new PurchaseRejectedException("Pelanggan tidak ditemukan.");
        var needCollector = await work.Row("SELECT bPakaiKolektor FROM tbumum LIMIT 1");
        Require(!Flag(needCollector!["bPakaiKolektor"]) || !string.IsNullOrEmpty(draft.KodeKolektor), "Kolektor belum diisi.");
        Require(string.IsNullOrEmpty(draft.KodeKolektor) || await work.Row("SELECT Kode FROM tbkolektor WHERE Kode=@kolektor", values) is not null,
            "Kolektor tidak ditemukan.");
        Require(await work.Row($"SELECT Kode FROM tbakun WHERE Kode=@akun AND {CashAccount}", values) is not null, "Akun kas/bank belum dipilih atau belum didukung.");

        if (excess > 0)
        {
            var overpay = Text((await work.Row("SELECT KodeAkunOverpayPelanggan Akun FROM tbumum LIMIT 1"))!["Akun"]);
            Require(overpay != "", "Akun lebih bayar pelanggan belum diisi di pengaturan.");
            values["akunLebih"] = overpay;
        }

        // Faktur dikunci supaya sisanya tidak berubah oleh penyimpanan lain.
        var invoices = new List<(OpenInvoice Invoice, decimal Bayar, decimal Diskon)>();
        foreach (var item in items)
        {
            var key = new Dictionary<string, object?> { ["pelanggan"] = draft.KodePelanggan, ["faktur"] = item.NoFaktur, ["kecuali"] = values["kecuali"] };
            var row = await work.Row(OpenInvoiceSql + " AND t.NoForm=@faktur FOR UPDATE", key)
                ?? await work.Row(OpenCreditNoteSql + " AND t.NoForm=@faktur FOR UPDATE", key)
                ?? throw new PurchaseRejectedException($"Faktur {item.NoFaktur} tidak ditemukan, sudah lunas, atau bukan milik pelanggan ini.");
            var invoice = ToInvoice(row, draft.TglSetor);
            Require(invoice.Halangan is null, $"{invoice.NoFaktur}: {invoice.Halangan}");
            if (stored.TryGetValue(invoice.NoFaktur, out var piutang))
            {
                var paidByOthers = Number((await work.Row("SELECT FJ_JUMLUNAS(@faktur,@kecuali) Jumlah",
                    new() { ["faktur"] = invoice.NoFaktur, ["kecuali"] = values["kecuali"] }))!["Jumlah"]);
                Require(paidByOthers != 0 || piutang == invoice.Sisa,
                    $"Sisa piutang {invoice.NoFaktur} tidak sesuai lagi; ubah lewat TokoPro lama.");
                invoice = invoice with { Sisa = piutang };
                Require(Within(item.Bayar + item.Diskon, Number(row["Sisa"])), $"Jumlah bayar {invoice.NoFaktur} melebihi sisa piutang.");
            }

            Require(invoice.Total >= 0 || item.Diskon == 0, $"{invoice.NoFaktur}: Credit Note tidak bisa diberi diskon.");
            Require(Within(item.Bayar + item.Diskon, invoice.Sisa),
                $"Jumlah bayar dan diskon {invoice.NoFaktur} lebih besar dari sisa piutang ({invoice.Sisa.ToString("#,##0.##", CultureInfo.GetCultureInfo("id-ID"))}).");
            Require(settings.Contains("|PelunasanSebelumTglFormFaktur|") || invoice.TglForm <= date,
                $"Tidak dapat melunasi {invoice.NoFaktur} yang bertanggal sesudah pelunasan.");
            Require(versi is not null || await work.Row("""
                SELECT l.NoForm FROM tblunasjual l JOIN tblunasjual_item i ON i.NoForm=l.NoForm
                WHERE i.NoFaktur=@faktur AND i.JumlahPiutang0=@sisa AND l.TglForm=@tgl
                  AND ((l.KodeAkunVia1=@akun AND l.JumlahVia1=@diterima) OR (l.KodeAkunVia2=@akun AND l.JumlahVia2=@diterima)) LIMIT 1
                """, new() { ["faktur"] = invoice.NoFaktur, ["sisa"] = invoice.Sisa, ["tgl"] = date, ["akun"] = draft.KodeAkun, ["diterima"] = values["diterima"] }) is null,
                $"Pelunasan {invoice.NoFaktur} terduplikasi (sudah dibuat).");
            invoices.Add((invoice, item.Bayar, item.Diskon));
        }

        values["alamat"] = string.Join("\r\n", Text(customer["Alamat"]), Text(customer["Kota"]), " / " + Text(customer["NoHP"])).Trim('\r', '\n');
        values["piutang"] = Text(customer["Piutang"]);

        if (versi is null)
        {
            await work.Run("""
                INSERT INTO tblunasjual (NoForm, TglForm, TglEfektif, bCetak, TipeFormUseOverpay, NoFormUseOverpay)
                VALUES (@noForm, @tgl, @setor, '0', '', '')
                """, values);
        }
        else
        {
            // Faktur yang dikeluarkan dari pelunasan ikut jadi belum lunas, seperti di TokoPro lama.
            await work.Run("""
                UPDATE tbfakturjual t JOIN tblunasjual_item i ON i.NoFaktur=t.NoForm SET t.bLunas='0'
                WHERE i.NoForm=@noForm AND i.TipeForm IN ('FJ','CN')
                """, values);
        }

        await work.Run("""
            UPDATE tblunasjual SET TglForm=@tgl, TglEfektif=@setor, NoPrefix='', KodePelanggan=@pelanggan, AlamatTujuan=@alamat, KodeKolektor=NULLIF(@kolektor,''),
              KodeMU=(SELECT KodeMU FROM tbumum LIMIT 1), KursMU='1', KursInfo='', TotalNET=@total, TotalDiskon=@diskon, Catatan=@catatan,
              bHanyaFaktur_JatuhTempo='0', bHanyaFaktur_MataUang='0', KodeAkunVia1=@akun, KodeAkunVia2=NULL, KodeAkunSaldo=NULLIF(@akunLebih,''),
              JumlahVia1=@diterima, JumlahVia2='0', JumlahSaldo=@lebih, JumlahOverpay=@lebih
            WHERE NoForm=@noForm
            """, values);

        await work.Run("DELETE FROM tblunasjual_item WHERE NoForm=@noForm", values);
        var number = 0;
        foreach (var (invoice, bayar, potongan) in invoices.OrderBy(i => i.Invoice.Total < 0).ThenBy(i => i.Invoice.TglForm).ThenBy(i => i.Invoice.NoFaktur, StringComparer.OrdinalIgnoreCase))
        {
            await work.Run("""
                INSERT INTO tblunasjual_item VALUES (@noForm, @no, @tipe, @faktur, NULL, NULL, NULL, NULL,
                  @sisa, @bayar, @potongan, '0', '0', @sisa, @bayar, @potongan, '0', '0', @potongan, '0')
                """, new() { ["noForm"] = draft.NoForm, ["no"] = ++number, ["tipe"] = invoice.Total < 0 ? "CN" : "FJ", ["faktur"] = invoice.NoFaktur, ["sisa"] = invoice.Sisa, ["bayar"] = bayar, ["potongan"] = potongan });
        }

        await work.Run("""
            UPDATE tbfakturjual t JOIN tblunasjual_item i ON i.NoFaktur=t.NoForm
            SET t.bLunas=IF(IF(t.TipeForm='CN', t.TotalNET-t.JumlahVia1-t.JumlahVia2+FJ_JUMLUNAS(t.NoForm,''), t.TotalNET-t.JumlahVia1-t.JumlahVia2-FJ_JUMLUNAS(t.NoForm,''))<=0,'1','0')
            WHERE i.NoForm=@noForm AND t.TipeForm IN ('FJ','CN')
            """, values);

        // Jurnal: kas/bank dan diskon pada piutang. TokoPro menyisipkan baris laba rugi kurs sebelum piutang, yang nol
        // di mata uang utama lalu dihapus, sehingga nomornya loncat satu.
        await work.Run("DELETE FROM tbju WHERE NoForm=@jurnal", values);
        await work.Run("INSERT INTO tbju (NoForm, TglForm, bAuto) VALUES (@jurnal, @tgl, '1')", values);
        await work.Run("""
            INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR)
            VALUES (@jurnal, 1, @akun, '', @diterima, 0, @diterima, 0)
            """, values);
        if (discount != 0)
        {
            values["akunDiskon"] = Text((await work.Row("SELECT KodeAkunDiskonLunasPiutang Akun FROM tbumum LIMIT 1"))!["Akun"]);
            Require(Text(values["akunDiskon"]!) != "", "Akun diskon pelunasan piutang belum diisi di pengaturan.");
            await work.Run("""
                INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR)
                VALUES (@jurnal, 2, @akunDiskon, 'Diskon Pelunasan Piutang ', @diskon, 0, @diskon, 0)
                """, values);
        }

        values["noPiutang"] = discount != 0 ? 4 : 3;
        values["kredit"] = total + discount;
        await work.Run("""
            INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR)
            VALUES (@jurnal, @noPiutang, @piutang, '', 0, @kredit, 0, @kredit)
            """, values);
        if (excess != 0)
        {
            values["noLebih"] = (int)values["noPiutang"]! + 1;
            await work.Run("""
                INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR)
                VALUES (@jurnal, @noLebih, @akunLebih, 'Saldo Bayar', 0, @lebih, 0, @lebih)
                """, values);
        }

        values["jumlahJurnal"] = total + discount + excess;
        await work.Run("UPDATE tbju SET TotalDebet=@jumlahJurnal, TotalKredit=@jumlahJurnal, TotalDebetIDR=@jumlahJurnal, TotalKreditIDR=@jumlahJurnal WHERE NoForm=@jurnal", values);

        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('LJ', @noForm, 1) ON DUPLICATE KEY UPDATE Versi=ABS(Versi)+1", values);
        if (overDiscount)
        {
            await work.Run(
                "INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir) VALUES (@user, @komputer, '', '', 'PERMIT', CURDATE(), CURTIME(), @awal, '')",
                new() { ["user"] = userId, ["komputer"] = workstation, ["awal"] = $"LAINNYA: Password dari {approver}" });
        }

        var summary = $"{Text(customer["Nama"])}|{Amount(total)}|{Amount(discount)}";
        if (versi is null)
        {
            await LogAsync(work, userId, workstation, "BARU", date, summary, "");
        }
        else
        {
            await LogAsync(work, userId, workstation, "UBAH", date, beforeLog, $"{draft.NoForm} [{date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}]|{summary}");
            // Ubah membatalkan status sudah diperiksa.
            await work.Run("DELETE FROM tblog WHERE TipeLog='PERIKSA' AND TipeForm='LJ' AND NoForm=@noForm", values);
            await work.Run("DELETE FROM tbperiksa WHERE NoFormLJ=@noForm", values);
        }

        return total;
    }

    private static string Text(object value) => value is DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    private static decimal Number(object value) => value is DBNull || Text(value) == "" ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
    private static DateTime Date(object value) => Convert.ToDateTime(value, CultureInfo.InvariantCulture).Date;
    private static bool Flag(object value) => Text(value) is "1" or "True";

    private static void Require(bool ok, string message)
    {
        if (!ok) throw new PurchaseRejectedException(message);
    }
}

using System.Globalization;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

public sealed record ReceiptItem(string NoFaktur, decimal Bayar);

/// <summary>Pelunasan piutang: faktur satu pelanggan, mata uang utama, satu akun kas/bank.</summary>
public sealed record ReceiptDraft(
    string NoForm, DateTime TglForm, DateTime TglSetor, string KodePelanggan, string? KodeKolektor, string KodeAkun, string Catatan, List<ReceiptItem> Items);

/// <summary>Faktur yang belum lunas; <paramref name="Halangan"/> berisi alasan kalau belum bisa dilunasi di sini.</summary>
public sealed record OpenInvoice(string NoFaktur, DateTime TglForm, DateTime JatuhTempo, string Salesman, decimal Total, decimal Sisa, string? Halangan);

public sealed record ReceiptCustomer(string Kode, string Nama);
public sealed record ReceiptAccount(string Kode, string Nama);
public sealed record ReceiptOptions(List<ReceiptCustomer> Customers, List<ReceiptAccount> Accounts, List<string> Collectors, bool WajibKolektor);

/// <summary>
/// Menyimpan pelunasan piutang ke database legacy, meniru <c>SIMPAN</c> di frmLunasJual.vb, lihat docs/input-pelunasan-piutang.md.
/// </summary>
public sealed class LegacyMySqlReceiptWriter(string connectionString)
{
    // Sisa tagihan seperti yang dihitung TokoPro lama: pajak tidak ikut ditagih untuk pelanggan tipe pajak 02/03.
    private const string OpenInvoiceSql = """
        SELECT t.NoForm, t.TglForm, t.JatuhTempo, t.KodeSalesman, t.TotalNET,
          t.TotalNET-(t.JumlahVia1+t.JumlahVia2)-FJ_JUMLUNAS(t.NoForm,'') Sisa,
          IFNULL(p.KodeTipePajak,'') TipePajak, IFNULL(t.DiskonSB,0) DiskonSB, t.TglDiskonSB, IFNULL(t.JumlahSaldo,0) JumlahSaldo
        FROM tbfakturjual t JOIN tbpelanggan p ON p.Kode=t.KodePelanggan
        WHERE t.TipeForm='FJ' AND t.bLunas='0' AND t.KodePelanggan=@pelanggan AND t.KodeMU=(SELECT KodeMU FROM tbumum LIMIT 1)
        """;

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
        var rows = await work.Rows(OpenInvoiceSql + " AND t.TglForm<=@tgl ORDER BY t.TglForm, t.NoForm",
            new() { ["pelanggan"] = customer, ["tgl"] = date.Date });
        return rows.Where(r => Number(r["Sisa"]) > 0).Select(r => ToInvoice(r, date)).ToList();
    }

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

    public async Task<decimal> SaveAsync(ReceiptDraft draft, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var work = await Work.OpenAsync(connectionString, draft.NoForm, cancellationToken);
            var total = await RunAsync(work, draft, userId, workstation);
            await work.CommitAsync();
            return total;
        }
        catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            throw new PurchaseRejectedException($"No Form '{draft.NoForm}' sudah digunakan.");
        }
    }

    private static async Task<decimal> RunAsync(Work work, ReceiptDraft draft, string userId, string workstation)
    {
        var date = draft.TglForm.Date;
        Require(draft.NoForm != "", "No Form belum diisi.");
        Require(draft.NoForm.Length <= 30, "No Form terlalu panjang.");
        var items = draft.Items.Where(i => i.Bayar != 0).ToList();
        Require(items.Count > 0, "Pelunasan belum diisi.");
        Require(items.All(i => i.Bayar > 0), "Jumlah bayar tidak boleh minus.");
        Require(items.Select(i => i.NoFaktur.ToUpperInvariant()).Distinct().Count() == items.Count, "Faktur yang sama diisi dua kali.");

        var company = await LegacyMySqlSalesWriter.ReadCompanyAsync(work);
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, date);
        var settings = Text(company["SettingLain"]);
        var values = new Dictionary<string, object?>
        {
            ["noForm"] = draft.NoForm, ["tgl"] = date, ["setor"] = draft.TglSetor.Date, ["pelanggan"] = draft.KodePelanggan,
            ["kolektor"] = draft.KodeKolektor, ["akun"] = draft.KodeAkun, ["catatan"] = draft.Catatan, ["total"] = items.Sum(i => i.Bayar),
            ["user"] = userId, ["komputer"] = workstation, ["jurnal"] = "LJ/" + draft.NoForm,
        };

        Require(await work.Row("SELECT NoForm FROM tblunasjual WHERE NoForm=@noForm", values) is null, $"No Form '{draft.NoForm}' sudah digunakan.");
        var customer = await work.Row(
            "SELECT p.Nama, p.Alamat, p.Kota, p.NoHP, IFNULL(p.KodeAkunPiutang, u.KodeAkunPiutang) Piutang FROM tbpelanggan p, tbumum u WHERE p.Kode=@pelanggan", values)
            ?? throw new PurchaseRejectedException("Pelanggan tidak ditemukan.");
        var needCollector = await work.Row("SELECT bPakaiKolektor FROM tbumum LIMIT 1");
        Require(!Flag(needCollector!["bPakaiKolektor"]) || !string.IsNullOrEmpty(draft.KodeKolektor), "Kolektor belum diisi.");
        Require(string.IsNullOrEmpty(draft.KodeKolektor) || await work.Row("SELECT Kode FROM tbkolektor WHERE Kode=@kolektor", values) is not null,
            "Kolektor tidak ditemukan.");
        Require(await work.Row($"SELECT Kode FROM tbakun WHERE Kode=@akun AND {CashAccount}", values) is not null, "Akun kas/bank belum dipilih atau belum didukung.");

        // Faktur dikunci supaya sisanya tidak berubah oleh penyimpanan lain.
        var invoices = new List<(OpenInvoice Invoice, decimal Bayar)>();
        foreach (var item in items)
        {
            var row = await work.Row(OpenInvoiceSql + " AND t.NoForm=@faktur FOR UPDATE",
                new() { ["pelanggan"] = draft.KodePelanggan, ["faktur"] = item.NoFaktur })
                ?? throw new PurchaseRejectedException($"Faktur {item.NoFaktur} tidak ditemukan, sudah lunas, atau bukan milik pelanggan ini.");
            var invoice = ToInvoice(row, draft.TglSetor);
            Require(invoice.Halangan is null, $"{invoice.NoFaktur}: {invoice.Halangan}");
            Require(item.Bayar <= invoice.Sisa,
                $"Jumlah bayar {invoice.NoFaktur} lebih besar dari sisa piutang ({invoice.Sisa.ToString("#,##0.##", CultureInfo.GetCultureInfo("id-ID"))}).");
            Require(settings.Contains("|PelunasanSebelumTglFormFaktur|") || invoice.TglForm <= date,
                $"Tidak dapat melunasi {invoice.NoFaktur} yang bertanggal sesudah pelunasan.");
            Require(await work.Row("""
                SELECT l.NoForm FROM tblunasjual l JOIN tblunasjual_item i ON i.NoForm=l.NoForm
                WHERE i.NoFaktur=@faktur AND i.JumlahPiutang0=@sisa AND l.TglForm=@tgl
                  AND ((l.KodeAkunVia1=@akun AND l.JumlahVia1=@total) OR (l.KodeAkunVia2=@akun AND l.JumlahVia2=@total)) LIMIT 1
                """, new() { ["faktur"] = invoice.NoFaktur, ["sisa"] = invoice.Sisa, ["tgl"] = date, ["akun"] = draft.KodeAkun, ["total"] = values["total"] }) is null,
                $"Pelunasan {invoice.NoFaktur} terduplikasi (sudah dibuat).");
            invoices.Add((invoice, item.Bayar));
        }

        values["alamat"] = string.Join("\r\n", Text(customer["Alamat"]), Text(customer["Kota"]), " / " + Text(customer["NoHP"])).Trim('\r', '\n');
        values["piutang"] = Text(customer["Piutang"]);

        await work.Run("""
            INSERT INTO tblunasjual (NoForm, TglForm, TglEfektif, bCetak, TipeFormUseOverpay, NoFormUseOverpay)
            VALUES (@noForm, @tgl, @setor, '0', '', '')
            """, values);
        await work.Run("""
            UPDATE tblunasjual SET NoPrefix='', KodePelanggan=@pelanggan, AlamatTujuan=@alamat, KodeKolektor=NULLIF(@kolektor,''),
              KodeMU=(SELECT KodeMU FROM tbumum LIMIT 1), KursMU='1', KursInfo='', TotalNET=@total, TotalDiskon='0', Catatan=@catatan,
              bHanyaFaktur_JatuhTempo='0', bHanyaFaktur_MataUang='0', KodeAkunVia1=@akun, KodeAkunVia2=NULL, KodeAkunSaldo=NULL,
              JumlahVia1=@total, JumlahVia2='0', JumlahSaldo='0', JumlahOverpay='0'
            WHERE NoForm=@noForm
            """, values);

        var number = 0;
        foreach (var (invoice, bayar) in invoices.OrderBy(i => i.Invoice.TglForm).ThenBy(i => i.Invoice.NoFaktur, StringComparer.OrdinalIgnoreCase))
        {
            await work.Run("""
                INSERT INTO tblunasjual_item VALUES (@noForm, @no, 'FJ', @faktur, NULL, NULL, NULL, NULL,
                  @sisa, @bayar, '0', '0', '0', @sisa, @bayar, '0', '0', '0', '0', '0')
                """, new() { ["noForm"] = draft.NoForm, ["no"] = ++number, ["faktur"] = invoice.NoFaktur, ["sisa"] = invoice.Sisa, ["bayar"] = bayar });
        }

        await work.Run("""
            UPDATE tbfakturjual t JOIN tblunasjual_item i ON i.NoFaktur=t.NoForm
            SET t.bLunas=IF(t.TotalNET-t.JumlahVia1-t.JumlahVia2-FJ_JUMLUNAS(t.NoForm,'')<=0,'1','0')
            WHERE i.NoForm=@noForm AND t.TipeForm='FJ'
            """, values);

        // Jurnal: kas/bank pada piutang. Nomor baris 2 di TokoPro dipakai laba rugi kurs, yang nol di mata uang utama.
        await work.Run("DELETE FROM tbju WHERE NoForm=@jurnal", values);
        await work.Run("INSERT INTO tbju (NoForm, TglForm, bAuto) VALUES (@jurnal, @tgl, '1')", values);
        await work.Run("""
            INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR)
            VALUES (@jurnal, 1, @akun, '', @total, 0, @total, 0), (@jurnal, 3, @piutang, '', 0, @total, 0, @total)
            """, values);
        await work.Run("UPDATE tbju SET TotalDebet=@total, TotalKredit=@total, TotalDebetIDR=@total, TotalKreditIDR=@total WHERE NoForm=@jurnal", values);

        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('LJ', @noForm, 1) ON DUPLICATE KEY UPDATE Versi=ABS(Versi)+1", values);
        values["awal"] = $"{Text(customer["Nama"])}|{items.Sum(i => i.Bayar).ToString("#,##0", CultureInfo.GetCultureInfo("id-ID"))}|0";
        await work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, 'Pelunasan Piutang', CONCAT(@noForm,' [',DATE_FORMAT(@tgl,'%Y-%m-%d'),']'), 'BARU', CURDATE(), CURTIME(), @awal, '')
            """, values);
        return items.Sum(i => i.Bayar);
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

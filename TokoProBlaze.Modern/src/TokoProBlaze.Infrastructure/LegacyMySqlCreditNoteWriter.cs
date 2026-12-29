using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

public sealed record CreditNoteItem(string KodeBarang, decimal Qty, decimal Harga);
public sealed record CreditNoteDraft(string NoForm, DateTime TglForm, string KodePelanggan, string Catatan, List<CreditNoteItem> Items);
/// <param name="Halangan">Alasan kalau tidak bisa diubah atau dihapus di sini.</param>
public sealed record StoredCreditNote(CreditNoteDraft Draft, string? Halangan, int Versi);
public sealed record CreditNoteRow(string NoForm, DateTime TglForm, string KodePelanggan, string Pelanggan, decimal Total, string Lunas, string Dipakai, string Catatan);
/// <summary>Barang non-stok atau jasa beserta akun tempat nilainya diposting.</summary>
public sealed record CreditNoteProduct(string Kode, string Nama, string Satuan, string KodeAkun, string NamaAkun);
public sealed record CreditNoteOptions(List<CashAccount> Pelanggan, List<CreditNoteProduct> Barang);

/// <summary>
/// Credit Note tanpa pajak dan tanpa pembayaran, berisi barang non-stok (mis. cashback), meniru simpan di frmCreditNote.vb,
/// lihat docs/credit-note.md. Credit Note dipotong kemudian lewat Pelunasan Piutang.
/// </summary>
public sealed class LegacyMySqlCreditNoteWriter(string connectionString)
{
    private const string ChangedByOther = "Transaksi sudah diubah atau dihapus user lain. Buka ulang.";
    private const string ProductAccount = "IF(b.KodeTipeBarang='BRG', b.KodeAkunPenjualan, b.KodeAkunPenjualanServis)";

    public async Task<CreditNoteOptions> OptionsAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var customers = await work.Rows("SELECT Kode, Nama FROM tbpelanggan WHERE IFNULL(bNonAktif,'0')<>'1' ORDER BY Nama");
        var products = await work.Rows($"""
            SELECT b.Kode, b.Nama, b.Satuan1, a.Kode Akun, a.Nama NamaAkun FROM tbbarang b JOIN tbakun a ON a.Kode={ProductAccount}
            WHERE b.KodeTipeBarang<>'BRG' AND IFNULL(b.bNonAktif,'0')<>'1' ORDER BY b.Kode
            """);
        return new CreditNoteOptions(
            customers.Select(r => new CashAccount(Text(r["Kode"]), Text(r["Nama"]))).ToList(),
            products.Select(r => new CreditNoteProduct(Text(r["Kode"]), Text(r["Nama"]), Text(r["Satuan1"]), Text(r["Akun"]), Text(r["NamaAkun"]))).ToList());
    }

    public async Task<string> NextNumberAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var prefix = "CN/" + date.ToString("yy/MM/", CultureInfo.InvariantCulture);
        await using var work = await Work.OpenAsync(connectionString, prefix, cancellationToken);
        var row = await work.Row("SELECT IFNULL(MAX(CAST(SUBSTRING(NoForm, 10) AS UNSIGNED)), 0) N FROM tbfakturjual WHERE NoForm LIKE CONCAT(@noForm,'%')");
        return prefix + (Number(row!["N"]) + 1).ToString("000000", CultureInfo.InvariantCulture);
    }

    public async Task<List<CreditNoteRow>> ListAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        work.Parameters["from"] = from.Date;
        work.Parameters["to"] = to.Date;
        var rows = await work.Rows("""
            SELECT t.NoForm, t.TglForm, IFNULL(t.KodePelanggan,'') Kode, IFNULL(p.Nama,'') Nama, t.TotalNET, t.bLunas,
              IFNULL((SELECT GROUP_CONCAT(DISTINCT l.NoForm SEPARATOR ', ') FROM tblunasjual_item l WHERE l.TipeForm='CN' AND l.NoFaktur=t.NoForm),'') Dipakai,
              IFNULL(t.Catatan,'') Catatan
            FROM tbfakturjual t LEFT JOIN tbpelanggan p ON p.Kode=t.KodePelanggan
            WHERE t.TipeForm='CN' AND t.TglForm BETWEEN @from AND @to ORDER BY t.TglForm DESC, t.NoForm DESC LIMIT 5000
            """);
        return rows.Select(r => new CreditNoteRow(Text(r["NoForm"]), Date(r["TglForm"]), Text(r["Kode"]), Text(r["Nama"]),
            Number(r["TotalNET"]), Text(r["bLunas"]) == "1" ? "Ya" : "Belum", Text(r["Dipakai"]), Text(r["Catatan"]))).ToList();
    }

    public async Task<StoredCreditNote> LoadAsync(string noForm, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (h, items, versi) = await ReadAsync(work);
        var draft = new CreditNoteDraft(noForm, Date(h["TglForm"]), Text(h["KodePelanggan"]), Text(h["Catatan"]),
            items.Select(i => new CreditNoteItem(Text(i["KodeBarang"]), Number(i["Qty"]), Number(i["HargaSatuan"]))).ToList());
        return new StoredCreditNote(draft, await BlockedAsync(work, h), versi);
    }

    public async Task SaveAsync(CreditNoteDraft draft, int? versi, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        var date = draft.TglForm.Date;
        Require(draft.NoForm.Length > 0, "No Form belum diisi.");
        Require(draft.NoForm.Length <= 30, "No Form terlalu panjang.");
        Require(draft.KodePelanggan.Length > 0, "Pelanggan belum diisi.");
        Require(draft.Items.Count > 0, "Barang belum diisi.");
        Require(draft.Items.All(i => i.Qty > 0 && i.Qty == Math.Round(i.Qty, 6)), "Qty belum diisi.");
        Require(draft.Items.All(i => i.Harga > 0 && i.Harga == Math.Round(i.Harga, 2)), "Harga belum diisi.");

        await using var work = await Work.OpenAsync(connectionString, draft.NoForm, cancellationToken);
        var company = await LegacyMySqlSalesWriter.ReadCompanyAsync(work);
        var settings = Text(company["SettingLain"]);
        Require(!settings.Contains("|bPakaiCabang|") && !settings.Contains("|Proyek|"), "Pemisahan cabang / proyek belum didukung; simpan lewat TokoPro lama.");
        Require(!settings.Contains("|CNHarusPilihFJ|"), "Pengaturan mewajibkan No Faktur; buat Credit Note lewat TokoPro lama.");
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, date);

        var customer = await work.Row("SELECT * FROM tbpelanggan WHERE Kode=@kode", new() { ["kode"] = draft.KodePelanggan })
            ?? throw new PurchaseRejectedException("Pelanggan tidak ditemukan.");
        Require(Text(customer["KodeMU"]) is "" || Text(customer["KodeMU"]) == Text(company["KodeMU"]), "Pelanggan mata uang asing belum didukung.");
        var receivable = Text(customer["KodeAkunPiutang"]);
        if (receivable == "") receivable = Text((await work.Row("SELECT KodeAkunPiutang FROM tbumum LIMIT 1"))!["KodeAkunPiutang"]);
        Require(receivable != "", "Akun piutang pelanggan ini belum diisi.");

        var lines = new List<(CreditNoteItem Item, string Name, string Unit, decimal Amount)>();
        var accounts = new HashSet<string>();
        foreach (var item in draft.Items)
        {
            var product = await work.Row($"SELECT b.Nama, b.Satuan1, b.KodeTipeBarang, {ProductAccount} Akun FROM tbbarang b WHERE b.Kode=@kode", new() { ["kode"] = item.KodeBarang })
                ?? throw new PurchaseRejectedException($"Barang '{item.KodeBarang}' tidak ditemukan.");
            Require(Text(product["KodeTipeBarang"]) != "BRG", $"'{item.KodeBarang}' barang stok; Credit Note berisi barang dibuat lewat TokoPro lama.");
            Require(Text(product["Akun"]) != "", $"Akun posting '{item.KodeBarang}' belum diisi di data barang.");
            accounts.Add(Text(product["Akun"]));
            lines.Add((item, Text(product["Nama"]), Text(product["Satuan1"]), Math.Round(item.Qty * item.Harga, 2)));
        }
        // Posting ke akun di TokoPro satu untuk seluruh Credit Note.
        Require(accounts.Count == 1, "Semua baris harus memakai akun posting yang sama.");
        var total = lines.Sum(l => l.Amount);

        var before = "";
        if (versi is null)
        {
            Require(await work.Row("SELECT NoForm FROM tbfakturjual WHERE NoForm=@noForm") is null, $"No Form '{draft.NoForm}' sudah digunakan.");
            await work.Run("""
                INSERT INTO tbfakturjual (NoForm, TglForm, TglKembali, TipeForm, bPiutangAwal, bCetak, SJ_NoForm, TipeFormUseOverpay, NoFormUseOverpay, bPromosi)
                VALUES (@noForm, @tgl, NULL, 'CN', '0', '0', NULL, '', '', '0')
                """, new() { ["noForm"] = draft.NoForm, ["tgl"] = date });
        }
        else
        {
            var (header, _, current) = await ReadAsync(work);
            Require(current == versi, ChangedByOther);
            await RequireEditableAsync(work, company, header, userId, "HakUbah");
            before = $"{draft.NoForm} [{Day(Date(header["TglForm"]))}]|{await SummaryAsync(work, header)}";
        }

        var taxCode = Text(customer["KodePajak"]);
        var tax = await work.Row("SELECT PersenPajak FROM tbpajak WHERE Kode=@kode", new() { ["kode"] = taxCode });
        var address = Text(customer["Alamat"]) + "\r\n" + Text(customer["Kota"]) + "\r\n" + Text(customer["Telp"])
            + (Text(customer["Telp"]) + Text(customer["NoHP"]) != "" ? " / " : "") + Text(customer["NoHP"]);

        await work.Run("""
            UPDATE tbfakturjual SET TglForm=@tgl, NoPrefix='', Termin='0', JatuhTempo=@tgl, TglDiskonSB='1900-01-01', KodePelanggan=@pelanggan,
              AlamatTujuan=@alamat, KodeSalesman=NULL, KodeGudang=NULL, KodeJasaKirim=NULL, TipeKirim='A', StatusKirim='',
              KodeMU=@mu, KursMU='1', KursInfo='', SubTotal=@total, Diskon2='', TotalDiskon2='0', KodePajak=NULLIF(@pajak,''), PersenPajak=@persen,
              bInclusive=@inclusive, DPP='0', TotalPajak='0', TotalNET=@total, TotalJenis='', TotalQty='', Catatan=@catatan, TipePilih='',
              MemprosesPO='', MemprosesKB='', MemprosesKN='', bLunas='0', KodeAkunVia1=NULL, KodeAkunVia2=NULL, KodeAkunSaldo=NULL,
              JumlahVia1='0', JumlahVia2='0', JumlahSaldo='0', JumlahOverpay='0', CN_NoFJ=NULL
            WHERE NoForm=@noForm
            """, new()
        {
            ["noForm"] = draft.NoForm, ["tgl"] = date, ["pelanggan"] = draft.KodePelanggan, ["alamat"] = address.TrimEnd('\r', '\n').TrimStart('\r', '\n'),
            ["mu"] = company["KodeMU"], ["total"] = total, ["pajak"] = tax is null ? "" : taxCode,
            ["persen"] = tax is null ? "0" : Text(tax["PersenPajak"]), ["inclusive"] = Text(customer["bInclusive"]) == "1" ? "1" : "0", ["catatan"] = draft.Catatan,
        });

        await work.Run("DELETE FROM tbfakturjual_item WHERE NoForm=@noForm");
        var number = 0;
        foreach (var (item, name, unit, amount) in lines)
        {
            await work.Run("""
                INSERT INTO tbfakturjual_item VALUES (@noForm, @no, '', NULL, NULL, @kode, @kode, @nama, @qty, @satuan, @harga, '0', '', '0', '0',
                  @jumlah, '0', @jumlah, @jumlah, '0', '0', '', '', '', '', '1', @qty, @hargaNet, '0', NULL, '0', NULL, '0', NULL, '0', '', NULL, 0, 0, NULL)
                """, new()
            {
                ["noForm"] = draft.NoForm, ["no"] = ++number, ["kode"] = item.KodeBarang, ["nama"] = name, ["satuan"] = unit,
                ["qty"] = item.Qty, ["harga"] = item.Harga, ["jumlah"] = amount, ["hargaNet"] = amount / item.Qty,
            });
        }

        await work.Run("UPDATE tbfakturjual SET bLunas=IF(TotalNET-JumlahVia1-JumlahVia2+FJ_JUMLUNAS(NoForm,'')<=0,'1','0') WHERE NoForm=@noForm AND TipeForm='CN'");
        await work.Run("""
            UPDATE tbfakturjual SET
              TotalQty=(SELECT GROUP_CONCAT(QtySat SEPARATOR ', ') FROM
                 (SELECT CONCAT(SUM(tbitem.Qty)+'',' ',tbitem.Satuan) AS QtySat FROM tbfakturjual_item AS tbitem WHERE tbitem.NoForm=@noForm GROUP BY tbitem.Satuan) AS tb1),
              TotalJenis=(SELECT IFNULL(COUNT(DISTINCT(tbitem.KodeBarang)),0) FROM tbfakturjual_item AS tbitem WHERE tbitem.NoForm=@noForm)
            WHERE NoForm=@noForm
            """);

        // Jurnal: akun barang (mis. biaya marketing) pada piutang.
        var journal = new Dictionary<string, object?> { ["jurnal"] = "CN/" + draft.NoForm, ["tgl"] = date, ["total"] = total, ["biaya"] = accounts.Single(), ["piutang"] = receivable };
        await work.Run("DELETE FROM tbju WHERE NoForm=@jurnal", journal);
        await work.Run("""
            INSERT INTO tbju (NoForm, TglForm, TotalDebet, TotalKredit, TotalDebetIDR, TotalKreditIDR, bAuto)
            VALUES (@jurnal, @tgl, @total, @total, @total, @total, '1')
            """, journal);
        await work.Run("""
            INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR)
            VALUES (@jurnal, 1, @biaya, '', @total, 0, @total, 0), (@jurnal, 2, @piutang, '', 0, @total, 0, @total)
            """, journal);

        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('CN', @noForm, 1) ON DUPLICATE KEY UPDATE Versi=ABS(Versi)+1");

        var summary = await SummaryAsync(work, (await work.Row("SELECT * FROM tbfakturjual WHERE NoForm=@noForm"))!);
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
        var (header, _, current) = await ReadAsync(work);
        Require(current == versi, ChangedByOther);
        await RequireEditableAsync(work, await LegacyMySqlSalesWriter.ReadCompanyAsync(work), header, userId, "HakHapus");

        var log = await SummaryAsync(work, header);
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('CN/',@noForm)");
        await work.Run("DELETE FROM tbfakturjual WHERE NoForm=@noForm AND TipeForm='CN'");
        await work.Run("DELETE FROM tbfakturpajak WHERE NoForm=@noForm AND TipeForm='CN'");
        // Versi negatif menandai transaksi yang sudah dihapus.
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('CN', @noForm, -1) ON DUPLICATE KEY UPDATE Versi=-(ABS(Versi)+1)");
        await LogAsync(work, userId, workstation, "HAPUS", Date(header["TglForm"]), log, "");
        await work.CommitAsync();
    }

    /// <summary>Alasan Credit Note tidak boleh diubah atau dihapus di sini, atau null.</summary>
    private static async Task<string?> BlockedAsync(Work work, Dictionary<string, object> header)
    {
        var paid = await work.Row("SELECT NoForm FROM tblunasjual_item WHERE TipeForm='CN' AND NoFaktur=@noForm LIMIT 1");
        if (paid is not null) return $"Sudah digunakan Pelunasan Piutang {Text(paid["NoForm"])}.";
        var billed = await work.Row("SELECT NoForm FROM tbtagihjual_item WHERE NoFaktur=@noForm AND TipeForm='CN' LIMIT 1");
        if (billed is not null) return $"Sudah masuk Daftar Penagihan {Text(billed["NoForm"])}.";
        var invoice = await work.Row("SELECT NoFormFJ FROM tbfjcn WHERE NoFormCN=@noForm LIMIT 1");
        if (invoice is not null) return $"Sudah digunakan Faktur Penjualan {Text(invoice["NoFormFJ"])}.";

        var plain = Text(header["NoPrefix"]) == "" && Text(header["CN_NoFJ"]) == "" && Number(header["TotalPajak"]) == 0
            && new[] { "JumlahVia1", "JumlahVia2", "JumlahSaldo" }.All(column => Number(header[column]) == 0)
            && await work.Row("""
                SELECT 1 FROM tbfakturjual_item i JOIN tbbarang b ON b.Kode=i.KodeBarang WHERE i.NoForm=@noForm
                  AND (b.KodeTipeBarang='BRG' OR i.bPajak='1' OR i.DiskonRp<>0 OR i.Diskon<>'' OR i.Satuan<>b.Satuan1 OR IFNULL(i.CatatanItem,'')<>'')
                UNION ALL SELECT 1 FROM tbbg WHERE TipeFormOUT='CN' AND NoFormOUT=@noForm
                UNION ALL SELECT 1 FROM tbcnakun WHERE NoFormFJ=@noForm
                LIMIT 1
                """) is null;
        return plain ? null : "Credit Note ini memakai fitur yang belum didukung (mis. No Faktur, pajak, pembayaran, atau barang stok); ubah atau hapus lewat TokoPro lama.";
    }

    private static async Task RequireEditableAsync(Work work, Dictionary<string, object> company, Dictionary<string, object> header, string userId, string column)
    {
        var blocked = await BlockedAsync(work, header);
        Require(blocked is null, blocked ?? "");
        var user = await work.Row($"SELECT IFNULL({column},'') Hak, IFNULL(HakAkses,'') Akses FROM tbuser WHERE IDUser=@user", new() { ["user"] = userId })
            ?? throw new PurchaseRejectedException("User tidak ditemukan.");
        Require(Text(user["Hak"]).Contains("|CN|"), "User ini tidak berhak mengubah atau menghapus Credit Note.");
        Require(Number(header["bCetak"]) == 0 || Text(user["Akses"]).Contains("|LL_UBAHCETAK|"),
            "Credit Note sudah dicetak; user ini tidak berhak mengubah atau menghapusnya.");
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, Date(header["TglForm"]));
    }

    private static async Task<(Dictionary<string, object> Header, List<Dictionary<string, object>> Items, int Versi)> ReadAsync(Work work)
    {
        var header = await work.Row("SELECT * FROM tbfakturjual WHERE NoForm=@noForm AND TipeForm='CN' FOR UPDATE")
            ?? throw new PurchaseRejectedException("Transaksi tidak ditemukan.");
        var items = await work.Rows("SELECT KodeBarang, Qty, HargaSatuan FROM tbfakturjual_item WHERE NoForm=@noForm ORDER BY NoItem");
        // Perubahan user lain dikenali dari isi barisnya, tidak bergantung pada tbversiform.
        var content = string.Join('\u001f', new[] { header }.Concat(items)
            .SelectMany(r => r.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => Convert.ToString(p.Value, CultureInfo.InvariantCulture))));
        return (header, items, BitConverter.ToInt32(SHA256.HashData(Encoding.UTF8.GetBytes(content))) & int.MaxValue);
    }

    /// <summary>"Pelanggan|total|qty (n jenis)" seperti yang dicatat TokoPro.</summary>
    private static async Task<string> SummaryAsync(Work work, Dictionary<string, object> header)
    {
        var customer = await work.Row("SELECT Nama FROM tbpelanggan WHERE Kode=@kode", new() { ["kode"] = Text(header["KodePelanggan"]) });
        return $"{(customer is null ? "" : Text(customer["Nama"]))}|{Number(header["TotalNET"]).ToString("#,##0", CultureInfo.GetCultureInfo("id-ID"))}"
            + $"|{Text(header["TotalQty"])} ({Text(header["TotalJenis"])} jenis)";
    }

    private static Task LogAsync(Work work, string userId, string workstation, string type, DateTime date, string before, string after) =>
        work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, 'Credit Note', CONCAT(@noForm,' [',DATE_FORMAT(@tanggal,'%Y-%m-%d'),']'), @tipe, CURDATE(), CURTIME(), @awal, @akhir)
            """,
            new() { ["user"] = userId, ["komputer"] = workstation, ["noForm"] = work.Parameters["noForm"], ["tanggal"] = date, ["tipe"] = type, ["awal"] = before, ["akhir"] = after });

    private static string Day(DateTime date) => date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
    private static string Text(object value) => value is null or DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    private static decimal Number(object value) => value is null or DBNull ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
    private static DateTime Date(object value) => Convert.ToDateTime(value, CultureInfo.InvariantCulture);
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new PurchaseRejectedException(message);
    }
}

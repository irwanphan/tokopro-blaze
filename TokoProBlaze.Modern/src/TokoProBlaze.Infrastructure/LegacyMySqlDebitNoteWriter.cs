using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

public sealed record DebitNoteItem(string KodeBarang, decimal Qty, decimal Harga);
public sealed record DebitNoteDraft(string NoForm, DateTime TglForm, string KodePemasok, string Catatan, List<DebitNoteItem> Items);
/// <param name="Halangan">Alasan kalau tidak bisa diubah atau dihapus di sini.</param>
public sealed record StoredDebitNote(DebitNoteDraft Draft, string? Halangan, int Versi);
public sealed record DebitNoteRow(string NoForm, DateTime TglForm, string KodePemasok, string Pemasok, decimal Total, string Lunas, string Dipakai, string Catatan);
/// <summary>Barang non-stok atau jasa beserta akun tempat nilainya diposting.</summary>
public sealed record DebitNoteProduct(string Kode, string Nama, string Satuan, string KodeAkun, string NamaAkun);
public sealed record DebitNoteOptions(List<CashAccount> Pemasok, List<DebitNoteProduct> Barang);

/// <summary>
/// Debit Note tanpa pajak dan tanpa pembayaran, berisi barang non-stok (mis. cashback dari pemasok), meniru simpan di
/// frmDebetNote.vb dan PostingGL "DN", lihat docs/debit-note.md. Debit Note dipotong kemudian lewat Pelunasan Hutang.
/// </summary>
public sealed class LegacyMySqlDebitNoteWriter(string connectionString)
{
    private const string ChangedByOther = "Transaksi sudah diubah atau dihapus user lain. Buka ulang.";

    public async Task<DebitNoteOptions> OptionsAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var suppliers = await work.Rows("SELECT Kode, Nama FROM tbpemasok WHERE IFNULL(bNonAktif,'0')<>'1' ORDER BY Nama");
        var products = await work.Rows("""
            SELECT b.Kode, b.Nama, b.Satuan1, a.Kode Akun, a.Nama NamaAkun FROM tbbarang b JOIN tbumum u JOIN tbakun a ON a.Kode=u.KodeAkunDN
            WHERE b.KodeTipeBarang NOT IN ('BRG','PKT') AND IFNULL(b.bNonAktif,'0')<>'1' ORDER BY b.Kode
            """);
        return new DebitNoteOptions(
            suppliers.Select(r => new CashAccount(Text(r["Kode"]), Text(r["Nama"]))).ToList(),
            products.Select(r => new DebitNoteProduct(Text(r["Kode"]), Text(r["Nama"]), Text(r["Satuan1"]), Text(r["Akun"]), Text(r["NamaAkun"]))).ToList());
    }

    public async Task<string> NextNumberAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var prefix = "DN/" + date.ToString("yy/MM/", CultureInfo.InvariantCulture);
        await using var work = await Work.OpenAsync(connectionString, prefix, cancellationToken);
        var row = await work.Row("SELECT IFNULL(MAX(CAST(SUBSTRING(NoForm, 10) AS UNSIGNED)), 0) N FROM tbfakturbeli WHERE NoForm LIKE CONCAT(@noForm,'%')");
        return prefix + (Number(row!["N"]) + 1).ToString("000000", CultureInfo.InvariantCulture);
    }

    public async Task<List<DebitNoteRow>> ListAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        work.Parameters["from"] = from.Date;
        work.Parameters["to"] = to.Date;
        var rows = await work.Rows("""
            SELECT t.NoForm, t.TglForm, IFNULL(t.KodePemasok,'') Kode, IFNULL(p.Nama,'') Nama, t.TotalNET, t.bLunas,
              IFNULL((SELECT GROUP_CONCAT(DISTINCT l.NoForm SEPARATOR ', ') FROM tblunasbeli_item l WHERE l.TipeForm='DN' AND l.NoFaktur=t.NoForm),'') Dipakai,
              IFNULL(t.Catatan,'') Catatan
            FROM tbfakturbeli t LEFT JOIN tbpemasok p ON p.Kode=t.KodePemasok
            WHERE t.TipeForm='DN' AND t.TglForm BETWEEN @from AND @to ORDER BY t.TglForm DESC, t.NoForm DESC LIMIT 5000
            """);
        return rows.Select(r => new DebitNoteRow(Text(r["NoForm"]), Date(r["TglForm"]), Text(r["Kode"]), Text(r["Nama"]),
            Number(r["TotalNET"]), Text(r["bLunas"]) == "1" ? "Ya" : "Belum", Text(r["Dipakai"]), Text(r["Catatan"]))).ToList();
    }

    public async Task<StoredDebitNote> LoadAsync(string noForm, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (h, items, versi) = await ReadAsync(work);
        var draft = new DebitNoteDraft(noForm, Date(h["TglForm"]), Text(h["KodePemasok"]), Text(h["Catatan"]),
            items.Select(i => new DebitNoteItem(Text(i["KodeBarang"]), Number(i["Qty"]), Number(i["HargaSatuan"]))).ToList());
        return new StoredDebitNote(draft, await BlockedAsync(work, h), versi);
    }

    public async Task SaveAsync(DebitNoteDraft draft, int? versi, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        var date = draft.TglForm.Date;
        Require(draft.NoForm.Length > 0, "No Form belum diisi.");
        Require(draft.NoForm.Length <= 30, "No Form terlalu panjang.");
        Require(draft.KodePemasok.Length > 0, "Pemasok belum diisi.");
        Require(draft.Items.Count > 0, "Barang belum diisi.");
        Require(draft.Items.All(i => i.Qty > 0 && i.Qty == Math.Round(i.Qty, 6)), "Qty belum diisi.");
        Require(draft.Items.All(i => i.Harga > 0 && i.Harga == Math.Round(i.Harga, 2)), "Harga belum diisi.");

        await using var work = await Work.OpenAsync(connectionString, draft.NoForm, cancellationToken);
        var company = await LegacyMySqlSalesWriter.ReadCompanyAsync(work);
        var settings = Text(company["SettingLain"]);
        Require(!settings.Contains("|bPakaiCabang|") && !settings.Contains("|Proyek|"), "Pemisahan cabang / proyek belum didukung; simpan lewat TokoPro lama.");
        Require(!settings.Contains("|DNHarusPilihFB|"), "Pengaturan mewajibkan No Faktur; buat Debit Note lewat TokoPro lama.");
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, date);

        var supplier = await work.Row("SELECT * FROM tbpemasok WHERE Kode=@kode", new() { ["kode"] = draft.KodePemasok })
            ?? throw new PurchaseRejectedException("Pemasok tidak ditemukan.");
        Require(Text(supplier["KodeMU"]) is "" || Text(supplier["KodeMU"]) == Text(company["KodeMU"]), "Pemasok mata uang asing belum didukung.");
        Require(Text(supplier["KodeAkunHutang"]) != "", "Akun hutang pemasok ini belum diisi.");
        var account = Text((await work.Row("SELECT KodeAkunDN FROM tbumum LIMIT 1"))!["KodeAkunDN"]);
        Require(account != "", "Akun Debit Note belum diisi di pengaturan perusahaan.");

        var lines = new List<(DebitNoteItem Item, string Name, string Unit, decimal Factor, decimal Amount)>();
        foreach (var item in draft.Items)
        {
            var product = await work.Row("SELECT Nama, Satuan1, QtyBagi1, KodeTipeBarang FROM tbbarang WHERE Kode=@kode", new() { ["kode"] = item.KodeBarang })
                ?? throw new PurchaseRejectedException($"Barang '{item.KodeBarang}' tidak ditemukan.");
            Require(Text(product["KodeTipeBarang"]) is not ("BRG" or "PKT"), $"'{item.KodeBarang}' barang stok; Debit Note berisi barang dibuat lewat TokoPro lama.");
            var factor = Number(product["QtyBagi1"]);
            lines.Add((item, Text(product["Nama"]), Text(product["Satuan1"]), factor == 0 ? 1 : factor, Math.Round(item.Qty * item.Harga, 2)));
        }
        var total = lines.Sum(l => l.Amount);

        var before = "";
        if (versi is null)
        {
            Require(await work.Row("SELECT NoForm FROM tbfakturbeli WHERE NoForm=@noForm") is null, $"No Form '{draft.NoForm}' sudah digunakan.");
            await work.Run("""
                INSERT INTO tbfakturbeli (NoForm, TglForm, TglPemasok, TipeForm, TipePilih, bHutangAwal, bCetak, TipeFormUseOverpay, NoFormUseOverpay)
                VALUES (@noForm, @tgl, @tgl, 'DN', 'PD', '0', '0', '', '')
                """, new() { ["noForm"] = draft.NoForm, ["tgl"] = date });
        }
        else
        {
            var (header, _, current) = await ReadAsync(work);
            Require(current == versi, ChangedByOther);
            await RequireEditableAsync(work, company, header, userId, "HakUbah");
            before = $"{draft.NoForm} [{Day(Date(header["TglForm"]))}]|{await SummaryAsync(work, header)}";
        }

        var taxCode = Text(supplier["KodePajak"]);
        var tax = taxCode.StartsWith("PPN", StringComparison.OrdinalIgnoreCase)
            ? await work.Row("SELECT PersenPajak FROM tbpajak WHERE Kode=@kode", new() { ["kode"] = taxCode })
            : null;

        await work.Run("""
            UPDATE tbfakturbeli SET TglForm=@tgl, TglPemasok=@tgl, NoPrefix='', Termin='0', JatuhTempo=@tgl, TglDiskonSB='1900-01-01', KodePemasok=@pemasok,
              KodeGudang=NULL, KodeJasaKirim=NULL, TipeKirim='A', StatusKirim='', KodeMU=@mu, KursMU='1', KursInfo='', SubTotal=@total, Diskon2='',
              TotalDiskon2='0', KodePajak=NULLIF(@pajak,''), PersenPajak=@persen, bInclusive=@inclusive, DPP='0', TotalPajak='0', TotalNET=@total,
              TotalJenis='', TotalQty='', Catatan=@catatan, TipePilih='PD', MemprosesPB='', MemprosesTB='', MemprosesKN='', bLunas='0',
              KodeAkunVia1=NULL, KodeAkunVia2=NULL, KodeAkunSaldo=NULL, JumlahVia1='0', JumlahVia2='0', JumlahSaldo='0', JumlahOverpay='0', DN_NoFB=NULL
            WHERE NoForm=@noForm
            """, new()
        {
            ["noForm"] = draft.NoForm, ["tgl"] = date, ["pemasok"] = draft.KodePemasok, ["mu"] = company["KodeMU"], ["total"] = total,
            ["pajak"] = tax is null ? "" : taxCode, ["persen"] = tax is null ? "" : Text(tax["PersenPajak"]),
            ["inclusive"] = Text(supplier["bInclusive"]) == "1" ? "1" : "0", ["catatan"] = draft.Catatan,
        });

        await work.Run("DELETE FROM tbfakturbeli_item WHERE NoForm=@noForm");
        var number = 0;
        foreach (var (item, name, unit, factor, amount) in lines)
        {
            await work.Run("""
                INSERT INTO tbfakturbeli_item VALUES (@noForm, @no, NULL, @kode, @kode, @nama, @qty, @satuan, @harga, '', '0', '0', @jumlah, '0',
                  @jumlah, @jumlah, '0', '0', @tgl, '0', '0', '0', @qtyK, @hargaK, '0', NULL, '0', NULL, '0', NULL, '0', '', 0, 0, 0, 0, 0, NULL, 0)
                """, new()
            {
                ["noForm"] = draft.NoForm, ["no"] = ++number, ["kode"] = item.KodeBarang, ["nama"] = name, ["satuan"] = unit, ["tgl"] = date,
                ["qty"] = item.Qty, ["harga"] = item.Harga, ["jumlah"] = amount, ["qtyK"] = item.Qty * factor, ["hargaK"] = amount / (item.Qty * factor),
            });
        }

        await work.Run("UPDATE tbfakturbeli SET bLunas=IF(TotalNET-JumlahVia1-JumlahVia2+FB_JUMLUNAS(NoForm,'')<=0,'1','0') WHERE NoForm=@noForm AND TipeForm='DN'");
        await work.Run("""
            UPDATE tbfakturbeli SET
              TotalQty=(SELECT GROUP_CONCAT(QtySat SEPARATOR ', ') FROM
                 (SELECT CONCAT(SUM(tbitem.Qty)+'',' ',tbitem.Satuan) AS QtySat FROM tbfakturbeli_item AS tbitem WHERE tbitem.NoForm=@noForm GROUP BY tbitem.Satuan) AS tb1),
              TotalJenis=(SELECT IFNULL(COUNT(DISTINCT(tbitem.KodeBarang)),0) FROM tbfakturbeli_item AS tbitem WHERE tbitem.NoForm=@noForm)
            WHERE NoForm=@noForm
            """);

        await UpdatePurchasePriceAsync(work, company, draft.NoForm, date);

        // Jurnal: hutang pemasok pada akun Debit Note.
        var journal = new Dictionary<string, object?> { ["jurnal"] = "DN/" + draft.NoForm, ["tgl"] = date, ["total"] = total, ["lawan"] = account, ["hutang"] = Text(supplier["KodeAkunHutang"]) };
        await work.Run("DELETE FROM tbju WHERE NoForm=@jurnal", journal);
        await work.Run("""
            INSERT INTO tbju (NoForm, TglForm, TotalDebet, TotalKredit, TotalDebetIDR, TotalKreditIDR, bAuto)
            VALUES (@jurnal, @tgl, @total, @total, @total, @total, '1')
            """, journal);
        await work.Run("""
            INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR)
            VALUES (@jurnal, 1, @hutang, '', @total, 0, @total, 0), (@jurnal, 2, @lawan, '', 0, @total, 0, @total)
            """, journal);

        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('DN', @noForm, 1) ON DUPLICATE KEY UPDATE Versi=ABS(Versi)+1");

        var summary = await SummaryAsync(work, (await work.Row("SELECT * FROM tbfakturbeli WHERE NoForm=@noForm"))!);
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
        var company = await LegacyMySqlSalesWriter.ReadCompanyAsync(work);
        await RequireEditableAsync(work, company, header, userId, "HakHapus");

        var log = await SummaryAsync(work, header);
        // Urutan TokoPro lama: harga beli dihitung saat Debit Note masih ada, jadi potongannya tetap terpasang sesudah dihapus.
        await UpdatePurchasePriceAsync(work, company, noForm, Date(header["TglForm"]));
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('DN/',@noForm)");
        await work.Run("DELETE FROM tbfakturbeli WHERE NoForm=@noForm AND TipeForm='DN'");
        await work.Run("DELETE FROM tbfakturpajak WHERE NoForm=@noForm AND TipeForm='DN'");
        // Versi negatif menandai transaksi yang sudah dihapus.
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('DN', @noForm, -1) ON DUPLICATE KEY UPDATE Versi=-(ABS(Versi)+1)");
        await LogAsync(work, userId, workstation, "HAPUS", Date(header["TglForm"]), log, "");
        await work.CommitAsync();
    }

    /// <summary>
    /// Debit Note selalu "Price Drop" (centang di TokoPro lama tidak bisa dilepas): harga beli bersih barang = pembelian
    /// terakhir dikurangi Debit Note terakhir.
    /// </summary>
    private static async Task UpdatePurchasePriceAsync(Work work, Dictionary<string, object> company, string noForm, DateTime date)
    {
        work.Parameters["noForm"] = noForm;
        work.Parameters["tgl"] = date;
        work.Parameters["perTgl"] = date.AddDays(-1);
        work.Parameters["mulai"] = company["dtStartingPeriod"];
        work.Parameters["gudang"] = company["KodeGudang"];
        work.Parameters["mataUang"] = company["KodeMU"];
        foreach (var sql in PurchaseHppSql.UpdatePurchasePrice())
        {
            await work.Run(sql);
        }
    }

    /// <summary>Alasan Debit Note tidak boleh diubah atau dihapus di sini, atau null.</summary>
    private static async Task<string?> BlockedAsync(Work work, Dictionary<string, object> header)
    {
        var paid = await work.Row("SELECT NoForm FROM tblunasbeli_item WHERE TipeForm='DN' AND NoFaktur=@noForm LIMIT 1");
        if (paid is not null) return $"Sudah digunakan Pelunasan Hutang {Text(paid["NoForm"])}.";
        var invoice = await work.Row("SELECT NoFormFB FROM tbfbdn WHERE NoFormDN=@noForm LIMIT 1");
        if (invoice is not null) return $"Sudah digunakan Faktur Pembelian {Text(invoice["NoFormFB"])}.";

        var plain = Text(header["NoPrefix"]) == "" && Text(header["DN_NoFB"]) == "" && Text(header["TipePilih"]) is "" or "PD" && Number(header["TotalPajak"]) == 0
            && new[] { "JumlahVia1", "JumlahVia2", "JumlahSaldo" }.All(column => Number(header[column]) == 0)
            && await work.Row("""
                SELECT 1 FROM tbfakturbeli_item i JOIN tbbarang b ON b.Kode=i.KodeBarang WHERE i.NoForm=@noForm
                  AND (b.KodeTipeBarang IN ('BRG','PKT') OR i.bPajak='1' OR i.DiskonRp<>0 OR i.Diskon<>'' OR i.Satuan<>b.Satuan1 OR IFNULL(i.CatatanItem,'')<>'')
                UNION ALL SELECT 1 FROM tbbg WHERE TipeFormIN='DN' AND NoFormIN=@noForm
                LIMIT 1
                """) is null;
        return plain ? null : "Debit Note ini memakai fitur yang belum didukung (mis. No Faktur, pajak, pembayaran, atau barang stok); ubah atau hapus lewat TokoPro lama.";
    }

    private static async Task RequireEditableAsync(Work work, Dictionary<string, object> company, Dictionary<string, object> header, string userId, string column)
    {
        var blocked = await BlockedAsync(work, header);
        Require(blocked is null, blocked ?? "");
        var user = await work.Row($"SELECT IFNULL({column},'') Hak, IFNULL(HakAkses,'') Akses FROM tbuser WHERE IDUser=@user", new() { ["user"] = userId })
            ?? throw new PurchaseRejectedException("User tidak ditemukan.");
        Require(Text(user["Hak"]).Contains("|DN|"), "User ini tidak berhak mengubah atau menghapus Debit Note.");
        Require(Number(header["bCetak"]) == 0 || Text(user["Akses"]).Contains("|LL_UBAHCETAK|"),
            "Debit Note sudah dicetak; user ini tidak berhak mengubah atau menghapusnya.");
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, Date(header["TglForm"]));
    }

    private static async Task<(Dictionary<string, object> Header, List<Dictionary<string, object>> Items, int Versi)> ReadAsync(Work work)
    {
        var header = await work.Row("SELECT * FROM tbfakturbeli WHERE NoForm=@noForm AND TipeForm='DN' FOR UPDATE")
            ?? throw new PurchaseRejectedException("Transaksi tidak ditemukan.");
        var items = await work.Rows("SELECT KodeBarang, Qty, HargaSatuan FROM tbfakturbeli_item WHERE NoForm=@noForm ORDER BY NoItem");
        // Perubahan user lain dikenali dari isi barisnya, tidak bergantung pada tbversiform.
        var content = string.Join('\u001f', new[] { header }.Concat(items)
            .SelectMany(r => r.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => Convert.ToString(p.Value, CultureInfo.InvariantCulture))));
        return (header, items, BitConverter.ToInt32(SHA256.HashData(Encoding.UTF8.GetBytes(content))) & int.MaxValue);
    }

    /// <summary>"Pemasok|total|qty (n jenis)" seperti yang dicatat TokoPro.</summary>
    private static async Task<string> SummaryAsync(Work work, Dictionary<string, object> header)
    {
        var supplier = await work.Row("SELECT Nama FROM tbpemasok WHERE Kode=@kode", new() { ["kode"] = Text(header["KodePemasok"]) });
        return $"{(supplier is null ? "" : Text(supplier["Nama"]))}|{Number(header["TotalNET"]).ToString("#,##0", CultureInfo.GetCultureInfo("id-ID"))}"
            + $"|{Text(header["TotalQty"])} ({Text(header["TotalJenis"])} jenis)";
    }

    private static Task LogAsync(Work work, string userId, string workstation, string type, DateTime date, string before, string after) =>
        work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, 'Debet Note', CONCAT(@noForm,' [',DATE_FORMAT(@tanggal,'%Y-%m-%d'),']'), @tipe, CURDATE(), CURTIME(), @awal, @akhir)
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

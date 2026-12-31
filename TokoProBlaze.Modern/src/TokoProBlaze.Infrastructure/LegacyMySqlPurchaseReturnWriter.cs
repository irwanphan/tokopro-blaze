using System.Globalization;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

/// <param name="NoItem">Nomor baris di faktur pembelian yang diretur.</param>
/// <param name="Qty">Dalam satuan baris faktur.</param>
public sealed record PurchaseReturnItem(int NoItem, decimal Qty, decimal? DiskonJumlah = null);

/// <summary>Retur atas satu faktur pembelian, tanpa uang tunai: dipotong lewat Pelunasan Hutang.</summary>
/// <param name="KodeGudang">Gudang tempat barang dikeluarkan; boleh beda dari gudang faktur.</param>
/// <param name="Diskon">Diskon faktur untuk retur ini: kosong, nominal ("1500"), atau persen ("1%").</param>
public sealed record PurchaseReturnDraft(
    string NoForm, DateTime TglForm, string KodePemasok, string NoFaktur, string KodeGudang, string Diskon, string Catatan,
    List<PurchaseReturnItem> Items);

/// <summary>Faktur pembelian yang bisa diretur; <paramref name="Halangan"/> berisi alasan kalau belum bisa di sini.</summary>
public sealed record ReturnableInvoice(string NoFaktur, DateTime TglForm, string NotaPemasok, decimal Total, string? Halangan);

/// <summary>Baris faktur yang masih bisa diretur. <paramref name="QtySisa"/> sudah dikurangi retur lain.</summary>
public sealed record ReturnableLine(
    int NoItem, string KodeBarang, string NamaBarang, string Satuan, decimal HargaSatuan, decimal DiskonRp, bool Pajak,
    decimal QtyFaktur, decimal QtySisa, string? Halangan, decimal DiskonJumlah = 0);

/// <param name="Diskon">Usulan isian diskon, supaya sebanding dengan diskon fakturnya.</param>
public sealed record ReturnableDetail(string KodeGudang, string Diskon, List<ReturnableLine> Lines);

public sealed record PurchaseReturnOptions(List<PaymentSupplier> Suppliers, List<ReceiptWarehouse> Warehouses);
public sealed record PurchaseReturnRow(string NoForm, DateTime TglForm, string Pemasok, string NoFaktur, string Gudang, decimal Total, bool Lunas, string Catatan);
public sealed record ReceiptWarehouse(string Kode, string Nama);
public sealed record StoredPurchaseReturn(PurchaseReturnDraft Draft, string Versi, ReturnableDetail Detail);

/// <summary>
/// Menyimpan retur pembelian ke database legacy, meniru <c>SIMPAN</c> di frmReturBeli.vb, lihat docs/input-retur-beli.md.
/// Stok berkurang saat simpan; jurnalnya dibuat TokoPro saat posting.
/// </summary>
public sealed class LegacyMySqlPurchaseReturnWriter(string connectionString)
{
    public async Task<PurchaseReturnOptions> OptionsAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var suppliers = await work.Rows("SELECT Kode, Nama FROM tbpemasok WHERE IFNULL(bNonAktif,'0')<>'1' ORDER BY Nama");
        var warehouses = await work.Rows("SELECT Kode FROM tbgudang WHERE IFNULL(bNonAktif,'0')<>'1' ORDER BY Kode");
        return new PurchaseReturnOptions(
            suppliers.Select(r => new PaymentSupplier(Text(r["Kode"]), Text(r["Nama"]))).ToList(),
            warehouses.Select(r => new ReceiptWarehouse(Text(r["Kode"]), Text(r["Kode"]))).ToList());
    }

    /// <summary>Usulan nomor berikutnya; user boleh menggantinya.</summary>
    public async Task<string> NextNumberAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var prefix = "RB/" + date.ToString("yy/MM/", CultureInfo.InvariantCulture);
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var last = await work.Row(
            "SELECT IFNULL(MAX(CAST(SUBSTRING(NoForm, 10) AS UNSIGNED)), 0) Nomor FROM tbreturbeli WHERE NoForm LIKE @prefix",
            new() { ["prefix"] = prefix + "%" });
        return prefix + (Number(last!["Nomor"]) + 1).ToString("000000", CultureInfo.InvariantCulture);
    }

    /// <summary>Faktur pemasok sampai tanggal retur, terbaru dulu.</summary>
    public async Task<List<ReturnableInvoice>> InvoicesAsync(string supplier, DateTime date, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows("""
            SELECT t.NoForm, t.TglForm, IFNULL(t.NotaPemasok,'') Nota, t.TotalNET, t.TipeKirim, t.KodeMU=u.KodeMU bUtama, t.bInclusive
            FROM tbfakturbeli t, tbumum u
            WHERE t.TipeForm='FB' AND t.KodePemasok=@pemasok AND t.TglForm<=@tgl AND t.SubTotal<>0
            ORDER BY t.TglForm DESC, t.NoForm DESC LIMIT 500
            """, new() { ["pemasok"] = supplier, ["tgl"] = date.Date });
        return rows.Select(r => new ReturnableInvoice(Text(r["NoForm"]), Date(r["TglForm"]), Text(r["Nota"]), Number(r["TotalNET"]),
            Blocked(Text(r["TipeKirim"]), Number(r["bUtama"]) != 0, Flag(r["bInclusive"])))).ToList();
    }

    public async Task<ReturnableDetail> InvoiceAsync(string invoice, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var header = await ReadInvoiceAsync(work, invoice, forUpdate: false);
        return await DetailAsync(work, header, "");
    }

    public async Task<List<PurchaseReturnRow>> ListAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows("""
            SELECT r.NoForm, r.TglForm, IFNULL(p.Nama,'') Pemasok, IFNULL(r.FB_Teretur,IFNULL(r.TB_Teretur,'')) Faktur,
              IFNULL(r.KodeGudang,'') Gudang, IFNULL(r.TotalNET,0) Total, r.bLunas, IFNULL(r.Catatan,'') Catatan
            FROM tbreturbeli r LEFT JOIN tbpemasok p ON p.Kode=r.KodePemasok
            WHERE r.TglForm BETWEEN @dari AND @sampai ORDER BY r.TglForm DESC, r.NoForm DESC LIMIT 5000
            """, new() { ["dari"] = from.Date, ["sampai"] = to.Date });
        return rows.Select(r => new PurchaseReturnRow(Text(r["NoForm"]), Date(r["TglForm"]), Text(r["Pemasok"]), Text(r["Faktur"]),
            Text(r["Gudang"]), Number(r["Total"]), Flag(r["bLunas"]), Text(r["Catatan"]))).ToList();
    }

    /// <summary>Membaca retur untuk diubah atau dihapus; ditolak kalau tidak boleh.</summary>
    public async Task<StoredPurchaseReturn> LoadAsync(string noForm, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, versi) = await ReadEditableAsync(work);
        var items = await work.Rows("SELECT FBTB_NoItem, Qty, IFNULL(DiskonRp2,0) DiskonRp2 FROM tbreturbeli_item WHERE NoForm=@noForm ORDER BY NoItem");
        var discount = AsPercent(Text(header["Diskon2"]));
        if (discount == "" && Number(header["TotalDiskon2"]) != 0) discount = Plain(Number(header["TotalDiskon2"]));
        var draft = new PurchaseReturnDraft(noForm, Date(header["TglForm"]), Text(header["KodePemasok"]), Text(header["FB_Teretur"]),
            Text(header["KodeGudang"]), discount, Text(header["Catatan"]),
            items.Select(i => new PurchaseReturnItem((int)Number(i["FBTB_NoItem"]), Number(i["Qty"]), Number(i["DiskonRp2"]))).ToList());
        var invoice = await ReadInvoiceAsync(work, draft.NoFaktur, forUpdate: false);
        return new StoredPurchaseReturn(draft, versi, await DetailAsync(work, invoice, noForm));
    }

    /// <summary>Pemeriksaan dan hitungan yang sama dengan simpan, tanpa menulis apa pun.</summary>
    /// <param name="versi">Diisi kalau yang dihitung adalah perubahan retur tersimpan.</param>
    public async Task<PurchaseTotals> PreviewAsync(PurchaseReturnDraft draft, string userId, string? versi = null, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, draft.NoForm, cancellationToken);
        return await RunAsync(work, draft, userId, "", save: false, versi);
    }

    public Task<PurchaseTotals> SaveAsync(PurchaseReturnDraft draft, string userId, string workstation, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, null, cancellationToken);

    public Task<PurchaseTotals> UpdateAsync(PurchaseReturnDraft draft, string versi, string userId, string workstation, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, versi, cancellationToken);

    public async Task DeleteAsync(string noForm, string versi, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, stored) = await ReadEditableAsync(work);
        Require(stored == versi, ChangedByOther);
        await RequireRightAsync(work, userId, "HakHapus", header);
        var date = Date(header["TglForm"]);
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, await LegacyMySqlSalesWriter.ReadCompanyAsync(work), date);

        var items = await work.Row(
            "SELECT CONCAT('<item>',GROUP_CONCAT(CONCAT(KodeBarang,'=',Qty+'',' ',Satuan) SEPARATOR ';'),'</item>') item FROM tbreturbeli_item WHERE NoForm=@noForm ORDER BY NoItem");
        var log = $"{await SummaryAsync(work, header)}|{Text(items!["item"])}";

        await work.Run("UPDATE tbbg SET KursIN=1, TipeFormIN='', NoFormIN='', Dari='' WHERE TipeFormIN='RB' AND NoFormIN=@noForm");
        await TakeBackStockAsync(work);
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('RB/',@noForm)");
        await work.Run("DELETE FROM tbreturbeli WHERE NoForm=@noForm");
        await work.Run("DELETE FROM tbfakturpajak WHERE NoForm=@noForm AND TipeForm='RB'");
        await work.Run("UPDATE tbumum SET TglReposting=@tgl WHERE TglReposting>@tgl", new() { ["tgl"] = date });
        // Versi negatif menandai retur yang sudah dihapus.
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('RB', @noForm, -1) ON DUPLICATE KEY UPDATE Versi=-(ABS(Versi)+1)");
        await LogAsync(work, userId, workstation, "HAPUS", date, log, "");
        await work.CommitAsync();
    }

    private const string ChangedByOther = "Retur ini sudah diubah user lain; buka ulang lalu ulangi.";

    private async Task<PurchaseTotals> WriteAsync(PurchaseReturnDraft draft, string userId, string workstation, string? versi, CancellationToken cancellationToken)
    {
        try
        {
            await using var work = await Work.OpenAsync(connectionString, draft.NoForm, cancellationToken);
            var totals = await RunAsync(work, draft, userId, workstation, save: true, versi);
            await work.CommitAsync();
            return totals;
        }
        catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            throw new PurchaseRejectedException($"No Form '{draft.NoForm}' sudah digunakan.");
        }
    }

    private static string? Blocked(string shipping, bool mainCurrency, bool inclusive) =>
        shipping != "I" ? "Barangnya diterima terpisah; retur lewat TokoPro lama."
        : !mainCurrency ? "Faktur mata uang asing; retur lewat TokoPro lama."
        : inclusive ? "Harga faktur termasuk pajak; retur lewat TokoPro lama."
        : null;

    private static async Task<Dictionary<string, object>> ReadInvoiceAsync(Work work, string invoice, bool forUpdate)
    {
        var header = await work.Row(
            "SELECT t.*, t.KodeMU=(SELECT KodeMU FROM tbumum LIMIT 1) bUtama FROM tbfakturbeli t WHERE t.NoForm=@faktur AND t.TipeForm='FB'" + (forUpdate ? " FOR UPDATE" : ""),
            new() { ["faktur"] = invoice })
            ?? throw new PurchaseRejectedException("Faktur pembelian tidak ditemukan.");
        var blocked = Blocked(Text(header["TipeKirim"]), Number(header["bUtama"]) != 0, Flag(header["bInclusive"]));
        Require(blocked is null, blocked ?? "");
        Require(await work.Row("SELECT NoForm FROM tbterimabarang_item WHERE FB_Terproses=@faktur LIMIT 1", new() { ["faktur"] = invoice }) is null,
            "Faktur ini sudah dipakai Terima Barang; retur lewat TokoPro lama.");
        return header;
    }

    private static async Task<ReturnableDetail> DetailAsync(Work work, Dictionary<string, object> invoice, string editing)
    {
        var rows = await work.Rows("""
            SELECT i.NoItem, i.KodeBarang, i.NamaBarang, i.Satuan, i.HargaSatuan, i.DiskonRp, i.bPajak, i.Qty, i.QtyK,
              IFNULL((SELECT SUM(x.QtyK) FROM tbreturbeli r, tbreturbeli_item x
                       WHERE r.NoForm=x.NoForm AND r.FB_Teretur=i.NoForm AND x.FBTB_NoItem=i.NoItem AND r.NoForm<>@kecuali),0) Diretur,
              IFNULL(i.DiskonRp2,0) DiskonRp2, b.KodeTipeBarang, b.bSerialNumber,
              (SELECT COUNT(*) FROM tbbarang_detppn d WHERE d.KodeBarang=i.KodeBarang AND d.bPPNDibebaskan='1') Dibebaskan
            FROM tbfakturbeli_item i JOIN tbbarang b ON b.Kode=i.KodeBarang
            WHERE i.NoForm=@faktur ORDER BY i.NoItem
            """, new() { ["faktur"] = Text(invoice["NoForm"]), ["kecuali"] = editing });

        var lines = rows.Select(r =>
        {
            var qty = Number(r["Qty"]);
            var factor = qty == 0 ? 1 : Number(r["QtyK"]) / qty;
            var left = factor == 0 ? 0 : (Number(r["QtyK"]) - Number(r["Diretur"])) / factor;
            var blocked =
                Text(r["KodeTipeBarang"]) is not ("BRG" or "NON" or "JAS") ? "Tipe barang ini belum didukung."
                : Flag(r["bSerialNumber"]) ? "Memakai nomor seri; belum didukung."
                : Number(r["Dibebaskan"]) != 0 ? "PPN dibebaskan belum didukung."
                : null;
            return new ReturnableLine((int)Number(r["NoItem"]), Text(r["KodeBarang"]), Text(r["NamaBarang"]), Text(r["Satuan"]),
                Number(r["HargaSatuan"]), Number(r["DiskonRp"]), Flag(r["bPajak"]), qty, Math.Max(left, 0), blocked, Number(r["DiskonRp2"]));
        }).ToList();

        // Diskon faktur diusulkan sebagai persen, supaya sebanding dengan yang diretur.
        var discount = AsPercent(Text(invoice["Diskon2"]));
        if (discount == "" && Number(invoice["TotalDiskon2"]) != 0 && Number(invoice["SubTotal"]) != 0)
        {
            discount = Plain(Math.Round(Number(invoice["TotalDiskon2"]) * 100 / Number(invoice["SubTotal"]), 4)) + "%";
        }

        return new ReturnableDetail(Text(invoice["KodeGudang"]), discount, lines);
    }

    /// <summary>
    /// Retur yang sudah dipakai transaksi lain ditolak seperti di TokoPro lama. Retur yang memakai fitur di luar
    /// layar ini juga ditolak, supaya isinya tidak hilang saat disimpan ulang.
    /// </summary>
    private static async Task<(Dictionary<string, object> Header, string Versi)> ReadEditableAsync(Work work)
    {
        var header = await work.Row("SELECT * FROM tbreturbeli WHERE NoForm=@noForm FOR UPDATE")
            ?? throw new PurchaseRejectedException("Retur tidak ditemukan.");
        foreach (var (sql, used) in new[]
        {
            ("SELECT NoForm FROM tblunasbeli_item WHERE NoRetur=@noForm LIMIT 1", "Pelunasan Hutang"),
            ("SELECT NoFormFB NoForm FROM tbfbdn WHERE NoFormRB=@noForm LIMIT 1", "Faktur Pembelian"),
        })
        {
            if (await work.Row(sql) is { } row)
            {
                throw new PurchaseRejectedException($"Retur sudah dipakai {used} {Text(row["NoForm"])}.");
            }
        }

        var company = await LegacyMySqlSalesWriter.ReadCompanyAsync(work);
        var plain = Text(header["FB_Teretur"]) != "" && Text(header["TB_Teretur"]) == "" && Text(header["KodeMU"]) == Text(company["KodeMU"])
            && Text(header["NoPrefix"]) == "" && !Flag(header["bInclusive"])
            && new[] { "JumlahVia1", "JumlahVia2", "JumlahSaldo" }.All(column => Number(header[column]) == 0);
        Require(plain && await work.Row("""
            SELECT 1 FROM tbreturbeli r JOIN tbreturbeli_item i ON i.NoForm=r.NoForm
              LEFT JOIN tbfakturbeli_item f ON f.NoForm=r.FB_Teretur AND f.NoItem=i.FBTB_NoItem AND f.KodeBarang=i.KodeBarang
            WHERE r.NoForm=@noForm AND (f.NoItem IS NULL OR f.Satuan<>i.Satuan OR f.HargaSatuan<>i.HargaSatuan OR f.DiskonRp<>i.DiskonRp
              OR IFNULL(i.CatatanItem,'')<>'' OR IFNULL(i.bFLCompleted,'0')='1')
            UNION ALL SELECT 1 FROM tbsn WHERE TipeForm='RB' AND NoForm=@noForm
            UNION ALL SELECT 1 FROM tbbg WHERE TipeFormIN='RB' AND NoFormIN=@noForm
            UNION ALL SELECT 1 FROM tbreturbeli_latercompleted WHERE NoFormRB=@noForm
            LIMIT 1
            """) is null,
            "Retur ini memakai fitur yang belum didukung; ubah atau hapus lewat TokoPro lama.");

        // Perubahan dideteksi dari isinya, supaya simpan ulang yang tidak menaikkan tbversiform tetap ketahuan.
        var version = await work.Row("""
            SELECT MD5(CONCAT_WS('|', r.TglForm, r.FB_Teretur, r.KodeGudang, r.TotalNET, r.Catatan, r.bCetak,
              (SELECT GROUP_CONCAT(i.FBTB_NoItem, ':', i.QtyK, ':', IFNULL(i.DiskonRp2,0) ORDER BY i.NoItem) FROM tbreturbeli_item i WHERE i.NoForm=r.NoForm))) Versi
            FROM tbreturbeli r WHERE r.NoForm=@noForm
            """);
        return (header, Text(version!["Versi"]));
    }

    /// <summary>Hak ubah/hapus retur beli; yang sudah dicetak butuh LL_UBAHCETAK.</summary>
    private static async Task RequireRightAsync(Work work, string userId, string column, Dictionary<string, object> header)
    {
        var user = await work.Row($"SELECT IFNULL({column},'') Hak, IFNULL(HakAkses,'') Akses FROM tbuser WHERE IDUser=@user", new() { ["user"] = userId })
            ?? throw new PurchaseRejectedException("User tidak ditemukan.");
        Require(Text(user["Hak"]).Contains("|RB|"), "User ini tidak berhak mengubah atau menghapus retur pembelian.");
        Require(Number(header["bCetak"]) == 0 || Text(user["Akses"]).Contains("|LL_UBAHCETAK|"),
            "Retur sudah dicetak; user ini tidak berhak mengubah atau menghapusnya.");
    }

    /// <summary>Qty retur bernilai minus, jadi mengurangkannya mengembalikan stok.</summary>
    private static Task TakeBackStockAsync(Work work) => work.Run("""
        UPDATE tbqty, (SELECT KodeGudang, KodeBarang, IFNULL(SUM(QtyT),0) QtyT, IFNULL(SUM(QtyR),0) QtyR FROM tbreturbeli_item WHERE NoForm=@noForm GROUP BY KodeGudang, KodeBarang) t1
        SET tbqty.Qty=tbqty.Qty-t1.QtyT, tbqty.QtyReady=tbqty.QtyReady-t1.QtyR
        WHERE tbqty.KodeGudang=t1.KodeGudang AND tbqty.KodeBarang=t1.KodeBarang
        """);

    /// <summary>"Nama pemasok|total|qty (n jenis)" seperti yang dicatat TokoPro.</summary>
    private static async Task<string> SummaryAsync(Work work, Dictionary<string, object> header)
    {
        var supplier = await work.Row("SELECT Nama FROM tbpemasok WHERE Kode=@kode", new() { ["kode"] = Text(header["KodePemasok"]) });
        var total = Number(header["TotalNET"]).ToString("#,##0", CultureInfo.GetCultureInfo("id-ID"));
        return $"{(supplier is null ? "" : Text(supplier["Nama"]))}|{total}|{Text(header["TotalQty"])} ({Text(header["TotalJenis"])} jenis)";
    }

    private static Task LogAsync(Work work, string userId, string workstation, string type, DateTime date, string before, string after) =>
        work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, 'Retur Pembelian', CONCAT(@noForm,' [',DATE_FORMAT(@tanggal,'%Y-%m-%d'),']'), @tipe, CURDATE(), CURTIME(), @awal, @akhir)
            """,
            new() { ["user"] = userId, ["komputer"] = workstation, ["noForm"] = work.Parameters["noForm"], ["tanggal"] = date, ["tipe"] = type, ["awal"] = before, ["akhir"] = after });

    private sealed record Line(ReturnableLine Source, decimal Qty, decimal QtyK, decimal Gross, bool Taxed, decimal DiskonJumlah);

    private static async Task<PurchaseTotals> RunAsync(Work work, PurchaseReturnDraft draft, string userId, string workstation, bool save, string? versi)
    {
        var date = draft.TglForm.Date;
        var edit = versi is not null;
        Require(draft.NoForm != "", "No Form belum diisi.");
        Require(draft.NoForm.Length <= 30, "No Form terlalu panjang.");
        var items = draft.Items.Where(i => i.Qty != 0).ToList();
        Require(items.Count > 0, "Qty retur belum diisi.");
        Require(items.All(i => i.Qty > 0), "Qty retur tidak boleh minus.");
        Require(items.Select(i => i.NoItem).Distinct().Count() == items.Count, "Baris faktur yang sama diisi dua kali.");

        var company = await LegacyMySqlSalesWriter.ReadCompanyAsync(work);
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, date);

        var beforeLog = "";
        Dictionary<string, object>? old = null;
        if (edit)
        {
            var (before, current) = await ReadEditableAsync(work);
            Require(current == versi, ChangedByOther);
            await RequireRightAsync(work, userId, "HakUbah", before);
            old = before;
            Require(Text(before["KodePemasok"]) == draft.KodePemasok && Text(before["FB_Teretur"]) == draft.NoFaktur,
                "Pemasok dan faktur retur tidak bisa diganti.");
            var beforeDate = Date(before["TglForm"]);
            await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, beforeDate);
            beforeLog = $"{draft.NoForm} [{beforeDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}]|{await SummaryAsync(work, before)}";
        }
        else
        {
            Require(await work.Row("SELECT NoForm FROM tbreturbeli WHERE NoForm=@noForm") is null, $"No Form '{draft.NoForm}' sudah digunakan.");
        }

        var supplier = await work.Row(
            "SELECT Nama, IFNULL(Alamat,'') Alamat, IFNULL(Kota,'') Kota, IFNULL(Telp,'') Telp, IFNULL(NoHP,'') NoHP FROM tbpemasok WHERE Kode=@kode",
            new() { ["kode"] = draft.KodePemasok })
            ?? throw new PurchaseRejectedException("Pemasok tidak ditemukan.");
        Require(await work.Row("SELECT Kode FROM tbgudang WHERE Kode=@kode", new() { ["kode"] = draft.KodeGudang }) is not null, "Gudang tidak ditemukan.");

        // Faktur dikunci supaya sisa qty-nya tidak berubah oleh retur lain.
        var invoice = await ReadInvoiceAsync(work, draft.NoFaktur, forUpdate: true);
        Require(Text(invoice["KodePemasok"]) == draft.KodePemasok, "Faktur bukan milik pemasok ini.");
        Require(Date(invoice["TglForm"]) <= date, "Tanggal retur sebelum tanggal fakturnya.");
        var detail = await DetailAsync(work, invoice, edit ? draft.NoForm : "");

        var percent = 0m;
        var factor = 1m;
        var percentText = Text(invoice["PersenPajak"]);
        var taxCode = Optional(invoice["KodePajak"]);
        if (taxCode is not null)
        {
            var tax = await work.Row("SELECT PersenPajak, FaktorNilaiLain FROM tbpajak WHERE Kode=@kode", new() { ["kode"] = taxCode })
                ?? throw new PurchaseRejectedException("Kode pajak tidak ditemukan.");
            percentText = Text(tax["PersenPajak"]);
            Require(decimal.TryParse(percentText, NumberStyles.Number, CultureInfo.InvariantCulture, out percent), "Pajak bertingkat belum didukung.");
            factor = Number(tax["FaktorNilaiLain"]);
        }

        // Cek stok mengikuti pengaturan TokoPro (saat simpan).
        var checkStock = Number((await work.Row("SELECT iTransaksi_SaatCekStok Cek FROM tbumum LIMIT 1"))!["Cek"]) is 2 or 3;
        if (save && edit) await TakeBackStockAsync(work);

        var lines = new List<Line>();
        var used = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in items.OrderBy(i => i.NoItem))
        {
            var source = detail.Lines.FirstOrDefault(l => l.NoItem == item.NoItem)
                ?? throw new PurchaseRejectedException("Baris faktur sudah berubah; buka ulang fakturnya.");
            Require(source.Halangan is null, $"{source.NamaBarang}: {source.Halangan}");
            Require(item.Qty <= source.QtySisa,
                $"Qty retur {source.NamaBarang} melebihi sisa faktur ({Plain(source.QtySisa)} {source.Satuan}).");
            var row = await work.Row("SELECT QtyK/Qty Faktor FROM tbfakturbeli_item WHERE NoForm=@faktur AND NoItem=@no",
                new() { ["faktur"] = draft.NoFaktur, ["no"] = item.NoItem });
            var qtyK = item.Qty * Number(row!["Faktor"]);

            var type = await work.Row("SELECT KodeTipeBarang FROM tbbarang WHERE Kode=@kode", new() { ["kode"] = source.KodeBarang });
            if (Text(type!["KodeTipeBarang"]) == "BRG")
            {
                var stock = await work.Row("SELECT COUNT(*) Ada, IFNULL(SUM(QtyReady),0) QtyReady FROM tbqty WHERE KodeBarang=@barang AND KodeGudang=@gudang",
                    new() { ["barang"] = source.KodeBarang, ["gudang"] = draft.KodeGudang });
                Require(Number(stock!["Ada"]) > 0, $"'{source.NamaBarang}' belum terdaftar di gudang ini.");
                var wanted = used.GetValueOrDefault(source.KodeBarang) + qtyK;
                used[source.KodeBarang] = wanted;
                // Saat hitung tanpa menyimpan, stok retur lama belum dikembalikan.
                var own = !save && edit
                    ? Number((await work.Row("SELECT IFNULL(-SUM(QtyR),0) Qty FROM tbreturbeli_item WHERE NoForm=@noForm AND KodeBarang=@barang AND KodeGudang=@gudang",
                        new() { ["noForm"] = draft.NoForm, ["barang"] = source.KodeBarang, ["gudang"] = draft.KodeGudang }))!["Qty"])
                    : 0;
                var ready = Number(stock["QtyReady"]) + own;
                Require(!checkStock || wanted <= ready, $"Stok {source.NamaBarang} di gudang ini tidak cukup (tersedia {Plain(ready)}).");
            }

            // Bawaannya potongan jumlah faktur utuh, seperti TokoPro lama; layar boleh menggantinya.
            var amount = item.DiskonJumlah ?? source.DiskonJumlah;
            Require(amount >= 0 && amount <= item.Qty * (source.HargaSatuan - source.DiskonRp),
                $"Diskon jumlah {source.NamaBarang} melebihi jumlah barisnya.");
            var taxed = taxCode is not null && source.Pajak;
            lines.Add(new Line(source, item.Qty, qtyK, item.Qty * (source.HargaSatuan - source.DiskonRp), taxed, amount));
        }

        Require(lines.All(l => l.Taxed) || lines.All(l => !l.Taxed), "Campuran barang kena dan tidak kena pajak belum didukung.");

        static decimal Money(decimal value) => Math.Round(value, 0, MidpointRounding.AwayFromZero);
        var subTotal = lines.Sum(l => l.Gross - l.DiskonJumlah);
        var (discount, discountText) = ParseDiscount(draft.Diskon, subTotal, Money);
        // "2" dan "2%" sama artinya; tulisan yang sudah ada dipertahankan.
        foreach (var source in new[] { old, invoice })
        {
            if (discountText != "" && source is not null && AsPercent(Text(source["Diskon2"])) == discountText)
            {
                discountText = Text(source["Diskon2"]);
                break;
            }
        }
        Require(discount >= 0 && discount <= subTotal, "Diskon melebihi nilai barang yang diretur.");
        var afterDiscount = subTotal - discount;
        var anyTaxed = lines[0].Taxed;
        var dpp = taxCode is null ? 0 : anyTaxed ? Math.Round(afterDiscount * factor) : Math.Round(afterDiscount);
        var taxTotal = anyTaxed ? Money(afterDiscount * percent * factor / 100) : 0;
        var total = afterDiscount + taxTotal;

        var totals = new PurchaseTotals(subTotal, discount, dpp, taxTotal, total, lines.Select(l => l.Gross).ToList());
        if (!save) return totals;

        var parts = new[] { Text(supplier["Alamat"]), Text(supplier["Kota"]),
            Text(supplier["Telp"]) + (Text(supplier["Telp"]) + Text(supplier["NoHP"]) != "" ? " / " : "") + Text(supplier["NoHP"]) };
        var values = new Dictionary<string, object?>
        {
            ["noForm"] = draft.NoForm, ["tgl"] = date, ["faktur"] = draft.NoFaktur, ["pemasok"] = draft.KodePemasok,
            ["alamat"] = old is null ? string.Join("\r\n", parts).Trim('\r', '\n', ' ') : Text(old["AlamatTujuan"]), ["gudang"] = draft.KodeGudang,
            ["jasaKirim"] = Optional((old ?? invoice)["KodeJasaKirim"]), ["mataUang"] = company["KodeMU"],
            ["sub"] = subTotal, ["diskonTeks"] = discountText, ["diskon"] = discount, ["pajak"] = taxCode,
            ["persen"] = taxCode is null ? "" : percentText, ["dpp"] = dpp, ["totalPajak"] = taxTotal, ["total"] = total, ["catatan"] = draft.Catatan,
        };

        if (!edit)
        {
            await work.Run("INSERT INTO tbreturbeli (NoForm, TglForm, bCetak) VALUES (@noForm, @tgl, '0')", values);
        }

        await work.Run("""
            UPDATE tbreturbeli SET TglForm=@tgl, NoPrefix='', FB_Teretur=@faktur, TB_Teretur=NULL, KodePemasok=@pemasok, AlamatTujuan=@alamat,
              KodeGudang=@gudang, KodeJasaKirim=@jasaKirim, KodeMU=@mataUang, KursMU='1', KursInfo='', SubTotal=@sub, Diskon2=@diskonTeks,
              TotalDiskon2=@diskon, KodePajak=@pajak, PersenPajak=@persen, bInclusive='0', DPP=@dpp, TotalPajak=@totalPajak, TotalNET=@total,
              TotalJenis='', TotalQty='', Catatan=@catatan, bLunas='0', KodeAkunVia1=NULL, KodeAkunVia2=NULL, KodeAkunSaldo=NULL,
              JumlahVia1='0', JumlahVia2='0', JumlahSaldo='0'
            WHERE NoForm=@noForm
            """, values);

        // Baris tbfakturpajak dibuat dari menu Pajak; di sini hanya diselaraskan bila sudah ada.
        await work.Run("""
            UPDATE tbfakturpajak p JOIN tbfakturbeli f ON f.NoForm=@faktur AND f.TipeForm='FB'
            SET p.TglForm=@tgl, p.NoTeretur=f.NoFakturPajak,
              p.TglTeretur=IF((SELECT SettingLain FROM tbumum LIMIT 1) LIKE '%FPMTglPemasok%', f.TglPemasok, f.TglForm)
            WHERE p.NoForm=@noForm AND p.TipeForm='RB'
            """, values);

        // Stok lama sudah dikembalikan di atas.
        await work.Run("DELETE FROM tbreturbeli_item WHERE NoForm=@noForm", values);

        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            var gross = line.Gross - line.DiskonJumlah;
            var cost = subTotal == 0 ? gross : gross - gross * (discount / subTotal);
            var net = Money(line.Taxed ? cost * (100 + percent * factor) / 100 : cost);
            await work.Run("""
                INSERT INTO tbreturbeli_item (NoForm, NoItem, KodeGudang, KodeBarang, KodeInput, NamaBarang, Qty, Satuan, HargaSatuan, Diskon, DiskonRp,
                  bPajak, JumlahHarga, DiskonRp2, JumlahHargaNET, NETDiskonItem, NETDiskonFaktur, QtyK, HargaSatuanK, FBTB_NoItem, CatatanItem,
                  QtyR, QtyT, KodeAset, bFLCompleted)
                SELECT @noForm, @no, @gudang, f.KodeBarang, f.KodeInput, f.NamaBarang, @qty, f.Satuan, f.HargaSatuan, f.Diskon, f.DiskonRp,
                  @kena, @jumlah, @diskonJumlah, @net, 0, 0, @qtyK, @hargaK, f.NoItem, '',
                  IF(b.KodeTipeBarang='BRG', -@qtyK, 0), IF(b.KodeTipeBarang='BRG', -@qtyK, 0), NULL, '0'
                FROM tbfakturbeli_item f JOIN tbbarang b ON b.Kode=f.KodeBarang
                WHERE f.NoForm=@faktur AND f.NoItem=@baris
                """,
                new()
                {
                    ["noForm"] = draft.NoForm, ["no"] = i + 1, ["gudang"] = draft.KodeGudang, ["qty"] = line.Qty,
                    ["kena"] = line.Taxed ? "1" : "0", ["jumlah"] = line.Gross, ["diskonJumlah"] = line.DiskonJumlah, ["net"] = net, ["qtyK"] = line.QtyK,
                    ["hargaK"] = Money(net / line.QtyK), ["faktur"] = draft.NoFaktur, ["baris"] = line.Source.NoItem,
                });
        }

        await work.Run("""
            UPDATE tbqty, (SELECT KodeGudang, KodeBarang, IFNULL(SUM(QtyT),0) QtyT, IFNULL(SUM(QtyR),0) QtyR FROM tbreturbeli_item WHERE NoForm=@noForm GROUP BY KodeGudang, KodeBarang) t1
            SET tbqty.Qty=tbqty.Qty+t1.QtyT, tbqty.QtyReady=tbqty.QtyReady+t1.QtyR
            WHERE tbqty.KodeGudang=t1.KodeGudang AND tbqty.KodeBarang=t1.KodeBarang
            """);
        await work.Run("UPDATE tbreturbeli SET bLunas=IF(TotalNET-JumlahVia1-JumlahVia2+RB_JUMLUNAS(NoForm,'')<=0,'1','0') WHERE NoForm=@noForm");
        await work.Run("""
            UPDATE tbreturbeli SET
              TotalQty=(SELECT GROUP_CONCAT(QtySat SEPARATOR ', ') FROM
                         (SELECT CONCAT(SUM(tbitem.Qty)+'',' ',tbitem.Satuan) AS QtySat FROM tbreturbeli_item AS tbitem WHERE tbitem.NoForm=@noForm GROUP BY tbitem.Satuan) AS tb1),
              TotalJenis=(SELECT IFNULL(COUNT(DISTINCT(tbitem.KodeBarang)),0) FROM tbreturbeli_item AS tbitem WHERE tbitem.NoForm=@noForm)
            WHERE NoForm=@noForm
            """);
        await work.Run("""
            UPDATE tbreturbeli AS tbt, tbreturbeli_item AS tbitem
            SET tbitem.NETDiskonItem=(tbitem.DiskonRp*tbitem.Qty)+tbitem.DiskonRp2,
                tbitem.NETDiskonFaktur=IF(tbt.SubTotal=0,0,(tbitem.JumlahHarga-tbitem.DiskonRp2)*tbt.TotalDiskon2/tbt.SubTotal)
            WHERE tbt.NoForm=@noForm AND tbt.NoForm=tbitem.NoForm
            """);
        await work.Run("UPDATE tbumum SET TglReposting=@tgl WHERE TglReposting>@tgl", values);
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('RB/',@noForm)");
        await work.Run("DELETE FROM tbreturbeli_latercompleted WHERE NoFormRB=@noForm");
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('RB', @noForm, 1) ON DUPLICATE KEY UPDATE Versi=ABS(Versi)+1");

        var saved = await work.Row("SELECT KodePemasok, TotalNET, TotalQty, TotalJenis FROM tbreturbeli WHERE NoForm=@noForm");
        var summary = await SummaryAsync(work, saved!);
        if (edit)
        {
            await LogAsync(work, userId, workstation, "UBAH", date, beforeLog,
                $"{draft.NoForm} [{date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}]|{summary}");
        }
        else
        {
            await LogAsync(work, userId, workstation, "BARU", date, summary, "");
        }

        return totals;
    }

    private static (decimal Amount, string Text) ParseDiscount(string input, decimal subTotal, Func<decimal, decimal> money)
    {
        var text = input.Trim();
        if (text == "") return (0, "");
        var percent = text.EndsWith('%');
        Require(decimal.TryParse(percent ? text[..^1] : text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value),
            "Diskon diisi angka, mis. 1500 atau 1%.");
        if (!percent) return (value, "");
        Require(value <= 100, "Diskon persen melebihi 100%.");
        return (subTotal - money(subTotal * (100 - value) / 100), text);
    }

    /// <summary>Di TokoPro, isian diskon persen boleh tanpa tanda %.</summary>
    private static string AsPercent(string text) => text == "" || text.EndsWith('%') ? text : text.Replace(',', '.') + "%";

    private static string Plain(decimal value) => value.ToString("0.########", CultureInfo.InvariantCulture);
    private static string Text(object value) => value is DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    private static string? Optional(object value) => Text(value) is { Length: > 0 } text ? text : null;
    private static decimal Number(object value) => value is DBNull || Text(value) == "" ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
    private static bool Flag(object value) => Text(value) is "1" or "True";
    private static DateTime Date(object value) => Convert.ToDateTime(value, CultureInfo.InvariantCulture).Date;

    private static void Require(bool ok, string message)
    {
        if (!ok) throw new PurchaseRejectedException(message);
    }
}

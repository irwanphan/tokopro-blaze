using System.Globalization;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

/// <param name="NoItem">Nomor baris di faktur penjualan yang diretur.</param>
/// <param name="Qty">Dalam satuan baris faktur.</param>
public sealed record SalesReturnItem(int NoItem, decimal Qty, DateTime? TglExpired = null, decimal? DiskonJumlah = null);

/// <summary>Retur atas satu faktur penjualan, tanpa uang tunai: dipotong lewat Pelunasan Piutang.</summary>
/// <param name="KodeGudang">Gudang tempat barang diterima; boleh beda dari gudang faktur.</param>
/// <param name="Diskon">Diskon faktur untuk retur ini: kosong, nominal ("1500"), atau persen ("1%").</param>
public sealed record SalesReturnDraft(
    string NoForm, DateTime TglForm, string KodePelanggan, string NoFaktur, string KodeGudang, string KodeSalesman, string Diskon,
    string Catatan, List<SalesReturnItem> Items);

public sealed record SalesReturnDetail(string KodeGudang, string KodeSalesman, string Diskon, List<ReturnableLine> Lines);
public sealed record ReturnCustomer(string Kode, string Nama);
public sealed record SalesReturnOptions(List<ReturnCustomer> Customers, List<ReceiptWarehouse> Warehouses, List<string> Salesmen);
public sealed record SalesReturnRow(string NoForm, DateTime TglForm, string Pelanggan, string NoFaktur, string Gudang, string Salesman, decimal Total, bool Lunas, string Catatan);
public sealed record StoredSalesReturn(SalesReturnDraft Draft, string Versi, SalesReturnDetail Detail);

public sealed record SalesReturnTotals(decimal SubTotal, decimal Diskon, decimal Dpp, decimal Pajak, decimal Total);

/// <summary>
/// Menyimpan retur penjualan ke database legacy, meniru <c>SIMPAN</c> di frmReturJual.vb, lihat docs/input-retur-jual.md.
/// Stok bertambah saat simpan; jurnalnya dibuat TokoPro saat posting.
/// </summary>
public sealed class LegacyMySqlSalesReturnWriter(string connectionString)
{
    public async Task<SalesReturnOptions> OptionsAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var customers = await work.Rows("SELECT Kode, Nama FROM tbpelanggan WHERE IFNULL(bNonAktif,'0')<>'1' ORDER BY Nama");
        var warehouses = await work.Rows("SELECT Kode FROM tbgudang WHERE IFNULL(bNonAktif,'0')<>'1' ORDER BY Kode");
        var salesmen = await work.Rows("SELECT Kode FROM tbsalesman WHERE IFNULL(bNonAktif,'0')<>'1' ORDER BY Kode");
        return new SalesReturnOptions(
            customers.Select(r => new ReturnCustomer(Text(r["Kode"]), Text(r["Nama"]))).ToList(),
            warehouses.Select(r => new ReceiptWarehouse(Text(r["Kode"]), Text(r["Kode"]))).ToList(),
            salesmen.Select(r => Text(r["Kode"])).ToList());
    }

    /// <summary>Usulan nomor berikutnya; user boleh menggantinya.</summary>
    public async Task<string> NextNumberAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var prefix = "RJ/" + date.ToString("yy/MM/", CultureInfo.InvariantCulture);
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var last = await work.Row(
            "SELECT IFNULL(MAX(CAST(SUBSTRING(NoForm, 10) AS UNSIGNED)), 0) Nomor FROM tbreturjual WHERE NoForm LIKE @prefix",
            new() { ["prefix"] = prefix + "%" });
        return prefix + (Number(last!["Nomor"]) + 1).ToString("000000", CultureInfo.InvariantCulture);
    }

    /// <summary>Faktur pelanggan sampai tanggal retur, terbaru dulu.</summary>
    public async Task<List<ReturnableInvoice>> InvoicesAsync(string customer, DateTime date, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows("""
            SELECT t.NoForm, t.TglForm, '' Nota, t.TotalNET, t.TipeKirim, t.KodeMU=u.KodeMU bUtama, t.bInclusive
            FROM tbfakturjual t, tbumum u
            WHERE t.TipeForm='FJ' AND t.KodePelanggan=@pelanggan AND t.TglForm<=@tgl AND t.SubTotal<>0
            ORDER BY t.TglForm DESC, t.NoForm DESC LIMIT 500
            """, new() { ["pelanggan"] = customer, ["tgl"] = date.Date });
        return rows.Select(r => new ReturnableInvoice(Text(r["NoForm"]), Date(r["TglForm"]), Text(r["Nota"]), Number(r["TotalNET"]),
            Blocked(Text(r["TipeKirim"]), Number(r["bUtama"]) != 0, Flag(r["bInclusive"])))).ToList();
    }

    public async Task<SalesReturnDetail> InvoiceAsync(string invoice, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var header = await ReadInvoiceAsync(work, invoice, forUpdate: false);
        return await DetailAsync(work, header, "");
    }

    public async Task<List<SalesReturnRow>> ListAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows("""
            SELECT r.NoForm, r.TglForm, IFNULL(p.Nama,'') Pelanggan, IFNULL(r.FJ_Teretur,IFNULL(r.KB_Teretur,'')) Faktur,
              IFNULL(r.KodeGudang,'') Gudang, IFNULL(r.KodeSalesman,'') Salesman, IFNULL(r.TotalNET,0) Total, r.bLunas, IFNULL(r.Catatan,'') Catatan
            FROM tbreturjual r LEFT JOIN tbpelanggan p ON p.Kode=r.KodePelanggan
            WHERE r.TglForm BETWEEN @dari AND @sampai ORDER BY r.TglForm DESC, r.NoForm DESC LIMIT 5000
            """, new() { ["dari"] = from.Date, ["sampai"] = to.Date });
        return rows.Select(r => new SalesReturnRow(Text(r["NoForm"]), Date(r["TglForm"]), Text(r["Pelanggan"]), Text(r["Faktur"]),
            Text(r["Gudang"]), Text(r["Salesman"]), Number(r["Total"]), Flag(r["bLunas"]), Text(r["Catatan"]))).ToList();
    }

    /// <summary>Membaca retur untuk diubah atau dihapus; ditolak kalau tidak boleh.</summary>
    public async Task<StoredSalesReturn> LoadAsync(string noForm, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, versi) = await ReadEditableAsync(work);
        var items = await work.Rows("SELECT FJKB_NoItem, Qty, TglExpired, IFNULL(DiskonRp2,0) DiskonRp2 FROM tbreturjual_item WHERE NoForm=@noForm ORDER BY NoItem");
        var discount = AsPercent(Text(header["Diskon2"]));
        if (discount == "" && Number(header["TotalDiskon2"]) != 0) discount = Plain(Number(header["TotalDiskon2"]));
        var draft = new SalesReturnDraft(noForm, Date(header["TglForm"]), Text(header["KodePelanggan"]), Text(header["FJ_Teretur"]),
            Text(header["KodeGudang"]), Text(header["KodeSalesman"]), discount, Text(header["Catatan"]),
            items.Select(i => new SalesReturnItem((int)Number(i["FJKB_NoItem"]), Number(i["Qty"]), LegacyMySqlExpiry.FromDb(i["TglExpired"]), Number(i["DiskonRp2"]))).ToList());
        var invoice = await ReadInvoiceAsync(work, draft.NoFaktur, forUpdate: false);
        return new StoredSalesReturn(draft, versi, await DetailAsync(work, invoice, noForm));
    }

    /// <summary>Pemeriksaan dan hitungan yang sama dengan simpan, tanpa menulis apa pun.</summary>
    /// <param name="versi">Diisi kalau yang dihitung adalah perubahan retur tersimpan.</param>
    public async Task<SalesReturnTotals> PreviewAsync(SalesReturnDraft draft, string userId, string? versi = null, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, draft.NoForm, cancellationToken);
        return await RunAsync(work, draft, userId, "", save: false, versi);
    }

    public Task<SalesReturnTotals> SaveAsync(SalesReturnDraft draft, string userId, string workstation, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, null, cancellationToken);

    public Task<SalesReturnTotals> UpdateAsync(SalesReturnDraft draft, string versi, string userId, string workstation, CancellationToken cancellationToken = default) =>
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
            "SELECT CONCAT('<item>',GROUP_CONCAT(CONCAT(KodeBarang,'=',Qty+'',' ',Satuan) SEPARATOR ';'),'</item>') item FROM tbreturjual_item WHERE NoForm=@noForm ORDER BY NoItem");
        var log = $"{await SummaryAsync(work, header)}|{Text(items!["item"])}";

        await work.Run("UPDATE tbbg SET TipeFormOUT='', NoFormOUT='', Kepada='' WHERE TipeFormOUT='RJ' AND NoFormOUT=@noForm");
        await TakeBackStockAsync(work);
        await work.Run("DELETE FROM tbtambahpoin WHERE NoFormRJ=@noForm");
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('RJ/',@noForm)");
        await work.Run("DELETE FROM tbreturjual WHERE NoForm=@noForm");
        await work.Run("DELETE FROM tbfakturpajak WHERE NoForm=@noForm AND TipeForm='RJ'");
        await work.Run("UPDATE tbumum SET TglReposting=@tgl WHERE TglReposting>@tgl", new() { ["tgl"] = date });
        // Versi negatif menandai retur yang sudah dihapus.
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('RJ', @noForm, -1) ON DUPLICATE KEY UPDATE Versi=-(ABS(Versi)+1)");
        await LogAsync(work, userId, workstation, "HAPUS", date, log, "");
        await work.CommitAsync();
    }

    private const string ChangedByOther = "Retur ini sudah diubah user lain; buka ulang lalu ulangi.";

    private async Task<SalesReturnTotals> WriteAsync(SalesReturnDraft draft, string userId, string workstation, string? versi, CancellationToken cancellationToken)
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
        shipping != "I" ? "Barangnya dikirim terpisah; retur lewat TokoPro lama."
        : !mainCurrency ? "Faktur mata uang asing; retur lewat TokoPro lama."
        : inclusive ? "Harga faktur termasuk pajak; retur lewat TokoPro lama."
        : null;

    private static async Task<Dictionary<string, object>> ReadInvoiceAsync(Work work, string invoice, bool forUpdate)
    {
        var header = await work.Row(
            "SELECT t.*, t.KodeMU=(SELECT KodeMU FROM tbumum LIMIT 1) bUtama FROM tbfakturjual t WHERE t.NoForm=@faktur AND t.TipeForm='FJ'" + (forUpdate ? " FOR UPDATE" : ""),
            new() { ["faktur"] = invoice })
            ?? throw new PurchaseRejectedException("Faktur penjualan tidak ditemukan.");
        var blocked = Blocked(Text(header["TipeKirim"]), Number(header["bUtama"]) != 0, Flag(header["bInclusive"]));
        Require(blocked is null, blocked ?? "");
        Require(await work.Row("SELECT NoForm FROM tbkirimbarang_item WHERE FJ_Terproses=@faktur LIMIT 1", new() { ["faktur"] = invoice }) is null,
            "Faktur ini sudah dipakai Kirim Barang; retur lewat TokoPro lama.");
        return header;
    }

    private static async Task<SalesReturnDetail> DetailAsync(Work work, Dictionary<string, object> invoice, string editing)
    {
        var rows = await work.Rows("""
            SELECT i.NoItem, i.KodeBarang, i.NamaBarang, i.Satuan, i.HargaSatuan, i.DiskonRp, i.bPajak, i.Qty, i.QtyK,
              IFNULL((SELECT SUM(x.QtyK) FROM tbreturjual r, tbreturjual_item x
                       WHERE r.NoForm=x.NoForm AND r.FJ_Teretur=i.NoForm AND x.FJKB_NoItem=i.NoItem AND r.NoForm<>@kecuali),0) Diretur,
              IFNULL(i.DiskonRp2,0) DiskonRp2, IFNULL(i.DiscPromo,'') DiscPromo, i.KodePaket, b.KodeTipeBarang, b.bSerialNumber,
              (SELECT COUNT(*) FROM tbbarang_detppn d WHERE d.KodeBarang=i.KodeBarang AND d.bPPNDibebaskan='1') Dibebaskan
            FROM tbfakturjual_item i JOIN tbbarang b ON b.Kode=i.KodeBarang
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
                : Number(r["DiskonRp2"]) != 0 && Text(r["DiscPromo"]) != "" ? "Punya promo dengan diskon jumlah; belum didukung."
                : Text(r["KodePaket"]) != "" ? "Barang paket; belum didukung."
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

        return new SalesReturnDetail(Text(invoice["KodeGudang"]), Text(invoice["KodeSalesman"]), discount, lines);
    }

    /// <summary>
    /// Retur yang sudah dipakai transaksi lain ditolak seperti di TokoPro lama. Retur yang memakai fitur di luar
    /// layar ini juga ditolak, supaya isinya tidak hilang saat disimpan ulang.
    /// </summary>
    private static async Task<(Dictionary<string, object> Header, string Versi)> ReadEditableAsync(Work work)
    {
        var header = await work.Row("SELECT * FROM tbreturjual WHERE NoForm=@noForm FOR UPDATE")
            ?? throw new PurchaseRejectedException("Retur tidak ditemukan.");
        foreach (var (sql, used) in new[]
        {
            ("SELECT NoForm FROM tblunasjual_item WHERE NoRetur=@noForm LIMIT 1", "Pelunasan Piutang"),
            ("SELECT NoForm FROM tbtagihjual_item WHERE NoRetur=@noForm LIMIT 1", "Tagihan Penjualan"),
            ("SELECT NoFormFJ NoForm FROM tbfjcn WHERE NoFormRJ=@noForm LIMIT 1", "Faktur Penjualan"),
        })
        {
            if (await work.Row(sql) is { } row)
            {
                throw new PurchaseRejectedException($"Retur sudah dipakai {used} {Text(row["NoForm"])}.");
            }
        }

        var company = await LegacyMySqlSalesWriter.ReadCompanyAsync(work);
        var plain = Text(header["FJ_Teretur"]) != "" && Text(header["KB_Teretur"]) == "" && Text(header["KodeMU"]) == Text(company["KodeMU"])
            && Text(header["NoPrefix"]) == "" && !Flag(header["bInclusive"])
            && new[] { "JumlahVia1", "JumlahVia2", "JumlahSaldo" }.All(column => Number(header[column]) == 0);
        Require(plain && await work.Row("""
            SELECT 1 FROM tbreturjual r JOIN tbreturjual_item i ON i.NoForm=r.NoForm
              LEFT JOIN tbfakturjual_item f ON f.NoForm=r.FJ_Teretur AND f.NoItem=i.FJKB_NoItem AND f.KodeBarang=i.KodeBarang
            WHERE r.NoForm=@noForm AND (f.NoItem IS NULL OR f.Satuan<>i.Satuan OR f.HargaSatuan<>i.HargaSatuan OR f.DiskonRp<>i.DiskonRp
              OR IFNULL(i.CatatanItem,'')<>'' OR i.KodePaket IS NOT NULL OR IFNULL(i.bFLCompleted,'0')='1')
            UNION ALL SELECT 1 FROM tbsn WHERE TipeForm='RJ' AND NoForm=@noForm
            UNION ALL SELECT 1 FROM tbbg WHERE TipeFormOUT='RJ' AND NoFormOUT=@noForm
            UNION ALL SELECT 1 FROM tbreturjual_latercompleted WHERE NoFormRJ=@noForm
            LIMIT 1
            """) is null,
            "Retur ini memakai fitur yang belum didukung; ubah atau hapus lewat TokoPro lama.");

        // Perubahan dideteksi dari isinya, supaya simpan ulang yang tidak menaikkan tbversiform tetap ketahuan.
        var version = await work.Row("""
            SELECT MD5(CONCAT_WS('|', r.TglForm, r.FJ_Teretur, r.KodeGudang, r.TotalNET, r.Catatan, r.bCetak, r.KodeSalesman,
              (SELECT GROUP_CONCAT(i.FJKB_NoItem, ':', i.QtyK, ':', IFNULL(i.DiskonRp2,0) ORDER BY i.NoItem) FROM tbreturjual_item i WHERE i.NoForm=r.NoForm))) Versi
            FROM tbreturjual r WHERE r.NoForm=@noForm
            """);
        return (header, Text(version!["Versi"]));
    }

    /// <summary>Hak ubah/hapus retur jual; yang sudah dicetak butuh LL_UBAHCETAK.</summary>
    private static async Task RequireRightAsync(Work work, string userId, string column, Dictionary<string, object> header)
    {
        var user = await work.Row($"SELECT IFNULL({column},'') Hak, IFNULL(HakAkses,'') Akses FROM tbuser WHERE IDUser=@user", new() { ["user"] = userId })
            ?? throw new PurchaseRejectedException("User tidak ditemukan.");
        Require(Text(user["Hak"]).Contains("|RJ|"), "User ini tidak berhak mengubah atau menghapus retur penjualan.");
        var locked = Number(header["bCetak"]) > 0 || await work.Row("SELECT NoFormRJ FROM tbperiksa WHERE NoFormRJ=@noForm LIMIT 1") is not null;
        Require(!locked || Text(user["Akses"]).Contains("|LL_UBAHCETAK|"),
            "Retur sudah dicetak atau diperiksa; user ini tidak berhak mengubah atau menghapusnya.");
    }

    /// <summary>Mengeluarkan lagi stok yang ditambahkan retur ini.</summary>
    private static Task TakeBackStockAsync(Work work) => work.Run("""
        UPDATE tbqty, (SELECT KodeGudang, KodeBarang, IFNULL(SUM(QtyT),0) QtyT, IFNULL(SUM(QtyR),0) QtyR FROM tbreturjual_item WHERE NoForm=@noForm GROUP BY KodeGudang, KodeBarang) t1
        SET tbqty.Qty=tbqty.Qty-t1.QtyT, tbqty.QtyReady=tbqty.QtyReady-t1.QtyR
        WHERE tbqty.KodeGudang=t1.KodeGudang AND tbqty.KodeBarang=t1.KodeBarang
        """);

    /// <summary>"Nama pelanggan|total|qty (n jenis)" seperti yang dicatat TokoPro.</summary>
    private static async Task<string> SummaryAsync(Work work, Dictionary<string, object> header)
    {
        var customer = await work.Row("SELECT Nama FROM tbpelanggan WHERE Kode=@kode", new() { ["kode"] = Text(header["KodePelanggan"]) });
        var total = Number(header["TotalNET"]).ToString("#,##0", CultureInfo.GetCultureInfo("id-ID"));
        return $"{(customer is null ? "" : Text(customer["Nama"]))}|{total}|{Text(header["TotalQty"])} ({Text(header["TotalJenis"])} jenis)|{Text(header["KodeSalesman"])}";
    }

    private static Task LogAsync(Work work, string userId, string workstation, string type, DateTime date, string before, string after) =>
        work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, 'Retur Penjualan', CONCAT(@noForm,' [',DATE_FORMAT(@tanggal,'%Y-%m-%d'),']'), @tipe, CURDATE(), CURTIME(), @awal, @akhir)
            """,
            new() { ["user"] = userId, ["komputer"] = workstation, ["noForm"] = work.Parameters["noForm"], ["tanggal"] = date, ["tipe"] = type, ["awal"] = before, ["akhir"] = after });

    private sealed record Line(ReturnableLine Source, decimal Qty, decimal QtyK, decimal Gross, bool Taxed, decimal DiskonJumlah);

    private static async Task<SalesReturnTotals> RunAsync(Work work, SalesReturnDraft draft, string userId, string workstation, bool save, string? versi)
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
        Require(!Text(company["SettingLain"]).Contains("|PakaiPoin|", StringComparison.OrdinalIgnoreCase), "Poin pelanggan belum didukung; simpan lewat TokoPro lama.");

        var beforeLog = "";
        Dictionary<string, object>? old = null;
        if (edit)
        {
            var (before, current) = await ReadEditableAsync(work);
            Require(current == versi, ChangedByOther);
            await RequireRightAsync(work, userId, "HakUbah", before);
            old = before;
            Require(Text(before["KodePelanggan"]) == draft.KodePelanggan && Text(before["FJ_Teretur"]) == draft.NoFaktur,
                "Pelanggan dan faktur retur tidak bisa diganti.");
            var beforeDate = Date(before["TglForm"]);
            await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, beforeDate);
            beforeLog = $"{draft.NoForm} [{beforeDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}]|{await SummaryAsync(work, before)}";
        }
        else
        {
            Require(await work.Row("SELECT NoForm FROM tbreturjual WHERE NoForm=@noForm") is null, $"No Form '{draft.NoForm}' sudah digunakan.");
        }

        var customer = await work.Row(
            "SELECT Nama, IFNULL(Alamat,'') Alamat, IFNULL(Kota,'') Kota, IFNULL(Telp,'') Telp, IFNULL(NoHP,'') NoHP FROM tbpelanggan WHERE Kode=@kode",
            new() { ["kode"] = draft.KodePelanggan })
            ?? throw new PurchaseRejectedException("Pelanggan tidak ditemukan.");
        Require(await work.Row("SELECT Kode FROM tbgudang WHERE Kode=@kode", new() { ["kode"] = draft.KodeGudang }) is not null, "Gudang tidak ditemukan.");

        // Faktur dikunci supaya sisa qty-nya tidak berubah oleh retur lain.
        var invoice = await ReadInvoiceAsync(work, draft.NoFaktur, forUpdate: true);
        Require(Text(invoice["KodePelanggan"]) == draft.KodePelanggan, "Faktur bukan milik pelanggan ini.");
        Require(Date(invoice["TglForm"]) <= date, "Tanggal retur sebelum tanggal fakturnya.");
        Require(await work.Row("SELECT Kode FROM tbsalesman WHERE Kode=@kode", new() { ["kode"] = draft.KodeSalesman }) is not null, "Salesman belum dipilih.");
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

        if (save && edit) await TakeBackStockAsync(work);

        var lines = new List<Line>();
        foreach (var item in items.OrderBy(i => i.NoItem))
        {
            var source = detail.Lines.FirstOrDefault(l => l.NoItem == item.NoItem)
                ?? throw new PurchaseRejectedException("Baris faktur sudah berubah; buka ulang fakturnya.");
            Require(source.Halangan is null, $"{source.NamaBarang}: {source.Halangan}");
            Require(item.Qty <= source.QtySisa,
                $"Qty retur {source.NamaBarang} melebihi sisa faktur ({Plain(source.QtySisa)} {source.Satuan}).");
            var row = await work.Row("SELECT QtyK/Qty Faktor FROM tbfakturjual_item WHERE NoForm=@faktur AND NoItem=@no",
                new() { ["faktur"] = draft.NoFaktur, ["no"] = item.NoItem });
            var qtyK = item.Qty * Number(row!["Faktor"]);

            var type = await work.Row("SELECT KodeTipeBarang FROM tbbarang WHERE Kode=@kode", new() { ["kode"] = source.KodeBarang });
            if (Text(type!["KodeTipeBarang"]) == "BRG")
            {
                Require(await work.Row("SELECT KodeBarang FROM tbqty WHERE KodeBarang=@barang AND KodeGudang=@gudang LIMIT 1",
                        new() { ["barang"] = source.KodeBarang, ["gudang"] = draft.KodeGudang }) is not null,
                    $"'{source.NamaBarang}' belum terdaftar di gudang ini.");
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

        var totals = new SalesReturnTotals(subTotal, discount, dpp, taxTotal, total);
        if (!save) return totals;

        var values = new Dictionary<string, object?>
        {
            ["noForm"] = draft.NoForm, ["tgl"] = date, ["faktur"] = draft.NoFaktur, ["pelanggan"] = draft.KodePelanggan,
            ["alamat"] = Text((old ?? invoice)["AlamatTujuan"]), ["salesman"] = draft.KodeSalesman, ["gudang"] = draft.KodeGudang,
            ["jasaKirim"] = Optional((old ?? invoice)["KodeJasaKirim"]), ["mataUang"] = company["KodeMU"],
            ["sub"] = subTotal, ["diskonTeks"] = discountText, ["diskon"] = discount, ["pajak"] = taxCode,
            ["persen"] = taxCode is null ? "" : percentText, ["dpp"] = dpp, ["totalPajak"] = taxTotal, ["total"] = total, ["catatan"] = draft.Catatan,
        };

        if (!edit)
        {
            await work.Run("INSERT INTO tbreturjual (NoForm, TglForm, bCetak) VALUES (@noForm, @tgl, '0')", values);
        }

        await work.Run("""
            UPDATE tbreturjual SET TglForm=@tgl, NoPrefix='', FJ_Teretur=@faktur, KB_Teretur=NULL, KodePelanggan=@pelanggan, AlamatTujuan=@alamat,
              KodeSalesman=@salesman, KodeGudang=@gudang, KodeJasaKirim=@jasaKirim, KodeMU=@mataUang, KursMU='1', KursInfo='', SubTotal=@sub, Diskon2=@diskonTeks,
              TotalDiskon2=@diskon, KodePajak=@pajak, PersenPajak=@persen, bInclusive='0', DPP=@dpp, TotalPajak=@totalPajak, TotalNET=@total,
              TotalJenis='', TotalQty='', Catatan=@catatan, bLunas='0', KodeAkunVia1=NULL, KodeAkunVia2=NULL, KodeAkunSaldo=NULL,
              JumlahVia1='0', JumlahVia2='0', JumlahSaldo='0'
            WHERE NoForm=@noForm
            """, values);

        // Baris tbfakturpajak dibuat dari menu Pajak; di sini hanya diselaraskan bila sudah ada.
        await work.Run("""
            UPDATE tbfakturpajak p JOIN tbfakturjual f ON f.NoForm=@faktur AND f.TipeForm='FJ'
              LEFT JOIN tbfakturpajak a ON a.NoForm=f.NoForm AND a.TipeForm='FJ'
            SET p.TglForm=@tgl, p.NoTeretur=a.NoFakturPajak, p.TglTeretur=f.TglForm
            WHERE p.NoForm=@noForm AND p.TipeForm='RJ'
            """, values);

        // Stok lama sudah dikembalikan di atas.
        await work.Run("DELETE FROM tbreturjual_item WHERE NoForm=@noForm", values);

        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            var gross = line.Gross - line.DiskonJumlah;
            var cost = subTotal == 0 ? gross : gross - gross * (discount / subTotal);
            var net = Money(line.Taxed ? cost * (100 + percent * factor) / 100 : cost);
            await work.Run("""
                INSERT INTO tbreturjual_item (NoForm, NoItem, KodeGudang, KodeBarang, KodeInput, NamaBarang, Qty, Satuan, HargaSatuan, Diskon, DiskonRp,
                  bPajak, JumlahHarga, DiskonRp2, JumlahHargaNET, HargaJualDPP, KodePaket, TglExpired, NETDiskonItem, NETDiskonFaktur, QtyK, HargaSatuanK, FJKB_NoItem, CatatanItem,
                  QtyR, QtyT, KodeAset, bFLCompleted)
                SELECT @noForm, @no, @gudang, f.KodeBarang, f.KodeInput, f.NamaBarang, @qty, f.Satuan, f.HargaSatuan, f.Diskon, f.DiskonRp,
                  @kena, @jumlah, @diskonJumlah, @net, @dppBaris, NULL, @expired, 0, 0, @qtyK, @hargaK, f.NoItem, '',
                  IF(b.KodeTipeBarang='BRG', @qtyK, 0), IF(b.KodeTipeBarang='BRG', @qtyK, 0), NULL, '0'
                FROM tbfakturjual_item f JOIN tbbarang b ON b.Kode=f.KodeBarang
                WHERE f.NoForm=@faktur AND f.NoItem=@baris
                """,
                new()
                {
                    ["noForm"] = draft.NoForm, ["no"] = i + 1, ["gudang"] = draft.KodeGudang, ["qty"] = line.Qty,
                    ["kena"] = line.Taxed ? "1" : "0", ["jumlah"] = line.Gross, ["diskonJumlah"] = line.DiskonJumlah, ["net"] = net, ["dppBaris"] = Money(cost), ["qtyK"] = line.QtyK,
                    ["hargaK"] = Money(net / line.QtyK), ["faktur"] = draft.NoFaktur, ["baris"] = line.Source.NoItem,
                    ["expired"] = LegacyMySqlExpiry.ToDb(draft.Items.FirstOrDefault(d => d.NoItem == line.Source.NoItem && d.Qty != 0)?.TglExpired),
                });
        }

        await work.Run("""
            UPDATE tbqty, (SELECT KodeGudang, KodeBarang, IFNULL(SUM(QtyT),0) QtyT, IFNULL(SUM(QtyR),0) QtyR FROM tbreturjual_item WHERE NoForm=@noForm GROUP BY KodeGudang, KodeBarang) t1
            SET tbqty.Qty=tbqty.Qty+t1.QtyT, tbqty.QtyReady=tbqty.QtyReady+t1.QtyR
            WHERE tbqty.KodeGudang=t1.KodeGudang AND tbqty.KodeBarang=t1.KodeBarang
            """);
        await work.Run("UPDATE tbreturjual SET bLunas=IF(TotalNET-JumlahVia1-JumlahVia2+RJ_JUMLUNAS(NoForm,'')<=0,'1','0') WHERE NoForm=@noForm");
        await work.Run("""
            UPDATE tbreturjual SET
              TotalQty=(SELECT GROUP_CONCAT(QtySat SEPARATOR ', ') FROM
                         (SELECT CONCAT(SUM(tbitem.Qty)+'',' ',tbitem.Satuan) AS QtySat FROM tbreturjual_item AS tbitem WHERE tbitem.NoForm=@noForm AND tbitem.KodePaket IS NULL GROUP BY tbitem.Satuan) AS tb1),
              TotalJenis=(SELECT IFNULL(COUNT(DISTINCT(tbitem.KodeBarang)),0) FROM tbreturjual_item AS tbitem WHERE tbitem.NoForm=@noForm AND tbitem.KodePaket IS NULL)
            WHERE NoForm=@noForm
            """);
        await work.Run("""
            UPDATE tbreturjual AS tbt, tbreturjual_item AS tbitem
            SET tbitem.NETDiskonItem=(tbitem.DiskonRp*tbitem.Qty)+tbitem.DiskonRp2,
                tbitem.NETDiskonFaktur=IF(tbt.SubTotal=0,0,(tbitem.JumlahHarga-tbitem.DiskonRp2)*tbt.TotalDiskon2/tbt.SubTotal)
            WHERE tbt.NoForm=@noForm AND tbt.NoForm=tbitem.NoForm
            """);
        await work.Run("UPDATE tbumum SET TglReposting=@tgl WHERE TglReposting>@tgl", values);
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('RJ/',@noForm)");
        await work.Run("DELETE FROM tbreturjual_latercompleted WHERE NoFormRJ=@noForm");
        await work.Run("DELETE FROM tbtambahpoin WHERE NoFormRJ=@noForm");
        if (edit)
        {
            // Ubah membatalkan status sudah diperiksa.
            await work.Run("DELETE FROM tblog WHERE TipeLog='PERIKSA' AND TipeForm='RJ' AND NoForm=@noForm");
            await work.Run("DELETE FROM tbperiksa WHERE NoFormRJ=@noForm");
        }
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('RJ', @noForm, 1) ON DUPLICATE KEY UPDATE Versi=ABS(Versi)+1");

        var saved = await work.Row("SELECT KodePelanggan, KodeSalesman, TotalNET, TotalQty, TotalJenis FROM tbreturjual WHERE NoForm=@noForm");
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

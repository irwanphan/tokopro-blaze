using System.Globalization;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

/// <summary>Baris dari pesanan, dari faktur "terima nanti" (<c>Faktur</c>), atau tanpa pesanan: <c>Pesanan</c> kosong, barang dan satuannya diisi.</summary>
public sealed record GoodsReceiptDraftItem(string Pesanan, int PesananItem, decimal Qty, string? KodeBarang = null, string? Satuan = null,
    string? Faktur = null, int FakturItem = 0, DateTime? TglExpired = null);

/// <summary>
/// Penerimaan barang. Dari pesanan, harga, diskon dan pajak mengikuti baris pesanannya. Tanpa pesanan, jasa kirim dan pajak
/// diisi di layar, sedangkan harga mengikuti harga beli terakhir barang.
/// </summary>
public sealed record GoodsReceiptDraft(
    string NoForm, DateTime TglForm, string KodePemasok, string KodeGudang, string NotaPemasok, string Catatan,
    List<GoodsReceiptDraftItem> Items, string? KodeJasaKirim = null, string? KodePajak = null);

public sealed record StoredGoodsReceipt(GoodsReceiptDraft Draft, int Versi);
public sealed record GoodsReceiptRow(string NoForm, DateTime TglForm, string Pemasok, string Gudang, string Pesanan, string Qty);

/// <summary>Baris pesanan yang masih bisa diterima.</summary>
public sealed record GoodsReceiptOrderLine(
    string Pesanan, DateTime TglPesanan, int PesananItem, string KodeBarang, string Nama, decimal Dipesan, decimal Sisa, string Satuan, DateTime? TglExpired = null);

/// <summary>
/// Menyimpan penerimaan barang ke database legacy, meniru <c>SIMPAN</c> di frmTerimaBarang.vb,
/// lihat docs/input-terima-barang.md. Stok, harga pokok dan harga beli ikut berubah.
/// </summary>
public sealed class LegacyMySqlGoodsReceiptWriter(string connectionString)
{
    private const string Table = "tbterimabarang";
    private const string NoInvoiceDiscount = "0,000000000000";
    private const string ChangedByOther = "Penerimaan ini sudah diubah user lain. Buka ulang lalu ulangi.";

    private sealed record Line(
        GoodsReceiptDraftItem Draft, string KodeBarang, string Name, string Satuan, decimal QtyK, decimal Factor,
        decimal Harga, decimal DiskonRp, bool Taxed, string? KodePajak,
        string Diskon = "", decimal DiskonJumlah = 0);

    /// <summary>Usulan nomor "TB/yy/MM/000001" seperti TokoPro desktop.</summary>
    public async Task<string> NextNumberAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var prefix = "TB/" + date.ToString("yy/MM/", CultureInfo.InvariantCulture);
        await using var work = await Work.OpenAsync(connectionString, prefix, cancellationToken);
        var row = await work.Row("SELECT IFNULL(MAX(CAST(SUBSTRING(NoForm, 10) AS UNSIGNED)), 0) N FROM tbterimabarang WHERE NoForm LIKE CONCAT(@noForm,'%')");
        return prefix + (Number(row!["N"]) + 1).ToString("000000", CultureInfo.InvariantCulture);
    }

    public async Task<List<GoodsReceiptRow>> ListAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows("""
            SELECT h.NoForm, h.TglForm, IFNULL(c.Nama,'') Pemasok, IFNULL(h.KodeGudang,'') Gudang,
              IFNULL(h.MemprosesPB,'') Pesanan, IFNULL(h.TotalQty,'') Qty
            FROM tbterimabarang h LEFT JOIN tbpemasok c ON c.Kode=h.KodePemasok
            WHERE h.TglForm BETWEEN @dari AND @sampai ORDER BY h.TglForm DESC, h.NoForm DESC
            """, new() { ["dari"] = from.Date, ["sampai"] = to.Date });
        return rows.Select(r => new GoodsReceiptRow(Text(r["NoForm"]), Date(r["TglForm"]), Text(r["Pemasok"]), Text(r["Gudang"]),
            Text(r["Pesanan"]).TrimEnd(';'), Text(r["Qty"]))).ToList();
    }

    /// <summary>Baris pesanan pemasok yang belum terpenuhi. Saat ubah, qty penerimaan ini ikut dihitung sebagai sisa.</summary>
    public async Task<List<GoodsReceiptOrderLine>> OpenLinesAsync(string supplier, string noForm, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var rows = await work.Rows("""
            SELECT * FROM (
              SELECT p.NoForm, p.TglForm, i.NoItem, i.KodeBarang, i.NamaBarang, i.Qty, i.Satuan,
                (i.QtyK-i.QtyTerprosesK+(SELECT IFNULL(SUM(t.QtyK),0) FROM tbterimabarang_item t
                   WHERE t.NoForm=@noForm AND t.PB_Terproses=i.NoForm AND t.PB_NoItem=i.NoItem))*i.Qty/i.QtyK Sisa
              FROM tbpesanbeli p JOIN tbpesanbeli_item i ON i.NoForm=p.NoForm
              WHERE p.KodePemasok=@pemasok AND p.Status IN ('A','U','P')
                -- pesanan yang sudah tertutup oleh penerimaan ini tetap tampil saat diubah
                AND (p.bClosed='0' OR EXISTS(SELECT 1 FROM tbterimabarang_item u
                  WHERE u.NoForm=@noForm AND u.PB_Terproses=p.NoForm))) x
            WHERE Sisa>0 ORDER BY TglForm DESC, NoForm DESC, NoItem
            """, new() { ["pemasok"] = supplier, ["noForm"] = noForm });
        return rows.Select(r => new GoodsReceiptOrderLine(Text(r["NoForm"]), Date(r["TglForm"]), (int)Number(r["NoItem"]),
            Text(r["KodeBarang"]), Text(r["NamaBarang"]), Number(r["Qty"]), Number(r["Sisa"]), Text(r["Satuan"]))).ToList();
    }

    /// <summary>Baris faktur "terima nanti" yang belum diterima semua. <c>Pesanan</c> berisi nomor fakturnya.</summary>
    public async Task<List<GoodsReceiptOrderLine>> OpenInvoiceLinesAsync(string supplier, string noForm, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var rows = await work.Rows("""
            SELECT * FROM (
              SELECT f.NoForm, f.TglForm, i.NoItem, i.KodeBarang, i.NamaBarang, i.Qty, i.Satuan, i.TglExpired,
                (i.QtyK-i.QtyTerimaK+(SELECT IFNULL(SUM(t.QtyK),0) FROM tbterimabarang_item t
                   WHERE t.NoForm=@noForm AND t.FB_Terproses=i.NoForm AND t.FB_NoItem=i.NoItem))*i.Qty/i.QtyK Sisa
              FROM tbfakturbeli f JOIN tbfakturbeli_item i ON i.NoForm=f.NoForm
              WHERE f.KodePemasok=@pemasok AND f.TipeForm='FB' AND f.TipeKirim='L' AND IFNULL(f.bInclusive,'0')<>'1'
                AND IFNULL(f.Diskon2,'')='' AND f.TotalDiskon2=0
                AND (f.StatusKirim<>'P' OR EXISTS(SELECT 1 FROM tbterimabarang_item u WHERE u.NoForm=@noForm AND u.FB_Terproses=f.NoForm))) x
            WHERE Sisa>0 ORDER BY TglForm DESC, NoForm DESC, NoItem
            """, new() { ["pemasok"] = supplier, ["noForm"] = noForm });
        return rows.Select(r => new GoodsReceiptOrderLine(Text(r["NoForm"]), Date(r["TglForm"]), (int)Number(r["NoItem"]),
            Text(r["KodeBarang"]), Text(r["NamaBarang"]), Number(r["Qty"]), Number(r["Sisa"]), Text(r["Satuan"]), LegacyMySqlExpiry.FromDb(r["TglExpired"]))).ToList();
    }

    /// <summary>Membaca penerimaan untuk diubah atau dihapus; ditolak kalau tidak boleh.</summary>
    public async Task<StoredGoodsReceipt> LoadAsync(string noForm, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, versi) = await ReadEditableAsync(work);
        var items = await work.Rows("SELECT PB_Terproses, PB_NoItem, Qty, KodeBarang, Satuan, FB_Terproses, FB_NoItem, TglExpired FROM tbterimabarang_item WHERE NoForm=@noForm ORDER BY NoItem");
        return new StoredGoodsReceipt(new GoodsReceiptDraft(
            noForm, Date(header["TglForm"]), Text(header["KodePemasok"]), Text(header["KodeGudang"]), Text(header["NotaPemasok"]),
            Text(header["Catatan"]),
            items.Select(i => new GoodsReceiptDraftItem(Text(i["PB_Terproses"]), (int)Number(i["PB_NoItem"]), Number(i["Qty"]),
                Text(i["KodeBarang"]), Text(i["Satuan"]),
                Text(i["FB_Terproses"]) is { Length: > 0 } faktur ? faktur : null, (int)Number(i["FB_NoItem"]),
                LegacyMySqlExpiry.FromDb(i["TglExpired"]))).ToList(),
            Text(header["KodeJasaKirim"]) is { Length: > 0 } jasa ? jasa : null,
            Text(header["KodePajak"]) is { Length: > 0 } pajak ? pajak : null), versi);
    }

    public Task SaveAsync(GoodsReceiptDraft draft, string userId, string workstation, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, null, cancellationToken);

    public Task UpdateAsync(GoodsReceiptDraft draft, int versi, string userId, string workstation, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, versi, cancellationToken);

    private async Task WriteAsync(GoodsReceiptDraft draft, string userId, string workstation, int? versi, CancellationToken cancellationToken)
    {
        try
        {
            await using var work = await Work.OpenAsync(connectionString, draft.NoForm, cancellationToken);
            await RunAsync(work, draft, userId, workstation, versi);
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
        var (header, stored) = await ReadEditableAsync(work);
        Require(stored == versi, ChangedByOther);
        var company = await LegacyMySqlPurchaseWriter.ReadCompanyAsync(work);
        var date = Date(header["TglForm"]);
        await LegacyMySqlPurchaseWriter.RequireOpenPeriodAsync(work, company, date);
        LegacyMySqlPurchaseWriter.SetCostParameters(work, company, date);

        var items = await work.Row(
            "SELECT CONCAT('<item>',GROUP_CONCAT(CONCAT(KodeBarang,'=',Qty+'',' ',Satuan) SEPARATOR ';'),'</item>') item FROM tbterimabarang_item WHERE NoForm=@noForm");
        var log = $"{await SummaryAsync(work, header)}|{Text(items!["item"])}";

        foreach (var sql in PurchaseHppSql.UpdatePurchasePrice(excludeThisInvoice: true, table: Table))
        {
            await work.Run(sql);
        }

        var orderLines = await ReadOrderLinesAsync(work);
        var invoiceLines = await ReadInvoiceItemsAsync(work);
        await ReturnStockAsync(work);
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('TB/',@noForm)");
        await work.Run("DELETE FROM tbterimabarang WHERE NoForm=@noForm");
        await LegacyMySqlPurchaseWriter.RefreshOrdersAsync(work, orderLines);
        await RefreshInvoicesAsync(work, company, invoiceLines);
        await work.Run("UPDATE tbumum SET TglReposting=@tgl WHERE TglReposting>@tgl");
        // Versi negatif menandai penerimaan yang sudah dihapus.
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('TB', @noForm, -1) ON DUPLICATE KEY UPDATE Versi=-(ABS(Versi)+1)");
        await LogAsync(work, userId, workstation, "HAPUS", date, log, "");
        await work.CommitAsync();
    }

    /// <summary>
    /// Penerimaan yang sudah difaktur atau diretur ditolak seperti di TokoPro lama. Penerimaan dengan biaya kirim
    /// atau fitur lain yang belum didukung juga ditolak, supaya isinya tidak hilang.
    /// </summary>
    private static async Task<(Dictionary<string, object> Header, int Versi)> ReadEditableAsync(Work work)
    {
        var header = await work.Row("SELECT * FROM tbterimabarang WHERE NoForm=@noForm FOR UPDATE")
            ?? throw new PurchaseRejectedException("Penerimaan tidak ditemukan.");

        foreach (var (sql, used) in new[]
        {
            ("SELECT NoForm FROM tbfakturbeli_item WHERE TB_Terproses=@noForm LIMIT 1", "Faktur Pembelian"),
            ("SELECT NoForm FROM tbreturbeli WHERE TB_Teretur=@noForm LIMIT 1", "Retur Pembelian"),
        })
        {
            if (await work.Row(sql) is { } row) throw new PurchaseRejectedException($"Penerimaan sudah dipakai {used} {Text(row["NoForm"])}.");
        }

        var company = await LegacyMySqlPurchaseWriter.ReadCompanyAsync(work);
        var plain = Text(header["TipePilih"]) is "PB" or "FB" or "" && Text(header["KodeMU"]) == Text(company["KodeMU"]) && !Flag(header["bInclusive"])
            && Text(header["NoPrefix"]) == "" && Text(header["Diskon2"]) is "" or NoInvoiceDiscount && (Text(header["TipePilih"]) == "FB" || Text(header["MemprosesFB"]) == "")
            && Text(header["Status"]) == "P" && Number(header["TotalDiskon2"]) == 0 && Number(header["BiayaKirim"]) == 0 && Number(header["TotalFBK"]) == 0;
        Require(plain && await work.Row("""
            SELECT NoItem FROM tbterimabarang_item WHERE NoForm=@noForm AND ((PB_Terproses IS NULL)<>(SELECT IFNULL(TipePilih,'')<>'PB' FROM tbterimabarang WHERE NoForm=@noForm)
              OR (FB_Terproses IS NULL)<>(SELECT IFNULL(TipePilih,'')<>'FB' FROM tbterimabarang WHERE NoForm=@noForm)
              OR IFNULL(CatatanItem,'')<>'' OR IFNULL(JumlahFBK,0)<>0
              OR KodeGudang<>(SELECT KodeGudang FROM tbterimabarang WHERE NoForm=@noForm)) LIMIT 1
            """) is null,
            "Penerimaan ini memakai fitur yang belum didukung; ubah atau hapus lewat TokoPro lama.");

        var version = await work.Row("SELECT Versi FROM tbversiform WHERE TipeForm='TB' AND NoForm=@noForm");
        return (header, version is null ? 0 : (int)Number(version["Versi"]));
    }

    private static async Task RunAsync(Work work, GoodsReceiptDraft draft, string userId, string workstation, int? versi)
    {
        var edit = versi is not null;
        Dictionary<string, object>? before = null;
        var beforeLog = "";
        if (edit)
        {
            (before, var stored) = await ReadEditableAsync(work);
            Require(stored == versi, ChangedByOther);
            beforeLog = $"{draft.NoForm} [{Date(before["TglForm"]).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}]|{await SummaryAsync(work, before)}";
        }

        var company = await LegacyMySqlPurchaseWriter.ReadCompanyAsync(work);
        // Status terima, serial number per penerimaan dan database periode lama belum ditiru.
        Require(!Text(company["SettingLain"]).Contains("|TBStatus|", StringComparison.OrdinalIgnoreCase),
            "Pengaturan TBStatus belum didukung; simpan lewat TokoPro lama.");
        var date = draft.TglForm.Date;
        if (before is not null) await LegacyMySqlPurchaseWriter.RequireOpenPeriodAsync(work, company, Date(before["TglForm"]));
        await LegacyMySqlPurchaseWriter.RequireOpenPeriodAsync(work, company, date);

        Require(!string.IsNullOrWhiteSpace(draft.NoForm), "No Form belum diisi.");
        Require(draft.Items.Count > 0, "Barang belum diisi.");
        var invoiced = draft.Items.Any(i => i.Faktur is not null);
        Require(!invoiced || draft.Items.All(i => i.Faktur is not null && i.Pesanan == ""), "Barang dari faktur tidak bisa dicampur dengan barang lain.");
        var manual = !invoiced && draft.Items.All(i => i.Pesanan == "");
        Require(invoiced || manual || draft.Items.All(i => i.Pesanan != ""), "Barang tanpa pesanan tidak bisa dicampur dengan barang dari pesanan.");
        Require(manual || draft.Items.Select(i => (i.Pesanan, i.PesananItem, i.Faktur, i.FakturItem)).Distinct().Count() == draft.Items.Count,
            "Baris yang sama terisi dua kali.");
        Require(edit || await work.Row("SELECT NoForm FROM tbterimabarang WHERE NoForm=@noForm") is null, $"No Form '{draft.NoForm}' sudah digunakan.");
        Require(draft.NotaPemasok == "" || await work.Row(
            "SELECT NoForm FROM tbterimabarang WHERE NotaPemasok=@nota AND KodePemasok=@pemasok AND NoForm<>@noForm LIMIT 1",
            new() { ["nota"] = draft.NotaPemasok, ["pemasok"] = draft.KodePemasok, ["noForm"] = draft.NoForm }) is null,
            $"Nota Pemasok '{draft.NotaPemasok}' sudah ada.");
        Require(await work.Row("SELECT Kode FROM tbpemasok WHERE Kode=@kode", new() { ["kode"] = draft.KodePemasok }) is not null, "Pemasok belum diisi.");
        Require(await work.Row("SELECT Kode FROM tbgudang WHERE Kode=@kode", new() { ["kode"] = draft.KodeGudang }) is not null, "Gudang belum diisi.");

        var lines = manual ? await ReadManualLinesAsync(work, draft, edit) : [];
        var courier = manual ? draft.KodeJasaKirim ?? "" : "";
        foreach (var item in manual ? [] : draft.Items)
        {
            var source = item.Faktur ?? item.Pesanan;
            var row = item.Faktur is null
                ? await work.Row("""
                    SELECT i.KodeBarang, i.HargaSatuan, IFNULL(i.DiskonRp,0) DiskonRp, IFNULL(i.DiskonRp2,0) DiskonRp2, IFNULL(i.Diskon,'') Diskon,
                      i.Satuan, i.Qty, i.QtyK, i.bPajak, p.KodePemasok, p.KodePajak, p.bInclusive, p.KodeMU, p.TotalDiskon2, p.Status, p.bClosed,
                      IFNULL(p.KodeJasaKirim,'') KodeJasaKirim, b.Nama, b.KodeTipeBarang, b.bSerialNumber
                    FROM tbpesanbeli_item i JOIN tbpesanbeli p ON p.NoForm=i.NoForm JOIN tbbarang b ON b.Kode=i.KodeBarang
                    WHERE i.NoForm=@pesanan AND i.NoItem=@baris
                    """, new() { ["pesanan"] = item.Pesanan, ["baris"] = item.PesananItem })
                    ?? throw new PurchaseRejectedException($"Pesanan '{source}' sudah diubah. Ambil ulang barangnya.")
                // Kolom diberi nama sama dengan pesanan supaya diperiksa dengan aturan yang sama.
                : await work.Row("""
                    SELECT i.KodeBarang, i.HargaSatuan, IFNULL(i.DiskonRp,0) DiskonRp, IFNULL(i.DiskonRp2,0) DiskonRp2, IFNULL(i.Diskon,'') Diskon,
                      i.Satuan, i.Qty, i.QtyK, i.bPajak, f.KodePemasok, f.KodePajak, f.bInclusive, f.KodeMU, f.TotalDiskon2, 'A' Status, '0' bClosed,
                      IFNULL(f.KodeJasaKirim,'') KodeJasaKirim, b.Nama, b.KodeTipeBarang, b.bSerialNumber, f.TglForm, f.TipeKirim, i.KodeGudang,
                      i.QtyK-i.QtyTerimaK+(SELECT IFNULL(SUM(t.QtyK),0) FROM tbterimabarang_item t
                        WHERE t.NoForm=@noForm AND t.FB_Terproses=i.NoForm AND t.FB_NoItem=i.NoItem) SisaK
                    FROM tbfakturbeli_item i JOIN tbfakturbeli f ON f.NoForm=i.NoForm JOIN tbbarang b ON b.Kode=i.KodeBarang
                    WHERE i.NoForm=@faktur AND i.NoItem=@baris AND f.TipeForm='FB'
                    """, new() { ["faktur"] = item.Faktur, ["baris"] = item.FakturItem, ["noForm"] = draft.NoForm })
                    ?? throw new PurchaseRejectedException($"Faktur '{source}' sudah diubah. Ambil ulang barangnya.");
            if (item.Faktur is not null)
            {
                Require(Text(row["TipeKirim"]) == "L", $"Faktur '{source}' tidak dikirim terpisah.");
                Require(Text(row["KodeGudang"]) == draft.KodeGudang, $"Barang dari faktur '{source}' untuk {Text(row["KodeGudang"])}; terima di gudang itu.");
                Require(Date(row["TglForm"]) <= date, $"Tanggal penerimaan sebelum tanggal faktur '{source}'.");
                Require(item.Qty * Number(row["QtyK"]) / Number(row["Qty"]) <= Number(row["SisaK"]),
                    $"Qty '{Text(row["Nama"])}' melebihi sisa faktur {source}.");
            }

            var name = Text(row["Nama"]);
            var type = Text(row["KodeTipeBarang"]);
            Require(Text(row["KodePemasok"]) == draft.KodePemasok, $"'{source}' milik pemasok lain.");
            Require(Text(row["Status"]) is "A" or "U" or "P" && !Flag(row["bClosed"]), $"Pesanan '{source}' sudah ditutup.");
            Require(!Flag(row["bInclusive"]) && Text(row["KodeMU"]) == Text(company["KodeMU"]) && Number(row["TotalDiskon2"]) == 0,
                $"'{source}' memakai harga termasuk pajak atau diskon faktur/pesanan; terima lewat TokoPro lama.");
            Require(type is "BRG" or "NON" or "JAS", $"Tipe barang '{type}' belum didukung.");
            Require(!Flag(row["bSerialNumber"]), $"'{name}' memakai nomor seri; belum didukung.");
            Require(item.Qty > 0, "Qty belum diisi.");
            var factor = Number(row["QtyK"]) / Number(row["Qty"]);
            if (type == "BRG")
            {
                Require(await work.Row("SELECT KodeBarang FROM tbqty WHERE KodeBarang=@barang AND KodeGudang=@gudang LIMIT 1",
                        new() { ["barang"] = Text(row["KodeBarang"]), ["gudang"] = draft.KodeGudang }) is not null,
                    $"'{name}' belum terdaftar di gudang ini.");
            }

            var taxCode = Text(row["KodePajak"]);
            if (courier == "") courier = Text(row["KodeJasaKirim"]);
            lines.Add(new Line(item, Text(row["KodeBarang"]), name, Text(row["Satuan"]), item.Qty * factor, factor,
                Number(row["HargaSatuan"]), Number(row["DiskonRp"]), Flag(row["bPajak"]), taxCode == "" ? null : taxCode,
                Text(row["Diskon"]), Number(row["DiskonRp2"])));
        }

        foreach (var line in lines)
        {
            Require(line.DiskonJumlah >= 0 && line.DiskonJumlah <= line.Draft.Qty * (line.Harga - line.DiskonRp), $"Diskon jumlah '{line.Name}' melebihi jumlah barisnya.");
        }

        var kodePajak = lines[0].KodePajak;
        Require(lines.All(l => l.KodePajak == kodePajak), "Pesanan dengan kode pajak berbeda tidak bisa diterima sekaligus.");
        Require(lines.All(l => l.Taxed) || lines.All(l => !l.Taxed), "Campuran barang kena dan tidak kena pajak belum didukung.");
        var (percentText, percent, factorTax) = ("", 0m, 1m);
        if (kodePajak is not null)
        {
            var tax = await work.Row("SELECT PersenPajak, FaktorNilaiLain FROM tbpajak WHERE Kode=@kode", new() { ["kode"] = kodePajak })
                ?? throw new PurchaseRejectedException("Kode pajak tidak ditemukan.");
            percentText = Text(tax["PersenPajak"]);
            Require(decimal.TryParse(percentText, NumberStyles.Number, CultureInfo.InvariantCulture, out percent), "Pajak bertingkat belum didukung.");
            factorTax = Number(tax["FaktorNilaiLain"]);
        }

        var subTotal = lines.Sum(l => l.Draft.Qty * (l.Harga - l.DiskonRp) - l.DiskonJumlah);
        var taxed = lines[0].Taxed && kodePajak is not null;
        var dpp = kodePajak is null ? 0 : taxed ? Math.Round(subTotal * factorTax) : Math.Round(subTotal);
        var taxTotal = taxed ? Money(subTotal * percent * factorTax / 100) : 0;
        LegacyMySqlPurchaseWriter.SetCostParameters(work, company, date);
        // Jasa kirim mengikuti pesanan; saat ubah dengan pemasok yang sama, isian lama dipertahankan.
        if (!manual && before is not null && Text(before["KodePemasok"]) == draft.KodePemasok) courier = Text(before["KodeJasaKirim"]);
        var supplierDate = before is null ? date : Date(before["TglPemasok"]);

        var header = new Dictionary<string, object?>(work.Parameters)
        {
            ["tglPemasok"] = supplierDate, ["nota"] = draft.NotaPemasok, ["pemasok"] = draft.KodePemasok,
            ["gudangTerima"] = draft.KodeGudang, ["jasa"] = courier == "" ? null : courier, ["sub"] = subTotal, ["pajak"] = kodePajak,
            ["persen"] = percentText, ["dpp"] = dpp, ["totalPajak"] = taxTotal, ["total"] = subTotal + taxTotal, ["catatan"] = draft.Catatan,
            ["memprosesFb"] = string.Join(" ", draft.Items.Where(i => i.Faktur is not null).Select(i => i.Faktur + ";").Distinct()),
            ["memprosesPb"] = manual || invoiced ? "" : string.Join(" ", draft.Items.Select(i => i.Pesanan).Distinct().Select(o => o + ";")),
            ["tipePilih"] = manual ? "" : invoiced ? "FB" : "PB",
            // TokoPro menulis diskon nol dalam bentuk ini untuk penerimaan dari faktur.
            ["diskon2"] = invoiced ? NoInvoiceDiscount : "",
        };
        if (!edit)
        {
            await work.Run("INSERT INTO tbterimabarang (NoForm, TglForm, TglPemasok, bCetak) VALUES (@noForm, @tgl, @tglPemasok, '0')", header);
        }

        await work.Run("""
            UPDATE tbterimabarang SET TglForm=@tgl, TglPemasok=@tglPemasok, NoPrefix='', NotaPemasok=@nota, KodePemasok=@pemasok,
              KodeGudang=@gudangTerima, KodeJasaKirim=@jasa, BiayaKirim=0, KodeMU=@mataUang, KursMU=1, KursInfo='', SubTotal=@sub,
              Diskon2=@diskon2, TotalDiskon2=0, KodePajak=@pajak, PersenPajak=@persen, bInclusive='0', DPP=@dpp, TotalPajak=@totalPajak,
              TotalNET=@total, TotalJenis='', TotalQty='', Catatan=@catatan, TipePilih=@tipePilih, TotalFBK=0, MemprosesPB=@memprosesPb,
              MemprosesFB=@memprosesFb, Status='P'
            WHERE NoForm=@noForm
            """, header);

        var orderLines = edit ? await ReadOrderLinesAsync(work) : [];
        var invoiceLines = edit ? await ReadInvoiceItemsAsync(work) : [];
        if (edit)
        {
            foreach (var sql in PurchaseHppSql.UpdatePurchasePrice(excludeThisInvoice: true, table: Table))
            {
                await work.Run(sql);
            }

            await ReturnStockAsync(work);
            await work.Run("DELETE FROM tbterimabarang_item WHERE NoForm=@noForm");
        }

        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            var gross = line.Draft.Qty * (line.Harga - line.DiskonRp);
            var afterAmount = gross - line.DiskonJumlah;
            var net = Money(line.Taxed ? afterAmount * (100 + percent * factorTax) / 100 : afterAmount);
            var stock = await work.Row("SELECT KodeTipeBarang FROM tbbarang WHERE Kode=@kode", new() { ["kode"] = line.KodeBarang });
            await work.Run("""
                INSERT INTO tbterimabarang_item (NoForm, NoItem, KodeGudang, KodeBarang, KodeInput, NamaBarang, Qty, Satuan, HargaSatuan,
                  Diskon, DiskonRp, bPajak, JumlahHarga, DiskonRp2, TB_HargaSatuan, TB_Diskon, TB_DiskonRp, TB_JumlahHarga, TB_DiskonRp2,
                  JumlahHargaNET, HargaBeliNET, NETDiskonItem, NETDiskonFaktur, TglExpired, PersenFBK, JumlahFBK, QtyK, QtyReturK,
                  HargaSatuanK, PB_Terproses, PB_NoItem, FB_Terproses, FB_NoItem, CatatanItem, QtyR, QtyT, HPPK, FBKK, AvgHargaBeliK,
                  KodeAset, Kubikasi, TglPemasok)
                VALUES (@noForm, @no, @gudang2, @barang, @barang, @nama, @qty, @satuan, @harga, @diskon, @diskonRp, @kena, @jumlah, @diskonJumlah, @harga, @diskon,
                  @diskonRp, @jumlah, @diskonJumlah, @net, @hargaNet, 0, 0, @expired, 0, 0, @qtyK, 0, @hargaK, @pesanan, @baris, @faktur, @barisFaktur, '', @gerak,
                  @gerak, 0, 0, 0, NULL, 0, @tglPemasok)
                """,
                new()
                {
                    ["noForm"] = draft.NoForm, ["no"] = i + 1, ["gudang2"] = draft.KodeGudang, ["barang"] = line.KodeBarang, ["nama"] = line.Name,
                    ["qty"] = line.Draft.Qty, ["satuan"] = line.Satuan, ["harga"] = line.Harga, ["diskonRp"] = line.DiskonRp, ["diskon"] = line.Diskon, ["diskonJumlah"] = line.DiskonJumlah, ["hargaNet"] = afterAmount, ["expired"] = LegacyMySqlExpiry.ToDb(line.Draft.TglExpired),
                    ["kena"] = line.Taxed ? "1" : "0", ["jumlah"] = gross, ["net"] = net, ["qtyK"] = line.QtyK,
                    ["hargaK"] = line.Harga / line.Factor, ["pesanan"] = manual || invoiced ? null : line.Draft.Pesanan, ["baris"] = manual || invoiced ? 0 : line.Draft.PesananItem,
                    ["faktur"] = line.Draft.Faktur, ["barisFaktur"] = line.Draft.Faktur is null ? 0 : line.Draft.FakturItem,
                    ["gerak"] = Text(stock!["KodeTipeBarang"]) == "BRG" ? line.QtyK : 0, ["tglPemasok"] = supplierDate,
                });
        }

        await work.Run("""
            UPDATE tbqty, (SELECT KodeGudang, KodeBarang, IFNULL(SUM(QtyT),0) QtyT, IFNULL(SUM(QtyR),0) QtyR FROM tbterimabarang_item WHERE NoForm=@noForm GROUP BY KodeGudang, KodeBarang) t1
            SET tbqty.Qty=tbqty.Qty+t1.QtyT, tbqty.QtyReady=tbqty.QtyReady+t1.QtyR
            WHERE tbqty.KodeGudang=t1.KodeGudang AND tbqty.KodeBarang=t1.KodeBarang
            """);
        await work.Run("""
            UPDATE tbterimabarang SET
              TotalQty=(SELECT GROUP_CONCAT(QtySat SEPARATOR ', ') FROM
                         (SELECT CONCAT(SUM(tbitem.Qty)+'',' ',tbitem.Satuan) AS QtySat FROM tbterimabarang_item AS tbitem WHERE tbitem.NoForm=@noForm GROUP BY tbitem.Satuan) AS tb1),
              TotalJenis=(SELECT IFNULL(COUNT(DISTINCT(tbitem.KodeBarang)),0) FROM tbterimabarang_item AS tbitem WHERE tbitem.NoForm=@noForm)
            WHERE NoForm=@noForm
            """);
        await work.Run("""
            UPDATE tbterimabarang AS tbt, tbterimabarang_item AS tbitem
            SET tbitem.NETDiskonItem=(tbitem.DiskonRp*tbitem.Qty)+tbitem.DiskonRp2,
                tbitem.NETDiskonFaktur=IF(tbt.SubTotal=0,0,(tbitem.JumlahHarga-tbitem.DiskonRp2)*tbt.TotalDiskon2/tbt.SubTotal)
            WHERE tbt.NoForm=@noForm AND tbt.NoForm=tbitem.NoForm
            """);

        orderLines.UnionWith(draft.Items.Where(i => i.Pesanan != "").Select(i => (i.Pesanan, i.PesananItem)));
        await LegacyMySqlPurchaseWriter.RefreshOrdersAsync(work, orderLines);
        invoiceLines.UnionWith(draft.Items.Where(i => i.Faktur is not null).Select(i => (i.Faktur!, i.FakturItem)));
        await RefreshInvoicesAsync(work, company, invoiceLines);

        foreach (var sql in PurchaseHppSql.UpdateHpp(Table).Concat(PurchaseHppSql.UpdatePurchasePrice(table: Table)))
        {
            await work.Run(sql);
        }

        await work.Run("UPDATE tbumum SET TglReposting=@tgl WHERE TglReposting>@tgl");
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('TB/',@noForm)");
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('TB', @noForm, 1) ON DUPLICATE KEY UPDATE Versi=ABS(Versi)+1");

        var saved = await work.Row("SELECT KodePemasok, TotalQty, TotalJenis FROM tbterimabarang WHERE NoForm=@noForm");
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
    }

    /// <summary>
    /// Baris tanpa pesanan: harga dari harga beli terakhir (<c>HargaBeli_I</c>, untuk satuan terbesar), pajak menurut barang.
    /// Saat ubah, baris yang barang dan satuannya sudah tersimpan mempertahankan harga lamanya.
    /// </summary>
    private static async Task<List<Line>> ReadManualLinesAsync(Work work, GoodsReceiptDraft draft, bool edit)
    {
        var supplier = (await work.Row("SELECT bInclusive, Diskon FROM tbpemasok WHERE Kode=@kode", new() { ["kode"] = draft.KodePemasok }))!;
        Require(!Flag(supplier["bInclusive"]) && Text(supplier["Diskon"]) is "" or "0",
            "Pemasok ini memakai harga termasuk pajak atau diskon faktur; terima lewat TokoPro lama.");
        var stored = edit
            ? await work.Rows("SELECT KodeBarang, Satuan, HargaSatuan, IFNULL(DiskonRp,0) DiskonRp, bPajak, IFNULL(Diskon,'') Diskon, IFNULL(DiskonRp2,0) DiskonRp2 FROM tbterimabarang_item WHERE NoForm=@noForm")
            : [];

        var lines = new List<Line>();
        foreach (var item in draft.Items)
        {
            var row = await work.Row(
                "SELECT Nama, KodeTipeBarang, bPajakBeli, bSerialNumber, Satuan1, Satuan2, Satuan3, Satuan4, QtyBagi1, QtyBagi2, QtyBagi3, Qty2, Qty3, Qty4, HargaBeli_I, Diskon_Beli, DiskonRp_Beli FROM tbbarang WHERE Kode=@kode",
                new() { ["kode"] = item.KodeBarang ?? "" })
                ?? throw new PurchaseRejectedException($"Barang '{item.KodeBarang}' tidak ditemukan.");
            var name = Text(row["Nama"]);
            var type = Text(row["KodeTipeBarang"]);
            Require(type is "BRG" or "NON" or "JAS", $"Tipe barang '{type}' belum didukung.");
            Require(!Flag(row["bSerialNumber"]), $"'{name}' memakai nomor seri; belum didukung.");
            Require(item.Qty > 0, "Qty belum diisi.");
            var units = new[] { Text(row["Satuan1"]), Text(row["Satuan2"]), Text(row["Satuan3"]), Text(row["Satuan4"]) };
            var unit = Array.FindIndex(units, u => u != "" && u.Equals(item.Satuan, StringComparison.OrdinalIgnoreCase));
            Require(unit >= 0, $"Satuan salah untuk '{name}'.");
            if (type == "BRG")
            {
                Require(await work.Row("SELECT KodeBarang FROM tbqty WHERE KodeBarang=@barang AND KodeGudang=@gudang LIMIT 1",
                        new() { ["barang"] = item.KodeBarang, ["gudang"] = draft.KodeGudang }) is not null,
                    $"'{name}' belum terdaftar di gudang ini.");
            }

            decimal[] factors = [Number(row["QtyBagi1"]), Number(row["QtyBagi2"]), Number(row["QtyBagi3"]), 1];
            var factor = factors[unit] == 0 ? 1 : factors[unit];
            var price = Number(row["HargaBeli_I"]);
            foreach (var column in new[] { "Qty2", "Qty3", "Qty4" }.Take(unit))
            {
                price /= Number(row[column]) == 0 ? 1 : Number(row[column]);
            }

            var discount = 0m;
            var (percentDiscount, amountDiscount) = ("", 0m);
            var taxed = Flag(row["bPajakBeli"]);
            var old = stored.FirstOrDefault(o => Text(o["KodeBarang"]) == item.KodeBarang && Text(o["Satuan"]).Equals(units[unit], StringComparison.OrdinalIgnoreCase));
            if (old is not null)
            {
                (price, discount, taxed) = (Number(old["HargaSatuan"]), Number(old["DiskonRp"]), Flag(old["bPajak"]));
                (percentDiscount, amountDiscount) = (Text(old["Diskon"]), Number(old["DiskonRp2"]));
            }
            else
            {
                Require(Text(row["Diskon_Beli"]) is "" or "0" && Number(row["DiskonRp_Beli"]) == 0,
                    $"'{name}' punya diskon beli bawaan; terima lewat TokoPro lama.");
            }

            lines.Add(new Line(item, item.KodeBarang!, name, units[unit], item.Qty * factor, factor, price, discount,
                taxed && draft.KodePajak is not null, draft.KodePajak, percentDiscount, amountDiscount));
        }

        return lines;
    }

    private static Task ReturnStockAsync(Work work) => work.Run("""
        UPDATE tbqty, (SELECT KodeGudang, KodeBarang, IFNULL(SUM(QtyT),0) QtyT, IFNULL(SUM(QtyR),0) QtyR FROM tbterimabarang_item WHERE NoForm=@noForm GROUP BY KodeGudang, KodeBarang) t1
        SET tbqty.Qty=tbqty.Qty-t1.QtyT, tbqty.QtyReady=tbqty.QtyReady-t1.QtyR
        WHERE tbqty.KodeGudang=t1.KodeGudang AND tbqty.KodeBarang=t1.KodeBarang
        """);

    private static async Task<HashSet<(string NoForm, int NoItem)>> ReadInvoiceItemsAsync(Work work) =>
        (await work.Rows("SELECT FB_Terproses, FB_NoItem FROM tbterimabarang_item WHERE NoForm=@noForm AND FB_Terproses IS NOT NULL"))
            .Select(r => (Text(r["FB_Terproses"]), (int)Number(r["FB_NoItem"])))
            .ToHashSet();

    /// <summary>Qty diterima per baris faktur "terima nanti" (terima barang + retur), lalu status terimanya.</summary>
    private static async Task RefreshInvoicesAsync(Work work, Dictionary<string, object> company, HashSet<(string NoForm, int NoItem)> lines)
    {
        foreach (var (invoice, item) in lines)
        {
            var values = new Dictionary<string, object?> { ["faktur"] = invoice, ["baris"] = item, ["awal"] = company["dtStartingPeriod"] };
            await work.Run("""
                UPDATE tbfakturbeli f, tbfakturbeli_item d SET d.QtyTerimaK=
                  (SELECT IFNULL(SUM(i.QtyK),0) FROM tbterimabarang t, tbterimabarang_item i WHERE t.NoForm=i.NoForm AND t.TglForm>=@awal AND i.FB_Terproses=@faktur AND i.FB_NoItem=@baris)+
                  (SELECT IFNULL(SUM(i.QtyK),0) FROM tbreturbeli t, tbreturbeli_item i WHERE t.NoForm=i.NoForm AND t.TglForm>=@awal AND t.FB_Teretur=@faktur AND i.FBTB_NoItem=@baris AND i.bFLCompleted='0')
                WHERE d.NoForm=@faktur AND d.NoItem=@baris AND f.NoForm=d.NoForm AND f.TipeKirim IN ('L','XL')
                """, values);
            await work.Run("UPDATE tbfakturbeli_item SET bClosed=IF(QtyTerimaK>=QtyK,1,0) WHERE NoForm=@faktur AND NoItem=@baris", values);
        }

        foreach (var invoice in lines.Select(l => l.NoForm).Distinct())
        {
            await work.Run("""
                UPDATE tbfakturbeli SET StatusKirim=(SELECT IF(SUM(bClosed)=COUNT(NoItem),'P',IF(SUM(bClosed)=0,'A','U')) FROM tbfakturbeli_item WHERE NoForm=@faktur)
                WHERE NoForm=@faktur
                """, new() { ["faktur"] = invoice });
        }
    }

    private static async Task<HashSet<(string NoForm, int NoItem)>> ReadOrderLinesAsync(Work work) =>
        (await work.Rows("SELECT PB_Terproses, PB_NoItem FROM tbterimabarang_item WHERE NoForm=@noForm AND PB_Terproses IS NOT NULL"))
            .Select(r => (Text(r["PB_Terproses"]), (int)Number(r["PB_NoItem"])))
            .ToHashSet();

    /// <summary>"Nama pemasok|qty (n jenis)"; TokoPro tidak mencatat nilai untuk penerimaan.</summary>
    private static async Task<string> SummaryAsync(Work work, Dictionary<string, object> header)
    {
        var supplier = await work.Row("SELECT Nama FROM tbpemasok WHERE Kode=@kode", new() { ["kode"] = Text(header["KodePemasok"]) });
        return $"{(supplier is null ? "" : Text(supplier["Nama"]))}|{Text(header["TotalQty"])} ({Text(header["TotalJenis"])} jenis)";
    }

    private static Task LogAsync(Work work, string userId, string workstation, string type, DateTime date, string before, string after) =>
        work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, 'Penerimaan Barang', CONCAT(@noForm,' [',DATE_FORMAT(@tanggal,'%Y-%m-%d'),']'), @tipe, CURDATE(), CURTIME(), @awal, @akhir)
            """,
            new() { ["user"] = userId, ["komputer"] = workstation, ["noForm"] = work.Parameters["noForm"], ["tanggal"] = date, ["tipe"] = type, ["awal"] = before, ["akhir"] = after });

    private static string Text(object value) => value is DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    private static decimal Number(object value) => value is DBNull || Text(value) == "" ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
    private static DateTime Date(object value) => Convert.ToDateTime(value, CultureInfo.InvariantCulture).Date;
    private static bool Flag(object value) => Text(value) is "1" or "True";
    private static decimal Money(decimal value) => Math.Round(value, 0, MidpointRounding.AwayFromZero);

    private static void Require(bool ok, string message)
    {
        if (!ok) throw new PurchaseRejectedException(message);
    }
}

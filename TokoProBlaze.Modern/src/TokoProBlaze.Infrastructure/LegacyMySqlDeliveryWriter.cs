using System.Globalization;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

/// <summary>Baris dari pesanan, dari faktur "kirim nanti" (<c>Faktur</c>), atau tanpa pesanan: <c>Pesanan</c> kosong, barang dan satuannya diisi.</summary>
public sealed record DeliveryDraftItem(string Pesanan, int PesananItem, decimal Qty, string? KodeBarang = null, string? Satuan = null,
    string? Faktur = null, int FakturItem = 0, string NoPacking = "");

/// <summary>
/// Pengiriman barang. Dari pesanan, harga, diskon, pajak dan kepalanya mengikuti pesanan. Tanpa pesanan, salesman, jasa kirim
/// dan pajak diisi di layar, sedangkan harga mengikuti daftar harga pelanggan. Salesman, jasa kirim dan alamat tujuan boleh
/// diganti di semua cara; kalau kosong, mengikuti pesanan, faktur atau pelanggannya.
/// </summary>
public sealed record DeliveryDraft(
    string NoForm, DateTime TglForm, string KodePelanggan, string KodeGudang, string Catatan, List<DeliveryDraftItem> Items,
    string? KodeSalesman = null, string? KodeJasaKirim = null, string? KodePajak = null, string? Alamat = null, decimal BiayaKirim = 0);

public sealed record StoredDelivery(DeliveryDraft Draft, int Versi);
public sealed record DeliveryRow(string NoForm, DateTime TglForm, string Pelanggan, string Salesman, string Gudang, string Pesanan, string Qty, decimal Total);

/// <summary>Baris pesanan yang masih bisa dikirim.</summary>
public sealed record DeliveryOrderLine(
    string Pesanan, DateTime TglPesanan, int PesananItem, string KodeBarang, string Nama, decimal Dipesan, decimal Sisa, string Satuan);

/// <summary>
/// Menyimpan pengiriman barang ke database legacy, meniru <c>SIMPAN</c> di frmKirimBarang.vb,
/// lihat docs/input-kirim-barang.md. Stok berkurang; jurnal tidak dibuat.
/// </summary>
public sealed class LegacyMySqlDeliveryWriter(string connectionString)
{
    private const string ChangedByOther = "Pengiriman ini sudah diubah user lain. Buka ulang lalu ulangi.";

    private sealed record Line(
        DeliveryDraftItem Draft, string KodeBarang, string Name, string Satuan, bool Stock, decimal QtyK, decimal Factor,
        decimal Harga, string Diskon, decimal DiskonRp, bool Taxed, Dictionary<string, object> Order,
        decimal DiskonJumlah = 0);

    /// <summary>Usulan nomor "KJ/yy/MM/000001" seperti TokoPro desktop; TipeForm di tabel lain tetap 'KB'.</summary>
    public async Task<string> NextNumberAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var prefix = "KJ/" + date.ToString("yy/MM/", CultureInfo.InvariantCulture);
        await using var work = await Work.OpenAsync(connectionString, prefix, cancellationToken);
        var row = await work.Row("SELECT IFNULL(MAX(CAST(SUBSTRING(NoForm, 10) AS UNSIGNED)), 0) N FROM tbkirimbarang WHERE NoForm LIKE CONCAT(@noForm,'%')");
        return prefix + (Number(row!["N"]) + 1).ToString("000000", CultureInfo.InvariantCulture);
    }

    public async Task<List<DeliveryRow>> ListAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows("""
            SELECT h.NoForm, h.TglForm, IFNULL(c.Nama,'') Pelanggan, IFNULL(h.KodeSalesman,'') Salesman, IFNULL(h.KodeGudang,'') Gudang,
              IFNULL(NULLIF(TRIM(h.MemprosesPO),''), IFNULL(h.MemprosesFJ,'')) Pesanan, IFNULL(h.TotalQty,'') Qty, h.TotalNET
            FROM tbkirimbarang h LEFT JOIN tbpelanggan c ON c.Kode=h.KodePelanggan
            WHERE h.TglForm BETWEEN @dari AND @sampai ORDER BY h.TglForm DESC, h.NoForm DESC
            """, new() { ["dari"] = from.Date, ["sampai"] = to.Date });
        return rows.Select(r => new DeliveryRow(Text(r["NoForm"]), Date(r["TglForm"]), Text(r["Pelanggan"]), Text(r["Salesman"]), Text(r["Gudang"]),
            Text(r["Pesanan"]).Trim().TrimEnd(';'), Text(r["Qty"]), Number(r["TotalNET"]))).ToList();
    }

    /// <summary>Baris pesanan pelanggan yang belum terpenuhi. Saat ubah, qty pengiriman ini ikut dihitung sebagai sisa.</summary>
    public async Task<List<DeliveryOrderLine>> OpenLinesAsync(string customer, string noForm, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var rows = await work.Rows("""
            SELECT * FROM (
              SELECT p.NoForm, p.TglForm, i.NoItem, i.KodeBarang, i.NamaBarang, i.Qty, i.Satuan,
                (i.QtyK-i.QtyTerprosesK+(SELECT IFNULL(SUM(t.QtyK),0) FROM tbkirimbarang_item t
                   WHERE t.NoForm=@noForm AND t.PJ_Terproses=i.NoForm AND t.PJ_NoItem=i.NoItem))*i.Qty/i.QtyK Sisa
              FROM tbpesanjual p JOIN tbpesanjual_item i ON i.NoForm=p.NoForm
              WHERE p.KodePelanggan=@pelanggan AND p.Status IN ('A','U','P') AND i.KodePaket IS NULL
                -- pesanan yang sudah tertutup oleh pengiriman ini tetap tampil saat diubah
                AND (p.bClosed='0' OR EXISTS(SELECT 1 FROM tbkirimbarang_item u
                  WHERE u.NoForm=@noForm AND u.PJ_Terproses=p.NoForm))) x
            WHERE Sisa>0 ORDER BY TglForm DESC, NoForm DESC, NoItem
            """, new() { ["pelanggan"] = customer, ["noForm"] = noForm });
        return rows.Select(r => new DeliveryOrderLine(Text(r["NoForm"]), Date(r["TglForm"]), (int)Number(r["NoItem"]),
            Text(r["KodeBarang"]), Text(r["NamaBarang"]), Number(r["Qty"]), Number(r["Sisa"]), Text(r["Satuan"]))).ToList();
    }

    /// <summary>Baris faktur "kirim nanti" yang belum terkirim semua. <c>Pesanan</c> berisi nomor fakturnya.</summary>
    public async Task<List<DeliveryOrderLine>> OpenInvoiceLinesAsync(string customer, string noForm, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var rows = await work.Rows("""
            SELECT * FROM (
              SELECT f.NoForm, f.TglForm, i.NoItem, i.KodeBarang, i.NamaBarang, i.Qty, i.Satuan,
                (i.QtyK-i.QtyTerkirimK+(SELECT IFNULL(SUM(t.QtyK),0) FROM tbkirimbarang_item t
                   WHERE t.NoForm=@noForm AND t.FJ_Terproses=i.NoForm AND t.FJ_NoItem=i.NoItem))*i.Qty/i.QtyK Sisa
              FROM tbfakturjual f JOIN tbfakturjual_item i ON i.NoForm=f.NoForm
              WHERE f.KodePelanggan=@pelanggan AND f.TipeForm='FJ' AND f.TipeKirim='L' AND IFNULL(i.KodePaket,'')=''
                AND f.bInclusive<>'1' AND IFNULL(f.Diskon2,'')='' AND f.TotalDiskon2=0
                AND (f.StatusKirim<>'P' OR EXISTS(SELECT 1 FROM tbkirimbarang_item u WHERE u.NoForm=@noForm AND u.FJ_Terproses=f.NoForm))) x
            WHERE Sisa>0 ORDER BY TglForm DESC, NoForm DESC, NoItem
            """, new() { ["pelanggan"] = customer, ["noForm"] = noForm });
        return rows.Select(r => new DeliveryOrderLine(Text(r["NoForm"]), Date(r["TglForm"]), (int)Number(r["NoItem"]),
            Text(r["KodeBarang"]), Text(r["NamaBarang"]), Number(r["Qty"]), Number(r["Sisa"]), Text(r["Satuan"]))).ToList();
    }

    /// <summary>Membaca pengiriman untuk diubah atau dihapus; ditolak kalau tidak boleh.</summary>
    public async Task<StoredDelivery> LoadAsync(string noForm, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, versi) = await ReadEditableAsync(work);
        var items = await work.Rows("SELECT PJ_Terproses, PJ_NoItem, Qty, KodeBarang, Satuan, FJ_Terproses, FJ_NoItem, NoPacking FROM tbkirimbarang_item WHERE NoForm=@noForm ORDER BY NoItem");
        return new StoredDelivery(new DeliveryDraft(
            noForm, Date(header["TglForm"]), Text(header["KodePelanggan"]), Text(header["KodeGudang"]), Text(header["Catatan"]),
            items.Select(i => new DeliveryDraftItem(Text(i["PJ_Terproses"]), (int)Number(i["PJ_NoItem"]), Number(i["Qty"]),
                Text(i["KodeBarang"]), Text(i["Satuan"]), Nullable(i["FJ_Terproses"]), (int)Number(i["FJ_NoItem"]), Text(i["NoPacking"]))).ToList(),
            Nullable(header["KodeSalesman"]), Nullable(header["KodeJasaKirim"]), Nullable(header["KodePajak"]), Nullable(header["AlamatTujuan"]), Number(header["BiayaKirim"])), versi);
    }

    /// <param name="approver">User yang sudah diverifikasi berhak meloloskan piutang jatuh tempo atau lewat limit.</param>
    public Task SaveAsync(DeliveryDraft draft, string userId, string workstation, string? approver = null, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, approver, null, cancellationToken);

    public Task UpdateAsync(DeliveryDraft draft, int versi, string userId, string workstation, string? approver = null, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, approver, versi, cancellationToken);

    private async Task WriteAsync(DeliveryDraft draft, string userId, string workstation, string? approver, int? versi, CancellationToken cancellationToken)
    {
        try
        {
            await using var work = await Work.OpenAsync(connectionString, draft.NoForm, cancellationToken);
            await RunAsync(work, draft, userId, workstation, approver, versi);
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
        var company = await ReadCompanyAsync(work);
        var date = Date(header["TglForm"]);
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, date);

        var log = $"{await SummaryAsync(work, header)}";
        // TokoPro hanya mencatat rincian barang yang dihapus kalau aplikasi SalesPro dipakai.
        if (((int)Number((await work.Row("SELECT bPakaiSalesPro N FROM tbumum LIMIT 1"))!["N"]) & 1) == 1)
        {
            var items = await work.Row(
                "SELECT CONCAT('<item>',GROUP_CONCAT(CONCAT(KodeBarang,'=',Qty+'',' ',Satuan) SEPARATOR ';'),'</item>') item FROM tbkirimbarang_item WHERE NoForm=@noForm");
            log += "|" + Text(items!["item"]);
        }

        var orderLines = await ReadOrderLinesAsync(work);
        var invoiceLines = await ReadInvoiceItemsAsync(work);
        await ReturnStockAsync(work);
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('KB/',@noForm)");
        await work.Run("DELETE FROM tbkirimbarang WHERE NoForm=@noForm");
        await RefreshOrdersAsync(work, company, orderLines);
        await RefreshInvoicesAsync(work, company, invoiceLines);
        await work.Run("UPDATE tbumum SET TglReposting=@tgl WHERE TglReposting>@tgl", new() { ["tgl"] = date });
        // Versi negatif menandai pengiriman yang sudah dihapus.
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('KB', @noForm, -1) ON DUPLICATE KEY UPDATE Versi=-(ABS(Versi)+1)");
        await LogAsync(work, userId, workstation, "HAPUS", date, log, "");
        await work.CommitAsync();
    }

    /// <summary>
    /// Pengiriman yang sudah difaktur, diretur atau dibuatkan surat jalan ditolak seperti di TokoPro lama.
    /// Pengiriman dengan fitur yang belum didukung juga ditolak, supaya isinya tidak hilang.
    /// </summary>
    private static async Task<(Dictionary<string, object> Header, int Versi)> ReadEditableAsync(Work work)
    {
        var header = await work.Row("SELECT * FROM tbkirimbarang WHERE NoForm=@noForm FOR UPDATE")
            ?? throw new PurchaseRejectedException("Pengiriman tidak ditemukan.");

        foreach (var (sql, used) in new[]
        {
            ("SELECT NoForm FROM tbfakturjual_item WHERE KB_Terproses=@noForm LIMIT 1", "Faktur Penjualan"),
            ("SELECT NoForm FROM tbreturjual WHERE KB_Teretur=@noForm LIMIT 1", "Retur Penjualan"),
        })
        {
            if (await work.Row(sql) is { } row) throw new PurchaseRejectedException($"Pengiriman sudah dipakai {used} {Text(row["NoForm"])}.");
        }

        Require(Text(header["SJ_NoForm"]) == "", $"Pengiriman sudah dipakai Surat Jalan {Text(header["SJ_NoForm"])}.");

        var company = await ReadCompanyAsync(work);
        var plain = Text(header["TipePilih"]) is "PJ" or "FJ" or "" && Text(header["KodeMU"]) == Text(company["KodeMU"]) && !Flag(header["bInclusive"])
            && Text(header["NoPrefix"]) == "" && Text(header["Diskon2"]) == "" && Number(header["TotalDiskon2"]) == 0;
        Require(plain && await work.Row("""
            SELECT NoItem FROM tbkirimbarang_item WHERE NoForm=@noForm AND ((PJ_Terproses IS NULL)<>(SELECT IFNULL(TipePilih,'')<>'PJ' FROM tbkirimbarang WHERE NoForm=@noForm)
              OR (FJ_Terproses IS NULL)<>(SELECT IFNULL(TipePilih,'')<>'FJ' FROM tbkirimbarang WHERE NoForm=@noForm)
              OR KodePaket IS NOT NULL OR IFNULL(CatatanItem,'')<>''
              OR KodeGudang<>(SELECT KodeGudang FROM tbkirimbarang WHERE NoForm=@noForm)) LIMIT 1
            """) is null,
            "Pengiriman ini memakai fitur yang belum didukung; ubah atau hapus lewat TokoPro lama.");

        var version = await work.Row("SELECT Versi FROM tbversiform WHERE TipeForm='KB' AND NoForm=@noForm");
        return (header, version is null ? 0 : (int)Number(version["Versi"]));
    }

    private static async Task RunAsync(Work work, DeliveryDraft draft, string userId, string workstation, string? approver, int? versi)
    {
        var edit = versi is not null;
        Dictionary<string, object>? before = null;
        var beforeLog = "";
        if (edit)
        {
            (before, var stored) = await ReadEditableAsync(work);
            Require(stored == versi, ChangedByOther);
            beforeLog = $"{draft.NoForm} [{Day(Date(before["TglForm"]))}]|{await SummaryAsync(work, before)}";
        }

        var company = await ReadCompanyAsync(work);
        var settings = Text(company["SettingLain"]);
        var date = draft.TglForm.Date;
        Require(draft.BiayaKirim >= 0, "Biaya kirim tidak boleh minus.");
        if (before is not null) await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, Date(before["TglForm"]));
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, date);

        Require(!string.IsNullOrWhiteSpace(draft.NoForm), "No Form belum diisi.");
        Require(draft.Items.Count > 0, "Barang belum diisi.");
        var invoiced = draft.Items.Any(i => i.Faktur is not null);
        Require(!invoiced || draft.Items.All(i => i.Faktur is not null && i.Pesanan == ""), "Barang dari faktur tidak bisa dicampur dengan barang lain.");
        var manual = !invoiced && draft.Items.All(i => i.Pesanan == "");
        Require(invoiced || manual || draft.Items.All(i => i.Pesanan != ""), "Barang tanpa pesanan tidak bisa dicampur dengan barang dari pesanan.");
        Require(manual || draft.Items.Select(i => (i.Pesanan, i.PesananItem, i.Faktur, i.FakturItem)).Distinct().Count() == draft.Items.Count,
            "Baris yang sama terisi dua kali.");
        Require(edit || await work.Row("SELECT NoForm FROM tbkirimbarang WHERE NoForm=@noForm") is null, $"No Form '{draft.NoForm}' sudah digunakan.");
        var customer = await work.Row("SELECT Alamat, Kota, Telp, NoHP, bNonAktif, KodeHargaJual, bInclusive, Diskon FROM tbpelanggan WHERE Kode=@kode", new() { ["kode"] = draft.KodePelanggan })
            ?? throw new PurchaseRejectedException("Pelanggan belum diisi.");
        Require(edit || !Flag(customer["bNonAktif"]), "Pelanggan ini sudah non-aktif.");
        Require(await work.Row("SELECT Kode FROM tbgudang WHERE Kode=@kode", new() { ["kode"] = draft.KodeGudang }) is not null, "Gudang belum diisi.");

        var lines = manual ? await ReadManualLinesAsync(work, company, draft, customer, edit)
            : invoiced ? await ReadInvoiceLinesAsync(work, draft) : [];
        foreach (var item in manual || invoiced ? [] : draft.Items)
        {
            var row = await work.Row("""
                SELECT i.KodeBarang, i.HargaSatuan, IFNULL(i.DiskonRp,0) DiskonRp, IFNULL(i.DiskonRp2,0) DiskonRp2, IFNULL(i.Diskon,'') Diskon,
                  i.Satuan, i.Qty, i.QtyK, i.bPajak, p.KodePelanggan, p.KodePajak, p.bInclusive, p.KodeMU, p.TotalDiskon2, p.Status, p.bClosed,
                  p.KodeSalesman, p.KodeJasaKirim, p.KodeSB, p.AlamatTujuan, IFNULL(p.NoPO,p.NoForm) NoPO, b.Nama, b.KodeTipeBarang, b.bSerialNumber
                FROM tbpesanjual_item i JOIN tbpesanjual p ON p.NoForm=i.NoForm JOIN tbbarang b ON b.Kode=i.KodeBarang
                WHERE i.NoForm=@pesanan AND i.NoItem=@baris AND i.KodePaket IS NULL
                """, new() { ["pesanan"] = item.Pesanan, ["baris"] = item.PesananItem })
                ?? throw new PurchaseRejectedException($"Pesanan '{item.Pesanan}' sudah diubah. Ambil ulang barangnya.");
            var name = Text(row["Nama"]);
            var type = Text(row["KodeTipeBarang"]);
            Require(Text(row["KodePelanggan"]) == draft.KodePelanggan, $"Pesanan '{item.Pesanan}' milik pelanggan lain.");
            // Saat ubah, pesanan yang tertutup oleh pengiriman ini masih boleh dipakai.
            Require(Text(row["Status"]) is "A" or "U" or "P" && (edit || !Flag(row["bClosed"])), $"Pesanan '{item.Pesanan}' sudah ditutup.");
            Require(!Flag(row["bInclusive"]) && Text(row["KodeMU"]) == Text(company["KodeMU"]) && Number(row["TotalDiskon2"]) == 0,
                $"Pesanan '{item.Pesanan}' memakai harga termasuk pajak atau diskon pesanan; kirim lewat TokoPro lama.");
            Require(type is "BRG" or "NON" or "JAS", $"Tipe barang '{type}' belum didukung.");
            Require(!Flag(row["bSerialNumber"]), $"'{name}' memakai nomor seri; belum didukung.");
            Require(item.Qty > 0, "Qty belum diisi.");
            var factor = Number(row["QtyK"]) / Number(row["Qty"]);
            var discount = Number(row["DiskonRp"]);
            lines.Add(new Line(item, Text(row["KodeBarang"]), name, Text(row["Satuan"]), type == "BRG", item.Qty * factor, factor,
                Number(row["HargaSatuan"]), Text(row["Diskon"]), discount, Flag(row["bPajak"]), row, Number(row["DiskonRp2"])));
        }

        foreach (var line in lines)
        {
            Require(line.DiskonJumlah >= 0 && line.DiskonJumlah <= line.Draft.Qty * (line.Harga - line.DiskonRp), $"Diskon jumlah '{line.Name}' melebihi jumlah barisnya.");
        }

        // Kepala pengiriman mengikuti pesanan pertama (tanpa pesanan: isian layar).
        var first = lines[0].Order;
        var kodePajak = Text(first["KodePajak"]) == "" ? null : Text(first["KodePajak"]);
        Require(lines.All(l => Text(l.Order["KodePajak"]) == Text(first["KodePajak"])), "Pesanan dengan kode pajak berbeda tidak bisa dikirim sekaligus.");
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

        var orderLines = edit ? await ReadOrderLinesAsync(work) : [];
        var invoiceLines = edit ? await ReadInvoiceItemsAsync(work) : [];
        if (edit)
        {
            await ReturnStockAsync(work);
            await work.Run("DELETE FROM tbkirimbarang_item WHERE NoForm=@noForm");
        }

        // Stok tidak dibiarkan minus. Stok dari pesanan diperiksa terhadap stok fisik (Qty), tanpa pesanan terhadap QtyReady.
        foreach (var group in lines.Where(l => l.Stock).GroupBy(l => l.KodeBarang))
        {
            var stock = await work.Row("SELECT COUNT(*) N, IFNULL(SUM(Qty),0) Qty, IFNULL(SUM(QtyReady),0) QtyReady FROM tbqty WHERE KodeBarang=@barang AND KodeGudang=@gudang",
                new() { ["barang"] = group.Key, ["gudang"] = draft.KodeGudang });
            Require(Number(stock!["N"]) > 0, $"'{group.First().Name}' belum terdaftar di gudang ini.");
            var available = Number(stock[manual ? "QtyReady" : "Qty"]);
            Require(group.Sum(l => l.QtyK) <= available, $"Stok '{group.First().Name}' tidak cukup (tersedia {available:0.##}).");
        }

        var subTotal = lines.Sum(l => l.Draft.Qty * (l.Harga - l.DiskonRp) - l.DiskonJumlah);
        var taxed = lines[0].Taxed && kodePajak is not null;
        var dpp = kodePajak is null ? 0 : taxed ? Math.Round(subTotal * factorTax) : Math.Round(subTotal);
        var taxTotal = taxed ? Money(subTotal * percent * factorTax / 100) : 0;
        var total = subTotal + taxTotal;

        var permits = 0;
        // Dari faktur, piutangnya sudah diperiksa waktu faktur dibuat.
        // Seperti TokoPro lama: saat ubah, piutang hanya diperiksa lagi kalau pelanggan atau totalnya berubah.
        if (!invoiced && (before is null || Text(before["KodePelanggan"]) != draft.KodePelanggan || Number(before["TotalNET"]) != total))
        {
            var approvals = new List<string>();
            void Check(string? message, string mode)
            {
                if (message is null) return;
                if (mode == "4") throw new PurchaseRejectedException(message);
                if (mode == "2") approvals.Add(message);
            }

            Check(await LegacyMySqlSalesWriter.OverdueWarningAsync(work, draft.KodePelanggan, date, draft.NoForm),
                LegacyMySqlSalesWriter.Setting(settings, "BilaOverduePiutang"));
            Check(await LegacyMySqlSalesWriter.OverLimitWarningAsync(work, company, settings, draft.KodePelanggan, draft.NoForm, total),
                Text(company["iTransaksi_BilaOverlimitPiutang"]));
            Require(approvals.Count == 0 || approver is not null,
                $"{string.Join(" | ", approvals)}. Isi password user yang berhak, lalu simpan lagi.");
            permits = approvals.Count;
        }

        // Isian layar menang atas pesanan atau faktur. Kode yang berbeda dari sumbernya harus terdaftar.
        var salesmanCode = draft.KodeSalesman ?? Text(first["KodeSalesman"]);
        var courierCode = draft.KodeJasaKirim ?? Text(first["KodeJasaKirim"]);
        if (salesmanCode != Text(first["KodeSalesman"]))
            Require(await work.Row("SELECT Kode FROM tbsalesman WHERE Kode=@kode", new() { ["kode"] = salesmanCode }) is not null,
                "Salesman tidak ditemukan.");
        if (courierCode != Text(first["KodeJasaKirim"]))
            Require(await work.Row("SELECT Kode FROM tbjasakirim WHERE Kode=@kode", new() { ["kode"] = courierCode }) is not null,
                "Jasa kirim tidak ditemukan.");

        // Alamat kosong mengikuti pesanan atau faktur, lalu data pelanggan. Saat ubah, layar mengirim alamat tersimpan.
        var typed = draft.Alamat?.ReplaceLineEndings("\r\n").Trim();
        var address = !string.IsNullOrEmpty(typed) ? typed
            : Text(first["AlamatTujuan"]) != "" ? Text(first["AlamatTujuan"])
            : string.Join("\r\n", Text(customer["Alamat"]), Text(customer["Kota"]),
                Text(customer["Telp"]) + (Text(customer["Telp"]) + Text(customer["NoHP"]) != "" ? " / " : "") + Text(customer["NoHP"]));
        var header = new Dictionary<string, object?>(work.Parameters)
        {
            ["tgl"] = date, ["sb"] = Nullable(first["KodeSB"]), ["pelanggan"] = draft.KodePelanggan, ["alamat"] = address,
            ["sales"] = Nullable(salesmanCode), ["gudangKirim"] = draft.KodeGudang, ["jasa"] = Nullable(courierCode),
            ["mataUang"] = company["KodeMU"], ["sub"] = subTotal, ["pajak"] = kodePajak, ["persen"] = percentText, ["dpp"] = dpp,
            ["totalPajak"] = taxTotal, ["total"] = total, ["catatan"] = draft.Catatan, ["biaya"] = draft.BiayaKirim,
            ["memprosesFj"] = string.Join(" ", draft.Items.Where(i => i.Faktur is not null).Select(i => i.Faktur + ";").Distinct()),
            ["memprosesPo"] = manual || invoiced ? "" : string.Join(" ", lines.Select(l => Text(l.Order["NoPO"])).Distinct().Select(po => po + ";")),
            ["tipePilih"] = manual ? "" : invoiced ? "FJ" : "PJ",
        };
        if (!edit)
        {
            await work.Run("INSERT INTO tbkirimbarang (NoForm, TglForm, bCetak, SJ_NoForm) VALUES (@noForm, @tgl, '0', NULL)", header);
        }

        await work.Run("""
            UPDATE tbkirimbarang SET TglForm=@tgl, NoPrefix='', KodeSB=@sb, KodePelanggan=@pelanggan, AlamatTujuan=@alamat,
              KodeSalesman=@sales, KodeGudang=@gudangKirim, KodeJasaKirim=@jasa, BiayaKirim=@biaya, KodeMU=@mataUang, KursMU=1, KursInfo='',
              SubTotal=@sub, Diskon2='', TotalDiskon2=0, KodePajak=@pajak, PersenPajak=@persen, bInclusive='0', DPP=@dpp,
              TotalPajak=@totalPajak, TotalNET=@total, TotalJenis='', TotalQty='', Catatan=@catatan, TipePilih=@tipePilih,
              MemprosesPO=@memprosesPo, MemprosesFJ=@memprosesFj
            WHERE NoForm=@noForm
            """, header);

        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            var gross = line.Draft.Qty * (line.Harga - line.DiskonRp);
            var afterAmount = gross - line.DiskonJumlah;
            var net = Money(line.Taxed ? afterAmount * (100 + percent * factorTax) / 100 : afterAmount);
            await work.Run("""
                INSERT INTO tbkirimbarang_item (NoForm, NoItem, NoPacking, KodeGudang, KodeBarang, KodeInput, NamaBarang, Qty, Satuan,
                  HargaSatuan, Diskon, DiskonRp, bPajak, JumlahHarga, DiskonRp2, JumlahHargaNET, NETDiskonItem, NETDiskonFaktur,
                  QtyK, QtyReturK, HargaSatuanK, PJ_Terproses, PJ_NoItem, FJ_Terproses, FJ_NoItem, CatatanItem, KodePaket, QtyR, QtyT, KodeAset)
                VALUES (@noForm, @no, @packing, @gudang, @barang, @barang, @nama, @qty, @satuan, @harga, @diskon, @diskonRp, @kena,
                  @jumlah, @diskonJumlah, @net, 0, 0, @qtyK, 0, @hargaK, @pesanan, @baris, @faktur, @barisFaktur, '', NULL, @gerakPesan, @gerak, NULL)
                """,
                new()
                {
                    ["noForm"] = draft.NoForm, ["no"] = i + 1, ["packing"] = line.Draft.NoPacking.Trim(), ["gudang"] = draft.KodeGudang, ["barang"] = line.KodeBarang, ["nama"] = line.Name,
                    ["qty"] = line.Draft.Qty, ["satuan"] = line.Satuan, ["harga"] = line.Harga, ["diskon"] = line.Diskon,
                    ["diskonRp"] = line.DiskonRp, ["diskonJumlah"] = line.DiskonJumlah, ["kena"] = line.Taxed ? "1" : "0", ["jumlah"] = gross, ["net"] = net, ["qtyK"] = line.QtyK,
                    ["hargaK"] = line.Harga / line.Factor, ["pesanan"] = manual || invoiced ? null : line.Draft.Pesanan, ["baris"] = manual || invoiced ? 0 : line.Draft.PesananItem,
                    ["faktur"] = line.Draft.Faktur, ["barisFaktur"] = line.Draft.Faktur is null ? 0 : line.Draft.FakturItem,
                    // Stok faktur "kirim nanti" sudah dipesan (QtyReady), jadi hanya fisiknya yang berkurang.
                    ["gerakPesan"] = line.Stock && !invoiced ? -line.QtyK : 0,
                    ["gerak"] = line.Stock ? -line.QtyK : 0,
                });
        }

        // QtyT dan QtyR bernilai minus, jadi dijumlahkan.
        await work.Run("""
            UPDATE tbqty, (SELECT KodeGudang, KodeBarang, IFNULL(SUM(QtyT),0) QtyT, IFNULL(SUM(QtyR),0) QtyR FROM tbkirimbarang_item WHERE NoForm=@noForm GROUP BY KodeGudang, KodeBarang) t1
            SET tbqty.Qty=tbqty.Qty+t1.QtyT, tbqty.QtyReady=tbqty.QtyReady+t1.QtyR
            WHERE tbqty.KodeGudang=t1.KodeGudang AND tbqty.KodeBarang=t1.KodeBarang
            """);
        await work.Run("""
            UPDATE tbkirimbarang SET
              TotalQty=(SELECT GROUP_CONCAT(QtySat SEPARATOR ', ') FROM
                         (SELECT CONCAT(SUM(tbitem.Qty)+'',' ',tbitem.Satuan) AS QtySat FROM tbkirimbarang_item AS tbitem WHERE tbitem.NoForm=@noForm GROUP BY tbitem.Satuan) AS tb1),
              TotalJenis=(SELECT IFNULL(COUNT(DISTINCT(tbitem.KodeBarang)),0) FROM tbkirimbarang_item AS tbitem WHERE tbitem.NoForm=@noForm)
            WHERE NoForm=@noForm
            """);
        await work.Run("""
            UPDATE tbkirimbarang AS tbt, tbkirimbarang_item AS tbitem
            SET tbitem.NETDiskonItem=(tbitem.DiskonRp*tbitem.Qty)+tbitem.DiskonRp2,
                tbitem.NETDiskonFaktur=IF(tbt.SubTotal=0,0,(tbitem.JumlahHarga-tbitem.DiskonRp2)*tbt.TotalDiskon2/tbt.SubTotal)
            WHERE tbt.NoForm=@noForm AND tbt.NoForm=tbitem.NoForm
            """);

        orderLines.UnionWith(draft.Items.Where(i => i.Pesanan != "").Select(i => (i.Pesanan, i.PesananItem)));
        await RefreshOrdersAsync(work, company, orderLines);
        invoiceLines.UnionWith(draft.Items.Where(i => i.Faktur is not null).Select(i => (i.Faktur!, i.FakturItem)));
        await RefreshInvoicesAsync(work, company, invoiceLines);

        if (edit)
        {
            // Ubah membatalkan status sudah diperiksa.
            await work.Run("DELETE FROM tblog WHERE TipeLog='PERIKSA' AND TipeForm='KB' AND NoForm=@noForm");
            await work.Run("DELETE FROM tbperiksa WHERE NoFormKB=@noForm");
        }

        await work.Run("UPDATE tbumum SET TglReposting=@tgl WHERE TglReposting>@tgl", new() { ["tgl"] = date });
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('KB/',@noForm)");
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('KB', @noForm, 1) ON DUPLICATE KEY UPDATE Versi=ABS(Versi)+1");

        for (var n = 0; n < permits; n++)
        {
            await work.Run(
                "INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir) VALUES (@user, @komputer, '', '', 'PERMIT', CURDATE(), CURTIME(), @awal, '')",
                new() { ["user"] = userId, ["komputer"] = workstation, ["awal"] = $"LAINNYA: Password dari {approver}" });
        }

        var saved = await work.Row("SELECT KodePelanggan, KodeSalesman, TotalQty, TotalJenis FROM tbkirimbarang WHERE NoForm=@noForm");
        var summary = await SummaryAsync(work, saved!);
        if (edit) await LogAsync(work, userId, workstation, "UBAH", date, beforeLog, $"{draft.NoForm} [{Day(date)}]|{summary}");
        else await LogAsync(work, userId, workstation, "BARU", date, summary, "");
    }

    /// <summary>
    /// Baris tanpa pesanan: harga dan diskon menurut kode harga pelanggan, pajak menurut barang. Saat ubah, baris yang
    /// barang dan satuannya sudah tersimpan mempertahankan harga lamanya.
    /// </summary>
    private static async Task<List<Line>> ReadManualLinesAsync(
        Work work, Dictionary<string, object> company, DeliveryDraft draft, Dictionary<string, object> customer, bool edit)
    {
        Require(!Flag(customer["bInclusive"]) && Text(customer["Diskon"]) is "" or "0",
            "Pelanggan ini memakai harga termasuk pajak atau diskon faktur; kirim lewat TokoPro lama.");
        var salesman = draft.KodeSalesman ?? "";
        Require(salesman != "" || !Flag(company["bJual_HarusInputSalesman"]), "Salesman belum diisi.");
        Require(salesman == "" || await work.Row("SELECT Kode FROM tbsalesman WHERE Kode=@kode", new() { ["kode"] = salesman }) is not null,
            "Salesman tidak ditemukan.");
        var head = new Dictionary<string, object>
        {
            ["KodePajak"] = draft.KodePajak ?? "", ["KodeSB"] = DBNull.Value, ["KodeSalesman"] = salesman,
            ["KodeJasaKirim"] = draft.KodeJasaKirim ?? "", ["AlamatTujuan"] = "", ["NoPO"] = "",
        };
        var stored = edit
            ? await work.Rows("SELECT KodeBarang, Satuan, HargaSatuan, IFNULL(Diskon,'') Diskon, IFNULL(DiskonRp,0) DiskonRp, bPajak, IFNULL(DiskonRp2,0) DiskonRp2 FROM tbkirimbarang_item WHERE NoForm=@noForm")
            : [];

        var lines = new List<Line>();
        foreach (var item in draft.Items)
        {
            var row = await work.Row(
                "SELECT Nama, KodeTipeBarang, bPajakJual, bSerialNumber, Satuan1, Satuan2, Satuan3, Satuan4, QtyBagi1, QtyBagi2, QtyBagi3 FROM tbbarang WHERE Kode=@kode",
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
            decimal[] factors = [Number(row["QtyBagi1"]), Number(row["QtyBagi2"]), Number(row["QtyBagi3"]), 1];
            var factor = factors[unit] == 0 ? 1 : factors[unit];

            decimal price = 0, discountAmount = 0, lineDiscount = 0;
            var discount = "";
            var taxed = Flag(row["bPajakJual"]);
            var old = stored.FirstOrDefault(o => Text(o["KodeBarang"]) == item.KodeBarang && Text(o["Satuan"]).Equals(units[unit], StringComparison.OrdinalIgnoreCase));
            if (old is not null)
            {
                (price, discount, discountAmount, taxed) = (Number(old["HargaSatuan"]), Text(old["Diskon"]), Number(old["DiskonRp"]), Flag(old["bPajak"]));
                lineDiscount = Number(old["DiskonRp2"]);
            }
            else if (await work.Row(
                $"SELECT HargaSatuan{unit + 1} Harga, DiskonSatuan{unit + 1} Diskon, DiskonRp_Jual{unit + 1} DiskonRp FROM tbhargajual WHERE KodeBarang=@barang AND KodeHargaJual=@harga",
                new() { ["barang"] = item.KodeBarang, ["harga"] = Text(customer["KodeHargaJual"]) }) is { } list)
            {
                price = Number(list["Harga"]);
                discount = Text(list["Diskon"]) is "0" ? "" : Text(list["Diskon"]);
                discountAmount = discount != "" ? LegacyMySqlSalesWriter.DiscountAmount(price, discount) : Number(list["DiskonRp"]);
            }

            lines.Add(new Line(item, item.KodeBarang!, name, units[unit], type == "BRG", item.Qty * factor, factor,
                price, discount, discountAmount, taxed && draft.KodePajak is not null, head, lineDiscount));
        }

        return lines;
    }

    /// <summary>Baris dari faktur "kirim nanti": harga, diskon dan pajak mengikuti fakturnya.</summary>
    private static async Task<List<Line>> ReadInvoiceLinesAsync(Work work, DeliveryDraft draft)
    {
        var lines = new List<Line>();
        foreach (var item in draft.Items)
        {
            var row = await work.Row("""
                SELECT i.KodeBarang, i.HargaSatuan, IFNULL(i.DiskonRp,0) DiskonRp, IFNULL(i.Diskon,'') Diskon, IFNULL(i.DiscPromo,'') DiscPromo, IFNULL(i.DiskonRp2,0) DiskonRp2,
                  i.Satuan, i.Qty, i.QtyK, i.bPajak, f.KodePelanggan, i.KodeGudang, f.TglForm, f.KodePajak, f.TipeKirim, f.bInclusive,
                  f.Diskon2, f.TotalDiskon2, f.KodeSalesman, f.KodeJasaKirim, f.KodeSB, f.AlamatTujuan, b.Nama, b.KodeTipeBarang, b.bSerialNumber,
                  i.QtyK-i.QtyTerkirimK+(SELECT IFNULL(SUM(t.QtyK),0) FROM tbkirimbarang_item t
                    WHERE t.NoForm=@noForm AND t.FJ_Terproses=i.NoForm AND t.FJ_NoItem=i.NoItem) SisaK
                FROM tbfakturjual_item i JOIN tbfakturjual f ON f.NoForm=i.NoForm JOIN tbbarang b ON b.Kode=i.KodeBarang
                WHERE i.NoForm=@faktur AND i.NoItem=@baris AND f.TipeForm='FJ' AND IFNULL(i.KodePaket,'')=''
                """, new() { ["faktur"] = item.Faktur, ["baris"] = item.FakturItem, ["noForm"] = draft.NoForm })
                ?? throw new PurchaseRejectedException($"Faktur '{item.Faktur}' sudah diubah. Ambil ulang barangnya.");
            var name = Text(row["Nama"]);
            var type = Text(row["KodeTipeBarang"]);
            Require(Text(row["KodePelanggan"]) == draft.KodePelanggan, $"Faktur '{item.Faktur}' milik pelanggan lain.");
            Require(Text(row["TipeKirim"]) == "L" && !Flag(row["bInclusive"]) && Text(row["Diskon2"]) == "" && Number(row["TotalDiskon2"]) == 0,
                $"Faktur '{item.Faktur}' tidak bisa dikirim dari layar ini.");
            Require(Text(row["KodeGudang"]) == draft.KodeGudang, $"Barang dari faktur '{item.Faktur}' ada di {Text(row["KodeGudang"])}; kirim dari gudang itu.");
            Require(Date(row["TglForm"]) <= draft.TglForm.Date, $"Tanggal pengiriman sebelum tanggal faktur '{item.Faktur}'.");
            Require(type is "BRG" or "NON" or "JAS", $"Tipe barang '{type}' belum didukung.");
            Require(!Flag(row["bSerialNumber"]), $"'{name}' memakai nomor seri; belum didukung.");
            Require(item.Qty > 0, "Qty belum diisi.");
            var factor = Number(row["QtyK"]) / Number(row["Qty"]);
            Require(item.Qty * factor <= Number(row["SisaK"]), $"Qty '{name}' melebihi sisa faktur {item.Faktur}.");
            lines.Add(new Line(item, Text(row["KodeBarang"]), name, Text(row["Satuan"]), type == "BRG", item.Qty * factor, factor,
                Number(row["HargaSatuan"]), LegacySalesPromo.Strip(Text(row["Diskon"]), Text(row["DiscPromo"])), Number(row["DiskonRp"]),
                Flag(row["bPajak"]), row, Number(row["DiskonRp2"])));
        }

        return lines;
    }

    private static async Task<HashSet<(string NoForm, int NoItem)>> ReadInvoiceItemsAsync(Work work) =>
        (await work.Rows("SELECT FJ_Terproses, FJ_NoItem FROM tbkirimbarang_item WHERE NoForm=@noForm AND FJ_Terproses IS NOT NULL"))
            .Select(r => (Text(r["FJ_Terproses"]), (int)Number(r["FJ_NoItem"])))
            .ToHashSet();

    /// <summary>Qty terkirim per baris faktur "kirim nanti" (kirim barang + retur), lalu status kirimnya.</summary>
    private static async Task RefreshInvoicesAsync(Work work, Dictionary<string, object> company, HashSet<(string NoForm, int NoItem)> lines)
    {
        foreach (var (invoice, item) in lines)
        {
            var values = new Dictionary<string, object?> { ["faktur"] = invoice, ["baris"] = item, ["mulai"] = company["dtStartingPeriod"] };
            await work.Run("""
                UPDATE tbfakturjual f, tbfakturjual_item d SET d.QtyTerkirimK=
                  (SELECT IFNULL(SUM(i.QtyK),0) FROM tbkirimbarang t, tbkirimbarang_item i WHERE t.NoForm=i.NoForm AND t.TglForm>=@mulai AND i.FJ_Terproses=@faktur AND i.FJ_NoItem=@baris)+
                  (SELECT IFNULL(SUM(i.QtyK),0) FROM tbreturjual t, tbreturjual_item i WHERE t.NoForm=i.NoForm AND t.TglForm>=@mulai AND t.FJ_Teretur=@faktur AND i.FJKB_NoItem=@baris AND i.bFLCompleted='0')
                WHERE d.NoForm=@faktur AND d.NoItem=@baris AND d.KodePaket IS NULL AND f.NoForm=d.NoForm AND f.TipeKirim IN ('L','XL')
                """, values);
            await work.Run("UPDATE tbfakturjual_item SET bClosed=IF(QtyTerkirimK>=QtyK,1,0) WHERE NoForm=@faktur AND NoItem=@baris AND KodePaket IS NULL", values);
        }

        foreach (var invoice in lines.Select(l => l.NoForm).Distinct())
        {
            await work.Run("""
                UPDATE tbfakturjual SET StatusKirim=(SELECT IF(SUM(bClosed)=COUNT(NoItem),'P',IF(SUM(bClosed)=0,'A','U')) FROM tbfakturjual_item WHERE NoForm=@faktur)
                WHERE NoForm=@faktur
                """, new() { ["faktur"] = invoice });
        }
    }

    private static async Task<Dictionary<string, object>> ReadCompanyAsync(Work work)
    {
        var company = await LegacyMySqlSalesWriter.ReadCompanyAsync(work);
        // Database hasil pindah periode belum ditiru.
        Require(Text(company["PindahDB_Dari"]) == "", "Database hasil pindah periode belum didukung; simpan lewat TokoPro lama.");
        return company;
    }

    /// <summary>Qty terpenuhi per baris pesanan (kirim barang + faktur), lalu status pesanannya.</summary>
    private static async Task RefreshOrdersAsync(Work work, Dictionary<string, object> company, HashSet<(string NoForm, int NoItem)> lines)
    {
        foreach (var (order, item) in lines)
        {
            var values = new Dictionary<string, object?> { ["pesanan"] = order, ["baris"] = item, ["mulai"] = company["dtStartingPeriod"] };
            await work.Run("""
                UPDATE tbpesanjual_item SET QtyTerprosesK=
                  (SELECT IFNULL(SUM(i.QtyK),0) FROM tbkirimbarang t, tbkirimbarang_item i WHERE t.NoForm=i.NoForm AND t.TglForm>=@mulai AND i.PJ_Terproses=@pesanan AND i.PJ_NoItem=@baris)+
                  (SELECT IFNULL(SUM(i.QtyK),0) FROM tbfakturjual t, tbfakturjual_item i WHERE t.NoForm=i.NoForm AND t.TglForm>=@mulai AND i.PJ_Terproses=@pesanan AND i.PJ_NoItem=@baris)
                WHERE NoForm=@pesanan AND NoItem=@baris AND KodePaket IS NULL
                """, values);
            await work.Run("UPDATE tbpesanjual_item SET bClosed=IF(QtyTerprosesK>=QtyK,1,0) WHERE NoForm=@pesanan AND NoItem=@baris AND KodePaket IS NULL", values);
        }

        foreach (var order in lines.Select(l => l.NoForm).Distinct())
        {
            var values = new Dictionary<string, object?> { ["pesanan"] = order };
            await work.Run("""
                UPDATE tbpesanjual SET Status=(SELECT IF(SUM(bClosed)=COUNT(NoItem),'P',IF(SUM(QtyTerprosesK)=0,'A','U')) FROM tbpesanjual_item WHERE NoForm=@pesanan)
                WHERE NoForm=@pesanan AND Status<>'C' AND Status NOT LIKE 'X%'
                """, values);
            await work.Run("""
                UPDATE tbpesanjual SET Status=(SELECT IF(SUM(bClosed)=COUNT(NoItem),'XP',IF(SUM(QtyTerprosesK)=0,'XA','XU')) FROM tbpesanjual_item WHERE NoForm=@pesanan)
                WHERE NoForm=@pesanan AND Status<>'XC' AND Status LIKE 'X%'
                """, values);
        }
    }

    private static Task ReturnStockAsync(Work work) => work.Run("""
        UPDATE tbqty, (SELECT KodeGudang, KodeBarang, IFNULL(SUM(QtyT),0) QtyT, IFNULL(SUM(QtyR),0) QtyR FROM tbkirimbarang_item WHERE NoForm=@noForm GROUP BY KodeGudang, KodeBarang) t1
        SET tbqty.Qty=tbqty.Qty-t1.QtyT, tbqty.QtyReady=tbqty.QtyReady-t1.QtyR
        WHERE tbqty.KodeGudang=t1.KodeGudang AND tbqty.KodeBarang=t1.KodeBarang
        """);

    private static async Task<HashSet<(string NoForm, int NoItem)>> ReadOrderLinesAsync(Work work) =>
        (await work.Rows("SELECT PJ_Terproses, PJ_NoItem FROM tbkirimbarang_item WHERE NoForm=@noForm AND PJ_Terproses IS NOT NULL"))
            .Select(r => (Text(r["PJ_Terproses"]), (int)Number(r["PJ_NoItem"])))
            .ToHashSet();

    /// <summary>"Nama pelanggan|qty (n jenis)|salesman" seperti yang dicatat TokoPro.</summary>
    private static async Task<string> SummaryAsync(Work work, Dictionary<string, object> header)
    {
        var customer = await work.Row("SELECT Nama FROM tbpelanggan WHERE Kode=@kode", new() { ["kode"] = Text(header["KodePelanggan"]) });
        return $"{(customer is null ? "" : Text(customer["Nama"]))}|{Text(header["TotalQty"])} ({Text(header["TotalJenis"])} jenis)|{Text(header["KodeSalesman"])}";
    }

    private static Task LogAsync(Work work, string userId, string workstation, string type, DateTime date, string before, string after) =>
        work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, 'Pengiriman Barang', CONCAT(@noForm,' [',DATE_FORMAT(@tanggal,'%Y-%m-%d'),']'), @tipe, CURDATE(), CURTIME(), @awal, @akhir)
            """,
            new() { ["user"] = userId, ["komputer"] = workstation, ["noForm"] = work.Parameters["noForm"], ["tanggal"] = date, ["tipe"] = type, ["awal"] = before, ["akhir"] = after });

    private static string Day(DateTime date) => date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
    private static string Text(object value) => value is DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    private static string? Nullable(object value) => Text(value) is { Length: > 0 } text ? text : null;
    private static decimal Number(object value) => value is DBNull || Text(value) == "" ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
    private static DateTime Date(object value) => Convert.ToDateTime(value, CultureInfo.InvariantCulture).Date;
    private static bool Flag(object value) => Text(value) is "1" or "True";
    private static decimal Money(decimal value) => Math.Round(value, 0, MidpointRounding.AwayFromZero);

    private static void Require(bool ok, string message)
    {
        if (!ok) throw new PurchaseRejectedException(message);
    }
}

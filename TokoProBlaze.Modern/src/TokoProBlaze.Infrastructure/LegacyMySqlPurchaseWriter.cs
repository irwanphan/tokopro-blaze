using System.Globalization;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

public sealed record PurchaseDraftItem(
    string KodeBarang, decimal Qty, string Satuan, decimal HargaSatuan, decimal DiskonRp = 0, bool? Pajak = null,
    string? Pesanan = null, int PesananItem = 0);

/// <summary>Faktur beli baru, kredit, mata uang utama, diterima dengan faktur.</summary>
public sealed record PurchaseDraft(
    string NoForm, DateTime TglForm, string KodePemasok, string KodeGudang, string? KodeSyaratBayar,
    string? KodePajak, decimal Diskon, string NotaPemasok, string Catatan, List<PurchaseDraftItem> Items, string NoFakturPajak = "");

/// <summary>Faktur tersimpan yang boleh diubah; Versi dipakai untuk mendeteksi perubahan oleh user lain.</summary>
public sealed record StoredPurchase(PurchaseDraft Draft, int Versi);

public sealed record PurchaseTotals(decimal SubTotal, decimal Diskon, decimal Dpp, decimal Pajak, decimal Total, List<decimal> Jumlah);

/// <summary>Faktur ditolak; pesannya aman ditampilkan ke user. Tidak ada yang tertulis.</summary>
public sealed class PurchaseRejectedException(string message) : Exception(message);

/// <summary>
/// Menyimpan faktur beli ke database legacy, meniru <c>SIMPAN</c> di frmFakturBeli.vb.
/// Semua dalam satu transaksi. Keadaan yang belum dibuktikan sama dengan TokoPro lama ditolak,
/// lihat docs/input-faktur-beli.md.
/// </summary>
public sealed class LegacyMySqlPurchaseWriter(string connectionString)
{
    private sealed record Item(string Name, string Type, bool TaxDefault, string[] Units, decimal[] Factors);
    private sealed record Line(PurchaseDraftItem Draft, Item Item, bool Taxed, decimal QtyK, decimal Gross);

    /// <summary>Pemeriksaan dan hitungan yang sama dengan simpan, tanpa menulis apa pun.</summary>
    /// <param name="versi">Diisi kalau yang dihitung adalah perubahan faktur tersimpan.</param>
    public async Task<PurchaseTotals> PreviewAsync(PurchaseDraft draft, int? versi = null, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, draft.NoForm, cancellationToken);
        return await RunAsync(work, draft, "", "", save: false, versi);
    }

    public Task<PurchaseTotals> SaveAsync(PurchaseDraft draft, string userId, string workstation, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, null, cancellationToken);

    public Task<PurchaseTotals> UpdateAsync(PurchaseDraft draft, int versi, string userId, string workstation, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, versi, cancellationToken);

    /// <summary>Membaca faktur untuk diubah atau dihapus; ditolak kalau tidak boleh.</summary>
    public async Task<StoredPurchase> LoadAsync(string noForm, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, versi) = await ReadEditableAsync(work);
        var items = await work.Rows(
            "SELECT KodeBarang, Qty, Satuan, HargaSatuan, DiskonRp, bPajak, PB_Terproses, PB_NoItem FROM tbfakturbeli_item WHERE NoForm=@noForm ORDER BY NoItem");
        var draft = new PurchaseDraft(
            noForm, Convert.ToDateTime(header["TglForm"], CultureInfo.InvariantCulture), Text(header["KodePemasok"]), Text(header["KodeGudang"]),
            Optional(header["KodeSB"]), Optional(header["KodePajak"]), Number(header["TotalDiskon2"]), Text(header["NotaPemasok"]), Text(header["Catatan"]),
            items.Select(i => new PurchaseDraftItem(Text(i["KodeBarang"]), Number(i["Qty"]), Text(i["Satuan"]), Number(i["HargaSatuan"]),
                Number(i["DiskonRp"]), Text(i["bPajak"]) is "1" or "True",
                Optional(i["PB_Terproses"]), (int)Number(i["PB_NoItem"]))).ToList(),
            Text(header["NoFakturPajak"]));
        return new StoredPurchase(draft, versi);
    }

    public async Task DeleteAsync(string noForm, int versi, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, stored) = await ReadEditableAsync(work);
        Require(stored == versi, ChangedByOther);
        var company = await ReadCompanyAsync(work);
        var date = Convert.ToDateTime(header["TglForm"], CultureInfo.InvariantCulture).Date;
        await RequireOpenPeriodAsync(work, company, date);
        SetCostParameters(work, company, date);

        var items = await work.Row(
            "SELECT CONCAT('<item>',GROUP_CONCAT(CONCAT(KodeBarang,'=',Qty+'',' ',Satuan) SEPARATOR ';'),'</item>') item FROM tbfakturbeli_item WHERE NoForm=@noForm ORDER BY NoItem");
        var log = $"{await SummaryAsync(work, header)}|{Text(items!["item"])}";

        foreach (var sql in PurchaseHppSql.UpdatePurchasePrice(excludeThisInvoice: true))
        {
            await work.Run(sql);
        }

        var orderLines = await ReadOrderLinesAsync(work);
        await ReturnStockAsync(work);
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('FB/',@noForm)");
        await work.Run("DELETE FROM tbfakturbeli WHERE NoForm=@noForm AND TipeForm='FB'");
        await RefreshOrdersAsync(work, orderLines);
        await work.Run("DELETE FROM tbfakturpajak WHERE NoForm=@noForm AND TipeForm='FB'");
        await work.Run("UPDATE tbumum SET TglReposting=@tgl WHERE TglReposting>@tgl");
        // Versi negatif menandai faktur yang sudah dihapus.
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('FB', @noForm, -1) ON DUPLICATE KEY UPDATE Versi=-(ABS(Versi)+1)");
        await LogAsync(work, userId, workstation, "HAPUS", date, log, "");
        await work.CommitAsync();
    }

    private async Task<PurchaseTotals> WriteAsync(PurchaseDraft draft, string userId, string workstation, int? versi, CancellationToken cancellationToken)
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
            // Dua user menyimpan nomor yang sama bersamaan.
            throw new PurchaseRejectedException($"No Form '{draft.NoForm}' sudah digunakan.");
        }
    }

    private const string ChangedByOther = "Faktur ini sudah diubah user lain. Buka ulang lalu ulangi.";

    private static string Text(object value) => value is DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    private static string? Optional(object value) => Text(value) is { Length: > 0 } text ? text : null;
    private static decimal Number(object value) => value is DBNull || Text(value) == "" ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);

    private static void Require(bool ok, string message)
    {
        if (!ok) throw new PurchaseRejectedException(message);
    }

    /// <summary>
    /// Faktur yang sudah dipakai transaksi lain ditolak seperti di TokoPro lama. Faktur yang memakai
    /// fitur di luar layar ini juga ditolak, supaya isinya tidak hilang saat disimpan ulang.
    /// </summary>
    private static async Task<(Dictionary<string, object> Header, int Versi)> ReadEditableAsync(Work work)
    {
        var header = await work.Row("SELECT * FROM tbfakturbeli WHERE NoForm=@noForm AND TipeForm='FB' FOR UPDATE")
            ?? throw new PurchaseRejectedException("Faktur tidak ditemukan.");

        foreach (var (sql, used) in new[]
        {
            ("SELECT NoForm FROM tbterimabarang_item WHERE FB_Terproses=@noForm LIMIT 1", "Terima Barang"),
            ("SELECT NoForm FROM tbreturbeli WHERE FB_Teretur=@noForm LIMIT 1", "Retur Pembelian"),
            ("SELECT NoForm FROM tblunasbeli_item WHERE TipeForm='FB' AND NoFaktur=@noForm LIMIT 1", "Pelunasan Hutang"),
            ("SELECT NoForm FROM tbfakturbeli WHERE DN_NoFB=@noForm AND TipeForm='DN' LIMIT 1", "Debit Note"),
        })
        {
            if (await work.Row(sql) is { } row)
            {
                throw new PurchaseRejectedException($"Faktur sudah dipakai {used} {Text(row["NoForm"])}.");
            }
        }

        var company = await ReadCompanyAsync(work);
        var plain = Text(header["TipeKirim"]) == "I" && Text(header["KodeMU"]) == Text(company["KodeMU"])
            && Text(header["bHutangAwal"]) is not ("1" or "True") && Text(header["bInclusive"]) is not ("1" or "True")
            && Text(header["TipePilih"]) is "" or "PB"
            && new[] { "Diskon2", "MemprosesTB", "MemprosesKN", "TipeFormUseOverpay", "NoPrefix" }
                .All(column => Text(header[column]) == "")
            && new[] { "BiayaKirim", "JumlahVia1", "JumlahVia2", "JumlahSaldo", "JumlahOverpay", "TotalFBK" }
                .All(column => Number(header[column]) == 0);
        Require(plain && await work.Row("""
            SELECT NoItem FROM tbfakturbeli_item WHERE NoForm=@noForm AND (IFNULL(Diskon,'')<>'' OR IFNULL(DiskonRp2,0)<>0
              OR IFNULL(CatatanItem,'')<>'' OR IFNULL(TglExpired,'9999-12-31')<>'9999-12-31' OR IFNULL(JumlahFBK,0)<>0 OR TB_Terproses IS NOT NULL
              OR KN_Terproses IS NOT NULL OR KodeGudang<>(SELECT KodeGudang FROM tbfakturbeli WHERE NoForm=@noForm)) LIMIT 1
            """) is null,
            "Faktur ini memakai fitur yang belum didukung; ubah atau hapus lewat TokoPro lama.");

        var version = await work.Row("SELECT Versi FROM tbversiform WHERE TipeForm='FB' AND NoForm=@noForm");
        return (header, version is null ? 0 : (int)Number(version["Versi"]));
    }

    private static async Task<Dictionary<string, object>> ReadCompanyAsync(Work work)
    {
        var company = await work.Row("SELECT SettingLain, KodeMU, dtStartingPeriod, KodeGudang, PindahDB_Dari FROM tbumum LIMIT 1")
            ?? throw new PurchaseRejectedException("Data perusahaan (tbumum) kosong.");
        var settings = Text(company["SettingLain"]);
        foreach (var unsupported in new[] { "Approval", "|bPakaiCabang|", "|Proyek|", "|PAKAIQTYB|", "|bDPPPPNDesimal|", "|HPPMinus|", "|HargaFBNolTidakDihitung|" })
        {
            Require(!settings.Contains(unsupported, StringComparison.OrdinalIgnoreCase),
                $"Pengaturan {unsupported.Trim('|')} belum didukung; simpan lewat TokoPro lama.");
        }

        // Hitungan qty pesanan juga membaca database periode lama kalau ada; itu belum ditiru.
        Require(Text(company["PindahDB_Dari"]) == "", "Database hasil pindah periode belum didukung; simpan lewat TokoPro lama.");
        return company;
    }

    private static async Task RequireOpenPeriodAsync(Work work, Dictionary<string, object> company, DateTime date)
    {
        Require(date >= Convert.ToDateTime(company["dtStartingPeriod"], CultureInfo.InvariantCulture).Date,
            "Tanggal faktur sebelum awal periode.");
        Require(await work.Row("SELECT ThnBln FROM tbtutupbuku WHERE TingkatTutup='1' AND ThnBln>=@bulan LIMIT 1",
                new() { ["bulan"] = date.ToString("yyyyMM", CultureInfo.InvariantCulture) }) is null,
            "Periode tanggal faktur sudah tutup buku.");
    }

    private static void SetCostParameters(Work work, Dictionary<string, object> company, DateTime date)
    {
        work.Parameters["tgl"] = date;
        work.Parameters["perTgl"] = date.AddDays(-1);
        work.Parameters["mulai"] = company["dtStartingPeriod"];
        work.Parameters["gudang"] = company["KodeGudang"];
        work.Parameters["mataUang"] = company["KodeMU"];
    }

    private static Task ReturnStockAsync(Work work) => work.Run("""
        UPDATE tbqty, (SELECT KodeGudang, KodeBarang, IFNULL(SUM(QtyT),0) QtyT, IFNULL(SUM(QtyR),0) QtyR FROM tbfakturbeli_item WHERE NoForm=@noForm GROUP BY KodeGudang, KodeBarang) t1
        SET tbqty.Qty=tbqty.Qty-t1.QtyT, tbqty.QtyReady=tbqty.QtyReady-t1.QtyR
        WHERE tbqty.KodeGudang=t1.KodeGudang AND tbqty.KodeBarang=t1.KodeBarang
        """);

    private static async Task<HashSet<(string NoForm, int NoItem)>> ReadOrderLinesAsync(Work work) =>
        (await work.Rows("SELECT PB_Terproses, PB_NoItem FROM tbfakturbeli_item WHERE NoForm=@noForm AND PB_Terproses IS NOT NULL"))
            .Select(r => (Text(r["PB_Terproses"]), (int)Number(r["PB_NoItem"])))
            .ToHashSet();

    /// <summary>Qty terpenuhi per baris pesanan (terima barang + faktur), lalu status pesanannya.</summary>
    private static async Task RefreshOrdersAsync(Work work, HashSet<(string NoForm, int NoItem)> lines)
    {
        foreach (var (order, item) in lines)
        {
            var values = new Dictionary<string, object?>(work.Parameters) { ["pesanan"] = order, ["baris"] = item };
            await work.Run("""
                UPDATE tbpesanbeli_item SET QtyTerprosesK=
                  (SELECT IFNULL(SUM(i.QtyK),0) FROM tbterimabarang t, tbterimabarang_item i WHERE t.NoForm=i.NoForm AND t.TglForm>=@mulai AND i.PB_Terproses=@pesanan AND i.PB_NoItem=@baris)+
                  (SELECT IFNULL(SUM(i.QtyK),0) FROM tbfakturbeli t, tbfakturbeli_item i WHERE t.NoForm=i.NoForm AND t.TglForm>=@mulai AND i.PB_Terproses=@pesanan AND i.PB_NoItem=@baris)
                WHERE NoForm=@pesanan AND NoItem=@baris
                """, values);
            await work.Run("UPDATE tbpesanbeli_item SET bClosed=IF(QtyTerprosesK>=QtyK,1,0) WHERE NoForm=@pesanan AND NoItem=@baris", values);
        }

        // Status 'C' (ditutup manual) dibiarkan; yang berawalan X tetap berawalan X.
        foreach (var order in lines.Select(l => l.NoForm).Distinct())
        {
            foreach (var (prefix, filter) in new[] { ("", "Status<>'C' AND Status NOT LIKE 'X%'"), ("X", "Status<>'XC' AND Status LIKE 'X%'") })
            {
                await work.Run($"""
                    UPDATE tbpesanbeli SET Status=(SELECT CONCAT('{prefix}', IF(SUM(bClosed)=COUNT(NoItem),'P',IF(SUM(QtyTerprosesK)=0,'A','U'))) FROM tbpesanbeli_item WHERE NoForm=@pesanan)
                    WHERE NoForm=@pesanan AND {filter}
                    """, new() { ["pesanan"] = order });
            }
        }
    }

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
            VALUES (@user, @komputer, 'Faktur Pembelian', CONCAT(@noForm,' [',DATE_FORMAT(@tanggal,'%Y-%m-%d'),']'), @tipe, CURDATE(), CURTIME(), @awal, @akhir)
            """,
            new() { ["user"] = userId, ["komputer"] = workstation, ["noForm"] = work.Parameters["noForm"], ["tanggal"] = date, ["tipe"] = type, ["awal"] = before, ["akhir"] = after });

    private async Task<PurchaseTotals> RunAsync(Work work, PurchaseDraft draft, string userId, string workstation, bool save, int? versi)
    {
        var edit = versi is not null;
        Dictionary<string, object>? before = null;
        var beforeLog = "";
        var beforeDate = DateTime.MinValue;
        if (edit)
        {
            (before, var stored) = await ReadEditableAsync(work);
            Require(stored == versi, ChangedByOther);
            beforeDate = Convert.ToDateTime(before["TglForm"], CultureInfo.InvariantCulture).Date;
            beforeLog = $"{draft.NoForm} [{beforeDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}]|{await SummaryAsync(work, before)}";
        }

        var company = await ReadCompanyAsync(work);
        if (edit) await RequireOpenPeriodAsync(work, company, beforeDate);

        Require(!string.IsNullOrWhiteSpace(draft.NoForm), "No Form belum diisi.");
        Require(draft.Items.Count > 0, "Barang belum diisi.");
        Require(draft.Diskon >= 0, "Diskon tidak boleh minus.");
        Require(edit || await work.Row("SELECT NoForm FROM tbfakturbeli WHERE NoForm=@noForm") is null, $"No Form '{draft.NoForm}' sudah digunakan.");
        Require(draft.NotaPemasok == "" || await work.Row(
            "SELECT NoForm FROM tbfakturbeli WHERE NotaPemasok=@nota AND KodePemasok=@pemasok AND NoForm<>@noForm LIMIT 1",
            new() { ["nota"] = draft.NotaPemasok, ["pemasok"] = draft.KodePemasok, ["noForm"] = draft.NoForm }) is null,
            $"Nota Pemasok '{draft.NotaPemasok}' sudah ada.");
        var supplier = await work.Row("SELECT Nama FROM tbpemasok WHERE Kode=@kode", new() { ["kode"] = draft.KodePemasok })
            ?? throw new PurchaseRejectedException("Pemasok tidak ditemukan.");
        Require(await work.Row("SELECT Kode FROM tbgudang WHERE Kode=@kode", new() { ["kode"] = draft.KodeGudang }) is not null, "Gudang tidak ditemukan.");
        if (draft.KodeSyaratBayar is not null)
        {
            Require(await work.Row("SELECT Kode FROM tbsyaratbayar WHERE Kode=@kode", new() { ["kode"] = draft.KodeSyaratBayar }) is not null,
                "Syarat bayar tidak ditemukan.");
        }

        await RequireOpenPeriodAsync(work, company, draft.TglForm.Date);

        var percent = 0m;
        var factor = 1m;
        var percentText = "";
        if (draft.KodePajak is not null)
        {
            var tax = await work.Row("SELECT PersenPajak, FaktorNilaiLain FROM tbpajak WHERE Kode=@kode", new() { ["kode"] = draft.KodePajak })
                ?? throw new PurchaseRejectedException("Kode pajak tidak ditemukan.");
            percentText = Text(tax["PersenPajak"]);
            Require(decimal.TryParse(percentText, NumberStyles.Number, CultureInfo.InvariantCulture, out percent),
                "Pajak bertingkat belum didukung.");
            factor = Number(tax["FaktorNilaiLain"]);
        }

        var lines = new List<Line>();
        foreach (var draftItem in draft.Items)
        {
            var row = await work.Row(
                "SELECT Nama, KodeTipeBarang, bPajakBeli, bSerialNumber, bTglExpired, Satuan1, Satuan2, Satuan3, Satuan4, QtyBagi1, QtyBagi2, QtyBagi3 FROM tbbarang WHERE Kode=@kode",
                new() { ["kode"] = draftItem.KodeBarang })
                ?? throw new PurchaseRejectedException($"Barang '{draftItem.KodeBarang}' tidak ditemukan.");
            var item = new Item(Text(row["Nama"]), Text(row["KodeTipeBarang"]), Text(row["bPajakBeli"]) is "1" or "True",
                [Text(row["Satuan1"]), Text(row["Satuan2"]), Text(row["Satuan3"]), Text(row["Satuan4"])],
                [Number(row["QtyBagi1"]), Number(row["QtyBagi2"]), Number(row["QtyBagi3"]), 1]);

            Require(item.Type is "BRG" or "NON" or "JAS", $"Tipe barang '{item.Type}' belum didukung.");
            // Barang bertanggal kedaluwarsa disimpan tanpa tanggal, sama seperti TokoPro lama bila kolomnya dikosongkan.
            Require(Text(row["bSerialNumber"]) is not ("1" or "True"), $"'{item.Name}' memakai nomor seri; belum didukung.");
            Require(draftItem.Qty > 0, "Qty belum diisi.");
            Require(draftItem.HargaSatuan >= 0 && draftItem.DiskonRp >= 0 && draftItem.DiskonRp <= draftItem.HargaSatuan, "Harga atau diskon salah.");
            var unit = Array.FindIndex(item.Units, u => u != "" && u.Equals(draftItem.Satuan, StringComparison.OrdinalIgnoreCase));
            Require(unit >= 0, $"Satuan salah untuk '{item.Name}'.");
            var qtyK = draftItem.Qty * (item.Factors[unit] == 0 ? 1 : item.Factors[unit]);
            if (item.Type == "BRG")
            {
                Require(await work.Row("SELECT KodeBarang FROM tbqty WHERE KodeBarang=@barang AND KodeGudang=@gudang LIMIT 1",
                        new() { ["barang"] = draftItem.KodeBarang, ["gudang"] = draft.KodeGudang }) is not null,
                    $"'{item.Name}' belum terdaftar di gudang ini.");
            }

            if (!string.IsNullOrEmpty(draftItem.Pesanan))
            {
                Require(await work.Row("""
                    SELECT i.NoItem FROM tbpesanbeli_item i JOIN tbpesanbeli p ON p.NoForm=i.NoForm
                    WHERE i.NoForm=@pesanan AND i.NoItem=@baris AND i.KodeBarang=@barang AND p.KodePemasok=@pemasok
                    """, new() { ["pesanan"] = draftItem.Pesanan, ["baris"] = draftItem.PesananItem, ["barang"] = draftItem.KodeBarang, ["pemasok"] = draft.KodePemasok }) is not null,
                    $"Pesanan '{draftItem.Pesanan}' sudah diubah. Ambil ulang barangnya.");
            }

            var taxed = draft.KodePajak is not null && (draftItem.Pajak ?? item.TaxDefault);
            lines.Add(new Line(draftItem, item, taxed, qtyK, draftItem.Qty * (draftItem.HargaSatuan - draftItem.DiskonRp)));
        }

        // Cara TokoPro menghitung DPP untuk faktur campuran belum punya patokan.
        Require(lines.All(l => l.Taxed) || lines.All(l => !l.Taxed), "Campuran barang kena dan tidak kena pajak belum didukung.");

        // Uang dibulatkan menjauhi nol (fFormatCur); DPP dan pajak memakai Math.Round (bulatPPN).
        static decimal Money(decimal value) => Math.Round(value, 0, MidpointRounding.AwayFromZero);
        var subTotal = lines.Sum(l => l.Gross);
        Require(draft.Diskon <= subTotal, "Total Nett tidak boleh minus.");
        var afterDiscount = subTotal - draft.Diskon;
        var anyTaxed = lines[0].Taxed;
        var dpp = draft.KodePajak is null ? 0 : anyTaxed ? Math.Round(afterDiscount * factor) : Math.Round(afterDiscount);
        var taxTotal = anyTaxed ? Math.Round(afterDiscount * percent * factor / 100) : 0;
        var total = afterDiscount + taxTotal;

        var totals = new PurchaseTotals(subTotal, draft.Diskon, dpp, taxTotal, total, lines.Select(l => l.Gross).ToList());
        if (!save) return totals;

        var date = draft.TglForm.Date;
        SetCostParameters(work, company, date);
        // Tanggal nota pemasok tidak ada di layar; saat ubah dipertahankan.
        var supplierDate = before is null ? date : Convert.ToDateTime(before["TglPemasok"], CultureInfo.InvariantCulture).Date;

        // Jasa kirim mengikuti data pemasok; saat ubah dengan pemasok yang sama, isian lama dipertahankan.
        var orders = draft.Items.Where(i => !string.IsNullOrEmpty(i.Pesanan)).Select(i => i.Pesanan!).Distinct().ToList();
        var courierSource = before is not null && Text(before["KodePemasok"]) == draft.KodePemasok
            ? before
            : orders.Count > 0
            ? await work.Row("SELECT KodeJasaKirim FROM tbpesanbeli WHERE NoForm=@kode", new() { ["kode"] = orders[0] })
            : await work.Row("SELECT KodeJasaKirim FROM tbpemasok WHERE Kode=@kode", new() { ["kode"] = draft.KodePemasok });
        var courier = courierSource is null ? "" : Text(courierSource["KodeJasaKirim"]);

        var header = new Dictionary<string, object?>(work.Parameters)
        {
            ["jasaKirim"] = courier == "" ? null : courier,
            ["tipePilih"] = orders.Count > 0 ? "PB" : "",
            ["memprosesPb"] = string.Join(" ", orders.Select(o => o + ";")),
            ["tglPemasok"] = supplierDate,
            ["nota"] = draft.NotaPemasok, ["sb"] = draft.KodeSyaratBayar, ["pemasok"] = draft.KodePemasok,
            ["gudangFaktur"] = draft.KodeGudang, ["pajak"] = draft.KodePajak, ["persen"] = percentText,
            ["sub"] = subTotal, ["diskon"] = draft.Diskon, ["dpp"] = dpp, ["totalPajak"] = taxTotal, ["total"] = total,
            ["catatan"] = draft.Catatan,
            ["noPajak"] = draft.NoFakturPajak.Trim().ToUpperInvariant(),
        };

        if (!edit)
        {
            await work.Run("INSERT INTO tbfakturbeli (NoForm, TglForm, TglPemasok, TipeForm, bHutangAwal, bCetak, TipeFormUseOverpay, NoFormUseOverpay) VALUES (@noForm, @tgl, @tglPemasok, 'FB', '0', '0', '', '')", header);
        }

        await work.Run("""
            UPDATE tbfakturbeli SET TglForm=@tgl, TglPemasok=@tglPemasok, NoPrefix='', NotaPemasok=@nota, NoFakturPajak=@noPajak, KodeSB=@sb, KodePemasok=@pemasok,
              KodeGudang=@gudangFaktur, KodeJasaKirim=@jasaKirim, TipeKirim='I', StatusKirim='P', KodeMU=@mataUang, KursMU=1, KursInfo='',
              SubTotal=@sub, Diskon2='', TotalDiskon2=@diskon, KodePajak=@pajak, PersenPajak=@persen, bInclusive='0',
              DPP=@dpp, TotalPajak=@totalPajak, BiayaKirim=0, TotalNET=@total, TotalJenis='', TotalQty='', Catatan=@catatan,
              TipePilih=@tipePilih, MemprosesPB=@memprosesPb, MemprosesTB='', MemprosesKN='', bLunas='0',
              KodeAkunVia1=NULL, KodeAkunVia2=NULL, KodeAkunSaldo=NULL, JumlahVia1=0, JumlahVia2=0, JumlahSaldo=0,
              JumlahOverpay=0, TotalFBK=0, bPostingHutangEkspedisi='0'
            WHERE NoForm=@noForm
            """, header);
        // Baris tbfakturpajak dibuat dari menu Pajak; di sini hanya diselaraskan bila sudah ada.
        await work.Run("UPDATE tbfakturpajak SET NoFakturPajak=@noPajak, TglForm=@tgl WHERE NoForm=@noForm AND TipeForm='FB'", header);
        await work.Run("""
            UPDATE tbfakturbeli tbt, tbsyaratbayar tbsb
            SET tbt.Termin=tbsb.HariJT, tbt.JatuhTempo=DATE_ADD(tbt.TglPemasok, INTERVAL tbsb.HariJT DAY),
                tbt.TglDiskonSB=DATE_ADD(tbt.TglPemasok, INTERVAL tbsb.HariDiskon DAY), tbt.DiskonSB=tbt.TotalNET-fDiskon(tbt.TotalNET,tbsb.Diskon)
            WHERE tbt.KodeSB=tbsb.Kode AND tbt.KodeSB IS NOT NULL AND tbt.NoForm=@noForm
            """);
        await work.Run("UPDATE tbfakturbeli tbt SET tbt.Termin=0, tbt.JatuhTempo=tbt.TglPemasok, tbt.TglDiskonSB=tbt.TglPemasok, tbt.DiskonSB=0 WHERE tbt.KodeSB IS NULL AND tbt.NoForm=@noForm");

        // Baris pesanan lama ikut dihitung ulang, termasuk yang dilepas dari faktur ini.
        var orderLines = edit ? await ReadOrderLinesAsync(work) : [];

        if (edit)
        {
            // Urutan TokoPro: harga beli dihitung tanpa faktur ini, stok lama ditarik, baru item diganti.
            foreach (var sql in PurchaseHppSql.UpdatePurchasePrice(excludeThisInvoice: true))
            {
                await work.Run(sql);
            }

            await ReturnStockAsync(work);
            await work.Run("DELETE FROM tbfakturbeli_item WHERE NoForm=@noForm");
        }

        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            // Bagi dulu baru kali, seperti TokoPro; urutannya menentukan pembulatan nilai pas ,5.
            var cost = subTotal == 0 ? line.Gross : line.Gross - line.Gross * (draft.Diskon / subTotal);
            var net = Money(line.Taxed ? cost * (100 + percent * factor) / 100 : cost);
            var movesStock = line.Item.Type == "BRG";
            await work.Run("""
                INSERT INTO tbfakturbeli_item (NoForm, NoItem, KodeGudang, KodeBarang, KodeInput, NamaBarang, Qty, Satuan, HargaSatuan,
                  Diskon, DiskonRp, bPajak, JumlahHarga, DiskonRp2, JumlahHargaNET, HargaBeliNET, NETDiskonItem, NETDiskonFaktur,
                  TglExpired, PersenFBK, JumlahFBK, bClosed, QtyK, HargaSatuanK, QtyTerimaK, PB_Terproses, PB_NoItem,
                  TB_Terproses, TB_NoItem, KN_Terproses, KN_NoItem, CatatanItem, QtyR, QtyT, HPPK, FBKK, AvgHargaBeliK, KodeAset, Kubikasi)
                VALUES (@noForm, @no, @gudang, @barang, @barang, @nama, @qty, @satuan, @harga, '', @diskonRp, @kena, @jumlah, 0, @net, @hbn, 0, 0,
                  '9999-12-31', 0, 0, '1', @qtyK, @hargaK, @qtyK, @pesanan, @pesananItem, NULL, 0, NULL, 0, '', @gerak, @gerak, 0, 0, 0, NULL, 0)
                """,
                new()
                {
                    ["noForm"] = draft.NoForm, ["no"] = i + 1, ["gudang"] = draft.KodeGudang, ["barang"] = line.Draft.KodeBarang,
                    ["nama"] = line.Item.Name, ["qty"] = line.Draft.Qty, ["satuan"] = line.Draft.Satuan, ["harga"] = line.Draft.HargaSatuan,
                    ["diskonRp"] = line.Draft.DiskonRp, ["kena"] = line.Taxed ? "1" : "0", ["jumlah"] = line.Gross, ["net"] = net,
                    ["hbn"] = Money(cost), ["qtyK"] = line.QtyK, ["hargaK"] = Money(net / line.QtyK), ["gerak"] = movesStock ? line.QtyK : 0,
                    ["pesanan"] = string.IsNullOrEmpty(line.Draft.Pesanan) ? null : line.Draft.Pesanan,
                    ["pesananItem"] = string.IsNullOrEmpty(line.Draft.Pesanan) ? 0 : line.Draft.PesananItem,
                });
        }

        await work.Run("""
            UPDATE tbqty, (SELECT KodeGudang, KodeBarang, IFNULL(SUM(QtyT),0) QtyT, IFNULL(SUM(QtyR),0) QtyR FROM tbfakturbeli_item WHERE NoForm=@noForm GROUP BY KodeGudang, KodeBarang) t1
            SET tbqty.Qty=tbqty.Qty+t1.QtyT, tbqty.QtyReady=tbqty.QtyReady+t1.QtyR
            WHERE tbqty.KodeGudang=t1.KodeGudang AND tbqty.KodeBarang=t1.KodeBarang
            """);
        await work.Run("UPDATE tbbarang SET bBaruBeli='1' WHERE Kode IN (SELECT KodeBarang FROM tbfakturbeli_item WHERE NoForm=@noForm)");
        await work.Run("UPDATE tbfakturbeli SET bLunas=IF(TotalNET-JumlahVia1-JumlahVia2-FB_JUMLUNAS(NoForm,'')<=0,'1','0') WHERE NoForm=@noForm AND TipeForm='FB'");
        await work.Run("""
            UPDATE tbfakturbeli SET
              TotalQty=(SELECT GROUP_CONCAT(QtySat SEPARATOR ', ') FROM
                         (SELECT CONCAT(SUM(tbitem.Qty)+'',' ',tbitem.Satuan) AS QtySat FROM tbfakturbeli_item AS tbitem WHERE tbitem.NoForm=@noForm GROUP BY tbitem.Satuan) AS tb1),
              TotalJenis=(SELECT IFNULL(COUNT(DISTINCT(tbitem.KodeBarang)),0) FROM tbfakturbeli_item AS tbitem WHERE tbitem.NoForm=@noForm)
            WHERE NoForm=@noForm
            """);
        await work.Run("""
            UPDATE tbfakturbeli AS tbt, tbfakturbeli_item AS tbitem
            SET tbitem.NETDiskonItem=(tbitem.DiskonRp*tbitem.Qty)+tbitem.DiskonRp2,
                tbitem.NETDiskonFaktur=IF(tbt.SubTotal=0,0,(tbitem.JumlahHarga-tbitem.DiskonRp2)*tbt.TotalDiskon2/tbt.SubTotal)
            WHERE tbt.NoForm=@noForm AND tbt.NoForm=tbitem.NoForm
            """);
        foreach (var sql in PurchaseHppSql.UpdateHpp().Concat(PurchaseHppSql.UpdatePurchasePrice()))
        {
            await work.Run(sql);
        }

        orderLines.UnionWith(draft.Items.Where(i => !string.IsNullOrEmpty(i.Pesanan)).Select(i => (i.Pesanan!, i.PesananItem)));
        await RefreshOrdersAsync(work, orderLines);

        // Faktur kredit tidak dijurnal saat simpan; TokoPro membuatnya saat posting.
        await work.Run("UPDATE tbumum SET TglReposting=@tgl WHERE TglReposting>@tgl");
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('FB/',@noForm)");
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('FB', @noForm, 1) ON DUPLICATE KEY UPDATE Versi=ABS(Versi)+1");

        var saved = await work.Row("SELECT KodePemasok, TotalNET, TotalQty, TotalJenis FROM tbfakturbeli WHERE NoForm=@noForm");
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

    /// <summary>Satu koneksi dan satu transaksi; tanpa commit, semuanya dibatalkan.</summary>
    private sealed class Work : IAsyncDisposable
    {
        private readonly MySqlConnection connection;
        private readonly CancellationToken cancellationToken;
        private MySqlTransaction transaction = null!;

        private Work(MySqlConnection connection, string noForm, CancellationToken cancellationToken)
        {
            this.connection = connection;
            this.cancellationToken = cancellationToken;
            Parameters = new() { ["noForm"] = noForm };
        }

        public Dictionary<string, object?> Parameters { get; }

        public static async Task<Work> OpenAsync(string connectionString, string noForm, CancellationToken cancellationToken)
        {
            var builder = new MySqlConnectionStringBuilder(connectionString) { AllowUserVariables = true };
            var work = new Work(new MySqlConnection(builder.ConnectionString), noForm, cancellationToken);
            await work.connection.OpenAsync(cancellationToken);
            work.transaction = await work.connection.BeginTransactionAsync(cancellationToken);
            return work;
        }

        private MySqlCommand Command(string sql, Dictionary<string, object?>? values)
        {
            var command = new MySqlCommand(sql, connection, transaction) { CommandTimeout = 300 };
            foreach (var (name, value) in values ?? Parameters)
            {
                command.Parameters.AddWithValue("@" + name, value ?? DBNull.Value);
            }

            return command;
        }

        public async Task Run(string sql, Dictionary<string, object?>? values = null)
        {
            await using var command = Command(sql, values);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<List<Dictionary<string, object>>> Rows(string sql, Dictionary<string, object?>? values = null)
        {
            await using var command = Command(sql, values);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            var rows = new List<Dictionary<string, object>>();
            while (await reader.ReadAsync(cancellationToken))
            {
                rows.Add(Enumerable.Range(0, reader.FieldCount).ToDictionary(reader.GetName, reader.GetValue, StringComparer.OrdinalIgnoreCase));
            }

            return rows;
        }

        public async Task<Dictionary<string, object>?> Row(string sql, Dictionary<string, object?>? values = null) =>
            (await Rows(sql, values)).FirstOrDefault();

        public Task CommitAsync() => transaction.CommitAsync(cancellationToken);

        public async ValueTask DisposeAsync()
        {
            await transaction.DisposeAsync();
            await connection.DisposeAsync();
        }
    }
}

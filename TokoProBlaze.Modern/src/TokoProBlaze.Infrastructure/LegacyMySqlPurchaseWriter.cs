using System.Globalization;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

public sealed record PurchaseDraftItem(
    string KodeBarang, decimal Qty, string Satuan, decimal HargaSatuan, decimal DiskonRp = 0, bool? Pajak = null,
    string? Pesanan = null, int PesananItem = 0, string? Penerimaan = null, int PenerimaanItem = 0, DateTime? TglExpired = null, string? KodeGudang = null, string? Konsinyasi = null, int KonsinyasiItem = 0, string Diskon = "", decimal DiskonJumlah = 0);

/// <summary>Faktur beli kredit, mata uang utama; barang diterima dengan faktur atau sudah diterima lewat Terima Barang.</summary>
public sealed record PurchaseDraft(
    string NoForm, DateTime TglForm, string KodePemasok, string KodeGudang, string? KodeSyaratBayar,
    string? KodePajak, decimal Diskon, string NotaPemasok, string Catatan, List<PurchaseDraftItem> Items, string NoFakturPajak = "", bool TerimaNanti = false);

/// <summary>Faktur tersimpan yang boleh diubah; Versi dipakai untuk mendeteksi perubahan oleh user lain.</summary>
public sealed record StoredPurchase(PurchaseDraft Draft, int Versi);

public sealed record PurchaseTotals(decimal SubTotal, decimal Diskon, decimal Dpp, decimal Pajak, decimal Total, List<decimal> Jumlah, List<decimal>? Potongan = null);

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
            "SELECT KodeBarang, Qty, Satuan, HargaSatuan, DiskonRp, bPajak, PB_Terproses, PB_NoItem, TB_Terproses, TB_NoItem, TglExpired, KodeGudang, KN_Terproses, KN_NoItem, Diskon, DiskonRp2 FROM tbfakturbeli_item WHERE NoForm=@noForm ORDER BY NoItem");
        var draft = new PurchaseDraft(
            noForm, Convert.ToDateTime(header["TglForm"], CultureInfo.InvariantCulture), Text(header["KodePemasok"]), Text(header["KodeGudang"]),
            Optional(header["KodeSB"]), Optional(header["KodePajak"]), Number(header["TotalDiskon2"]), Text(header["NotaPemasok"]), Text(header["Catatan"]),
            items.Select(i => new PurchaseDraftItem(Text(i["KodeBarang"]), Number(i["Qty"]), Text(i["Satuan"]), Number(i["HargaSatuan"]),
                Number(i["DiskonRp"]), Text(i["bPajak"]) is "1" or "True",
                Optional(i["PB_Terproses"]), (int)Number(i["PB_NoItem"]),
                Optional(i["TB_Terproses"]), (int)Number(i["TB_NoItem"]),
                LegacyMySqlExpiry.FromDb(i["TglExpired"]), Text(i["KodeGudang"]), Optional(i["KN_Terproses"]), (int)Number(i["KN_NoItem"]), Text(i["Diskon"]), Number(i["DiskonRp2"]))).ToList(),
            Text(header["NoFakturPajak"]), TerimaNanti: Text(header["TipeKirim"]) == "L");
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

        await ReleaseReceiptsAsync(work);
        foreach (var sql in PurchaseHppSql.UpdatePurchasePrice(excludeThisInvoice: true))
        {
            await work.Run(sql);
        }

        var orderLines = await ReadOrderLinesAsync(work);
        var consignmentLines = await ConsignmentFlow.ReadLinesAsync(work, "tbfakturbeli_item");
        await ReturnStockAsync(work);
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('FB/',@noForm)");
        await work.Run("DELETE FROM tbfakturbeli WHERE NoForm=@noForm AND TipeForm='FB'");
        await RefreshOrdersAsync(work, orderLines);
        await ConsignmentFlow.RefreshAsync(work, consignmentLines, returned: false);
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
        var fromReceipt = Text(header["TipePilih"]) == "TB";
        var consigned = Text(header["TipePilih"]) == "KN";
        var plain = (fromReceipt || consigned ? Text(header["TipeKirim"]) == "A" : Text(header["TipeKirim"]) is "I" or "L") && Text(header["KodeMU"]) == Text(company["KodeMU"])
            && Text(header["bHutangAwal"]) is not ("1" or "True") && Text(header["bInclusive"]) is not ("1" or "True")
            && Text(header["TipePilih"]) is "" or "PB" or "TB" or "KN" && (fromReceipt || Text(header["MemprosesTB"]) == "")
            && (consigned || Text(header["MemprosesKN"]) == "")
            && new[] { "Diskon2", "TipeFormUseOverpay", "NoPrefix" }
                .All(column => Text(header[column]) == "")
            && new[] { "BiayaKirim", "JumlahVia1", "JumlahVia2", "JumlahSaldo", "JumlahOverpay", "TotalFBK" }
                .All(column => Number(header[column]) == 0);
        Require(plain && await work.Row("""
            SELECT NoItem FROM tbfakturbeli_item WHERE NoForm=@noForm AND (IFNULL(CatatanItem,'')<>'' OR IFNULL(JumlahFBK,0)<>0
              OR (TB_Terproses IS NOT NULL)<>(SELECT TipePilih='TB' FROM tbfakturbeli WHERE NoForm=@noForm)
              OR (IFNULL(KN_Terproses,'')<>'')<>(SELECT IFNULL(TipePilih,'')='KN' FROM tbfakturbeli WHERE NoForm=@noForm) OR ((SELECT IFNULL(bGudangPerItem,0) FROM tbumum LIMIT 1)=0 AND KodeGudang<>(SELECT KodeGudang FROM tbfakturbeli WHERE NoForm=@noForm))) LIMIT 1
            """) is null,
            "Faktur ini memakai fitur yang belum didukung; ubah atau hapus lewat TokoPro lama.");

        var version = await work.Row("SELECT Versi FROM tbversiform WHERE TipeForm='FB' AND NoForm=@noForm");
        return (header, version is null ? 0 : (int)Number(version["Versi"]));
    }

    internal static async Task<Dictionary<string, object>> ReadCompanyAsync(Work work)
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

    internal static async Task RequireOpenPeriodAsync(Work work, Dictionary<string, object> company, DateTime date)
    {
        Require(date >= Convert.ToDateTime(company["dtStartingPeriod"], CultureInfo.InvariantCulture).Date,
            "Tanggal faktur sebelum awal periode.");
        Require(await work.Row("SELECT ThnBln FROM tbtutupbuku WHERE TingkatTutup='1' AND ThnBln>=@bulan LIMIT 1",
                new() { ["bulan"] = date.ToString("yyyyMM", CultureInfo.InvariantCulture) }) is null,
            "Periode tanggal faktur sudah tutup buku.");
        await TransactionPeriod.RequireAsync(work, date);
    }

    internal static void SetCostParameters(Work work, Dictionary<string, object> company, DateTime date)
    {
        work.Parameters["tgl"] = date;
        work.Parameters["perTgl"] = date.AddDays(-1);
        work.Parameters["mulai"] = company["dtStartingPeriod"];
        work.Parameters["gudang"] = company["KodeGudang"];
        work.Parameters["mataUang"] = company["KodeMU"];
    }

    /// <summary>Baris penerimaan harus difaktur utuh; mengembalikan qty satuan terkecilnya.</summary>
    private static async Task<decimal> CheckReceiptLineAsync(Work work, Dictionary<string, object> company, PurchaseDraft draft, PurchaseDraftItem item, string warehouse)
    {
        var row = await work.Row("""
            SELECT i.KodeBarang, i.Qty, i.QtyK, i.Satuan, IFNULL(i.QtyReturK,0) QtyReturK, IFNULL(i.FB_Terproses,'') FB_Terproses,
              IFNULL(i.FB_Pemroses,'') FB_Pemroses, t.TglForm, t.KodePemasok, t.KodeGudang, t.KodeMU, t.bInclusive,
              IFNULL(t.TotalDiskon2,0) TotalDiskon2,
              (SELECT COUNT(*) FROM tbreturbeli r WHERE r.TB_Teretur=t.NoForm) Retur
            FROM tbterimabarang_item i JOIN tbterimabarang t ON t.NoForm=i.NoForm
            WHERE i.NoForm=@terima AND i.NoItem=@baris FOR UPDATE
            """, new() { ["terima"] = item.Penerimaan, ["baris"] = item.PenerimaanItem });
        var changed = $"Penerimaan '{item.Penerimaan}' sudah diubah. Ambil ulang barangnya.";
        Require(row is not null, changed);
        Require(Text(row!["KodeBarang"]) == item.KodeBarang && Text(row["KodePemasok"]) == draft.KodePemasok, changed);
        Require(Text(row["FB_Terproses"]) == "" && (Text(row["FB_Pemroses"]) == "" || Text(row["FB_Pemroses"]) == draft.NoForm),
            $"Barang dari penerimaan '{item.Penerimaan}' sudah difaktur.");
        Require(Number(row["QtyReturK"]) == 0 && Number(row["Retur"]) == 0, $"Penerimaan '{item.Penerimaan}' sudah diretur; faktur lewat TokoPro lama.");
        Require(Number(row["Qty"]) == item.Qty && Text(row["Satuan"]) == item.Satuan,
            $"Qty dan satuan harus sama dengan penerimaan '{item.Penerimaan}'.");
        Require(Text(row["KodeGudang"]) == warehouse, $"Gudang harus sama dengan penerimaan '{item.Penerimaan}'.");
        Require(Text(row["KodeMU"]) == Text(company["KodeMU"]) && Text(row["bInclusive"]) is not ("1" or "True") && Number(row["TotalDiskon2"]) == 0,
            $"Penerimaan '{item.Penerimaan}' memakai fitur yang belum didukung.");
        var received = Convert.ToDateTime(row["TglForm"], CultureInfo.InvariantCulture).Date;
        Require(received <= draft.TglForm.Date, $"Tanggal faktur sebelum tanggal penerimaan '{item.Penerimaan}'.");
        await RequireOpenPeriodAsync(work, company, received);
        return Number(row["QtyK"]);
    }

    /// <summary>Melepas penerimaan dari faktur ini dan mengembalikan harga aslinya, seperti TokoPro lama.</summary>
    private static async Task ReleaseReceiptsAsync(Work work)
    {
        await work.Run("""
            UPDATE tbterimabarang_item SET HargaSatuan=TB_HargaSatuan, Diskon=TB_Diskon, DiskonRp=TB_DiskonRp,
              JumlahHarga=TB_JumlahHarga, DiskonRp2=TB_DiskonRp2
            WHERE FB_Pemroses=@noForm
            """);
        await work.Run("""
            UPDATE tbterimabarang tbt, tbterimabarang_item tbitem SET tbitem.FB_Pemroses=NULL, tbt.Diskon2='', tbt.TotalDiskon2=0
            WHERE tbitem.FB_Pemroses=@noForm AND tbt.NoForm=tbitem.NoForm
            """);
    }

    /// <summary>Harga faktur ditulis balik ke penerimaannya, lalu harga pokok penerimaan dihitung ulang.</summary>
    private static async Task ApplyToReceiptsAsync(
        Work work, Dictionary<string, object> company, DateTime date, string noForm, List<PurchaseDraftItem> lines)
    {
        if (lines.Count == 0) return;
        await work.Run("""
            UPDATE tbfakturbeli_item fb, tbterimabarang_item tb
            SET tb.HargaSatuan=fb.JumlahHarga/fb.QtyK*tb.QtyK/tb.Qty, tb.Diskon='', tb.DiskonRp=0, tb.bPajak=fb.bPajak,
              tb.JumlahHarga=fb.JumlahHarga/fb.QtyK*tb.QtyK, tb.DiskonRp2=fb.DiskonRp2/fb.QtyK*tb.QtyK,
              tb.JumlahHargaNET=fb.JumlahHargaNET/fb.QtyK*tb.QtyK, tb.HargaBeliNET=fb.HargaBeliNET/fb.QtyK*tb.QtyK,
              tb.NETDiskonItem=fb.NETDiskonItem/fb.QtyK*tb.QtyK, tb.NETDiskonFaktur=fb.NETDiskonFaktur/fb.QtyK*tb.QtyK,
              tb.HargaSatuanK=fb.HargaSatuanK
            WHERE tb.NoForm=fb.TB_Terproses AND tb.NoItem=fb.TB_NoItem AND fb.NoForm=@noForm
            """);
        foreach (var line in lines)
        {
            await work.Run("""
                UPDATE tbterimabarang tbt, tbterimabarang_item tbitem SET tbitem.FB_Pemroses=@noForm, tbt.FB_Pemroses=''
                WHERE tbitem.NoForm=@terima AND tbitem.NoItem=@baris AND tbt.NoForm=tbitem.NoForm
                """, new() { ["noForm"] = noForm, ["terima"] = line.Penerimaan, ["baris"] = line.PenerimaanItem });
        }

        foreach (var receipt in lines.Select(l => l.Penerimaan!).Distinct())
        {
            await work.Run("""
                UPDATE tbterimabarang SET SubTotal=(SELECT SUM(HargaBeliNET) FROM tbterimabarang_item WHERE NoForm=@terima),
                  Diskon2='', TotalDiskon2=0, DPP=0, TotalPajak=0,
                  TotalNET=(SELECT SUM(HargaBeliNET) FROM tbterimabarang_item WHERE NoForm=@terima)
                WHERE NoForm=@terima
                """, new() { ["terima"] = receipt });
            var row = await work.Row("SELECT TglForm FROM tbterimabarang WHERE NoForm=@terima", new() { ["terima"] = receipt });
            // Hitungan harga pokok memakai nomor dan tanggal penerimaan, bukan faktur.
            work.Parameters["noForm"] = receipt;
            SetCostParameters(work, company, Convert.ToDateTime(row!["TglForm"], CultureInfo.InvariantCulture).Date);
            foreach (var sql in PurchaseHppSql.UpdateHpp("tbterimabarang"))
            {
                await work.Run(sql);
            }
        }

        work.Parameters["noForm"] = noForm;
        SetCostParameters(work, company, date);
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
    internal static async Task RefreshOrdersAsync(Work work, HashSet<(string NoForm, int NoItem)> lines)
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

        var perItem = await LegacyMySqlItemWarehouse.ReadAsync(work);
        // Tanpa "Gudang Per Item", semua baris ikut gudang faktur.
        string Warehouse(PurchaseDraftItem item) => perItem && !string.IsNullOrEmpty(item.KodeGudang) ? item.KodeGudang : draft.KodeGudang;
        foreach (var code in draft.Items.Select(Warehouse).Distinct())
        {
            Require(await work.Row("SELECT Kode FROM tbgudang WHERE Kode=@kode", new() { ["kode"] = code }) is not null, $"Gudang '{code}' tidak ditemukan.");
        }

        var consigned = draft.Items.Any(i => !string.IsNullOrEmpty(i.Konsinyasi));
        Require(!consigned || draft.Items.All(i => !string.IsNullOrEmpty(i.Konsinyasi) && string.IsNullOrEmpty(i.Pesanan) && string.IsNullOrEmpty(i.Penerimaan)),
            "Faktur dari konsinyasi tidak bisa dicampur dengan barang lain.");
        Require(!consigned || !draft.TerimaNanti, "Barang konsinyasi sudah diterima; tidak bisa diterima nanti.");
        Require(!consigned || draft.Items.Select(i => (i.Konsinyasi, i.KonsinyasiItem)).Distinct().Count() == draft.Items.Count,
            "Baris konsinyasi yang sama terisi dua kali.");
        // Tulisan diskon persen ikut dari konsinyasi selama potongannya tidak diubah.
        var discountTexts = new Dictionary<(string?, int), string>();

        var lines = new List<Line>();
        foreach (var input in draft.Items)
        {
            // TokoPro lama menulis desimal diskon dengan koma. Diskon persen menimpa diskon harga, kecuali hasilnya nol.
            var text = (input.Diskon ?? "").Trim().Replace('.', ',');
            var percentDiscount = text == "" ? 0 : LegacyMySqlSalesWriter.DiscountAmount(input.HargaSatuan, text);
            var draftItem = input with { Diskon = text, DiskonRp = percentDiscount != 0 ? percentDiscount : input.DiskonRp };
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
            if (!string.IsNullOrEmpty(draftItem.Penerimaan)) qtyK = await CheckReceiptLineAsync(work, company, draft, draftItem, Warehouse(draftItem));
            if (!string.IsNullOrEmpty(draftItem.Konsinyasi))
            {
                var source = await ConsignmentFlow.RequireAsync(work, true, draft.KodePemasok, draft.TglForm.Date, draftItem.Konsinyasi, draftItem.KonsinyasiItem,
                    draftItem.KodeBarang, draftItem.Satuan, draftItem.Qty, draft.NoForm);
                Require(Text(source["KodeGudang"]) == Warehouse(draftItem), $"Gudang '{item.Name}' harus sama dengan konsinyasi {draftItem.Konsinyasi} ({Text(source["KodeGudang"])}).");
                qtyK = Number(source["Ambil"]);
                if (Number(source["DiskonRp"]) == draftItem.DiskonRp) discountTexts[(draftItem.Konsinyasi, draftItem.KonsinyasiItem)] = Text(source["Diskon"]);
            }

            if (item.Type == "BRG")
            {
                Require(await work.Row("SELECT KodeBarang FROM tbqty WHERE KodeBarang=@barang AND KodeGudang=@gudang LIMIT 1",
                        new() { ["barang"] = draftItem.KodeBarang, ["gudang"] = Warehouse(draftItem) }) is not null,
                    $"'{item.Name}' belum terdaftar di {(perItem ? Warehouse(draftItem) : "gudang ini")}.");
            }

            if (!string.IsNullOrEmpty(draftItem.Pesanan))
            {
                Require(await work.Row("""
                    SELECT i.NoItem FROM tbpesanbeli_item i JOIN tbpesanbeli p ON p.NoForm=i.NoForm
                    WHERE i.NoForm=@pesanan AND i.NoItem=@baris AND i.KodeBarang=@barang AND p.KodePemasok=@pemasok
                    """, new() { ["pesanan"] = draftItem.Pesanan, ["baris"] = draftItem.PesananItem, ["barang"] = draftItem.KodeBarang, ["pemasok"] = draft.KodePemasok }) is not null,
                    $"Pesanan '{draftItem.Pesanan}' sudah diubah. Ambil ulang barangnya.");
            }

            Require(draftItem.DiskonJumlah >= 0 && draftItem.DiskonJumlah <= draftItem.Qty * (draftItem.HargaSatuan - draftItem.DiskonRp),
                $"Diskon jumlah '{item.Name}' melebihi jumlah barisnya.");
            var taxed = draft.KodePajak is not null && (draftItem.Pajak ?? item.TaxDefault);
            lines.Add(new Line(draftItem, item, taxed, qtyK, draftItem.Qty * (draftItem.HargaSatuan - draftItem.DiskonRp)));
        }

        var receiptLines = draft.Items.Where(i => !string.IsNullOrEmpty(i.Penerimaan)).ToList();
        Require(receiptLines.Count == 0 || receiptLines.Count == draft.Items.Count && receiptLines.All(i => string.IsNullOrEmpty(i.Pesanan)),
            "Faktur dari penerimaan tidak bisa dicampur dengan barang lain.");
        Require(receiptLines.Select(i => (i.Penerimaan, i.PenerimaanItem)).Distinct().Count() == receiptLines.Count,
            "Baris penerimaan yang sama terisi dua kali.");
        var receipts = receiptLines.Select(i => i.Penerimaan!).Distinct().ToList();

        // Cara TokoPro menghitung DPP untuk faktur campuran belum punya patokan.
        Require(lines.All(l => l.Taxed) || lines.All(l => !l.Taxed), "Campuran barang kena dan tidak kena pajak belum didukung.");

        // Uang dibulatkan menjauhi nol (fFormatCur); DPP dan pajak memakai Math.Round (bulatPPN).
        static decimal Money(decimal value) => Math.Round(value, 0, MidpointRounding.AwayFromZero);
        // Diskon jumlah dipotong sesudah JumlahHarga; SubTotal dan pembagian diskon faktur memakai nilai sesudahnya.
        var subTotal = lines.Sum(l => l.Gross - l.Draft.DiskonJumlah);
        Require(draft.Diskon <= subTotal, "Total Nett tidak boleh minus.");
        var afterDiscount = subTotal - draft.Diskon;
        var anyTaxed = lines[0].Taxed;
        var dpp = draft.KodePajak is null ? 0 : anyTaxed ? Math.Round(afterDiscount * factor) : Math.Round(afterDiscount);
        var taxTotal = anyTaxed ? Money(afterDiscount * percent * factor / 100) : 0;
        var total = afterDiscount + taxTotal;

        var totals = new PurchaseTotals(subTotal, draft.Diskon, dpp, taxTotal, total, lines.Select(l => l.Gross).ToList(), lines.Select(l => l.Draft.DiskonRp).ToList());
        if (!save) return totals;

        var date = draft.TglForm.Date;
        SetCostParameters(work, company, date);
        // Tanggal nota pemasok tidak ada di layar; saat ubah dipertahankan.
        var supplierDate = before is null ? date : Convert.ToDateTime(before["TglPemasok"], CultureInfo.InvariantCulture).Date;

        // Jasa kirim mengikuti data pemasok; saat ubah dengan pemasok yang sama, isian lama dipertahankan.
        var orders = draft.Items.Where(i => !string.IsNullOrEmpty(i.Pesanan)).Select(i => i.Pesanan!).Distinct().ToList();
        var courierSource = before is not null && Text(before["KodePemasok"]) == draft.KodePemasok
            ? before
            : receipts.Count > 0
            ? await work.Row("SELECT KodeJasaKirim FROM tbterimabarang WHERE NoForm=@kode", new() { ["kode"] = receipts[0] })
            : orders.Count > 0
            ? await work.Row("SELECT KodeJasaKirim FROM tbpesanbeli WHERE NoForm=@kode", new() { ["kode"] = orders[0] })
            : await work.Row("SELECT KodeJasaKirim FROM tbpemasok WHERE Kode=@kode", new() { ["kode"] = draft.KodePemasok });
        var courier = courierSource is null ? "" : Text(courierSource["KodeJasaKirim"]);

        var header = new Dictionary<string, object?>(work.Parameters)
        {
            ["jasaKirim"] = courier == "" ? null : courier,
            ["tipePilih"] = consigned ? "KN" : receipts.Count > 0 ? "TB" : orders.Count > 0 ? "PB" : "",
            ["tipeKirim"] = consigned || receipts.Count > 0 ? "A" : draft.TerimaNanti ? "L" : "I",
            ["statusKirim"] = draft.TerimaNanti && receipts.Count == 0 ? "A" : "P",
            ["memprosesTb"] = string.Join(" ", receipts.Select(r => r + ";")),
            ["memprosesKn"] = string.Join(" ", draft.Items.Where(i => !string.IsNullOrEmpty(i.Konsinyasi)).Select(i => i.Konsinyasi + ";").Distinct()),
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
              KodeGudang=@gudangFaktur, KodeJasaKirim=@jasaKirim, TipeKirim=@tipeKirim, StatusKirim=@statusKirim, KodeMU=@mataUang, KursMU=1, KursInfo='',
              SubTotal=@sub, Diskon2='', TotalDiskon2=@diskon, KodePajak=@pajak, PersenPajak=@persen, bInclusive='0',
              DPP=@dpp, TotalPajak=@totalPajak, BiayaKirim=0, TotalNET=@total, TotalJenis='', TotalQty='', Catatan=@catatan,
              TipePilih=@tipePilih, MemprosesPB=@memprosesPb, MemprosesTB=@memprosesTb, MemprosesKN=@memprosesKn, bLunas='0',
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
        var consignmentLines = edit ? await ConsignmentFlow.ReadLinesAsync(work, "tbfakturbeli_item") : [];

        if (edit)
        {
            await ReleaseReceiptsAsync(work);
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
            var gross = line.Gross - line.Draft.DiskonJumlah;
            var cost = subTotal == 0 ? gross : gross - gross * (draft.Diskon / subTotal);
            var net = Money(line.Taxed ? cost * (100 + percent * factor) / 100 : cost);
            // Barang dari penerimaan sudah masuk stok saat diterima.
            var fromReceipt = !string.IsNullOrEmpty(line.Draft.Penerimaan);
            // Terima nanti: stok baru masuk saat diterima.
            var fromConsignment = !string.IsNullOrEmpty(line.Draft.Konsinyasi);
            var movesStock = line.Item.Type == "BRG" && !fromReceipt && !fromConsignment && !draft.TerimaNanti;
            await work.Run("""
                INSERT INTO tbfakturbeli_item (NoForm, NoItem, KodeGudang, KodeBarang, KodeInput, NamaBarang, Qty, Satuan, HargaSatuan,
                  Diskon, DiskonRp, bPajak, JumlahHarga, DiskonRp2, JumlahHargaNET, HargaBeliNET, NETDiskonItem, NETDiskonFaktur,
                  TglExpired, PersenFBK, JumlahFBK, bClosed, QtyK, HargaSatuanK, QtyTerimaK, PB_Terproses, PB_NoItem,
                  TB_Terproses, TB_NoItem, KN_Terproses, KN_NoItem, CatatanItem, QtyR, QtyT, HPPK, FBKK, AvgHargaBeliK, KodeAset, Kubikasi)
                VALUES (@noForm, @no, @gudang, @barang, @barang, @nama, @qty, @satuan, @harga, @diskon, @diskonRp, @kena, @jumlah, @diskonJumlah, @net, @hbn, 0, 0,
                  @expired, 0, 0, @selesai, @qtyK, @hargaK, @diterima, @pesanan, @pesananItem, @terima, @terimaItem, @konsinyasi, @konsinyasiItem, '', @gerak, @gerak, 0, 0, 0, NULL, 0)
                """,
                new()
                {
                    ["noForm"] = draft.NoForm, ["no"] = i + 1, ["gudang"] = Warehouse(line.Draft), ["barang"] = line.Draft.KodeBarang,
                    ["nama"] = line.Item.Name, ["qty"] = line.Draft.Qty, ["satuan"] = line.Draft.Satuan, ["harga"] = line.Draft.HargaSatuan,
                    ["diskon"] = line.Draft.Diskon != "" ? line.Draft.Diskon : discountTexts.GetValueOrDefault((line.Draft.Konsinyasi, line.Draft.KonsinyasiItem), ""),
                    ["diskonJumlah"] = line.Draft.DiskonJumlah,
                    ["konsinyasi"] = fromConsignment ? line.Draft.Konsinyasi : null,
                    ["konsinyasiItem"] = fromConsignment ? line.Draft.KonsinyasiItem : 0,
                    ["diskonRp"] = line.Draft.DiskonRp, ["expired"] = LegacyMySqlExpiry.ToDb(line.Draft.TglExpired), ["kena"] = line.Taxed ? "1" : "0", ["jumlah"] = line.Gross, ["net"] = net,
                    ["hbn"] = Money(cost), ["qtyK"] = line.QtyK, ["hargaK"] = Money(net / line.QtyK), ["gerak"] = movesStock ? line.QtyK : 0,
                    ["selesai"] = draft.TerimaNanti ? "0" : "1", ["diterima"] = draft.TerimaNanti ? 0 : line.QtyK,
                    ["pesanan"] = string.IsNullOrEmpty(line.Draft.Pesanan) ? null : line.Draft.Pesanan,
                    ["pesananItem"] = string.IsNullOrEmpty(line.Draft.Pesanan) ? 0 : line.Draft.PesananItem,
                    ["terima"] = fromReceipt ? line.Draft.Penerimaan : null,
                    ["terimaItem"] = fromReceipt ? line.Draft.PenerimaanItem : 0,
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
        await ApplyToReceiptsAsync(work, company, date, draft.NoForm, receiptLines);
        foreach (var sql in PurchaseHppSql.UpdateHpp().Concat(PurchaseHppSql.UpdatePurchasePrice()))
        {
            await work.Run(sql);
        }

        orderLines.UnionWith(draft.Items.Where(i => !string.IsNullOrEmpty(i.Pesanan)).Select(i => (i.Pesanan!, i.PesananItem)));
        await RefreshOrdersAsync(work, orderLines);
        consignmentLines.UnionWith(await ConsignmentFlow.ReadLinesAsync(work, "tbfakturbeli_item"));
        await ConsignmentFlow.RefreshAsync(work, consignmentLines, returned: false);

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
}

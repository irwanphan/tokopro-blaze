using System.Globalization;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

public sealed record TransferDraftItem(string KodeBarang, decimal Qty, string Satuan, string Catatan = "");
public sealed record TransferDraft(
    string NoForm, DateTime TglForm, string GudangDari, string GudangTuju, string Catatan, List<TransferDraftItem> Items);
public sealed record StoredTransfer(TransferDraft Draft, int Versi);
public sealed record TransferRow(string NoForm, DateTime TglForm, string Dari, string Tuju, string Qty, string Catatan);
public sealed record TransferStock(string Gudang, decimal Qty, decimal QtyReady);

/// <summary>
/// Mutasi antar gudang: stok fisik dan siap jual pindah dari gudang asal ke gudang tujuan. Tidak ada harga, jurnal
/// ataupun perubahan harga pokok. Barang paket, nomor seri, dan tanggal kedaluwarsa belum didukung.
/// </summary>
public sealed class LegacyMySqlTransferWriter(string connectionString)
{
    private const string ChangedByOther = "Mutasi sudah diubah atau dihapus user lain. Buka ulang.";

    public async Task<string> NextNumberAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var prefix = "M/" + date.ToString("yy/MM/", CultureInfo.InvariantCulture);
        await using var work = await Work.OpenAsync(connectionString, prefix, cancellationToken);
        var row = await work.Row("SELECT IFNULL(MAX(CAST(SUBSTRING(NoForm, 9) AS UNSIGNED)), 0) N FROM tbmutasigudang WHERE NoForm LIKE CONCAT(@noForm,'%')");
        return prefix + (Number(row!["N"]) + 1).ToString("000000", CultureInfo.InvariantCulture);
    }

    public async Task<List<TransferRow>> ListAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows("""
            SELECT NoForm, TglForm, IFNULL(KodeGudangDari,'') Dari, IFNULL(KodeGudangTuju,'') Tuju, IFNULL(TotalQty,'') Qty, IFNULL(Catatan,'') Catatan
            FROM tbmutasigudang WHERE TglForm BETWEEN @from AND @to ORDER BY TglForm DESC, NoForm DESC LIMIT 5000
            """, new() { ["from"] = from.Date, ["to"] = to.Date });
        return rows.Select(r => new TransferRow(Text(r["NoForm"]), Date(r["TglForm"]), Text(r["Dari"]), Text(r["Tuju"]), Text(r["Qty"]), Text(r["Catatan"]))).ToList();
    }

    public async Task<List<TransferStock>> StockAsync(string code, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows(
            "SELECT KodeGudang, IFNULL(SUM(Qty),0) Qty, IFNULL(SUM(QtyReady),0) QtyReady FROM tbqty WHERE KodeBarang=@barang GROUP BY KodeGudang",
            new() { ["barang"] = code });
        return rows.Select(r => new TransferStock(Text(r["KodeGudang"]), Number(r["Qty"]), Number(r["QtyReady"]))).ToList();
    }

    public async Task<StoredTransfer> LoadAsync(string noForm, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, versi) = await ReadEditableAsync(work);
        var items = await work.Rows("SELECT KodeBarang, Qty, Satuan, IFNULL(CatatanItem,'') CatatanItem FROM tbmutasigudang_item WHERE NoForm=@noForm ORDER BY NoItem");
        return new StoredTransfer(new TransferDraft(
            noForm, Date(header["TglForm"]), Text(header["KodeGudangDari"]), Text(header["KodeGudangTuju"]), Text(header["Catatan"]),
            items.Select(i => new TransferDraftItem(Text(i["KodeBarang"]), Number(i["Qty"]), Text(i["Satuan"]), Text(i["CatatanItem"]))).ToList()), versi);
    }

    public Task SaveAsync(TransferDraft draft, string userId, string workstation, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, null, cancellationToken);

    public Task UpdateAsync(TransferDraft draft, int versi, string userId, string workstation, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, versi, cancellationToken);

    public async Task DeleteAsync(string noForm, int versi, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, stored) = await ReadEditableAsync(work);
        Require(stored == versi, ChangedByOther);
        var date = Date(header["TglForm"]);
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, await ReadCompanyAsync(work), date);

        // Berbeda dari modul lain, log hapus mutasi di TokoPro diawali nomor dan tanggalnya.
        var log = $"{noForm} [{Day(date)}]|{Summary(header)}";
        // TokoPro hanya mencatat rincian barang yang dihapus kalau aplikasi SalesPro dipakai.
        if (((int)Number((await work.Row("SELECT bPakaiSalesPro N FROM tbumum LIMIT 1"))!["N"]) & 1) == 1)
        {
            var items = await work.Row(
                "SELECT CONCAT('<item>',GROUP_CONCAT(CONCAT(KodeBarang,'=',Qty+'',' ',Satuan) SEPARATOR ';'),'</item>') item FROM tbmutasigudang_item WHERE NoForm=@noForm");
            log += "|" + Text(items!["item"]);
        }

        var touched = await ReadTouchedAsync(work);
        await MoveStockAsync(work, header, back: true);
        await RequireNotNegativeAsync(work, touched);
        await DeleteJournalAsync(work);
        await work.Run("DELETE FROM tbmutasigudang_item WHERE NoForm=@noForm");
        await work.Run("DELETE FROM tbmutasigudang WHERE NoForm=@noForm");
        // Versi negatif menandai mutasi yang sudah dihapus.
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('M', @noForm, -1) ON DUPLICATE KEY UPDATE Versi=-(ABS(Versi)+1)");
        await LogAsync(work, userId, workstation, "HAPUS", date, log, "");
        await work.CommitAsync();
    }

    private async Task WriteAsync(TransferDraft draft, string userId, string workstation, int? versi, CancellationToken cancellationToken)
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

    private static async Task RunAsync(Work work, TransferDraft draft, string userId, string workstation, int? versi)
    {
        var edit = versi is not null;
        var date = draft.TglForm.Date;
        Require(draft.NoForm.Length > 0, "No Form belum diisi.");
        Require(draft.GudangDari != "" && draft.GudangTuju != "", "Gudang belum diisi.");
        Require(draft.GudangDari != draft.GudangTuju, "Gudang asal dan tujuan tidak boleh sama.");
        Require(draft.Items.Count > 0, "Barang belum diisi.");
        foreach (var gudang in new[] { draft.GudangDari, draft.GudangTuju })
            Require(await work.Row("SELECT Kode FROM tbgudang WHERE Kode=@kode", new() { ["kode"] = gudang }) is not null, $"Gudang '{gudang}' tidak ditemukan.");

        var company = await ReadCompanyAsync(work);
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, date);

        Dictionary<string, object>? before = null;
        var beforeLog = "";
        var touched = new HashSet<(string Gudang, string Barang)>();
        if (edit)
        {
            var (header, stored) = await ReadEditableAsync(work);
            Require(stored == versi, ChangedByOther);
            await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, Date(header["TglForm"]));
            before = header;
            beforeLog = $"{draft.NoForm} [{Day(Date(header["TglForm"]))}]|{Summary(header)}";
            touched = await ReadTouchedAsync(work);
            await MoveStockAsync(work, before, back: true);
            await work.Run("DELETE FROM tbmutasigudang_item WHERE NoForm=@noForm");
        }
        else
        {
            Require(await work.Row("SELECT NoForm FROM tbmutasigudang WHERE NoForm=@noForm") is null, $"No Form '{draft.NoForm}' sudah digunakan.");
            await work.Run("INSERT INTO tbmutasigudang (NoForm, TglForm, bCetak) VALUES (@noForm, @tgl, '0')",
                new() { ["noForm"] = draft.NoForm, ["tgl"] = date });
        }

        await work.Run("""
            UPDATE tbmutasigudang SET TglForm=@tgl, NoPrefix='', KodeGudangDari=@dari, KodeGudangTuju=@tuju, TotalJenis='', TotalQty='',
              Catatan=@catatan, NoFormDokInduk=NULL
            WHERE NoForm=@noForm
            """,
            new() { ["noForm"] = draft.NoForm, ["tgl"] = date, ["dari"] = draft.GudangDari, ["tuju"] = draft.GudangTuju, ["catatan"] = draft.Catatan });

        var needed = new Dictionary<string, (string Name, decimal Qty)>();
        for (var i = 0; i < draft.Items.Count; i++)
        {
            var item = draft.Items[i];
            var row = await work.Row(
                "SELECT Kode, Nama, KodeTipeBarang, bSerialNumber, Satuan1, Satuan2, Satuan3, Satuan4, QtyBagi1, QtyBagi2, QtyBagi3 FROM tbbarang WHERE Kode=@kode",
                new() { ["kode"] = item.KodeBarang })
                ?? throw new PurchaseRejectedException($"Barang '{item.KodeBarang}' tidak ditemukan.");
            var code = Text(row["Kode"]);
            var name = Text(row["Nama"]);
            var type = Text(row["KodeTipeBarang"]);
            Require(type is "BRG" or "NON", $"'{name}' bertipe {type}; mutasinya belum didukung.");
            Require(!Flag(row["bSerialNumber"]), $"'{name}' memakai nomor seri; belum didukung.");
            Require(item.Qty > 0, "Qty belum diisi.");
            var units = new[] { Text(row["Satuan1"]), Text(row["Satuan2"]), Text(row["Satuan3"]), Text(row["Satuan4"]) };
            var unit = Array.FindIndex(units, u => u != "" && u.Equals(item.Satuan, StringComparison.OrdinalIgnoreCase));
            Require(unit >= 0, $"Satuan salah untuk '{name}'.");
            decimal[] factors = [Number(row["QtyBagi1"]), Number(row["QtyBagi2"]), Number(row["QtyBagi3"]), 1];
            var qtyK = item.Qty * (factors[unit] == 0 ? 1 : factors[unit]);
            var moved = type == "BRG" ? qtyK : 0;
            if (moved > 0)
            {
                needed[code] = (name, needed.GetValueOrDefault(code).Qty + moved);
                foreach (var gudang in new[] { draft.GudangDari, draft.GudangTuju })
                {
                    Require(await work.Row("SELECT KodeBarang FROM tbqty WHERE KodeBarang=@barang AND KodeGudang=@gudang LIMIT 1",
                        new() { ["barang"] = code, ["gudang"] = gudang }) is not null, $"'{name}' belum terdaftar di {gudang}.");
                    touched.Add((gudang, code));
                }
            }

            await work.Run("""
                INSERT INTO tbmutasigudang_item (NoForm, NoItem, KodeBarang, KodeInput, NamaBarang, Qty, Satuan, QtyK, CatatanItem, KodePaket, QtyR, QtyT, TglExpired)
                VALUES (@noForm, @no, @barang, @barang, @nama, @qty, @satuan, @qtyK, @catatan, NULL, @gerak, @gerak, '9999-12-31')
                """,
                new()
                {
                    ["noForm"] = draft.NoForm, ["no"] = i + 1, ["barang"] = code, ["nama"] = name, ["qty"] = item.Qty,
                    ["satuan"] = units[unit], ["qtyK"] = qtyK, ["catatan"] = item.Catatan, ["gerak"] = moved,
                });
        }

        // Stok gudang asal harus cukup, baik fisik maupun siap jual.
        foreach (var (code, (name, qty)) in needed)
        {
            var stock = await work.Row("SELECT IFNULL(SUM(Qty),0) Qty, IFNULL(SUM(QtyReady),0) QtyReady FROM tbqty WHERE KodeBarang=@barang AND KodeGudang=@gudang",
                new() { ["barang"] = code, ["gudang"] = draft.GudangDari });
            var available = Math.Min(Number(stock!["Qty"]), Number(stock["QtyReady"]));
            Require(qty <= available, $"Stok '{name}' di gudang asal tidak cukup (tersedia {available:0.##}).");
        }

        var after = new Dictionary<string, object> { ["KodeGudangDari"] = draft.GudangDari, ["KodeGudangTuju"] = draft.GudangTuju };
        await MoveStockAsync(work, after, back: false);
        await RequireNotNegativeAsync(work, touched);
        await work.Run("""
            UPDATE tbmutasigudang SET
              TotalQty=(SELECT GROUP_CONCAT(QtySat SEPARATOR ', ') FROM
                         (SELECT CONCAT(SUM(tbitem.Qty)+'',' ',tbitem.Satuan) AS QtySat FROM tbmutasigudang_item AS tbitem
                          WHERE tbitem.NoForm=@noForm AND tbitem.KodePaket IS NULL GROUP BY tbitem.Satuan) AS tb1),
              TotalJenis=(SELECT IFNULL(COUNT(DISTINCT(tbitem.KodeBarang)),0) FROM tbmutasigudang_item AS tbitem WHERE tbitem.NoForm=@noForm AND tbitem.KodePaket IS NULL)
            WHERE NoForm=@noForm
            """);
        await work.Run("UPDATE tbumum SET TglReposting=@tgl WHERE TglReposting>@tgl", new() { ["tgl"] = date });
        await DeleteJournalAsync(work);
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('M', @noForm, 1) ON DUPLICATE KEY UPDATE Versi=ABS(Versi)+1");

        var summary = Summary((await work.Row("SELECT * FROM tbmutasigudang WHERE NoForm=@noForm"))!);
        if (edit) await LogAsync(work, userId, workstation, "UBAH", date, beforeLog, $"{draft.NoForm} [{Day(date)}]|{summary}");
        else await LogAsync(work, userId, workstation, "BARU", date, summary, "");
    }

    /// <summary>Mutasi yang dibuat dari dokumen lain atau memakai fitur yang belum didukung ditolak, supaya isinya tidak hilang.</summary>
    private static async Task<(Dictionary<string, object> Header, int Versi)> ReadEditableAsync(Work work)
    {
        var header = await work.Row("SELECT * FROM tbmutasigudang WHERE NoForm=@noForm FOR UPDATE")
            ?? throw new PurchaseRejectedException("Mutasi tidak ditemukan.");
        Require(Text(header["NoFormDokInduk"]) == "", $"Mutasi ini dibuat dari dokumen {Text(header["NoFormDokInduk"])}; ubah lewat TokoPro lama.");
        Require(Text(header["NoPrefix"]) == "" && await work.Row("""
            SELECT NoItem FROM tbmutasigudang_item WHERE NoForm=@noForm
              AND (KodePaket IS NOT NULL OR IFNULL(TglExpired,'9999-12-31')<>'9999-12-31') LIMIT 1
            """) is null && await work.Row("SELECT NoForm FROM tbsn WHERE TipeForm='M' AND NoForm=@noForm LIMIT 1") is null,
            "Mutasi ini memakai fitur yang belum didukung; ubah atau hapus lewat TokoPro lama.");

        var version = await work.Row("SELECT Versi FROM tbversiform WHERE TipeForm='M' AND NoForm=@noForm");
        return (header, version is null ? 0 : (int)Number(version["Versi"]));
    }

    /// <summary>Terapkan (atau batalkan, kalau back) perpindahan stok menurut baris yang tersimpan.</summary>
    private static async Task MoveStockAsync(Work work, Dictionary<string, object> header, bool back)
    {
        foreach (var (gudang, sign) in new[] { (Text(header["KodeGudangDari"]), -1), (Text(header["KodeGudangTuju"]), 1) })
        {
            await work.Run("""
                UPDATE tbqty, (SELECT KodeBarang, IFNULL(SUM(QtyT),0) QtyT, IFNULL(SUM(QtyR),0) QtyR FROM tbmutasigudang_item WHERE NoForm=@noForm GROUP BY KodeBarang) t1
                SET tbqty.Qty=tbqty.Qty+@arah*t1.QtyT, tbqty.QtyReady=tbqty.QtyReady+@arah*t1.QtyR
                WHERE tbqty.KodeGudang=@gudang AND tbqty.KodeBarang=t1.KodeBarang
                """, new() { ["noForm"] = work.Parameters["noForm"], ["gudang"] = gudang, ["arah"] = back ? -sign : sign });
        }
    }

    private static async Task<HashSet<(string Gudang, string Barang)>> ReadTouchedAsync(Work work) =>
        (await work.Rows("""
            SELECT g.Gudang, i.KodeBarang FROM tbmutasigudang_item i
            JOIN (SELECT NoForm, KodeGudangDari Gudang FROM tbmutasigudang WHERE NoForm=@noForm
                  UNION ALL SELECT NoForm, KodeGudangTuju FROM tbmutasigudang WHERE NoForm=@noForm) g ON g.NoForm=i.NoForm
            WHERE i.QtyT<>0
            """)).Select(r => (Text(r["Gudang"]), Text(r["KodeBarang"]))).ToHashSet();

    // Membatalkan mutasi tidak boleh membuat stok minus, misalnya barang di gudang tujuan sudah terjual.
    private static async Task RequireNotNegativeAsync(Work work, HashSet<(string Gudang, string Barang)> touched)
    {
        foreach (var (gudang, barang) in touched)
        {
            var row = await work.Row("SELECT IFNULL(SUM(Qty),0) Qty, IFNULL(SUM(QtyReady),0) QtyReady FROM tbqty WHERE KodeBarang=@barang AND KodeGudang=@gudang",
                new() { ["barang"] = barang, ["gudang"] = gudang });
            Require(Number(row!["Qty"]) >= 0 && Number(row["QtyReady"]) >= 0,
                $"Stok {barang} di {gudang} akan minus; barangnya sudah terpakai transaksi lain.");
        }
    }

    private static async Task DeleteJournalAsync(Work work)
    {
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('M/',@noForm,'/K')");
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('M/',@noForm,'/T')");
    }

    private static async Task<Dictionary<string, object>> ReadCompanyAsync(Work work) =>
        await work.Row("SELECT * FROM tbumum LIMIT 1") ?? throw new PurchaseRejectedException("Pengaturan perusahaan tidak ditemukan.");

    /// <summary>"Gudang asal to gudang tujuan|qty (n jenis)" seperti yang dicatat TokoPro.</summary>
    private static string Summary(Dictionary<string, object> header) =>
        $"{Text(header["KodeGudangDari"])} to {Text(header["KodeGudangTuju"])}|{Text(header["TotalQty"])} ({Text(header["TotalJenis"])} jenis)";

    private static Task LogAsync(Work work, string userId, string workstation, string type, DateTime date, string before, string after) =>
        work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, 'Mutasi antar Gudang', CONCAT(@noForm,' [',DATE_FORMAT(@tanggal,'%Y-%m-%d'),']'), @tipe, CURDATE(), CURTIME(), @awal, @akhir)
            """,
            new() { ["user"] = userId, ["komputer"] = workstation, ["noForm"] = work.Parameters["noForm"], ["tanggal"] = date, ["tipe"] = type, ["awal"] = before, ["akhir"] = after });

    private static string Day(DateTime date) => date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
    private static string Text(object value) => value is DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    private static decimal Number(object value) => value is DBNull || Text(value) == "" ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
    private static DateTime Date(object value) => Convert.ToDateTime(value, CultureInfo.InvariantCulture).Date;
    private static bool Flag(object value) => Text(value) is "1" or "True";

    private static void Require(bool ok, string message)
    {
        if (!ok) throw new PurchaseRejectedException(message);
    }
}

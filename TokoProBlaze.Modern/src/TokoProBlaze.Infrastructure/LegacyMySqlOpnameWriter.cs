using System.Globalization;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

/// <summary>Hasil hitung fisik per satuan barang.</summary>
public sealed record OpnameDraftItem(string KodeBarang, decimal Qty1, decimal Qty2, decimal Qty3, decimal Qty4, string Catatan = "", string Catatan2 = "");
public sealed record OpnameDraft(string NoForm, DateTime TglForm, string KodeGudang, string Catatan, List<OpnameDraftItem> Items);
public sealed record StoredOpname(OpnameDraft Draft, int Versi, string NoKoreksi, List<decimal> QtyReady);
public sealed record OpnameRow(string NoForm, DateTime TglForm, string Gudang, string TotalJenis, string Catatan, int Cetak, string NoKoreksi);
public sealed record OpnameDetailRow(
    string NoForm, DateTime Tanggal, string Gudang, string Kode, string Nama, string QtyOpname, string QtyReady, string QtySelisih,
    string Rak, string CatatanItem, string Catatan, string NoKoreksi);
public sealed record OpnameStock(string Gudang, decimal QtyReady);
/// <param name="Satuan">Empat posisi satuan; kosong berarti tidak dipakai.</param>
public sealed record OpnameItem(string Kode, string Nama, List<string> Satuan, List<decimal> Isi, List<OpnameStock> Stok);

/// <summary>
/// Stok opname TokoPro: hanya mencatat hasil hitung dan stok sistem saat itu, tidak mengubah stok. Stok baru berubah lewat
/// Koreksi Stok yang dibuat dari opname. Barang paket, nomor seri, dan tanggal kedaluwarsa belum didukung.
/// </summary>
public sealed class LegacyMySqlOpnameWriter(string connectionString)
{
    private const string ChangedByOther = "Opname sudah diubah atau dihapus user lain. Buka ulang.";

    public async Task<string> NextNumberAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var prefix = "O/" + date.ToString("yy/MM/", CultureInfo.InvariantCulture);
        await using var work = await Work.OpenAsync(connectionString, prefix, cancellationToken);
        var row = await work.Row("SELECT IFNULL(MAX(CAST(SUBSTRING(NoForm, 9) AS UNSIGNED)), 0) N FROM tbopnamestok WHERE NoForm LIKE CONCAT(@noForm,'%')");
        return prefix + (Number(row!["N"]) + 1).ToString("000000", CultureInfo.InvariantCulture);
    }

    public async Task<List<OpnameRow>> ListAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows("""
            SELECT o.NoForm, o.TglForm, o.KodeGudang, o.TotalJenis, o.Catatan, o.bCetak, k.NoForm NoKoreksi
            FROM tbopnamestok o LEFT JOIN tbkoreksistok k ON k.O_NoForm=o.NoForm
            WHERE o.TglForm BETWEEN @from AND @to ORDER BY o.TglForm DESC, o.NoForm DESC LIMIT 5000
            """, new() { ["from"] = from.Date, ["to"] = to.Date });
        return rows.Select(r => new OpnameRow(Text(r["NoForm"]), Date(r["TglForm"]), Text(r["KodeGudang"]), Text(r["TotalJenis"]),
            Text(r["Catatan"]), (int)Number(r["bCetak"]), Text(r["NoKoreksi"]))).ToList();
    }

    public async Task<List<OpnameDetailRow>> DetailAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows("""
            SELECT o.NoForm, o.TglForm, o.KodeGudang, i.KodeBarang, i.NamaBarang, i.CatatanItem, o.Catatan, k.NoForm NoKoreksi,
              QTY_FORMAT(i.KodeBarang, i.QtyK, NULL, ' ', ',') QtyOpname,
              QTY_FORMAT(i.KodeBarang, i.QtyReady, NULL, ' ', ',') QtyReady,
              CONCAT(IF(i.QtyK-i.QtyReady>0,'gudang lebih ','gudang kurang '),
                     REPLACE(QTY_FORMAT(i.KodeBarang, i.QtyK-i.QtyReady, NULL, ' ', ','),'-','')) QtySelisih,
              (SELECT q.Rak FROM tbqty q WHERE q.KodeGudang=o.KodeGudang AND q.KodeBarang=i.KodeBarang LIMIT 1) Rak
            FROM tbopnamestok o LEFT JOIN tbkoreksistok k ON k.O_NoForm=o.NoForm, tbopnamestok_item i, tbbarang b
            WHERE o.TglForm BETWEEN @from AND @to AND o.NoForm=i.NoForm AND i.KodeBarang=b.Kode AND i.KodePaket IS NULL
            ORDER BY i.KodeBarang, i.NoItem, o.NoForm
            """, new() { ["from"] = from.Date, ["to"] = to.Date });
        return rows.Select(r => new OpnameDetailRow(Text(r["NoForm"]), Date(r["TglForm"]), Text(r["KodeGudang"]), Text(r["KodeBarang"]),
            Text(r["NamaBarang"]), Text(r["QtyOpname"]), Text(r["QtyReady"]), Text(r["QtySelisih"]), Text(r["Rak"]),
            Text(r["CatatanItem"]), Text(r["Catatan"]), Text(r["NoKoreksi"]))).ToList();
    }

    /// <summary>Satuan, isi, dan stok ready per gudang untuk satu barang.</summary>
    public async Task<OpnameItem> ItemAsync(string code, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var row = await ReadItemAsync(work, code);
        var stock = await work.Rows("SELECT KodeGudang, IFNULL(SUM(QtyReady),0) QtyReady FROM tbqty WHERE KodeBarang=@barang GROUP BY KodeGudang",
            new() { ["barang"] = code });
        return new OpnameItem(Text(row["Kode"]), Text(row["Nama"]), Units(row), Factors(row).ToList(),
            stock.Select(s => new OpnameStock(Text(s["KodeGudang"]), Number(s["QtyReady"]))).ToList());
    }

    public async Task<StoredOpname> LoadAsync(string noForm, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var header = await work.Row("SELECT * FROM tbopnamestok WHERE NoForm=@noForm")
            ?? throw new PurchaseRejectedException("Stok opname tidak ditemukan.");
        var items = await work.Rows("SELECT KodeBarang, Qty1, Qty2, Qty3, Qty4, IFNULL(CatatanItem,'') CatatanItem, IFNULL(CatatanItem2,'') CatatanItem2, QtyReady FROM tbopnamestok_item WHERE NoForm=@noForm ORDER BY NoItem");
        var version = await work.Row("SELECT Versi FROM tbversiform WHERE TipeForm='O' AND NoForm=@noForm");
        return new StoredOpname(
            new OpnameDraft(noForm, Date(header["TglForm"]), Text(header["KodeGudang"]), Text(header["Catatan"]),
                items.Select(i => new OpnameDraftItem(Text(i["KodeBarang"]), Number(i["Qty1"]), Number(i["Qty2"]), Number(i["Qty3"]),
                    Number(i["Qty4"]), Text(i["CatatanItem"]), Text(i["CatatanItem2"]))).ToList()),
            version is null ? 0 : (int)Number(version["Versi"]),
            await AdjustmentOfAsync(work),
            items.Select(i => Number(i["QtyReady"])).ToList());
    }

    /// <summary>Isi awal Koreksi Stok dari selisih opname, dipecah per satuan seperti tombol "Buat Koreksi" di desktop.</summary>
    public async Task<AdjustmentDraft> AdjustmentDraftAsync(string noForm, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var header = await work.Row("SELECT * FROM tbopnamestok WHERE NoForm=@noForm")
            ?? throw new PurchaseRejectedException("Stok opname tidak ditemukan.");
        var existing = await AdjustmentOfAsync(work);
        Require(existing == "", $"Opname ini sudah punya koreksi {existing}.");
        var rows = await work.Rows("SELECT KodeBarang, QtyK, QtyReady, IFNULL(CatatanItem,'') CatatanItem FROM tbopnamestok_item WHERE NoForm=@noForm ORDER BY NoItem");

        List<AdjustmentDraftItem> lines = [];
        foreach (var r in rows)
        {
            var difference = Number(r["QtyK"]) - Number(r["QtyReady"]);
            if (difference == 0) continue;
            var item = await ReadItemAsync(work, Text(r["KodeBarang"]));
            var units = Units(item);
            var factors = Factors(item);
            var sign = Math.Sign(difference);
            var rest = Math.Abs(difference);
            for (var level = 0; level < 3; level++)
            {
                if (units[level] == "" || factors[level] <= 1) continue;
                var count = Math.Truncate(rest / factors[level]);
                if (count == 0) continue;
                lines.Add(new(Text(item["Kode"]), sign * count, units[level], Text(r["CatatanItem"])));
                rest -= count * factors[level];
            }

            if (rest != 0)
            {
                var smallest = units.FindLastIndex(u => u != "");
                Require(smallest >= 0, $"'{Text(item["Nama"])}' tidak punya satuan.");
                lines.Add(new(Text(item["Kode"]), sign * rest, units[smallest], Text(r["CatatanItem"])));
            }
        }

        Require(lines.Count > 0, "Tidak ada selisih, jadi tidak perlu koreksi.");
        return new AdjustmentDraft("", Date(header["TglForm"]), Text(header["KodeGudang"]), Text(header["Catatan"]), lines, null, noForm);
    }

    public Task SaveAsync(OpnameDraft draft, string userId, string workstation, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, null, cancellationToken);

    public Task UpdateAsync(OpnameDraft draft, int versi, string userId, string workstation, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, versi, cancellationToken);

    public async Task DeleteAsync(string noForm, int versi, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var header = await LockAsync(work, versi);
        var date = Date(header["TglForm"]);
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, await ReadCompanyAsync(work), date);

        var log = Summary(header);
        // TokoPro hanya mencatat rincian barang yang dihapus kalau aplikasi SalesPro dipakai.
        if (((int)Number((await work.Row("SELECT bPakaiSalesPro N FROM tbumum LIMIT 1"))!["N"]) & 1) == 1)
        {
            var items = await work.Row(
                "SELECT CONCAT('<item>',GROUP_CONCAT(CONCAT(KodeBarang,'=',QtyK+'') SEPARATOR ';'),'</item>') item FROM tbopnamestok_item WHERE NoForm=@noForm");
            log += "|" + Text(items!["item"]);
        }

        await work.Run("DELETE FROM tbopnamestok_item WHERE NoForm=@noForm");
        await work.Run("DELETE FROM tbopnamestok WHERE NoForm=@noForm");
        await work.Run("UPDATE tbumum SET TglReposting=@tgl WHERE TglReposting>@tgl", new() { ["tgl"] = date });
        // Versi negatif menandai opname yang sudah dihapus.
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('O', @noForm, -1) ON DUPLICATE KEY UPDATE Versi=-(ABS(Versi)+1)");
        await LogAsync(work, userId, workstation, "HAPUS", date, log, "");
        await work.CommitAsync();
    }

    private async Task WriteAsync(OpnameDraft draft, string userId, string workstation, int? versi, CancellationToken cancellationToken)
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

    private static async Task RunAsync(Work work, OpnameDraft draft, string userId, string workstation, int? versi)
    {
        var date = draft.TglForm.Date;
        Require(draft.NoForm.Length > 0, "No Form belum diisi.");
        Require(draft.Items.Count > 0, "Barang belum diisi.");
        Require(await work.Row("SELECT Kode FROM tbgudang WHERE Kode=@kode", new() { ["kode"] = draft.KodeGudang }) is not null, "Gudang belum diisi.");
        var company = await ReadCompanyAsync(work);
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, date);

        var beforeLog = "";
        // Stok sistem yang sudah tercatat dipertahankan, selama gudangnya tidak diganti.
        var recorded = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        if (versi is int current)
        {
            var header = await LockAsync(work, current);
            await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, Date(header["TglForm"]));
            beforeLog = $"{draft.NoForm} [{Day(Date(header["TglForm"]))}]|{Summary(header)}";
            if (Text(header["KodeGudang"]) == draft.KodeGudang)
                foreach (var r in await work.Rows("SELECT KodeBarang, QtyReady FROM tbopnamestok_item WHERE NoForm=@noForm"))
                    recorded[Text(r["KodeBarang"])] = Number(r["QtyReady"]);
            await work.Run("DELETE FROM tbopnamestok_item WHERE NoForm=@noForm");
        }
        else
        {
            Require(await work.Row("SELECT NoForm FROM tbopnamestok WHERE NoForm=@noForm") is null, $"No Form '{draft.NoForm}' sudah digunakan.");
            await work.Run("INSERT INTO tbopnamestok (NoForm, TglForm, bCetak) VALUES (@noForm, @tgl, '0')",
                new() { ["noForm"] = draft.NoForm, ["tgl"] = date });
        }

        await work.Run("""
            UPDATE tbopnamestok SET TglForm=@tgl, NoPrefix='', KodeGudang=@gudang, IDUser=@user, TotalJenis='', Catatan=@catatan
            WHERE NoForm=@noForm
            """,
            new() { ["noForm"] = draft.NoForm, ["tgl"] = date, ["gudang"] = draft.KodeGudang, ["user"] = userId, ["catatan"] = draft.Catatan });

        for (var i = 0; i < draft.Items.Count; i++)
        {
            var item = draft.Items[i];
            var row = await ReadItemAsync(work, item.KodeBarang);
            var code = Text(row["Kode"]);
            var name = Text(row["Nama"]);
            Require(Text(row["KodeTipeBarang"]) == "BRG", $"'{name}' bukan barang stok; opnamenya belum didukung.");
            Require(!Flag(row["bSerialNumber"]), $"'{name}' memakai nomor seri; belum didukung.");
            var units = Units(row);
            var factors = Factors(row);
            decimal[] counts = [item.Qty1, item.Qty2, item.Qty3, item.Qty4];
            for (var level = 0; level < 4; level++)
            {
                Require(counts[level] >= 0, $"Qty '{name}' tidak boleh minus.");
                Require(counts[level] == 0 || units[level] != "", $"Satuan salah untuk '{name}'.");
            }

            var stock = await work.Row("SELECT QtyReady FROM tbqty WHERE KodeBarang=@barang AND KodeGudang=@gudang LIMIT 1",
                new() { ["barang"] = code, ["gudang"] = draft.KodeGudang })
                ?? throw new PurchaseRejectedException($"'{name}' belum terdaftar di gudang ini.");
            var quantity = counts.Select((c, level) => c * factors[level]).Sum();

            await work.Run("""
                INSERT INTO tbopnamestok_item (NoForm, NoItem, KodeBarang, KodeInput, NamaBarang, Qty1, Satuan1, Qty2, Satuan2, Qty3, Satuan3,
                  Qty4, Satuan4, CatatanItem, CatatanItem2, QtyK, KodePaket, QtyReady, TglExpired)
                VALUES (@noForm, @no, @barang, @barang, @nama, @q1, @s1, @q2, @s2, @q3, @s3, @q4, @s4, @catatan, @catatan2, @qtyK, NULL, @ready, '9999-12-31')
                """,
                new()
                {
                    ["noForm"] = draft.NoForm, ["no"] = i + 1, ["barang"] = code, ["nama"] = name,
                    ["q1"] = counts[0], ["s1"] = units[0], ["q2"] = counts[1], ["s2"] = units[1],
                    ["q3"] = counts[2], ["s3"] = units[2], ["q4"] = counts[3], ["s4"] = units[3],
                    ["catatan"] = item.Catatan, ["catatan2"] = item.Catatan2, ["qtyK"] = quantity,
                    ["ready"] = recorded.TryGetValue(code, out var kept) ? kept : Number(stock["QtyReady"]),
                });
        }

        await work.Run("""
            UPDATE tbopnamestok SET TotalJenis=(SELECT IFNULL(COUNT(DISTINCT(i.KodeBarang)),0) FROM tbopnamestok_item i WHERE i.NoForm=@noForm)
            WHERE NoForm=@noForm
            """);
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('O', @noForm, 1) ON DUPLICATE KEY UPDATE Versi=ABS(Versi)+1");

        var summary = Summary((await work.Row("SELECT * FROM tbopnamestok WHERE NoForm=@noForm"))!);
        if (versi is not null) await LogAsync(work, userId, workstation, "UBAH", date, beforeLog, $"{draft.NoForm} [{Day(date)}]|{summary}");
        else await LogAsync(work, userId, workstation, "BARU", date, summary, "");
    }

    /// <summary>Kunci opname untuk diubah atau dihapus.</summary>
    private static async Task<Dictionary<string, object>> LockAsync(Work work, int versi)
    {
        var header = await work.Row("SELECT * FROM tbopnamestok WHERE NoForm=@noForm FOR UPDATE")
            ?? throw new PurchaseRejectedException(ChangedByOther);
        var adjustment = await AdjustmentOfAsync(work);
        Require(adjustment == "", $"Sudah dibuat Koreksi Stok {adjustment}; hapus koreksinya dulu.");
        Require(Text(header["NoPrefix"]) == "" && await work.Row("""
            SELECT NoItem FROM tbopnamestok_item WHERE NoForm=@noForm
              AND (KodePaket IS NOT NULL OR IFNULL(TglExpired,'9999-12-31')<>'9999-12-31') LIMIT 1
            """) is null && await work.Row("SELECT NoForm FROM tbsn WHERE TipeForm='O' AND NoForm=@noForm LIMIT 1") is null,
            "Opname ini memakai fitur yang belum didukung; ubah atau hapus lewat TokoPro lama.");
        var version = await work.Row("SELECT Versi FROM tbversiform WHERE TipeForm='O' AND NoForm=@noForm");
        Require((version is null ? 0 : (int)Number(version["Versi"])) == versi, ChangedByOther);
        return header;
    }

    private static async Task<string> AdjustmentOfAsync(Work work) =>
        await work.Row("SELECT NoForm FROM tbkoreksistok WHERE O_NoForm=@noForm LIMIT 1") is { } row ? Text(row["NoForm"]) : "";

    private static async Task<Dictionary<string, object>> ReadItemAsync(Work work, string code) =>
        await work.Row(
            "SELECT Kode, Nama, KodeTipeBarang, bSerialNumber, Satuan1, Satuan2, Satuan3, Satuan4, QtyBagi1, QtyBagi2, QtyBagi3 FROM tbbarang WHERE Kode=@kode",
            new() { ["kode"] = code })
        ?? throw new PurchaseRejectedException($"Barang '{code}' tidak ditemukan.");

    private static List<string> Units(Dictionary<string, object> row) =>
        [Text(row["Satuan1"]), Text(row["Satuan2"]), Text(row["Satuan3"]), Text(row["Satuan4"])];

    /// <summary>Isi tiap satuan dalam satuan terkecil; 0 dianggap 1, seperti desktop.</summary>
    private static decimal[] Factors(Dictionary<string, object> row) =>
        new[] { Number(row["QtyBagi1"]), Number(row["QtyBagi2"]), Number(row["QtyBagi3"]), 1m }.Select(f => f == 0 ? 1 : f).ToArray();

    private static async Task<Dictionary<string, object>> ReadCompanyAsync(Work work) =>
        await work.Row("SELECT * FROM tbumum LIMIT 1") ?? throw new PurchaseRejectedException("Pengaturan perusahaan tidak ditemukan.");

    private static string Summary(Dictionary<string, object> header) => $"{Text(header["KodeGudang"])}|{Text(header["TotalJenis"])} jenis";

    private static Task LogAsync(Work work, string userId, string workstation, string type, DateTime date, string before, string after) =>
        work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, 'Stock Opname', CONCAT(@noForm,' [',DATE_FORMAT(@tanggal,'%Y-%m-%d'),']'), @tipe, CURDATE(), CURTIME(), @awal, @akhir)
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

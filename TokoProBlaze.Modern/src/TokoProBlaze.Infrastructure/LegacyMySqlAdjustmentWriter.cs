using System.Globalization;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

/// <summary>Qty positif menambah stok, negatif mengurangi.</summary>
public sealed record AdjustmentDraftItem(string KodeBarang, decimal Qty, string Satuan, string Catatan = "", DateTime? TglExpired = null);

/// <param name="KodeAkun">Kosong berarti selisihnya diposting ke Harga Pokok Penjualan.</param>
public sealed record AdjustmentDraft(
    string NoForm, DateTime TglForm, string KodeGudang, string Catatan, List<AdjustmentDraftItem> Items, string? KodeAkun = null,
    string NoOpname = "");
public sealed record StoredAdjustment(AdjustmentDraft Draft, int Versi);
public sealed record AdjustmentRow(string NoForm, DateTime TglForm, string Gudang, string Qty, decimal Total, string Catatan);
public sealed record AdjustmentAccount(string Kode, string Nama);

/// <summary>
/// Koreksi stok. Harga satuan diambil dari HPP pada tanggal formulir seperti TokoPro lama. Jurnalnya tidak ditulis di sini:
/// TokoPro membuatnya saat reposting, jadi tanggal reposting dimundurkan. Barang paket dan nomor seri
/// belum didukung. Koreksi boleh berasal dari satu stok opname.
/// </summary>
public sealed class LegacyMySqlAdjustmentWriter(string connectionString)
{
    private const string ChangedByOther = "Koreksi sudah diubah atau dihapus user lain. Buka ulang.";

    public async Task<string> NextNumberAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var prefix = "K/" + date.ToString("yy/MM/", CultureInfo.InvariantCulture);
        await using var work = await Work.OpenAsync(connectionString, prefix, cancellationToken);
        var row = await work.Row("SELECT IFNULL(MAX(CAST(SUBSTRING(NoForm, 9) AS UNSIGNED)), 0) N FROM tbkoreksistok WHERE NoForm LIKE CONCAT(@noForm,'%')");
        return prefix + (Number(row!["N"]) + 1).ToString("000000", CultureInfo.InvariantCulture);
    }

    public async Task<List<AdjustmentRow>> ListAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows("""
            SELECT NoForm, TglForm, IFNULL(KodeGudang,'') Gudang, IFNULL(TotalQty,'') Qty, IFNULL(TotalBiaya,0) Total, IFNULL(Catatan,'') Catatan
            FROM tbkoreksistok WHERE TglForm BETWEEN @from AND @to ORDER BY TglForm DESC, NoForm DESC LIMIT 5000
            """, new() { ["from"] = from.Date, ["to"] = to.Date });
        return rows.Select(r => new AdjustmentRow(Text(r["NoForm"]), Date(r["TglForm"]), Text(r["Gudang"]), Text(r["Qty"]), Number(r["Total"]), Text(r["Catatan"]))).ToList();
    }

    /// <summary>Akun pendapatan dan biaya, pilihan selain Harga Pokok Penjualan.</summary>
    public async Task<List<AdjustmentAccount>> AccountsAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows("SELECT Kode, Nama FROM tbakun WHERE KodeTipeAkun LIKE '06%' OR KodeTipeAkun LIKE '07%' ORDER BY Kode");
        return rows.Select(r => new AdjustmentAccount(Text(r["Kode"]), Text(r["Nama"]))).ToList();
    }

    public async Task<StoredAdjustment> LoadAsync(string noForm, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, versi) = await ReadEditableAsync(work);
        var items = await work.Rows("SELECT KodeBarang, Qty, Satuan, IFNULL(CatatanItem,'') CatatanItem, TglExpired FROM tbkoreksistok_item WHERE NoForm=@noForm ORDER BY NoItem");
        return new StoredAdjustment(new AdjustmentDraft(
            noForm, Date(header["TglForm"]), Text(header["KodeGudang"]), Text(header["Catatan"]),
            items.Select(i => new AdjustmentDraftItem(Text(i["KodeBarang"]), Number(i["Qty"]), Text(i["Satuan"]), Text(i["CatatanItem"]), LegacyMySqlExpiry.FromDb(i["TglExpired"]))).ToList(),
            Flag(header["bCentangHPP"]) || Text(header["KodeAkunBiaya"]) == "" ? null : Text(header["KodeAkunBiaya"]), Text(header["O_NoForm"])), versi);
    }

    public Task SaveAsync(AdjustmentDraft draft, string userId, string workstation, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, null, cancellationToken);

    public Task UpdateAsync(AdjustmentDraft draft, int versi, string userId, string workstation, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, versi, cancellationToken);

    public async Task DeleteAsync(string noForm, int versi, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, stored) = await ReadEditableAsync(work);
        Require(stored == versi, ChangedByOther);
        var date = Date(header["TglForm"]);
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, await ReadCompanyAsync(work), date);

        var log = Summary(header);
        // TokoPro hanya mencatat rincian barang yang dihapus kalau aplikasi SalesPro dipakai.
        if (((int)Number((await work.Row("SELECT bPakaiSalesPro N FROM tbumum LIMIT 1"))!["N"]) & 1) == 1)
        {
            var items = await work.Row(
                "SELECT CONCAT('<item>',GROUP_CONCAT(CONCAT(KodeBarang,'=',Qty+'',' ',Satuan) SEPARATOR ';'),'</item>') item FROM tbkoreksistok_item WHERE NoForm=@noForm");
            log += "|" + Text(items!["item"]);
        }

        var touched = await ReadCodesAsync(work);
        await MoveStockAsync(work, Text(header["KodeGudang"]), back: true);
        await RequireNotNegativeAsync(work, Text(header["KodeGudang"]), touched);
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('K/',@noForm)");
        await work.Run("DELETE FROM tbkoreksistok_item WHERE NoForm=@noForm");
        await work.Run("DELETE FROM tbkoreksistok WHERE NoForm=@noForm");
        await work.Run("UPDATE tbumum SET TglReposting=@tgl WHERE TglReposting>@tgl", new() { ["tgl"] = date });
        // Versi negatif menandai koreksi yang sudah dihapus.
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('K', @noForm, -1) ON DUPLICATE KEY UPDATE Versi=-(ABS(Versi)+1)");
        await LogAsync(work, userId, workstation, "HAPUS", date, log, "");
        await work.CommitAsync();
    }

    private async Task WriteAsync(AdjustmentDraft draft, string userId, string workstation, int? versi, CancellationToken cancellationToken)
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

    private static async Task RunAsync(Work work, AdjustmentDraft draft, string userId, string workstation, int? versi)
    {
        var edit = versi is not null;
        var date = draft.TglForm.Date;
        Require(draft.NoForm.Length > 0, "No Form belum diisi.");
        Require(draft.Items.Count > 0, "Barang belum diisi.");
        Require(await work.Row("SELECT Kode FROM tbgudang WHERE Kode=@kode", new() { ["kode"] = draft.KodeGudang }) is not null, "Gudang belum diisi.");
        var account = string.IsNullOrEmpty(draft.KodeAkun) ? null : draft.KodeAkun;
        Require(account is null || await work.Row("SELECT Kode FROM tbakun WHERE Kode=@kode AND (KodeTipeAkun LIKE '06%' OR KodeTipeAkun LIKE '07%')",
            new() { ["kode"] = account }) is not null, "Akun harus akun pendapatan atau biaya.");

        var company = await ReadCompanyAsync(work);
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, date);

        // Satu opname hanya boleh punya satu koreksi, di gudang yang sama.
        var opname = draft.NoOpname;
        if (opname != "")
        {
            var source = await work.Row("SELECT KodeGudang FROM tbopnamestok WHERE NoForm=@opname FOR UPDATE", new() { ["opname"] = opname })
                ?? throw new PurchaseRejectedException($"Stok opname {opname} tidak ditemukan.");
            Require(Text(source["KodeGudang"]) == draft.KodeGudang, "Gudang koreksi harus sama dengan gudang opname.");
            var other = await work.Row("SELECT NoForm FROM tbkoreksistok WHERE O_NoForm=@opname AND NoForm<>@noForm LIMIT 1",
                new() { ["opname"] = opname, ["noForm"] = draft.NoForm });
            Require(other is null, $"Opname {opname} sudah punya koreksi {(other is null ? "" : Text(other["NoForm"]))}.");
        }

        var beforeLog = "";
        var oldWarehouse = "";
        var touched = new HashSet<string>();
        var stored = new List<Dictionary<string, object>>();
        if (edit)
        {
            var (header, current) = await ReadEditableAsync(work);
            Require(current == versi, ChangedByOther);
            await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, Date(header["TglForm"]));
            beforeLog = $"{draft.NoForm} [{Day(Date(header["TglForm"]))}]|{Summary(header)}";
            oldWarehouse = Text(header["KodeGudang"]);
            touched = await ReadCodesAsync(work);
            stored = await work.Rows("SELECT KodeBarang, Satuan, HargaSatuan FROM tbkoreksistok_item WHERE NoForm=@noForm");
            await MoveStockAsync(work, oldWarehouse, back: true);
            await work.Run("DELETE FROM tbkoreksistok_item WHERE NoForm=@noForm");
        }
        else
        {
            Require(await work.Row("SELECT NoForm FROM tbkoreksistok WHERE NoForm=@noForm") is null, $"No Form '{draft.NoForm}' sudah digunakan.");
            await work.Run("INSERT INTO tbkoreksistok (NoForm, TglForm, bCetak) VALUES (@noForm, @tgl, '0')",
                new() { ["noForm"] = draft.NoForm, ["tgl"] = date });
        }

        await work.Run("""
            UPDATE tbkoreksistok SET TglForm=@tgl, NoPrefix='', KodeGudang=@gudang, TotalJenis='', TotalQty='', Catatan=@catatan,
              bCentangHPP=@hpp, KodeAkunBiaya=@akun, TotalBiaya=0, O_NoForm=@opname
            WHERE NoForm=@noForm
            """,
            new()
            {
                ["noForm"] = draft.NoForm, ["tgl"] = date, ["gudang"] = draft.KodeGudang, ["catatan"] = draft.Catatan,
                ["hpp"] = account is null ? "1" : "0", ["akun"] = account, ["opname"] = opname == "" ? null : opname,
            });

        var lines = new List<(int No, string Code, string Name, string Unit, decimal Factor)>();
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
            Require(Text(row["KodeTipeBarang"]) == "BRG", $"'{name}' bukan barang stok; koreksinya belum didukung.");
            Require(!Flag(row["bSerialNumber"]), $"'{name}' memakai nomor seri; belum didukung.");
            Require(item.Qty != 0, "Qty tidak boleh nol.");
            var units = new[] { Text(row["Satuan1"]), Text(row["Satuan2"]), Text(row["Satuan3"]), Text(row["Satuan4"]) };
            var unit = Array.FindIndex(units, u => u != "" && u.Equals(item.Satuan, StringComparison.OrdinalIgnoreCase));
            Require(unit >= 0, $"Satuan salah untuk '{name}'.");
            decimal[] factors = [Number(row["QtyBagi1"]), Number(row["QtyBagi2"]), Number(row["QtyBagi3"]), 1];
            var factor = factors[unit] == 0 ? 1 : factors[unit];
            var qtyK = item.Qty * factor;
            needed[code] = (name, needed.GetValueOrDefault(code).Qty + qtyK);
            touched.Add(code);
            Require(await work.Row("SELECT KodeBarang FROM tbqty WHERE KodeBarang=@barang AND KodeGudang=@gudang LIMIT 1",
                new() { ["barang"] = code, ["gudang"] = draft.KodeGudang }) is not null, $"'{name}' belum terdaftar di gudang ini.");
            lines.Add((i + 1, code, name, units[unit], factor));

            await work.Run("""
                INSERT INTO tbkoreksistok_item (NoForm, NoItem, KodeBarang, KodeInput, NamaBarang, Qty, Satuan, HargaSatuan, JumlahHarga,
                  JumlahHargaNET, CatatanItem, QtyK, HargaSatuanK, KodePaket, QtyR, QtyT, TglExpired)
                VALUES (@noForm, @no, @barang, @barang, @nama, @qty, @satuan, 0, 0, 0, @catatan, @qtyK, 0, NULL, @qtyK, @qtyK, @expired)
                """,
                new()
                {
                    ["noForm"] = draft.NoForm, ["no"] = i + 1, ["barang"] = code, ["nama"] = name, ["qty"] = item.Qty,
                    ["satuan"] = units[unit], ["qtyK"] = qtyK, ["catatan"] = item.Catatan, ["expired"] = LegacyMySqlExpiry.ToDb(item.TglExpired),
                });
        }

        // Harga = HPP sampai tanggal formulir; baris lama mempertahankan harga tersimpan.
        work.Parameters["perTgl"] = date;
        work.Parameters["mulai"] = company["dtStartingPeriod"];
        work.Parameters["gudang"] = draft.KodeGudang;
        work.Parameters["mataUang"] = company["KodeMU"];
        var costs = (await work.Rows(PurchaseHppSql.LastHpp("tbkoreksistok")))
            .ToDictionary(r => Text(r["KodeBarang"]), r => Number(r["HPPK"]), StringComparer.OrdinalIgnoreCase);
        foreach (var line in lines)
        {
            var old = stored.FirstOrDefault(o => Text(o["KodeBarang"]) == line.Code && Text(o["Satuan"]).Equals(line.Unit, StringComparison.OrdinalIgnoreCase));
            var price = old is not null ? Number(old["HargaSatuan"])
                : Math.Round(costs.GetValueOrDefault(line.Code) * line.Factor, 0, MidpointRounding.AwayFromZero);
            await work.Run("""
                UPDATE tbkoreksistok_item SET HargaSatuan=@harga, JumlahHarga=Qty*@harga, JumlahHargaNET=Qty*@harga, HargaSatuanK=@hargaK
                WHERE NoForm=@noForm AND NoItem=@no
                """, new() { ["noForm"] = draft.NoForm, ["no"] = line.No, ["harga"] = price, ["hargaK"] = price / line.Factor });
        }

        // Stok yang dikurangi harus cukup, baik fisik maupun siap jual.
        foreach (var (code, (name, qty)) in needed.Where(n => n.Value.Qty < 0))
        {
            var stock = await work.Row("SELECT IFNULL(SUM(Qty),0) Qty, IFNULL(SUM(QtyReady),0) QtyReady FROM tbqty WHERE KodeBarang=@barang AND KodeGudang=@gudang",
                new() { ["barang"] = code, ["gudang"] = draft.KodeGudang });
            var available = Math.Min(Number(stock!["Qty"]), Number(stock["QtyReady"]));
            Require(-qty <= available, $"Stok '{name}' tidak cukup (tersedia {available:0.##}).");
        }

        await MoveStockAsync(work, draft.KodeGudang, back: false);
        await RequireNotNegativeAsync(work, draft.KodeGudang, needed.Keys);
        if (edit) await RequireNotNegativeAsync(work, oldWarehouse, touched);

        await work.Run("""
            UPDATE tbkoreksistok SET
              TotalQty=(SELECT GROUP_CONCAT(QtySat SEPARATOR ', ') FROM
                         (SELECT CONCAT(SUM(tbitem.Qty)+'',' ',tbitem.Satuan) AS QtySat FROM tbkoreksistok_item AS tbitem
                          WHERE tbitem.NoForm=@noForm GROUP BY tbitem.Satuan) AS tb1),
              TotalJenis=(SELECT IFNULL(COUNT(DISTINCT(tbitem.KodeBarang)),0) FROM tbkoreksistok_item AS tbitem WHERE tbitem.NoForm=@noForm),
              TotalBiaya=(SELECT IFNULL(SUM(tbitem.JumlahHarga),0) FROM tbkoreksistok_item AS tbitem WHERE tbitem.NoForm=@noForm)
            WHERE NoForm=@noForm
            """);
        await work.Run("UPDATE tbumum SET TglReposting=@tgl WHERE TglReposting>@tgl", new() { ["noForm"] = draft.NoForm, ["tgl"] = date });
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('K/',@noForm)");
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('K', @noForm, 1) ON DUPLICATE KEY UPDATE Versi=ABS(Versi)+1");

        var summary = Summary((await work.Row("SELECT * FROM tbkoreksistok WHERE NoForm=@noForm"))!);
        if (edit) await LogAsync(work, userId, workstation, "UBAH", date, beforeLog, $"{draft.NoForm} [{Day(date)}]|{summary}");
        else await LogAsync(work, userId, workstation, "BARU", date, summary, "");
    }

    private static async Task<(Dictionary<string, object> Header, int Versi)> ReadEditableAsync(Work work)
    {
        var header = await work.Row("SELECT * FROM tbkoreksistok WHERE NoForm=@noForm FOR UPDATE")
            ?? throw new PurchaseRejectedException("Koreksi stok tidak ditemukan.");
        Require(Text(header["NoPrefix"]) == "" && await work.Row("""
            SELECT NoItem FROM tbkoreksistok_item WHERE NoForm=@noForm
              AND KodePaket IS NOT NULL LIMIT 1
            """) is null && await work.Row("SELECT NoForm FROM tbsn WHERE TipeForm='K' AND NoForm=@noForm LIMIT 1") is null,
            "Koreksi ini memakai fitur yang belum didukung; ubah atau hapus lewat TokoPro lama.");

        var version = await work.Row("SELECT Versi FROM tbversiform WHERE TipeForm='K' AND NoForm=@noForm");
        return (header, version is null ? 0 : (int)Number(version["Versi"]));
    }

    /// <summary>Terapkan (atau batalkan, kalau back) perubahan stok menurut baris yang tersimpan.</summary>
    private static Task MoveStockAsync(Work work, string warehouse, bool back) => work.Run("""
        UPDATE tbqty, (SELECT KodeBarang, IFNULL(SUM(QtyT),0) QtyT, IFNULL(SUM(QtyR),0) QtyR FROM tbkoreksistok_item WHERE NoForm=@noForm GROUP BY KodeBarang) t1
        SET tbqty.Qty=tbqty.Qty+@arah*t1.QtyT, tbqty.QtyReady=tbqty.QtyReady+@arah*t1.QtyR
        WHERE tbqty.KodeGudang=@gudang AND tbqty.KodeBarang=t1.KodeBarang
        """, new() { ["noForm"] = work.Parameters["noForm"], ["gudang"] = warehouse, ["arah"] = back ? -1 : 1 });

    private static async Task<HashSet<string>> ReadCodesAsync(Work work) =>
        (await work.Rows("SELECT KodeBarang FROM tbkoreksistok_item WHERE NoForm=@noForm")).Select(r => Text(r["KodeBarang"])).ToHashSet();

    private static async Task RequireNotNegativeAsync(Work work, string warehouse, IEnumerable<string> codes)
    {
        foreach (var code in codes)
        {
            var row = await work.Row("SELECT IFNULL(SUM(Qty),0) Qty, IFNULL(SUM(QtyReady),0) QtyReady FROM tbqty WHERE KodeBarang=@barang AND KodeGudang=@gudang",
                new() { ["barang"] = code, ["gudang"] = warehouse });
            Require(Number(row!["Qty"]) >= 0 && Number(row["QtyReady"]) >= 0,
                $"Stok {code} di {warehouse} akan minus; barangnya sudah terpakai transaksi lain.");
        }
    }

    private static async Task<Dictionary<string, object>> ReadCompanyAsync(Work work) =>
        await work.Row("SELECT * FROM tbumum LIMIT 1") ?? throw new PurchaseRejectedException("Pengaturan perusahaan tidak ditemukan.");

    /// <summary>"Gudang|n jenis" seperti yang dicatat TokoPro.</summary>
    private static string Summary(Dictionary<string, object> header) => $"{Text(header["KodeGudang"])}|{Text(header["TotalJenis"])} jenis";

    private static Task LogAsync(Work work, string userId, string workstation, string type, DateTime date, string before, string after) =>
        work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, 'Koreksi Stok', CONCAT(@noForm,' [',DATE_FORMAT(@tanggal,'%Y-%m-%d'),']'), @tipe, CURDATE(), CURTIME(), @awal, @akhir)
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

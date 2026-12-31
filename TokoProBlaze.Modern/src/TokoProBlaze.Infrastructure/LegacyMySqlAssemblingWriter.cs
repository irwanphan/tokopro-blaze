using System.Globalization;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

/// <param name="Terbentuk">Barang hasil rakitan; kalau tidak, barang atau jasa yang terpakai.</param>
/// <param name="Harga">Hanya dipakai untuk jasa/non-stok terpakai; harga barang stok dihitung server.</param>
public sealed record AssemblingDraftItem(
    string KodeBarang, bool Terbentuk, decimal Qty, string Satuan, decimal? Harga = null, string Catatan = "",
    DateTime? TglExpired = null, string? KodeGudang = null);

/// <param name="KodeAkun">Kosong berarti selisih masuk Harga Pokok Penjualan.</param>
public sealed record AssemblingDraft(
    string NoForm, DateTime TglForm, string KodeGudang, string? KodeAkun, string Catatan, List<AssemblingDraftItem> Items);

public sealed record StoredAssembling(AssemblingDraft Draft, int Versi);

public sealed record AssemblingTotals(List<decimal> Harga, decimal Total, string? Peringatan);

public sealed record AssemblingRow(string NoForm, DateTime TglForm, string Gudang, string Terbentuk, int Jenis, string Catatan);

/// <summary>
/// Assembling, meniru frmRepacking.vb. Dokumen produksi dan formula belum didukung: web hanya menulis baris kosong
/// tbrepacking_doc seperti TokoPro. Jurnalnya dibuat TokoPro saat reposting.
/// </summary>
public sealed class LegacyMySqlAssemblingWriter(string connectionString)
{
    private const string ChangedByOther = "Assembling sudah diubah atau dihapus user lain. Buka ulang.";
    private const string Table = "tbrepacking";

    public async Task<string> NextNumberAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var prefix = "A/" + date.ToString("yy/MM/", CultureInfo.InvariantCulture);
        await using var work = await Work.OpenAsync(connectionString, prefix, cancellationToken);
        var row = await work.Row("SELECT IFNULL(MAX(CAST(SUBSTRING(NoForm, 9) AS UNSIGNED)), 0) N FROM tbrepacking WHERE NoForm LIKE CONCAT(@noForm,'%')");
        return prefix + (Number(row!["N"]) + 1).ToString("000000", CultureInfo.InvariantCulture);
    }

    public async Task<List<AssemblingRow>> ListAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows("""
            SELECT h.NoForm, h.TglForm, IFNULL(h.KodeGudang,'') Gudang, IFNULL(h.TotalJenis,0) Jenis, IFNULL(h.Catatan,'') Catatan,
              IFNULL((SELECT GROUP_CONCAT(i.NamaBarang ORDER BY i.NoItem SEPARATOR ', ') FROM tbrepacking_item i WHERE i.NoForm=h.NoForm AND i.QtyIN<>0),'') Terbentuk
            FROM tbrepacking h WHERE h.TglForm BETWEEN @from AND @to ORDER BY h.TglForm DESC, h.NoForm DESC LIMIT 5000
            """, new() { ["from"] = from.Date, ["to"] = to.Date });
        return rows.Select(r => new AssemblingRow(Text(r["NoForm"]), Date(r["TglForm"]), Text(r["Gudang"]), Text(r["Terbentuk"]),
            (int)Number(r["Jenis"]), Text(r["Catatan"]))).ToList();
    }

    public async Task<StoredAssembling> LoadAsync(string noForm, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, versi) = await ReadEditableAsync(work);
        var items = await work.Rows(
            "SELECT KodeBarang, KodeGudang, QtyIN, SatuanIN, QtyOUT, SatuanOUT, HargaSatuan, IFNULL(CatatanItem,'') CatatanItem, TglExpired FROM tbrepacking_item WHERE NoForm=@noForm ORDER BY NoItem");
        return new StoredAssembling(new AssemblingDraft(
            noForm, Date(header["TglForm"]), Text(header["KodeGudang"]), Text(header["KodeAkunBiaya"]) is { Length: > 0 } akun ? akun : null, Text(header["Catatan"]),
            items.Select(i =>
            {
                var formed = Number(i["QtyIN"]) != 0;
                return new AssemblingDraftItem(Text(i["KodeBarang"]), formed, Number(i[formed ? "QtyIN" : "QtyOUT"]), Text(i[formed ? "SatuanIN" : "SatuanOUT"]),
                    Number(i["HargaSatuan"]), Text(i["CatatanItem"]), LegacyMySqlExpiry.FromDb(i["TglExpired"]), Text(i["KodeGudang"]));
            }).ToList()), versi);
    }

    /// <summary>Harga dan selisih seperti yang akan disimpan, tanpa menyimpan apa pun.</summary>
    public async Task<AssemblingTotals> PreviewAsync(AssemblingDraft draft, int? versi, CancellationToken cancellationToken = default)
    {
        // Tidak di-commit: transaksinya dibatalkan saat work dibuang.
        await using var work = await Work.OpenAsync(connectionString, draft.NoForm, cancellationToken);
        return await RunAsync(work, draft, "", "", versi, save: false);
    }

    public Task<AssemblingTotals> SaveAsync(AssemblingDraft draft, string userId, string workstation, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, null, cancellationToken);

    public Task<AssemblingTotals> UpdateAsync(AssemblingDraft draft, int versi, string userId, string workstation, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, versi, cancellationToken);

    public async Task DeleteAsync(string noForm, int versi, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, stored) = await ReadEditableAsync(work);
        Require(stored == versi, ChangedByOther);
        var date = Date(header["TglForm"]);
        var company = await ReadCompanyAsync(work);
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, date);
        SetCostParameters(work, company, date, Text(header["KodeGudang"]));

        var touched = await ReadStockKeysAsync(work);
        foreach (var sql in PurchaseHppSql.UpdatePurchasePrice(excludeThisInvoice: true, table: Table)) await work.Run(sql);
        await MoveStockAsync(work, back: true);
        await RequireNotNegativeAsync(work, touched);
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('R/',@noForm)");
        await work.Run("DELETE FROM tbrepacking_doc WHERE NoForm=@noForm");
        await work.Run("DELETE FROM tbrepacking_item WHERE NoForm=@noForm");
        await work.Run("DELETE FROM tbrepacking WHERE NoForm=@noForm");
        await work.Run("UPDATE tbumum SET TglReposting=@tgl WHERE TglReposting>@tgl", new() { ["tgl"] = date });
        // Versi negatif menandai transaksi yang sudah dihapus.
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('R', @noForm, -1) ON DUPLICATE KEY UPDATE Versi=-(ABS(Versi)+1)");
        await LogAsync(work, userId, workstation, "HAPUS", date, $"{Text(header["TotalJenis"])} jenis", "");
        await work.CommitAsync();
    }

    private async Task<AssemblingTotals> WriteAsync(AssemblingDraft draft, string userId, string workstation, int? versi, CancellationToken cancellationToken)
    {
        try
        {
            await using var work = await Work.OpenAsync(connectionString, draft.NoForm, cancellationToken);
            var totals = await RunAsync(work, draft, userId, workstation, versi, save: true);
            await work.CommitAsync();
            return totals;
        }
        catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            throw new PurchaseRejectedException($"No Form '{draft.NoForm}' sudah digunakan.");
        }
    }

    private static async Task<AssemblingTotals> RunAsync(Work work, AssemblingDraft draft, string userId, string workstation, int? versi, bool save)
    {
        var edit = versi is not null;
        var date = draft.TglForm.Date;
        Require(draft.NoForm.Length > 0, "No Form belum diisi.");
        Require(draft.Items.Count > 0, "Barang belum diisi.");
        Require(draft.Items.Any(i => i.Terbentuk) && draft.Items.Any(i => !i.Terbentuk), "Isi minimal satu barang terpakai dan satu barang terbentuk.");

        var company = await ReadCompanyAsync(work);
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, date);
        var perItem = await LegacyMySqlItemWarehouse.ReadAsync(work);
        string Warehouse(AssemblingDraftItem item) => perItem && !string.IsNullOrEmpty(item.KodeGudang) ? item.KodeGudang : draft.KodeGudang;
        foreach (var code in draft.Items.Select(Warehouse).Append(draft.KodeGudang).Distinct())
        {
            Require(await work.Row("SELECT Kode FROM tbgudang WHERE Kode=@kode", new() { ["kode"] = code }) is not null, "Gudang belum diisi.");
        }

        var account = draft.KodeAkun is not { Length: > 0 } ? null
            : await work.Row("SELECT Kode, KodeTipeAkun FROM tbakun WHERE Kode=@kode AND bMaster='0' AND KodeTipeAkun>='06'", new() { ["kode"] = draft.KodeAkun })
              ?? throw new PurchaseRejectedException("Akun pendapatan/biaya tidak ditemukan.");

        SetCostParameters(work, company, date, draft.KodeGudang);
        var beforeLog = "";
        var touched = new HashSet<(string Code, string Warehouse)>();
        if (edit)
        {
            var (header, current) = await ReadEditableAsync(work);
            Require(current == versi, ChangedByOther);
            await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, Date(header["TglForm"]));
            beforeLog = $"{draft.NoForm} [{Day(Date(header["TglForm"]))}]|{Text(header["TotalJenis"])} jenis";
            touched = await ReadStockKeysAsync(work);
            // Harga beli master dikembalikan ke transaksi lain sebelum baris lama dibuang.
            if (save) foreach (var sql in PurchaseHppSql.UpdatePurchasePrice(excludeThisInvoice: true, table: Table)) await work.Run(sql);
            await MoveStockAsync(work, back: true);
            await work.Run("DELETE FROM tbrepacking_item WHERE NoForm=@noForm");
        }
        else
        {
            Require(await work.Row("SELECT NoForm FROM tbrepacking WHERE NoForm=@noForm") is null, $"No Form '{draft.NoForm}' sudah digunakan.");
            await work.Run("INSERT INTO tbrepacking (NoForm, TglForm, bCetak) VALUES (@noForm, @tgl, '0')",
                new() { ["noForm"] = draft.NoForm, ["tgl"] = date });
        }

        var sameAllowed = Text(company["SettingLain"]).Contains("|bAssemblingTerpakaiTerbentukSama|");
        var leaving = new Dictionary<(string Code, string Warehouse), (string Name, decimal Qty)>();
        var formedCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var usedCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < draft.Items.Count; i++)
        {
            var item = draft.Items[i];
            var row = await work.Row(
                "SELECT Kode, Nama, KodeTipeBarang, bSerialNumber, HargaBeli_I, Satuan1, Satuan2, Satuan3, Satuan4, QtyBagi1, QtyBagi2, QtyBagi3 FROM tbbarang WHERE Kode=@kode",
                new() { ["kode"] = item.KodeBarang })
                ?? throw new PurchaseRejectedException($"Barang '{item.KodeBarang}' tidak ditemukan.");
            var code = Text(row["Kode"]);
            var name = Text(row["Nama"]);
            var type = Text(row["KodeTipeBarang"]);
            var stocked = type == "BRG";
            var warehouse = Warehouse(item);
            Require(stocked || type is "JAS" or "NON", $"'{name}' belum didukung di assembling.");
            Require(stocked || !item.Terbentuk, $"'{name}' bukan barang stok; hanya bisa sebagai terpakai.");
            Require(!Flag(row["bSerialNumber"]), $"'{name}' memakai nomor seri; belum didukung.");
            Require(item.Qty > 0, "Qty belum diisi.");
            Require(item.Harga is null or >= 0, "Harga salah.");
            var units = new[] { Text(row["Satuan1"]), Text(row["Satuan2"]), Text(row["Satuan3"]), Text(row["Satuan4"]) };
            var unit = Array.FindIndex(units, u => u != "" && u.Equals(item.Satuan, StringComparison.OrdinalIgnoreCase));
            Require(unit >= 0, $"Satuan salah untuk '{name}'.");
            decimal[] factors = [Number(row["QtyBagi1"]), Number(row["QtyBagi2"]), Number(row["QtyBagi3"]), 1];
            var factor = factors[unit] == 0 ? 1 : factors[unit];
            var qtyK = (item.Terbentuk ? 1 : -1) * item.Qty * factor;
            (item.Terbentuk ? formedCodes : usedCodes).Add(code);
            if (stocked)
            {
                if (!item.Terbentuk) leaving[(code, warehouse)] = (name, leaving.GetValueOrDefault((code, warehouse)).Qty - qtyK);
                touched.Add((code, warehouse));
                Require(await work.Row("SELECT KodeBarang FROM tbqty WHERE KodeBarang=@barang AND KodeGudang=@gudang LIMIT 1",
                    new() { ["barang"] = code, ["gudang"] = warehouse }) is not null, $"'{name}' belum terdaftar di {warehouse}.");
            }

            var price = stocked ? 0 : item.Harga ?? Number(row["HargaBeli_I"]);
            await work.Run("""
                INSERT INTO tbrepacking_item (NoForm, NoItem, KodeGudang, KodeBarang, KodeInput, NamaBarang, QtyIN, SatuanIN, QtyOUT, SatuanOUT,
                  HargaSatuan, JumlahHarga, JumlahHargaNET, JumlahHargaVI, CatatanItem, QtyK, HargaSatuanK, Fase, QtyR, QtyT, HPPK, FBKK, AvgHargaBeliK, TglExpired)
                VALUES (@noForm, @no, @gudang, @barang, @barang, @nama, @qtyIn, @satuanIn, @qtyOut, @satuanOut,
                  @harga, 0, 0, 0, @catatan, @qtyK, @hargaK, '', @qtyStok, @qtyStok, 0, 0, 0, @expired)
                """,
                new()
                {
                    ["noForm"] = draft.NoForm, ["no"] = i + 1, ["gudang"] = warehouse, ["barang"] = code, ["nama"] = name,
                    ["qtyIn"] = item.Terbentuk ? item.Qty : 0, ["satuanIn"] = item.Terbentuk ? units[unit] : "",
                    ["qtyOut"] = item.Terbentuk ? 0 : item.Qty, ["satuanOut"] = item.Terbentuk ? "" : units[unit],
                    ["harga"] = price, ["hargaK"] = price / factor, ["catatan"] = item.Catatan, ["qtyK"] = qtyK,
                    ["qtyStok"] = stocked ? qtyK : 0, ["expired"] = LegacyMySqlExpiry.ToDb(item.TglExpired),
                });
        }

        Require(sameAllowed || !formedCodes.Overlaps(usedCodes), "Barang terpakai tidak bisa sekaligus menjadi barang terbentuk.");

        // Stok yang terpakai harus cukup, baik fisik maupun siap jual.
        foreach (var ((code, warehouse), (name, qty)) in leaving)
        {
            var stock = await work.Row("SELECT IFNULL(SUM(Qty),0) Qty, IFNULL(SUM(QtyReady),0) QtyReady FROM tbqty WHERE KodeBarang=@barang AND KodeGudang=@gudang",
                new() { ["barang"] = code, ["gudang"] = warehouse });
            var available = Math.Min(Number(stock!["Qty"]), Number(stock["QtyReady"]));
            Require(qty <= available, $"Stok '{name}' di {warehouse} tidak cukup (tersedia {available:0.##}).");
        }

        await MoveStockAsync(work, back: false);
        await RequireNotNegativeAsync(work, touched);
        foreach (var sql in PurchaseHppSql.AssemblingPrices()) await work.Run(sql);

        var priced = await work.Rows("SELECT HargaSatuan, JumlahHargaNET FROM tbrepacking_item WHERE NoForm=@noForm ORDER BY NoItem");
        var total = priced.Sum(r => Number(r["JumlahHargaNET"]));
        // Pembulatan pembagian rata bisa menyisakan pecahan sangat kecil.
        var difference = Math.Round(total, 2);
        var income = account is not null && Text(account["KodeTipeAkun"]).StartsWith("06", StringComparison.Ordinal);
        var warning = account is null ? null
            : difference > 0 && !income ? "Selisih assembling surplus; biasanya dicatat ke akun pendapatan."
            : difference < 0 && income ? "Selisih assembling defisit; biasanya dicatat ke akun biaya."
            : null;
        var totals = new AssemblingTotals(priced.Select(r => Number(r["HargaSatuan"])).ToList(), total, warning);
        if (!save) return totals;

        await work.Run("""
            UPDATE tbrepacking SET TglForm=@tgl, NoPrefix='', KodeGudang=@gudang, TotalQty='', Catatan=@catatan, bCentangHPP=@hpp, KodeAkunBiaya=@akun,
              TotalJenis=(SELECT IFNULL(COUNT(DISTINCT(i.KodeBarang)),0) FROM tbrepacking_item i WHERE i.NoForm=@noForm),
              TotalBiaya=IFNULL((SELECT SUM(i.JumlahHargaNET) FROM tbrepacking_item i WHERE i.NoForm=@noForm),0)
            WHERE NoForm=@noForm
            """,
            new()
            {
                ["noForm"] = draft.NoForm, ["tgl"] = date, ["gudang"] = draft.KodeGudang, ["catatan"] = draft.Catatan,
                ["hpp"] = account is null ? "1" : "0", ["akun"] = account is null ? null : draft.KodeAkun,
            });

        // TokoPro selalu menulis baris dokumen produksi. Baris yang sudah ada dibiarkan.
        await work.Run("""
            INSERT INTO tbrepacking_doc
            SELECT @noForm, NULL, NULL, '', '', '00:00:00', @tgl, '', '', @tgl, @tgl, @tgl, @tgl, '0', '0', '0',
              '', '', '', '', '', '', '', '', '', '',
              NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL,
              '9999-12-31', '9999-12-31', '9999-12-31', '9999-12-31', '9999-12-31', '9999-12-31', '9999-12-31', '9999-12-31', '9999-12-31', '9999-12-31',
              '9999-12-31', '9999-12-31', '9999-12-31', '9999-12-31', '9999-12-31', '9999-12-31', '9999-12-31', '9999-12-31', '9999-12-31', '9999-12-31',
              '', '', '', '', '', '', '', '', '', '', '0', '0'
            FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM tbrepacking_doc WHERE NoForm=@noForm)
            """, new() { ["noForm"] = draft.NoForm, ["tgl"] = date });

        // HPP rata-rata barang terbentuk dihitung dari posisi sehari sebelumnya.
        work.Parameters["perTgl"] = date.AddDays(-1);
        foreach (var sql in PurchaseHppSql.UpdateHpp(Table)) await work.Run(sql);
        work.Parameters["perTgl"] = date;
        foreach (var sql in PurchaseHppSql.UpdatePurchasePrice(table: Table)) await work.Run(sql);

        await work.Run("UPDATE tbumum SET TglReposting=@tgl WHERE TglReposting>@tgl", new() { ["tgl"] = date });
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('R/',@noForm)");
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('R', @noForm, 1) ON DUPLICATE KEY UPDATE Versi=ABS(Versi)+1");

        var summary = Text((await work.Row("SELECT TotalJenis FROM tbrepacking WHERE NoForm=@noForm"))!["TotalJenis"]) + " jenis";
        if (edit) await LogAsync(work, userId, workstation, "UBAH", date, beforeLog, $"{draft.NoForm} [{Day(date)}]|{summary}");
        else await LogAsync(work, userId, workstation, "BARU", date, summary, "");
        return totals;
    }

    private static void SetCostParameters(Work work, Dictionary<string, object> company, DateTime date, string warehouse)
    {
        work.Parameters["tgl"] = date;
        work.Parameters["perTgl"] = date;
        work.Parameters["mulai"] = company["dtStartingPeriod"];
        work.Parameters["gudang"] = warehouse;
        work.Parameters["mataUang"] = company["KodeMU"];
    }

    private static async Task<(Dictionary<string, object> Header, int Versi)> ReadEditableAsync(Work work)
    {
        var header = await work.Row("SELECT * FROM tbrepacking WHERE NoForm=@noForm FOR UPDATE")
            ?? throw new PurchaseRejectedException("Assembling tidak ditemukan.");
        Require(Text(header["NoPrefix"]) == ""
            && await work.Row("""
                SELECT NoForm FROM tbrepacking_doc WHERE NoForm=@noForm
                  AND (NoFormDokInduk IS NOT NULL OR KodeFormula IS NOT NULL OR IFNULL(NoBets,'')<>'' OR IFNULL(Tahap,'')<>'' OR KodeAset1 IS NOT NULL) LIMIT 1
                """) is null
            && await work.Row("SELECT NoItem FROM tbrepacking_item WHERE NoForm=@noForm AND ((QtyIN<>0)=(QtyOUT<>0) OR IFNULL(Fase,'')<>'') LIMIT 1") is null
            && await work.Row("SELECT NoForm FROM tbsn WHERE TipeForm='R' AND NoForm=@noForm LIMIT 1") is null,
            "Assembling ini memakai dokumen produksi atau fitur yang belum didukung; ubah atau hapus lewat TokoPro lama.");

        var version = await work.Row("SELECT Versi FROM tbversiform WHERE TipeForm='R' AND NoForm=@noForm");
        return (header, version is null ? 0 : (int)Number(version["Versi"]));
    }

    /// <summary>Terapkan (atau batalkan, kalau back) perubahan stok menurut baris yang tersimpan.</summary>
    private static Task MoveStockAsync(Work work, bool back) => work.Run("""
        UPDATE tbqty, (SELECT KodeGudang, KodeBarang, IFNULL(SUM(QtyT),0) QtyT, IFNULL(SUM(QtyR),0) QtyR FROM tbrepacking_item WHERE NoForm=@noForm GROUP BY KodeGudang, KodeBarang) t1
        SET tbqty.Qty=tbqty.Qty+@arah*t1.QtyT, tbqty.QtyReady=tbqty.QtyReady+@arah*t1.QtyR
        WHERE tbqty.KodeGudang=t1.KodeGudang AND tbqty.KodeBarang=t1.KodeBarang
        """, new() { ["noForm"] = work.Parameters["noForm"], ["arah"] = back ? -1 : 1 });

    private static async Task<HashSet<(string Code, string Warehouse)>> ReadStockKeysAsync(Work work) =>
        (await work.Rows("SELECT KodeBarang, KodeGudang FROM tbrepacking_item WHERE NoForm=@noForm AND QtyT<>0"))
            .Select(r => (Text(r["KodeBarang"]), Text(r["KodeGudang"]))).ToHashSet();

    private static async Task RequireNotNegativeAsync(Work work, IEnumerable<(string Code, string Warehouse)> keys)
    {
        foreach (var (code, warehouse) in keys)
        {
            var row = await work.Row("SELECT IFNULL(SUM(Qty),0) Qty, IFNULL(SUM(QtyReady),0) QtyReady FROM tbqty WHERE KodeBarang=@barang AND KodeGudang=@gudang",
                new() { ["barang"] = code, ["gudang"] = warehouse });
            Require(Number(row!["Qty"]) >= 0 && Number(row["QtyReady"]) >= 0,
                $"Stok {code} di {warehouse} akan minus; barangnya sudah terpakai transaksi lain.");
        }
    }

    private static async Task<Dictionary<string, object>> ReadCompanyAsync(Work work)
    {
        var company = await work.Row("SELECT * FROM tbumum LIMIT 1") ?? throw new PurchaseRejectedException("Pengaturan perusahaan tidak ditemukan.");
        var settings = Text(company["SettingLain"]);
        Require(!settings.Contains("|bPakaiCabang|") && !settings.Contains("|Proyek|"), "Pemisahan cabang / proyek belum didukung; simpan lewat TokoPro lama.");
        return company;
    }

    private static Task LogAsync(Work work, string userId, string workstation, string type, DateTime date, string before, string after) =>
        work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, 'Assembling', CONCAT(@noForm,' [',DATE_FORMAT(@tanggal,'%Y-%m-%d'),']'), @tipe, CURDATE(), CURTIME(), @awal, @akhir)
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

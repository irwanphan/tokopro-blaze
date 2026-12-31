using System.Globalization;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

/// <param name="Masuk">Barang diterima dari pihak; kalau tidak, barang diserahkan.</param>
/// <param name="Harga">Harga per satuan; kosong berarti diambil dari HPP pada tanggal formulir.</param>
public sealed record ExchangeDraftItem(
    string KodeBarang, bool Masuk, decimal Qty, string Satuan, decimal? Harga = null, string Catatan = "",
    DateTime? TglExpired = null, string? KodeGudang = null);

/// <param name="KePemasok">Penukaran ke pemasok; kalau tidak, dari pelanggan.</param>
public sealed record ExchangeDraft(
    string NoForm, DateTime TglForm, bool KePemasok, string KodePihak, string GudangMasuk, string GudangKeluar, string KodeAkun,
    string Catatan, List<ExchangeDraftItem> Items);

public sealed record StoredExchange(ExchangeDraft Draft, int Versi);

/// <param name="Total">Nilai barang masuk dikurangi nilai barang keluar.</param>
public sealed record ExchangeTotals(List<decimal> Harga, decimal Total, string? Peringatan);

public sealed record ExchangeRow(string NoForm, DateTime TglForm, string Jenis, string Pihak, string GudangMasuk, string GudangKeluar, decimal Total, string Catatan);

public sealed record ExchangeAccount(string Kode, string Nama);

/// <summary>
/// Penukaran barang, meniru frmTukarBarang.vb. Jurnalnya tidak ditulis di sini: TokoPro membuatnya saat reposting,
/// jadi tanggal reposting dimundurkan. Barang paket dan nomor seri belum didukung.
/// </summary>
public sealed class LegacyMySqlExchangeWriter(string connectionString)
{
    private const string ChangedByOther = "Penukaran sudah diubah atau dihapus user lain. Buka ulang.";

    public async Task<string> NextNumberAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var prefix = "NB/" + date.ToString("yy/MM/", CultureInfo.InvariantCulture);
        await using var work = await Work.OpenAsync(connectionString, prefix, cancellationToken);
        var row = await work.Row("SELECT IFNULL(MAX(CAST(SUBSTRING(NoForm, 10) AS UNSIGNED)), 0) N FROM tbtukarbarang WHERE NoForm LIKE CONCAT(@noForm,'%')");
        return prefix + (Number(row!["N"]) + 1).ToString("000000", CultureInfo.InvariantCulture);
    }

    public async Task<List<ExchangeRow>> ListAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows("""
            SELECT h.NoForm, h.TglForm, IF(h.TipeTukar='S','Ke Pemasok','Dari Pelanggan') Jenis,
              IFNULL(IF(h.TipeTukar='S', s.Nama, c.Nama),'') Pihak, IFNULL(h.KodeGudangTuju,'') Masuk, IFNULL(h.KodeGudangDari,'') Keluar,
              IFNULL(h.TotalBiaya,0) Total, IFNULL(h.Catatan,'') Catatan
            FROM tbtukarbarang h LEFT JOIN tbpelanggan c ON c.Kode=h.KodePelanggan LEFT JOIN tbpemasok s ON s.Kode=h.KodePemasok
            WHERE h.TglForm BETWEEN @from AND @to ORDER BY h.TglForm DESC, h.NoForm DESC LIMIT 5000
            """, new() { ["from"] = from.Date, ["to"] = to.Date });
        return rows.Select(r => new ExchangeRow(Text(r["NoForm"]), Date(r["TglForm"]), Text(r["Jenis"]), Text(r["Pihak"]),
            Text(r["Masuk"]), Text(r["Keluar"]), Number(r["Total"]), Text(r["Catatan"]))).ToList();
    }

    /// <summary>Akun pendapatan dan biaya, sama dengan pilihan di TokoPro lama.</summary>
    public async Task<List<ExchangeAccount>> AccountsAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows("SELECT Kode, Nama FROM tbakun WHERE bMaster='0' AND KodeTipeAkun>='06' ORDER BY Kode");
        return rows.Select(r => new ExchangeAccount(Text(r["Kode"]), Text(r["Nama"]))).ToList();
    }

    public async Task<StoredExchange> LoadAsync(string noForm, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, versi) = await ReadEditableAsync(work);
        var items = await work.Rows(
            "SELECT KodeBarang, KodeGudang, QtyIN, SatuanIN, QtyOUT, SatuanOUT, HargaSatuan, IFNULL(CatatanItem,'') CatatanItem, TglExpired FROM tbtukarbarang_item WHERE NoForm=@noForm ORDER BY NoItem");
        var supplier = Text(header["TipeTukar"]) == "S";
        return new StoredExchange(new ExchangeDraft(
            noForm, Date(header["TglForm"]), supplier, Text(header[supplier ? "KodePemasok" : "KodePelanggan"]),
            Text(header["KodeGudangTuju"]), Text(header["KodeGudangDari"]), Text(header["KodeAkunBiaya"]), Text(header["Catatan"]),
            items.Select(i =>
            {
                var masuk = Number(i["QtyIN"]) != 0;
                return new ExchangeDraftItem(Text(i["KodeBarang"]), masuk, Number(i[masuk ? "QtyIN" : "QtyOUT"]), Text(i[masuk ? "SatuanIN" : "SatuanOUT"]),
                    Number(i["HargaSatuan"]), Text(i["CatatanItem"]), LegacyMySqlExpiry.FromDb(i["TglExpired"]), Text(i["KodeGudang"]));
            }).ToList()), versi);
    }

    /// <summary>Harga dan selisih seperti yang akan disimpan, tanpa menyimpan apa pun.</summary>
    public async Task<ExchangeTotals> PreviewAsync(ExchangeDraft draft, int? versi, CancellationToken cancellationToken = default)
    {
        // Tidak di-commit: transaksinya dibatalkan saat work dibuang.
        await using var work = await Work.OpenAsync(connectionString, draft.NoForm, cancellationToken);
        return await RunAsync(work, draft, "", "", versi, save: false);
    }

    public Task<ExchangeTotals> SaveAsync(ExchangeDraft draft, string userId, string workstation, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, null, cancellationToken);

    public Task<ExchangeTotals> UpdateAsync(ExchangeDraft draft, int versi, string userId, string workstation, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, versi, cancellationToken);

    public async Task DeleteAsync(string noForm, int versi, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, stored) = await ReadEditableAsync(work);
        Require(stored == versi, ChangedByOther);
        var date = Date(header["TglForm"]);
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, await ReadCompanyAsync(work), date);

        var log = await SummaryAsync(work, header);
        var touched = await ReadStockKeysAsync(work);
        await MoveStockAsync(work, back: true);
        await RequireNotNegativeAsync(work, touched);
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('NB/',@noForm)");
        await work.Run("DELETE FROM tbtukarbarang_item WHERE NoForm=@noForm");
        await work.Run("DELETE FROM tbtukarbarang WHERE NoForm=@noForm");
        await work.Run("UPDATE tbumum SET TglReposting=@tgl WHERE TglReposting>@tgl", new() { ["tgl"] = date });
        // Versi negatif menandai transaksi yang sudah dihapus.
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('NB', @noForm, -1) ON DUPLICATE KEY UPDATE Versi=-(ABS(Versi)+1)");
        await LogAsync(work, userId, workstation, "HAPUS", date, log, "");
        await work.CommitAsync();
    }

    private async Task<ExchangeTotals> WriteAsync(ExchangeDraft draft, string userId, string workstation, int? versi, CancellationToken cancellationToken)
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

    private static async Task<ExchangeTotals> RunAsync(Work work, ExchangeDraft draft, string userId, string workstation, int? versi, bool save)
    {
        var edit = versi is not null;
        var date = draft.TglForm.Date;
        Require(draft.NoForm.Length > 0, "No Form belum diisi.");
        Require(draft.Items.Count > 0, "Barang belum diisi.");

        var company = await ReadCompanyAsync(work);
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, date);
        var perItem = await LegacyMySqlItemWarehouse.ReadAsync(work);
        string Warehouse(ExchangeDraftItem item) => perItem && !string.IsNullOrEmpty(item.KodeGudang)
            ? item.KodeGudang : item.Masuk ? draft.GudangMasuk : draft.GudangKeluar;
        foreach (var code in draft.Items.Select(Warehouse).Append(draft.GudangMasuk).Append(draft.GudangKeluar).Distinct())
        {
            Require(await work.Row("SELECT Kode FROM tbgudang WHERE Kode=@kode", new() { ["kode"] = code }) is not null, "Gudang belum diisi.");
        }

        var party = await work.Row(draft.KePemasok ? "SELECT Nama FROM tbpemasok WHERE Kode=@kode" : "SELECT Nama FROM tbpelanggan WHERE Kode=@kode",
            new() { ["kode"] = draft.KodePihak });
        Require(!save || party is not null, draft.KePemasok ? "Pemasok belum dipilih." : "Pelanggan belum dipilih.");
        var account = draft.KodeAkun == "" ? null : await work.Row("SELECT Kode, KodeTipeAkun FROM tbakun WHERE Kode=@kode AND bMaster='0' AND KodeTipeAkun>='06'",
            new() { ["kode"] = draft.KodeAkun });
        Require(!save || account is not null, "Akun pendapatan/biaya belum diisi.");

        var beforeLog = "";
        var touched = new HashSet<(string Code, string Warehouse)>();
        if (edit)
        {
            var (header, current) = await ReadEditableAsync(work);
            Require(current == versi, ChangedByOther);
            await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, Date(header["TglForm"]));
            beforeLog = $"{draft.NoForm} [{Day(Date(header["TglForm"]))}]|{await SummaryAsync(work, header)}";
            touched = await ReadStockKeysAsync(work);
            await MoveStockAsync(work, back: true);
            await work.Run("DELETE FROM tbtukarbarang_item WHERE NoForm=@noForm");
        }
        else
        {
            Require(await work.Row("SELECT NoForm FROM tbtukarbarang WHERE NoForm=@noForm") is null, $"No Form '{draft.NoForm}' sudah digunakan.");
            await work.Run("INSERT INTO tbtukarbarang (NoForm, TglForm, bCetak) VALUES (@noForm, @tgl, '0')",
                new() { ["noForm"] = draft.NoForm, ["tgl"] = date });
        }

        var lines = new List<(int No, string Code, string Unit, decimal Factor, decimal? Price)>();
        var leaving = new Dictionary<(string Code, string Warehouse), (string Name, decimal Qty)>();
        for (var i = 0; i < draft.Items.Count; i++)
        {
            var item = draft.Items[i];
            var row = await work.Row(
                "SELECT Kode, Nama, KodeTipeBarang, bSerialNumber, Satuan1, Satuan2, Satuan3, Satuan4, QtyBagi1, QtyBagi2, QtyBagi3 FROM tbbarang WHERE Kode=@kode",
                new() { ["kode"] = item.KodeBarang })
                ?? throw new PurchaseRejectedException($"Barang '{item.KodeBarang}' tidak ditemukan.");
            var code = Text(row["Kode"]);
            var name = Text(row["Nama"]);
            var warehouse = Warehouse(item);
            Require(Text(row["KodeTipeBarang"]) == "BRG", $"'{name}' bukan barang stok.");
            Require(!Flag(row["bSerialNumber"]), $"'{name}' memakai nomor seri; belum didukung.");
            Require(item.Qty > 0, "Qty belum diisi.");
            Require(item.Harga is null or >= 0, "Harga salah.");
            var units = new[] { Text(row["Satuan1"]), Text(row["Satuan2"]), Text(row["Satuan3"]), Text(row["Satuan4"]) };
            var unit = Array.FindIndex(units, u => u != "" && u.Equals(item.Satuan, StringComparison.OrdinalIgnoreCase));
            Require(unit >= 0, $"Satuan salah untuk '{name}'.");
            decimal[] factors = [Number(row["QtyBagi1"]), Number(row["QtyBagi2"]), Number(row["QtyBagi3"]), 1];
            var factor = factors[unit] == 0 ? 1 : factors[unit];
            var qtyK = (item.Masuk ? 1 : -1) * item.Qty * factor;
            if (!item.Masuk) leaving[(code, warehouse)] = (name, leaving.GetValueOrDefault((code, warehouse)).Qty - qtyK);
            touched.Add((code, warehouse));
            Require(await work.Row("SELECT KodeBarang FROM tbqty WHERE KodeBarang=@barang AND KodeGudang=@gudang LIMIT 1",
                new() { ["barang"] = code, ["gudang"] = warehouse }) is not null, $"'{name}' belum terdaftar di {warehouse}.");
            lines.Add((i + 1, code, units[unit], factor, item.Harga));

            await work.Run("""
                INSERT INTO tbtukarbarang_item (NoForm, NoItem, KodeGudang, KodeBarang, KodeInput, NamaBarang, QtyIN, SatuanIN, QtyOUT, SatuanOUT,
                  HargaSatuan, JumlahHarga, JumlahHargaNET, CatatanItem, QtyK, HargaSatuanK, KodePaket, QtyR, QtyT, TglExpired)
                VALUES (@noForm, @no, @gudang, @barang, @barang, @nama, @qtyIn, @satuanIn, @qtyOut, @satuanOut,
                  0, 0, 0, @catatan, @qtyK, 0, NULL, @qtyK, @qtyK, @expired)
                """,
                new()
                {
                    ["noForm"] = draft.NoForm, ["no"] = i + 1, ["gudang"] = warehouse, ["barang"] = code, ["nama"] = name,
                    ["qtyIn"] = item.Masuk ? item.Qty : 0, ["satuanIn"] = item.Masuk ? units[unit] : "",
                    ["qtyOut"] = item.Masuk ? 0 : item.Qty, ["satuanOut"] = item.Masuk ? "" : units[unit],
                    ["catatan"] = item.Catatan, ["qtyK"] = qtyK, ["expired"] = LegacyMySqlExpiry.ToDb(item.TglExpired),
                });
        }

        work.Parameters["perTgl"] = date;
        work.Parameters["mulai"] = company["dtStartingPeriod"];
        work.Parameters["gudang"] = draft.GudangKeluar;
        work.Parameters["mataUang"] = company["KodeMU"];
        var costs = (await work.Rows(PurchaseHppSql.LastHpp("tbtukarbarang")))
            .GroupBy(r => Text(r["KodeBarang"]), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => Number(g.First()["HPPK"]), StringComparer.OrdinalIgnoreCase);
        var prices = new List<decimal>();
        foreach (var line in lines)
        {
            var price = line.Price ?? Math.Round(costs.GetValueOrDefault(line.Code) * line.Factor, 0, MidpointRounding.AwayFromZero);
            prices.Add(price);
            // Barang keluar bernilai minus.
            await work.Run("""
                UPDATE tbtukarbarang_item SET HargaSatuan=@harga, JumlahHarga=IF(QtyK<0,-1,1)*(QtyIN+QtyOUT)*@harga,
                  JumlahHargaNET=IF(QtyK<0,-1,1)*(QtyIN+QtyOUT)*@harga, HargaSatuanK=@hargaK
                WHERE NoForm=@noForm AND NoItem=@no
                """, new() { ["noForm"] = draft.NoForm, ["no"] = line.No, ["harga"] = price, ["hargaK"] = price / line.Factor });
        }

        // Stok yang keluar harus cukup, baik fisik maupun siap jual.
        foreach (var ((code, warehouse), (name, qty)) in leaving)
        {
            var stock = await work.Row("SELECT IFNULL(SUM(Qty),0) Qty, IFNULL(SUM(QtyReady),0) QtyReady FROM tbqty WHERE KodeBarang=@barang AND KodeGudang=@gudang",
                new() { ["barang"] = code, ["gudang"] = warehouse });
            var available = Math.Min(Number(stock!["Qty"]), Number(stock["QtyReady"]));
            Require(qty <= available, $"Stok '{name}' di {warehouse} tidak cukup (tersedia {available:0.##}).");
        }

        var total = Number((await work.Row("SELECT IFNULL(SUM(JumlahHargaNET),0) N FROM tbtukarbarang_item WHERE NoForm=@noForm"))!["N"]);
        var income = account is not null && Text(account["KodeTipeAkun"]).StartsWith("06", StringComparison.Ordinal);
        var warning = account is null ? null
            : total > 0 && !income ? "Selisih penukaran surplus; biasanya dicatat ke akun pendapatan."
            : total < 0 && income ? "Selisih penukaran defisit; biasanya dicatat ke akun biaya."
            : null;
        var totals = new ExchangeTotals(prices, total, warning);
        if (!save) return totals;

        await MoveStockAsync(work, back: false);
        await RequireNotNegativeAsync(work, touched);

        // bClosed: jumlah barang masuk sama dengan yang keluar.
        await work.Run("""
            UPDATE tbtukarbarang SET TglForm=@tgl, NoPrefix='', TipeTukar=@tipe, KodePelanggan=@pelanggan, KodePemasok=@pemasok,
              KodeGudangDari=@dari, KodeGudangTuju=@tuju, TotalQty='', Catatan=@catatan, KodeAkunBiaya=@akun, TotalBiaya=@total,
              TotalJenis=(SELECT IFNULL(COUNT(DISTINCT(i.KodeBarang)),0) FROM tbtukarbarang_item i WHERE i.NoForm=@noForm),
              bClosed=(SELECT IF(IFNULL(SUM(i.QtyK),0)=0,'1','0') FROM tbtukarbarang_item i WHERE i.NoForm=@noForm)
            WHERE NoForm=@noForm
            """,
            new()
            {
                ["noForm"] = draft.NoForm, ["tgl"] = date, ["tipe"] = draft.KePemasok ? "S" : "C",
                ["pelanggan"] = draft.KePemasok ? null : draft.KodePihak, ["pemasok"] = draft.KePemasok ? draft.KodePihak : null,
                ["dari"] = draft.GudangKeluar, ["tuju"] = draft.GudangMasuk, ["catatan"] = draft.Catatan, ["akun"] = draft.KodeAkun, ["total"] = total,
            });
        await work.Run("UPDATE tbumum SET TglReposting=@tgl WHERE TglReposting>@tgl", new() { ["tgl"] = date });
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('NB/',@noForm)");
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('NB', @noForm, 1) ON DUPLICATE KEY UPDATE Versi=ABS(Versi)+1");

        var summary = await SummaryAsync(work, (await work.Row("SELECT * FROM tbtukarbarang WHERE NoForm=@noForm"))!);
        if (edit) await LogAsync(work, userId, workstation, "UBAH", date, beforeLog, $"{draft.NoForm} [{Day(date)}]|{summary}");
        else await LogAsync(work, userId, workstation, "BARU", date, summary, "");
        return totals;
    }

    private static async Task<(Dictionary<string, object> Header, int Versi)> ReadEditableAsync(Work work)
    {
        var header = await work.Row("SELECT * FROM tbtukarbarang WHERE NoForm=@noForm FOR UPDATE")
            ?? throw new PurchaseRejectedException("Penukaran barang tidak ditemukan.");
        Require(Text(header["NoPrefix"]) == "" && await work.Row("""
            SELECT NoItem FROM tbtukarbarang_item WHERE NoForm=@noForm AND (KodePaket IS NOT NULL OR (QtyIN<>0)=(QtyOUT<>0)) LIMIT 1
            """) is null && await work.Row("SELECT NoForm FROM tbsn WHERE TipeForm='NB' AND NoForm=@noForm LIMIT 1") is null,
            "Penukaran ini memakai fitur yang belum didukung; ubah atau hapus lewat TokoPro lama.");

        var version = await work.Row("SELECT Versi FROM tbversiform WHERE TipeForm='NB' AND NoForm=@noForm");
        return (header, version is null ? 0 : (int)Number(version["Versi"]));
    }

    /// <summary>Terapkan (atau batalkan, kalau back) perubahan stok menurut baris yang tersimpan.</summary>
    private static Task MoveStockAsync(Work work, bool back) => work.Run("""
        UPDATE tbqty, (SELECT KodeGudang, KodeBarang, IFNULL(SUM(QtyT),0) QtyT, IFNULL(SUM(QtyR),0) QtyR FROM tbtukarbarang_item WHERE NoForm=@noForm GROUP BY KodeGudang, KodeBarang) t1
        SET tbqty.Qty=tbqty.Qty+@arah*t1.QtyT, tbqty.QtyReady=tbqty.QtyReady+@arah*t1.QtyR
        WHERE tbqty.KodeGudang=t1.KodeGudang AND tbqty.KodeBarang=t1.KodeBarang
        """, new() { ["noForm"] = work.Parameters["noForm"], ["arah"] = back ? -1 : 1 });

    private static async Task<HashSet<(string Code, string Warehouse)>> ReadStockKeysAsync(Work work) =>
        (await work.Rows("SELECT KodeBarang, KodeGudang FROM tbtukarbarang_item WHERE NoForm=@noForm"))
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

    /// <summary>"Pelanggan|nama|n jenis" seperti yang dicatat TokoPro.</summary>
    private static async Task<string> SummaryAsync(Work work, Dictionary<string, object> header)
    {
        var supplier = Text(header["TipeTukar"]) == "S";
        var party = await work.Row(supplier ? "SELECT Nama FROM tbpemasok WHERE Kode=@kode" : "SELECT Nama FROM tbpelanggan WHERE Kode=@kode",
            new() { ["kode"] = Text(header[supplier ? "KodePemasok" : "KodePelanggan"]) });
        return $"{(supplier ? "Pemasok" : "Pelanggan")}|{(party is null ? "" : Text(party["Nama"]))}|{Text(header["TotalJenis"])} jenis";
    }

    private static Task LogAsync(Work work, string userId, string workstation, string type, DateTime date, string before, string after) =>
        work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, 'Penukaran Barang', CONCAT(@noForm,' [',DATE_FORMAT(@tanggal,'%Y-%m-%d'),']'), @tipe, CURDATE(), CURTIME(), @awal, @akhir)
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

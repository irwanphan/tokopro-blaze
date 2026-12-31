using System.Globalization;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

/// <summary>Qty positif berarti diberikan sebagai sampel (stok berkurang).</summary>
public sealed record SampleDraftItem(string KodeBarang, decimal Qty, string Satuan, string Catatan = "");

/// <param name="KodeAkun">Kosong berarti biayanya diposting ke Harga Pokok Penjualan.</param>
public sealed record SampleDraft(
    string NoForm, DateTime TglForm, string KodePelanggan, string Alamat, string KodeSalesman, string KodeGudang, string KodeJasaKirim,
    string Catatan, List<SampleDraftItem> Items, string? KodeAkun = null);
public sealed record StoredSample(SampleDraft Draft, int Versi);
public sealed record SampleRow(
    string NoForm, DateTime TglForm, string Pelanggan, string Salesman, string Gudang, string TotalJenis, string TotalQty, string Catatan,
    string Akun, decimal Total);
public sealed record SampleOption(string Kode, string Nama);
public sealed record SampleCustomer(string Kode, string Nama, string Alamat, string KodeJasaKirim, string KodeSalesman);
public sealed record SampleChoices(List<SampleOption> Accounts, List<SampleCustomer> Customers, List<string> Salesmen, List<string> Couriers, Dictionary<string, string> MataUang);

/// <summary>
/// Sampel Produk (frmSampelProduk): mengurangi stok dengan biaya sebesar HPP. Jurnalnya dibuat saat posting. Barang paket,
/// nomor seri, batch number, dan gudang per baris belum didukung.
/// </summary>
public sealed class LegacyMySqlSampleWriter(string connectionString)
{
    private const string ChangedByOther = "Sampel Produk sudah diubah atau dihapus user lain. Buka ulang.";

    public async Task<string> NextNumberAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var prefix = "SP/" + date.ToString("yy/MM/", CultureInfo.InvariantCulture);
        await using var work = await Work.OpenAsync(connectionString, prefix, cancellationToken);
        var row = await work.Row("SELECT IFNULL(MAX(CAST(SUBSTRING(NoForm, 10) AS UNSIGNED)), 0) N FROM tbsampelproduk WHERE NoForm LIKE CONCAT(@noForm,'%')");
        return prefix + (Number(row!["N"]) + 1).ToString("000000", CultureInfo.InvariantCulture);
    }

    public async Task<List<SampleRow>> ListAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows("""
            SELECT t.*, IFNULL(p.Nama,'') Pelanggan, IFNULL(s.Nama,'') Salesman
            FROM tbsampelproduk t LEFT JOIN tbpelanggan p ON p.Kode=t.KodePelanggan LEFT JOIN tbsalesman s ON s.Kode=t.KodeSalesman
            WHERE t.TglForm BETWEEN @from AND @to ORDER BY t.TglForm DESC, t.NoForm DESC LIMIT 5000
            """, new() { ["from"] = from.Date, ["to"] = to.Date });
        return rows.Select(r => new SampleRow(Text(r["NoForm"]), Date(r["TglForm"]), Text(r["Pelanggan"]), Text(r["Salesman"]), Text(r["KodeGudang"]),
            Text(r["TotalJenis"]), Text(r["TotalQty"]), Text(r["Catatan"]), Flag(r["bCentangHPP"]) ? "HPP" : Text(r["KodeAkunBiaya"]),
            Number(r["TotalBiaya"]))).ToList();
    }

    /// <summary>Pilihan akun, pelanggan, salesman, dan jasa kirim.</summary>
    public async Task<SampleChoices> ChoicesAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var accounts = await work.Rows("SELECT Kode, Nama FROM tbakun WHERE bMaster='0' AND (KodeTipeAkun LIKE '01%' OR KodeTipeAkun>='07') ORDER BY Kode");
        var customers = await work.Rows("SELECT Kode, Nama, Alamat, Kota, Telp, NoHP, KodeJasaKirim, KodeSalesman FROM tbpelanggan WHERE IFNULL(bNonAktif,'0')<>'1' ORDER BY Nama");
        var salesmen = await work.Rows("SELECT Kode FROM tbsalesman WHERE bNonAktif='0' ORDER BY Kode");
        var couriers = await work.Rows("SELECT Kode FROM tbjasakirim ORDER BY Kode");
        var currencies = await work.Rows("SELECT Kode, KodeMUHargaJual FROM tbbarang WHERE IFNULL(KodeMUHargaJual,'')<>''");
        return new SampleChoices(
            accounts.Select(r => new SampleOption(Text(r["Kode"]), Text(r["Nama"]))).ToList(),
            customers.Select(c =>
            {
                var (phone, mobile) = (Text(c["Telp"]), Text(c["NoHP"]));
                var address = $"{Text(c["Alamat"])}\r\n{Text(c["Kota"])}\r\n{phone}{(phone + mobile != "" ? " / " : "")}{mobile}";
                return new SampleCustomer(Text(c["Kode"]), Text(c["Nama"]), address, Text(c["KodeJasaKirim"]), Text(c["KodeSalesman"]));
            }).ToList(),
            salesmen.Select(r => Text(r["Kode"])).ToList(),
            couriers.Select(r => Text(r["Kode"])).ToList(),
            currencies.ToDictionary(r => Text(r["Kode"]), r => Text(r["KodeMUHargaJual"])));
    }

    public async Task<StoredSample> LoadAsync(string noForm, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, versi) = await ReadEditableAsync(work);
        var items = await work.Rows(
            "SELECT KodeBarang, Qty, Satuan, IFNULL(CatatanItem,'') CatatanItem FROM tbsampelproduk_item WHERE NoForm=@noForm ORDER BY NoItem");
        return new StoredSample(new SampleDraft(
            noForm, Date(header["TglForm"]), Text(header["KodePelanggan"]), Text(header["AlamatTujuan"]), Text(header["KodeSalesman"]),
            Text(header["KodeGudang"]), Text(header["KodeJasaKirim"]), Text(header["Catatan"]),
            items.Select(i => new SampleDraftItem(Text(i["KodeBarang"]), Number(i["Qty"]), Text(i["Satuan"]), Text(i["CatatanItem"]))).ToList(),
            Flag(header["bCentangHPP"]) || Text(header["KodeAkunBiaya"]) == "" ? null : Text(header["KodeAkunBiaya"])), versi);
    }

    public Task SaveAsync(SampleDraft draft, string userId, string workstation, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, null, cancellationToken);

    public Task UpdateAsync(SampleDraft draft, int versi, string userId, string workstation, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, versi, cancellationToken);

    public async Task DeleteAsync(string noForm, int versi, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, stored) = await ReadEditableAsync(work);
        Require(stored == versi, ChangedByOther);
        var date = Date(header["TglForm"]);
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, await ReadCompanyAsync(work), date);

        var items = await work.Row(
            "SELECT CONCAT('<item>',GROUP_CONCAT(CONCAT(KodeBarang,'=',Qty+'',' ',Satuan) SEPARATOR ';'),'</item>') item FROM tbsampelproduk_item WHERE NoForm=@noForm");
        var log = $"{await CustomerNameAsync(work, Text(header["KodePelanggan"]))}|{Summary(header)}";
        // TokoPro hanya mencatat rincian barang yang dihapus kalau aplikasi SalesPro dipakai.
        if (((int)Number((await work.Row("SELECT bPakaiSalesPro N FROM tbumum LIMIT 1"))!["N"]) & 1) == 1) log += "|" + Text(items!["item"]);

        var touched = await ReadCodesAsync(work);
        await MoveStockAsync(work, Text(header["KodeGudang"]), back: true);
        await RequireNotNegativeAsync(work, Text(header["KodeGudang"]), touched);
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('SP/',@noForm)");
        await work.Run("DELETE FROM tbsampelproduk_item WHERE NoForm=@noForm");
        await work.Run("DELETE FROM tbsampelproduk WHERE NoForm=@noForm");
        await work.Run("UPDATE tbumum SET TglReposting=@tgl WHERE TglReposting>@tgl", new() { ["tgl"] = date });
        // Versi negatif menandai Sampel Produk yang sudah dihapus.
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('SP', @noForm, -1) ON DUPLICATE KEY UPDATE Versi=-(ABS(Versi)+1)");
        await LogAsync(work, userId, workstation, "HAPUS", date, log, "");
        await work.CommitAsync();
    }

    private async Task WriteAsync(SampleDraft draft, string userId, string workstation, int? versi, CancellationToken cancellationToken)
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

    private static async Task RunAsync(Work work, SampleDraft draft, string userId, string workstation, int? versi)
    {
        var edit = versi is not null;
        var date = draft.TglForm.Date;
        Require(draft.NoForm.Length > 0, "No Form belum diisi.");
        Require(draft.Items.Count > 0, "Barang belum diisi.");
        Require(await work.Row("SELECT Kode FROM tbgudang WHERE Kode=@kode", new() { ["kode"] = draft.KodeGudang }) is not null, "Gudang belum diisi.");
        var account = string.IsNullOrEmpty(draft.KodeAkun) ? null : draft.KodeAkun;
        Require(account is null || await work.Row("SELECT Kode FROM tbakun WHERE Kode=@kode AND (KodeTipeAkun LIKE '01%' OR KodeTipeAkun>='07') AND bMaster='0'",
            new() { ["kode"] = account }) is not null, "Akun tidak bisa dipakai untuk Sampel Produk.");

        var company = await ReadCompanyAsync(work);
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, date);

        var customer = await work.Row("SELECT Kode, Nama FROM tbpelanggan WHERE Kode=@kode", new() { ["kode"] = draft.KodePelanggan })
            ?? throw new PurchaseRejectedException("Pelanggan belum diisi.");
        var customerName = Text(customer["Nama"]);
        Require(draft.KodeSalesman == "" || await work.Row("SELECT Kode FROM tbsalesman WHERE Kode=@kode", new() { ["kode"] = draft.KodeSalesman }) is not null,
            "Salesman tidak ditemukan.");
        Require(draft.KodeJasaKirim == "" || await work.Row("SELECT Kode FROM tbjasakirim WHERE Kode=@kode", new() { ["kode"] = draft.KodeJasaKirim }) is not null,
            "Jasa kirim tidak ditemukan.");

        var beforeLog = "";
        var oldWarehouse = "";
        var touched = new HashSet<string>();
        if (edit)
        {
            var (header, current) = await ReadEditableAsync(work);
            Require(current == versi, ChangedByOther);
            await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, Date(header["TglForm"]));
            beforeLog = $"{draft.NoForm} [{Day(Date(header["TglForm"]))}]|{await CustomerNameAsync(work, Text(header["KodePelanggan"]))}|{Summary(header)}";
            oldWarehouse = Text(header["KodeGudang"]);
            touched = await ReadCodesAsync(work);
            await MoveStockAsync(work, oldWarehouse, back: true);
            await work.Run("DELETE FROM tbsampelproduk_item WHERE NoForm=@noForm");
        }
        else
        {
            Require(await work.Row("SELECT NoForm FROM tbsampelproduk WHERE NoForm=@noForm") is null, $"No Form '{draft.NoForm}' sudah digunakan.");
            await work.Run("INSERT INTO tbsampelproduk (NoForm, TglForm, bCetak) VALUES (@noForm, @tgl, '0')",
                new() { ["noForm"] = draft.NoForm, ["tgl"] = date });
        }

        await work.Run("""
            UPDATE tbsampelproduk SET TglForm=@tgl, NoPrefix='', KodePelanggan=@pelanggan, AlamatTujuan=@alamat, KodeSalesman=@salesman,
              KodeGudang=@gudang, KodeJasaKirim=@kirim, TotalJenis='', TotalQty='', Catatan=@catatan, bCentangHPP=@hpp,
              KodeAkunBiaya=@akun, TotalBiaya=0
            WHERE NoForm=@noForm
            """,
            new()
            {
                ["noForm"] = draft.NoForm, ["tgl"] = date, ["pelanggan"] = Text(customer["Kode"]),
                ["alamat"] = draft.Alamat.ReplaceLineEndings("\r\n").Trim('\r', '\n'),
                ["salesman"] = draft.KodeSalesman == "" ? null : draft.KodeSalesman, ["gudang"] = draft.KodeGudang,
                ["kirim"] = draft.KodeJasaKirim == "" ? null : draft.KodeJasaKirim, ["catatan"] = draft.Catatan,
                ["hpp"] = account is null ? "1" : "0", ["akun"] = account,
            });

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
            Require(Text(row["KodeTipeBarang"]) == "BRG", $"'{name}' bukan barang stok; pemakaiannya belum didukung.");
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
            // Seperti desktop: harga satuan dari harga per pelanggan, kalau tidak ada diisi 1. Jumlah harganya tetap 0.
            var perCustomer = Text(company["SettingLain"]).Contains("|PakaiHargaPerPelanggan|", StringComparison.OrdinalIgnoreCase);
            var special = !perCustomer ? null : await work.Row("SELECT * FROM tbhargaperpelanggan WHERE KodePelanggan=@pelanggan AND KodeBarang=@barang",
                new() { ["pelanggan"] = draft.KodePelanggan, ["barang"] = code });
            var price = special is null ? 1 : Number(special[$"HargaSatuan{unit + 1}"]);

            await work.Run("""
                INSERT INTO tbsampelproduk_item (NoForm, NoItem, KodeGudang, KodeBarang, KodeInput, NamaBarang, Qty, Satuan, HargaSatuan, JumlahHarga,
                  JumlahHargaNET, CatatanItem, QtyK, HargaSatuanK, KodePaket, QtyR, QtyT)
                VALUES (@noForm, @no, @gudang, @barang, @barang, @nama, @qty, @satuan, @harga, 0, 0, @catatan, @qtyK, @hargaK, NULL, -@qtyK, -@qtyK)
                """,
                new()
                {
                    ["noForm"] = draft.NoForm, ["no"] = i + 1, ["gudang"] = draft.KodeGudang, ["barang"] = code, ["nama"] = name,
                    ["qty"] = item.Qty, ["satuan"] = units[unit], ["qtyK"] = qtyK, ["catatan"] = item.Catatan,
                    ["harga"] = price, ["hargaK"] = price / factor,
                });
        }

        // Biaya = HPP sampai tanggal formulir, dihitung ulang tiap simpan seperti desktop.
        work.Parameters["perTgl"] = date;
        work.Parameters["mulai"] = company["dtStartingPeriod"];
        work.Parameters["gudang"] = draft.KodeGudang;
        work.Parameters["mataUang"] = company["KodeMU"];

        // Stok yang dipakai harus cukup, baik fisik maupun siap jual.
        foreach (var (code, (name, qty)) in needed.Where(n => n.Value.Qty > 0))
        {
            var stock = await work.Row("SELECT IFNULL(SUM(Qty),0) Qty, IFNULL(SUM(QtyReady),0) QtyReady FROM tbqty WHERE KodeBarang=@barang AND KodeGudang=@gudang",
                new() { ["barang"] = code, ["gudang"] = draft.KodeGudang });
            var available = Math.Min(Number(stock!["Qty"]), Number(stock["QtyReady"]));
            Require(qty <= available, $"Stok '{name}' tidak cukup (tersedia {available:0.##}).");
        }

        await MoveStockAsync(work, draft.KodeGudang, back: false);
        await RequireNotNegativeAsync(work, draft.KodeGudang, needed.Keys);
        if (edit) await RequireNotNegativeAsync(work, oldWarehouse, touched);

        await work.Run("""
            UPDATE tbsampelproduk SET
              TotalQty=(SELECT GROUP_CONCAT(QtySat SEPARATOR ', ') FROM
                         (SELECT CONCAT(SUM(tbitem.Qty)+'',' ',tbitem.Satuan) AS QtySat FROM tbsampelproduk_item AS tbitem
                          WHERE tbitem.NoForm=@noForm AND tbitem.KodePaket IS NULL GROUP BY tbitem.Satuan) AS tb1),
              TotalJenis=(SELECT IFNULL(COUNT(DISTINCT(tbitem.KodeBarang)),0) FROM tbsampelproduk_item AS tbitem WHERE tbitem.NoForm=@noForm AND tbitem.KodePaket IS NULL)
            WHERE NoForm=@noForm
            """);
        await work.Run($"""
            UPDATE tbsampelproduk_item tbitem, ({PurchaseHppSql.LastHpp("tbsampelproduk")}) biaya
            SET tbitem.JumlahHargaNET=tbitem.QtyK*IFNULL(biaya.HPPK,0)
            WHERE tbitem.NoForm=@noForm AND tbitem.KodeBarang=biaya.KodeBarang
            """);
        await work.Run("""
            UPDATE tbsampelproduk SET TotalBiaya=IFNULL((SELECT SUM(JumlahHargaNET) FROM tbsampelproduk_item WHERE NoForm=@noForm),0)
            WHERE NoForm=@noForm
            """);
        await work.Run("UPDATE tbumum SET TglReposting=@tgl WHERE TglReposting>@tgl", new() { ["noForm"] = draft.NoForm, ["tgl"] = date });
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('SP/',@noForm)");
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('SP', @noForm, 1) ON DUPLICATE KEY UPDATE Versi=ABS(Versi)+1");

        var summary = $"{customerName}|{Summary((await work.Row("SELECT * FROM tbsampelproduk WHERE NoForm=@noForm"))!)}";
        if (edit) await LogAsync(work, userId, workstation, "UBAH", date, beforeLog, $"{draft.NoForm} [{Day(date)}]|{summary}");
        else await LogAsync(work, userId, workstation, "BARU", date, summary, "");
    }

    private static async Task<(Dictionary<string, object> Header, int Versi)> ReadEditableAsync(Work work)
    {
        var header = await work.Row("SELECT * FROM tbsampelproduk WHERE NoForm=@noForm FOR UPDATE")
            ?? throw new PurchaseRejectedException("Sampel Produk tidak ditemukan.");
        Require(Text(header["NoPrefix"]) == "" && await work.Row("""
            SELECT i.NoItem FROM tbsampelproduk_item i, tbsampelproduk t WHERE i.NoForm=@noForm AND t.NoForm=i.NoForm
              AND (i.KodePaket IS NOT NULL OR IFNULL(i.KodeGudang,'')<>IFNULL(t.KodeGudang,'')) LIMIT 1
            """) is null && await work.Row("SELECT NoForm FROM tbsn WHERE TipeForm='SP' AND NoForm=@noForm LIMIT 1") is null,
            "Sampel Produk ini memakai fitur yang belum didukung; ubah atau hapus lewat TokoPro lama.");

        var version = await work.Row("SELECT Versi FROM tbversiform WHERE TipeForm='SP' AND NoForm=@noForm");
        return (header, version is null ? 0 : (int)Number(version["Versi"]));
    }

    /// <summary>Terapkan (atau batalkan, kalau back) perubahan stok menurut baris yang tersimpan.</summary>
    private static Task MoveStockAsync(Work work, string warehouse, bool back) => work.Run("""
        UPDATE tbqty, (SELECT KodeBarang, IFNULL(SUM(QtyT),0) QtyT, IFNULL(SUM(QtyR),0) QtyR FROM tbsampelproduk_item WHERE NoForm=@noForm GROUP BY KodeBarang) t1
        SET tbqty.Qty=tbqty.Qty+@arah*t1.QtyT, tbqty.QtyReady=tbqty.QtyReady+@arah*t1.QtyR
        WHERE tbqty.KodeGudang=@gudang AND tbqty.KodeBarang=t1.KodeBarang
        """, new() { ["noForm"] = work.Parameters["noForm"], ["gudang"] = warehouse, ["arah"] = back ? -1 : 1 });

    private static async Task<HashSet<string>> ReadCodesAsync(Work work) =>
        (await work.Rows("SELECT KodeBarang FROM tbsampelproduk_item WHERE NoForm=@noForm")).Select(r => Text(r["KodeBarang"])).ToHashSet();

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

    /// <summary>"jumlah (n jenis)" seperti yang dicatat TokoPro untuk Sampel Produk.</summary>
    private static string Summary(Dictionary<string, object> header) => $"{Text(header["TotalQty"])} ({Text(header["TotalJenis"])} jenis)";

    private static Task LogAsync(Work work, string userId, string workstation, string type, DateTime date, string before, string after) =>
        work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, 'Sampel Produk', CONCAT(@noForm,' [',DATE_FORMAT(@tanggal,'%Y-%m-%d'),']'), @tipe, CURDATE(), CURTIME(), @awal, @akhir)
            """,
            new() { ["user"] = userId, ["komputer"] = workstation, ["noForm"] = work.Parameters["noForm"], ["tanggal"] = date, ["tipe"] = type, ["awal"] = before, ["akhir"] = after });

    private static async Task<string> CustomerNameAsync(Work work, string code) =>
        await work.Row("SELECT Nama FROM tbpelanggan WHERE Kode=@kode", new() { ["kode"] = code }) is { } row ? Text(row["Nama"]) : "";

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

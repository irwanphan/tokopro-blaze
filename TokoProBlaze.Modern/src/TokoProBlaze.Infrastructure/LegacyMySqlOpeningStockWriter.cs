using System.Globalization;

namespace TokoProBlaze.Infrastructure;

public sealed record OpeningStockLine(string Kode, decimal Qty1, decimal Qty2, decimal Qty3, decimal Qty4, decimal HargaSatuan, string KodePajak);
public sealed record OpeningStockRow(
    string Kode, string Nama, string Satuan1, string Satuan2, string Satuan3, string Satuan4,
    decimal Qty1, decimal Qty2, decimal Qty3, decimal Qty4, decimal HargaSatuan, string KodePajak, decimal JumlahHarga,
    string IsiSatuan, string Rak, decimal HargaPpn, bool HargaKosong, string AkunInventori, bool NonAktif);
public sealed record OpeningStockList(
    List<CashAccount> Gudang, List<string> Pajak, List<OpeningStockRow> Rows, decimal TotalGudang, string Terkunci);

/// <summary>
/// Stok Awal (fStokAwal) per gudang. Simpan menghitung ulang stok, HPP, harga beli barang, dan jurnal saldo awal.
/// Ditolak bila sudah ada periode Tutup Buku. Belum didukung: nomor seri, batch, cabang, mata uang asing.
/// </summary>
public sealed class LegacyMySqlOpeningStockWriter(string connectionString)
{
    private const string Closed = "Tidak dapat mengubah Stok Awal, sudah ada periode Tutup Buku.";
    private static readonly CultureInfo Id = CultureInfo.GetCultureInfo("id-ID");

    /// <param name="search">Kosong: hanya barang yang sudah punya stok awal di gudang itu.</param>
    public async Task<OpeningStockList> ListAsync(string warehouse, string search, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var warehouses = (await work.Rows("SELECT Kode FROM tbgudang ORDER BY Kode"))
            .Select(r => new CashAccount(Text(r["Kode"]), Text(r["Kode"]))).ToList();
        var taxes = (await work.Rows("SELECT Kode FROM tbpajak ORDER BY Kode")).Select(r => Text(r["Kode"])).ToList();
        var closed = await IsClosedAsync(work) ? Closed : "";
        search = search.Trim();
        var filter = search == "" ? "IFNULL(q.QtyAwal,0)<>0" : "(b.Kode LIKE @cari OR b.Nama LIKE @cari)";
        var rows = warehouse == "" ? [] : (await work.Rows($"""
            SELECT b.Kode, b.Nama, b.Satuan1, b.Satuan2, b.Satuan3, b.Satuan4, q.Init_Qty1, q.Init_Qty2, q.Init_Qty3, q.Init_Qty4,
              IF(q.Init_HargaSatuan=0, fDiskon(b.HargaBeli_I,b.Diskon_Beli)-b.DiskonRp_Beli, q.HPPK*IF(b.QtyBagi1=0,1,b.QtyBagi1)) Harga,
              q.KodePajak, q.Init_JumlahHarga, b.RumusanSatuan, q.Rak, b.bNonAktif,
              IF(q.Init_HargaSatuan=0, fDiskon(b.HargaBeli_I,b.Diskon_Beli)-b.DiskonRp_Beli, q.AvgHargaBeliK*IF(b.QtyBagi1=0,1,b.QtyBagi1)) HargaPpn,
              IF(q.Init_HargaSatuan=0,1,0) Kosong, CONCAT(a.Kode,' - ',a.Nama) Akun
            FROM tbbarang b LEFT JOIN tbqty q ON b.Kode=q.KodeBarang AND q.KodeGudang=@gudang
              LEFT JOIN tbakun a ON b.KodeAkunInventori=a.Kode
            WHERE b.bNonAktif<>'999' AND b.KodeTipeBarang='BRG' AND {filter} ORDER BY b.Kode LIMIT 200
            """, new() { ["gudang"] = warehouse, ["cari"] = $"%{search}%" }))
            .Select(r => new OpeningStockRow(Text(r["Kode"]), Text(r["Nama"]),
                Text(r["Satuan1"]), Text(r["Satuan2"]), Text(r["Satuan3"]), Text(r["Satuan4"]),
                Number(r["Init_Qty1"]), Number(r["Init_Qty2"]), Number(r["Init_Qty3"]), Number(r["Init_Qty4"]),
                Number(r["Harga"]), Text(r["KodePajak"]), Number(r["Init_JumlahHarga"]),
                Text(r["RumusanSatuan"]), Text(r["Rak"]), Number(r["HargaPpn"]), Number(r["Kosong"]) == 1,
                Text(r["Akun"]), Text(r["bNonAktif"]) == "1"))
            .ToList();
        var total = Number((await work.Row("SELECT IFNULL(SUM(Init_JumlahHargaIDR),0) N FROM tbqty WHERE KodeGudang=@gudang",
            new() { ["gudang"] = warehouse }))!["N"]);
        return new OpeningStockList(warehouses, taxes, rows, total, closed);
    }

    /// <param name="lines">Hanya barang yang diubah.</param>
    public async Task SaveAsync(string warehouse, List<OpeningStockLine> lines, string userId, string workstation,
        CancellationToken cancellationToken = default)
    {
        Require(lines.Count > 0, "Tidak ada perubahan.");
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var company = await LegacyMySqlAssetWriter.OpeningCompanyAsync(work);
        Require(!await IsClosedAsync(work), Closed);
        Require(!Text(company["SettingLain"]).Contains("|MRUBatchNum|"), "Stok awal dengan batch number belum didukung di web.");
        Require(await work.Row("SELECT Kode FROM tbgudang WHERE Kode=@kode", new() { ["kode"] = warehouse }) is not null, "Gudang belum dipilih.");

        foreach (var line in lines)
        {
            await SaveLineAsync(work, company, warehouse, line, userId, workstation);
        }

        await work.Run("UPDATE tbqty SET TglExpired='9999-12-31' WHERE TglExpired<='2000-01-01' AND KodeGudang=@gudang",
            new() { ["gudang"] = warehouse });
        await LegacyMySqlAssetWriter.OpeningJournalAsync(work, company);
        await work.CommitAsync();
    }

    private static async Task<bool> IsClosedAsync(Work work) =>
        await work.Row("SELECT ThnBln FROM tbtutupbuku WHERE TingkatTutup<>'0' LIMIT 1") is not null;

    private static async Task SaveLineAsync(Work work, Dictionary<string, object> company, string warehouse, OpeningStockLine line,
        string userId, string workstation)
    {
        var item = await work.Row("""
            SELECT Nama, Satuan1, Satuan2, Satuan3, Satuan4, QtyBagi1, QtyBagi2, QtyBagi3, bSerialNumber, KodeMUHargaBeli
            FROM tbbarang WHERE Kode=@barang AND KodeTipeBarang='BRG' AND bNonAktif<>'999'
            """, new() { ["barang"] = line.Kode }) ?? throw new PurchaseRejectedException($"Barang '{line.Kode}' tidak ditemukan.");
        Require(Text(item["bSerialNumber"]) is not ("1" or "True"), $"'{line.Kode}' memakai nomor seri, ubah di TokoPro lama.");
        var currency = Text(item["KodeMUHargaBeli"]) is "" ? Text(company["KodeMU"]) : Text(item["KodeMUHargaBeli"]);
        Require(currency == Text(company["KodeMU"]), $"'{line.Kode}' memakai mata uang asing, ubah di TokoPro lama.");
        Require(line is { Qty1: >= 0, Qty2: >= 0, Qty3: >= 0, Qty4: >= 0, HargaSatuan: >= 0 }, $"Qty atau harga '{line.Kode}' minus.");

        string[] units = [Text(item["Satuan1"]), Text(item["Satuan2"]), Text(item["Satuan3"]), Text(item["Satuan4"])];
        decimal[] quantities = [line.Qty1, line.Qty2, line.Qty3, line.Qty4];
        Require(Enumerable.Range(0, 4).All(i => units[i] != "" || quantities[i] == 0), $"Satuan '{line.Kode}' tidak ada.");
        static decimal Factor(object value) => Number(value) is var n && n == 0 ? 1 : n;
        var opening = line.Qty1 * Factor(item["QtyBagi1"]) + line.Qty2 * Factor(item["QtyBagi2"]) + line.Qty3 * Factor(item["QtyBagi3"]) + line.Qty4;

        var percentText = "";
        var priceWithTax = line.HargaSatuan;
        if (line.KodePajak != "")
        {
            var tax = await work.Row("SELECT PersenPajak, FaktorNilaiLain FROM tbpajak WHERE Kode=@kode", new() { ["kode"] = line.KodePajak })
                ?? throw new PurchaseRejectedException("Kode pajak tidak ditemukan.");
            percentText = Text(tax["PersenPajak"]);
            Require(decimal.TryParse(percentText, NumberStyles.Number, CultureInfo.InvariantCulture, out var percent),
                "Pajak bertingkat belum didukung.");
            priceWithTax += line.HargaSatuan * percent * Number(tax["FaktorNilaiLain"]) / 100;
        }

        Dictionary<string, object?> Keys() => new() { ["barang"] = line.Kode, ["gudang"] = warehouse };
        var existing = await work.Row("""
            SELECT QTY_FORMAT(KodeBarang, IFNULL(QtyAwal,0), NULL, @pemisah, @desimal) Sebelum
            FROM tbqty WHERE KodeBarang=@barang AND KodeGudang=@gudang LIMIT 1 FOR UPDATE
            """,
            new() { ["barang"] = line.Kode, ["gudang"] = warehouse, ["pemisah"] = company["PemisahSatuan"], ["desimal"] = company["PemisahDecimal"] });
        var moved = await work.Row($"""
            SELECT IFNULL(SUM(QtyR),0) R, IFNULL(SUM(QtyT),0) T FROM (
                (SELECT tbitem.QtyR QtyR, tbitem.QtyT QtyT FROM tbfakturbeli tbt, tbfakturbeli_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbitem.KodeBarang=@barang AND tbitem.KodeGudang=@gudang)
                UNION ALL (SELECT tbitem.QtyR QtyR, tbitem.QtyT QtyT FROM tbfakturjual tbt, tbfakturjual_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbitem.KodeBarang=@barang AND tbitem.KodeGudang=@gudang AND tbitem.KodePaket IS NULL)
                UNION ALL (SELECT tbitem.QtyR QtyR, tbitem.QtyT QtyT FROM tbitemused tbt, tbitemused_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbitem.KodeBarang=@barang AND tbitem.KodeGudang=@gudang AND tbitem.KodePaket IS NULL)
                UNION ALL (SELECT tbitem.QtyR QtyR, tbitem.QtyT QtyT FROM tbkirimbarang tbt, tbkirimbarang_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbitem.KodeBarang=@barang AND tbitem.KodeGudang=@gudang AND tbitem.KodePaket IS NULL)
                UNION ALL (SELECT tbitem.QtyR QtyR, tbitem.QtyT QtyT FROM tbkonsinyasi tbt, tbkonsinyasi_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbitem.KodeBarang=@barang AND tbitem.KodeGudang=@gudang AND tbitem.KodePaket IS NULL)
                UNION ALL (SELECT tbitem.QtyR QtyR, tbitem.QtyT QtyT FROM tbkoreksistok tbt, tbkoreksistok_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbitem.KodeBarang=@barang AND tbt.KodeGudang=@gudang AND tbitem.KodePaket IS NULL)
                UNION ALL (SELECT -tbitem.QtyR QtyR, -tbitem.QtyT QtyT FROM tbmutasigudang tbt, tbmutasigudang_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbitem.KodeBarang=@barang AND tbt.KodeGudangDari=@gudang AND tbitem.KodePaket IS NULL)
                UNION ALL (SELECT tbitem.QtyR QtyR, tbitem.QtyT QtyT FROM tbmutasigudang tbt, tbmutasigudang_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbitem.KodeBarang=@barang AND tbt.KodeGudangTuju=@gudang AND tbitem.KodePaket IS NULL)
                UNION ALL (SELECT tbitem.QtyR QtyR, tbitem.QtyT QtyT FROM tbrepacking tbt, tbrepacking_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbitem.KodeBarang=@barang AND tbitem.KodeGudang=@gudang)
                UNION ALL (SELECT tbitem.QtyR QtyR, tbitem.QtyT QtyT FROM tbreturbeli tbt, tbreturbeli_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbitem.KodeBarang=@barang AND tbitem.KodeGudang=@gudang)
                UNION ALL (SELECT tbitem.QtyR QtyR, tbitem.QtyT QtyT FROM tbreturjual tbt, tbreturjual_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbitem.KodeBarang=@barang AND tbitem.KodeGudang=@gudang AND tbitem.KodePaket IS NULL)
                UNION ALL (SELECT tbitem.QtyR QtyR, tbitem.QtyT QtyT FROM tbreturkonsinyasi tbt, tbreturkonsinyasi_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbitem.KodeBarang=@barang AND tbitem.KodeGudang=@gudang AND tbitem.KodePaket IS NULL)
                UNION ALL (SELECT tbitem.QtyR QtyR, tbitem.QtyT QtyT FROM tbsampelproduk tbt, tbsampelproduk_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbitem.KodeBarang=@barang AND tbitem.KodeGudang=@gudang AND tbitem.KodePaket IS NULL)
                UNION ALL (SELECT tbitem.QtyR QtyR, tbitem.QtyT QtyT FROM tbterimabarang tbt, tbterimabarang_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbitem.KodeBarang=@barang AND tbitem.KodeGudang=@gudang)
                UNION ALL (SELECT tbitem.QtyR QtyR, tbitem.QtyT QtyT FROM tbtukarbarang tbt, tbtukarbarang_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbitem.KodeBarang=@barang AND tbitem.KodeGudang=@gudang AND tbitem.KodePaket IS NULL)
            ) gerak
            """, Keys());

        if (existing is null)
        {
            await work.Run("INSERT INTO tbqty (KodeGudang, KodeBarang, TglExpired) VALUES (@gudang, @barang, '2000-01-01')", Keys());
        }

        var values = Keys();
        values["qty"] = opening + Number(moved!["T"]);
        values["ready"] = opening + Number(moved["R"]);
        values["awal"] = opening;
        values["mu"] = currency;
        values["harga"] = line.HargaSatuan;
        values["hargaPpn"] = priceWithTax;
        values["pajak"] = line.KodePajak == "" ? null : line.KodePajak;
        values["persen"] = percentText;
        for (var i = 0; i < 4; i++)
        {
            values[$"q{i + 1}"] = quantities[i];
            values[$"s{i + 1}"] = units[i];
        }

        await work.Run("""
            UPDATE tbqty SET Qty=@qty, QtyReady=@ready, QtyAwal=@awal,
              Init_Qty1=@q1, Init_Qty2=@q2, Init_Qty3=@q3, Init_Qty4=@q4,
              Init_Satuan1=@s1, Init_Satuan2=@s2, Init_Satuan3=@s3, Init_Satuan4=@s4,
              Init_KodeMU=@mu, Init_Kurs=1, Init_HargaSatuan=@harga, Init_HargaSatuanPPN=@hargaPpn, KodePajak=@pajak, PersenPajak=@persen
            WHERE KodeBarang=@barang AND KodeGudang=@gudang
            """, values);

        // Harga, pajak, dan nilai berlaku untuk barang itu di semua gudang, sama seperti TokoPro lama.
        await work.Run("""
            UPDATE tbqty SET Init_KodeMU=@mu, Init_Kurs=1, Init_HargaSatuan=@harga, Init_HargaSatuanPPN=@hargaPpn, KodePajak=@pajak, PersenPajak=@persen
            WHERE KodeBarang=@barang
            """, values);
        await work.Run("""
            UPDATE tbqty, tbbarang SET
              tbqty.Init_JumlahHarga=(Init_Qty1*Init_HargaSatuan)+IF(tbbarang.Qty2<>0,(Init_Qty2*Init_HargaSatuan/tbbarang.Qty2),0)
                +IF(tbbarang.Qty3<>0,(Init_Qty3*Init_HargaSatuan/tbbarang.Qty2/tbbarang.Qty3),0)
                +IF(tbbarang.Qty4<>0,(Init_Qty4*Init_HargaSatuan/tbbarang.Qty2/tbbarang.Qty3/tbbarang.Qty4),0),
              tbqty.Init_JumlahHargaPPN=(Init_Qty1*Init_HargaSatuanPPN)+IF(tbbarang.Qty2<>0,(Init_Qty2*Init_HargaSatuanPPN/tbbarang.Qty2),0)
                +IF(tbbarang.Qty3<>0,(Init_Qty3*Init_HargaSatuanPPN/tbbarang.Qty2/tbbarang.Qty3),0)
                +IF(tbbarang.Qty4<>0,(Init_Qty4*Init_HargaSatuanPPN/tbbarang.Qty2/tbbarang.Qty3/tbbarang.Qty4),0)
            WHERE tbqty.KodeBarang=tbbarang.Kode AND tbqty.KodeBarang=@barang
            """, Keys());
        await work.Run("""
            UPDATE tbqty, tbbarang SET tbqty.Init_JumlahHargaIDR=Init_JumlahHarga*IFNULL(Init_Kurs,1),
              tbqty.Init_JumlahHargaIDRPPN=Init_JumlahHargaPPN*IFNULL(Init_Kurs,1)
            WHERE tbqty.KodeBarang=tbbarang.Kode AND tbqty.KodeBarang=@barang
            """, Keys());
        await work.Run("""
            SET @SUMJumlahHarga=(SELECT IFNULL(SUM(Init_JumlahHargaIDR),0) FROM tbqty WHERE KodeBarang=@barang);
            SET @SUMJumlahHargaPPN=(SELECT IFNULL(SUM(Init_JumlahHargaIDRPPN),0) FROM tbqty WHERE KodeBarang=@barang);
            SET @SUMQtyAwal=(SELECT IFNULL(SUM(QtyAwal),0) FROM tbqty WHERE KodeBarang=@barang);
            UPDATE tbqty, tbbarang SET
              tbqty.HPPK=IF(@SUMQtyAwal=0,tbqty.Init_HargaSatuan/IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1),(@SUMJumlahHarga/@SUMQtyAwal)),
              tbqty.AvgHargaBeliK=IF(@SUMQtyAwal=0,tbqty.Init_HargaSatuanPPN/IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1),(@SUMJumlahHargaPPN/@SUMQtyAwal))
            WHERE tbqty.KodeBarang=@barang AND tbqty.KodeBarang=tbbarang.Kode
            """, Keys());
        // Harga beli barang hanya diperbarui bila barang belum pernah dibeli, diterima, atau dirakit.
        await work.Run("""
            SET @IN:=IFNULL((SELECT * FROM (
              (SELECT KodeBarang FROM tbfakturbeli_item WHERE KodeBarang=@barang LIMIT 0,1)
              UNION ALL (SELECT KodeBarang FROM tbkonsinyasi_item WHERE KodeBarang=@barang AND QtyK>0 LIMIT 0,1)
              UNION ALL (SELECT KodeBarang FROM tbrepacking_item WHERE KodeBarang=@barang AND QtyK>0 LIMIT 0,1)
              UNION ALL (SELECT KodeBarang FROM tbterimabarang_item WHERE KodeBarang=@barang LIMIT 0,1)) ttt LIMIT 0,1),'');
            SET @H_VI:=(SELECT HargaBeli_VI FROM tbbarang WHERE Kode=@barang);
            UPDATE tbbarang SET
              HargaBeli_VI=IFNULL((SELECT SUM((tbqty.AvgHargaBeliK+tbqty.FBKK)*tbqty.QtyAwal)/SUM(tbqty.QtyAwal) FROM tbqty WHERE tbqty.KodeBarang=tbbarang.Kode),0)*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1),
              HargaBeli_VI=IF(HargaBeli_VI=0,@H_VI,HargaBeli_VI),
              HargaBeli_I=HargaBeli_VI, Diskon_Beli='', DiskonRp_Beli=0
            WHERE Kode=@barang AND @IN=''
            """, Keys());

        var separator = Text(company["PemisahSatuan"]);
        var after = "";
        for (var i = 0; i < 4; i++)
        {
            if (units[i] == "" || (i > 0 && quantities[i] == 0)) continue;
            after += (i > 0 ? separator + " " : "") + quantities[i].ToString("0.######", Id) + " " + units[i];
        }

        await work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, 'Stok Awal', @nomor, 'PERSIAPAN', CURDATE(), CURTIME(), @awal, @akhir)
            """,
            new()
            {
                ["user"] = userId, ["komputer"] = workstation, ["nomor"] = $"{warehouse}: {line.Kode}",
                ["awal"] = existing is null ? "" : Text(existing["Sebelum"]), ["akhir"] = after,
            });
    }

    private static string Text(object value) => value is null or DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";

    private static decimal Number(object value) => value is null or DBNull ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new PurchaseRejectedException(message);
    }
}

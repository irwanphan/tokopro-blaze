using System.Globalization;

namespace TokoProBlaze.Infrastructure;

public sealed record StockCardRow(
    DateTime? Tanggal, string Keterangan, string Batch, DateTime? Kedaluwarsa, string NoTransaksi, string NoForm,
    string Masuk, string Keluar, string QtyReady, string QtyTotal, decimal Ready, decimal Total);

public sealed record StockMovementRow(
    string Kode, string Nama, string Awal, string Masuk, string Keluar, string Koreksi, string Mutasi, string Akhir,
    string TotalAwal, string TotalMasuk, string TotalKeluar, string TotalKoreksi, string TotalMutasi, string TotalAkhir);

public sealed record BestSellerRow(string Grup, string Kode, string Nama, string IsiSatuan, string QtyLaku, decimal Qty);

public sealed record ExpiringRow(
    string Kode, string Nama, string Gudang, string Rak, DateTime TglExpired, string Batch, string QtySisa, decimal Qty, string Tipe,
    string Divisi, string Merk, string Grup, string IsiSatuan, string Ukuran, string KodePemasok, string Pemasok);

public sealed record UnsoldRow(
    string Kode, string Nama, string IsiSatuan, DateTime? TerakhirBeli, string FakturBeli, string NotaPemasok, string QtyBeli,
    string QtyTotal, string QtyReady, int? HariPasif, string TerakhirJual);

public sealed record TransferDetailRow(
    string NoForm, DateTime Tanggal, string DariGudang, string DariRak, string KeGudang, string KeRak, string Kode, string Nama,
    decimal Qty, string Satuan, DateTime? Kedaluwarsa);

public sealed record AdjustmentDetailRow(
    string NoForm, DateTime Tanggal, string Kode, string Nama, decimal Qty, string Satuan, decimal HargaSatuan, decimal JumlahHarga,
    decimal JumlahHpp, string StockOpname);

public sealed record ReportItem(string Kode, string Nama);

public sealed record ReportWarehouse(string Kode, string Nama);

/// <summary>Laporan inventori TokoPro: kartu stok, pergerakan barang, barang paling laku, dan barang tidak terjual.</summary>
public sealed class LegacyMySqlInventoryReports(string connectionString)
{
    public async Task<List<StockCardRow>> StockCardAsync(string item, string warehouse, DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        if (item.Trim() == "") throw new PurchaseRejectedException("Pilih barang dulu.");
        if (from.Date > to.Date) throw new PurchaseRejectedException("Rentang tanggal terbalik.");
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        item = item.Trim();
        var start = Convert.ToDateTime((await work.Row("SELECT dtStartingPeriod FROM tbumum LIMIT 1"))!["dtStartingPeriod"], CultureInfo.InvariantCulture).Date;
        Dictionary<string, object?> parameters = new() { ["item"] = item, ["wh"] = warehouse.Trim(), ["from"] = from.Date, ["to"] = to.Date };
        if (await work.Row("SELECT 1 FROM tbbarang WHERE Kode=@item AND KodeTipeBarang='BRG'", parameters) is null)
            throw new PurchaseRejectedException("Kartu Stok hanya untuk barang bertipe BRG.");

        var opening = (await work.Row(OpeningSql, parameters))!;
        var before = from.Date.AddDays(-1);
        var first = before <= start;
        var moves = (await work.Rows(MovementSql, parameters))
            .GroupBy(r => (Text(r["TipeForm"]), Text(r["NoForm"]), Convert.ToInt64(r["NoItem"], CultureInfo.InvariantCulture), Text(r["NoTransaksi"])))
            .Select(g => g.First())
            .OrderBy(r => Convert.ToDateTime(r["TglForm"], CultureInfo.InvariantCulture))
            .ThenBy(r => Convert.ToInt32(r["urut"], CultureInfo.InvariantCulture))
            .ThenBy(r => Text(r["NoForm"]), StringComparer.OrdinalIgnoreCase)
            // Di desktop NoItem hasil UNION bertipe teks, jadi 10 diurutkan sebelum 2.
            .ThenBy(r => Text(r["NoItem"]), StringComparer.Ordinal)
            .ThenBy(r => Text(r["NoTransaksi"]), StringComparer.OrdinalIgnoreCase)
            .ToList();

        decimal ready = Number(opening["QtyR"]), total = Number(opening["QtyT"]);
        List<StockCardRow> card =
        [
            new(null, first ? FormattableString.Invariant($"Stok Awal per {start:dd'/'MM'/'yyyy}") : FormattableString.Invariant($"Saldo per {before:dd'/'MM'/'yyyy}"),
                "", null, "", "", "", "", "", "", ready, total)
        ];
        // Dokumen keluar tidak menyimpan tanggal kedaluwarsa; desktop mengambilnya dari penerimaan batch yang sama.
        var expiries = (await work.Rows(ExpirySql, parameters))
            .ToDictionary(r => Text(r["CatatanItem"]), r => r["TglExpired"], StringComparer.OrdinalIgnoreCase);
        foreach (var r in moves)
        {
            ready += Number(r["QtyR"]);
            total += Number(r["QtyT"]);
            var batch = Text(r["CatatanItem"]);
            var stored = r["TglExpired"] is DateTime own ? own : expiries.GetValueOrDefault(batch);
            var expired = stored is DateTime value && value.Year < 9999 ? value : (DateTime?)null;
            card.Add(new(Convert.ToDateTime(r["TglForm"], CultureInfo.InvariantCulture), Text(r["Keterangan"]), batch, expired,
                Text(r["NoTransaksi"]), Text(r["NoForm"]), Text(r["Masuk"]), Text(r["Keluar"]), "", "", ready, total));
        }

        var texts = await FormatAsync(work, item, card.SelectMany(r => new[] { r.Ready, r.Total }).Distinct().ToList());
        return card.Select(r => r with { QtyReady = texts[r.Ready], QtyTotal = texts[r.Total] }).ToList();
    }

    public async Task<List<StockMovementRow>> StockMovementAsync(string warehouse, DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        if (from.Date > to.Date) throw new PurchaseRejectedException("Rentang tanggal terbalik.");
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var start = Convert.ToDateTime((await work.Row("SELECT dtStartingPeriod FROM tbumum LIMIT 1"))!["dtStartingPeriod"], CultureInfo.InvariantCulture).Date;
        Dictionary<string, object?> parameters = new() { ["wh"] = warehouse.Trim(), ["from"] = from.Date, ["to"] = to.Date, ["start"] = start };

        // Urutan: awal, masuk, keluar, koreksi, mutasi, akhir.
        List<Dictionary<string, (decimal Ready, decimal Total)>> buckets = [];
        foreach (var sql in new[] { BeforeSql, IncomingSql, OutgoingSql, CorrectionSql, TransferSql, EndingSql })
        {
            buckets.Add((await work.Rows(sql, parameters)).ToDictionary(
                r => Text(r["KodeBarang"]), r => (Number(r["QtyR"]), Number(r["QtyT"])), StringComparer.OrdinalIgnoreCase));
        }

        var items = (await work.Rows("SELECT Kode, Nama FROM tbbarang WHERE KodeTipeBarang='BRG' ORDER BY Kode"))
            .Select(r => (Code: Text(r["Kode"]), Name: Text(r["Nama"])))
            .Select(item =>
            {
                var values = buckets.Select(b => b.GetValueOrDefault(item.Code)).ToArray();
                // Barang keluar ditampilkan positif, seperti desktop.
                values[2] = (-values[2].Ready, -values[2].Total);
                return (item.Code, item.Name, Values: values.Select(v => v.Ready).Concat(values.Select(v => v.Total)).ToArray());
            })
            .ToList();

        var texts = await FormatManyAsync(work, items.SelectMany(i => i.Values.Where(v => v != 0).Select(v => (i.Code, v))).Distinct().ToList());
        return items.Select(i =>
        {
            var v = i.Values.Select(value => value == 0 ? "---" : texts[(i.Code, value)]).ToArray();
            return new StockMovementRow(i.Code, i.Name, v[0], v[1], v[2], v[3], v[4], v[5], v[6], v[7], v[8], v[9], v[10], v[11]);
        }).ToList();
    }

    /// <param name="per">Kosong (per barang), pelanggan, tipe, area, atau grup. Selain per barang hanya 10 teratas tiap kelompok.</param>
    public async Task<List<BestSellerRow>> BestSellersAsync(string per, DateTime from, DateTime to, bool smallestUnit, CancellationToken cancellationToken = default)
    {
        if (from.Date > to.Date) throw new PurchaseRejectedException("Rentang tanggal terbalik.");
        var group = per switch
        {
            "" => "''",
            "pelanggan" => "CONCAT(p.Kode,' - ',p.Nama)",
            "tipe" => "p.KodeTipePelanggan",
            "area" => "p.KodeAreaPelanggan",
            "grup" => "b.KodeGrup",
            _ => throw new PurchaseRejectedException("Jenis laporan tidak dikenal."),
        };
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var customer = per is "pelanggan" or "tipe" or "area" ? "JOIN tbpelanggan p ON p.Kode=s.KodePelanggan" : "";
        var rows = await work.Rows($"""
            SELECT IFNULL({group},'') Grup, b.Kode, b.Nama, b.RumusanSatuan, b.QtyBagi1, SUM(s.QtyK) Qty,
                   IF(b.Satuan4<>'',b.Satuan4,IF(b.Satuan3<>'',b.Satuan3,IF(b.Satuan2<>'',b.Satuan2,b.Satuan1))) SatuanKecil
            FROM (
                {SoldSql}
            ) s JOIN tbbarang b ON b.Kode=s.KodeBarang {customer}
            WHERE b.KodeTipeBarang IN ('BRG','PKT')
            GROUP BY Grup, b.Kode HAVING SUM(s.QtyK)>0
            """, new() { ["from"] = from.Date, ["to"] = to.Date });

        var ranked = rows
            .Select(r =>
            {
                var quantity = Number(r["Qty"]);
                var divisor = Number(r["QtyBagi1"]);
                // Urutan memakai satuan terbesar, kecuali diminta satuan terkecil.
                return (Row: r, Quantity: quantity, Rank: smallestUnit || divisor == 0 ? quantity : quantity / divisor);
            })
            .GroupBy(x => Text(x.Row["Grup"]), StringComparer.OrdinalIgnoreCase)
            .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
            .SelectMany(g => g.OrderByDescending(x => x.Rank).ThenBy(x => Text(x.Row["Kode"]), StringComparer.OrdinalIgnoreCase).Take(per == "" ? int.MaxValue : 10))
            .ToList();

        var texts = smallestUnit ? [] : await FormatManyAsync(work, ranked.Select(x => (Text(x.Row["Kode"]), x.Quantity)).Distinct().ToList());
        return ranked.Select(x => new BestSellerRow(Text(x.Row["Grup"]), Text(x.Row["Kode"]), Text(x.Row["Nama"]), Text(x.Row["RumusanSatuan"]),
            smallestUnit ? $"{x.Quantity.ToString("0.####", CultureInfo.InvariantCulture)} {Text(x.Row["SatuanKecil"])}" : texts[(Text(x.Row["Kode"]), x.Quantity)],
            x.Quantity)).ToList();
    }

    public async Task<List<UnsoldRow>> UnsoldAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        if (from.Date > to.Date) throw new PurchaseRejectedException("Rentang tanggal terbalik.");
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        return (await work.Rows(UnsoldSql, new() { ["from"] = from.Date, ["to"] = to.Date }))
            .Select(r => new UnsoldRow(Text(r["Kode"]), Text(r["Nama"]), Text(r["RumusanSatuan"]),
                r["TglForm"] is DateTime bought ? bought : null, Text(r["NoForm"]), Text(r["NotaPemasok"]), Text(r["QtyBeli"]),
                Text(r["QtyTotal"]), Text(r["QtyReady"]), r["HariPasif"] is DBNull ? null : Convert.ToInt32(r["HariPasif"], CultureInfo.InvariantCulture),
                Text(r["TerakhirJual"])))
            .ToList();
    }

    /// <summary>
    /// Barang Expired seperti frmBarangExpired.vb: satu baris per barang, gudang dan batch, dengan tanggal terjauh dari
    /// barang masuknya. Qty sisa dijumlah dari transaksi, bukan dari tbqty, jadi stok awal tanpa batch tidak ikut.
    /// </summary>
    public async Task<List<ExpiringRow>> ExpiringAsync(int days, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        return (await work.Rows(ExpiringSql, new() { ["hari"] = Math.Clamp(days, -36500, 36500) }))
            .Select(r => new ExpiringRow(Text(r["KodeBarang"]), Text(r["NamaBarang"]), Text(r["KodeGudang"]), Text(r["Rak"]),
                Convert.ToDateTime(r["TglExpired"], CultureInfo.InvariantCulture), Text(r["CatatanItem"]), Text(r["QtySisa"]), Number(r["QtySisaK"]),
                Text(r["KodeTipeBarang"]), Text(r["KodeDivisi"]), Text(r["KodeMerk"]), Text(r["KodeGrup"]), Text(r["RumusanSatuan"]),
                Text(r["Ukuran"]), Text(r["KodePemasok"]), Text(r["NamaPemasok"])))
            .ToList();
    }

    public async Task<List<TransferDetailRow>> TransferDetailAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        return (await work.Rows(TransferDetailSql, new() { ["from"] = from.Date, ["to"] = to.Date }))
            .Select(r => new TransferDetailRow(Text(r["NoForm"]), Convert.ToDateTime(r["TglForm"], CultureInfo.InvariantCulture),
                Text(r["KodeGudangDari"]), Text(r["DariRak"]), Text(r["KodeGudangTuju"]), Text(r["KeRak"]), Text(r["KodeBarang"]), Text(r["NamaBarang"]),
                Number(r["Qty"]), Text(r["Satuan"]), r["TglExpired"] is DateTime d && d.Year < 9999 ? d : null))
            .ToList();
    }

    public async Task<List<AdjustmentDetailRow>> AdjustmentDetailAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        Dictionary<string, object?> parameters = new() { ["from"] = from.Date, ["to"] = to.Date };
        // HPP satuan: sumber biaya terbaru pada atau sebelum tanggal koreksi, urutan sama dengan desktop.
        var costs = (await work.Rows(CostSql, parameters))
            .GroupBy(r => Text(r["KodeBarang"]), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g
                .Select(r => (Date: Convert.ToDateTime(r["TglForm"], CultureInfo.InvariantCulture), No: Text(r["NoForm"]), Cost: Number(r["HPPK"])))
                .OrderByDescending(c => c.Date).ThenByDescending(c => c.No, StringComparer.OrdinalIgnoreCase).ToList(), StringComparer.OrdinalIgnoreCase);
        return (await work.Rows(AdjustmentDetailSql, parameters)).Select(r =>
        {
            var date = Convert.ToDateTime(r["TglForm"], CultureInfo.InvariantCulture);
            var code = Text(r["KodeBarang"]);
            var cost = costs.TryGetValue(code, out var list) ? list.FirstOrDefault(c => c.Date <= date).Cost : 0;
            return new AdjustmentDetailRow(Text(r["NoForm"]), date, code, Text(r["NamaBarang"]), Number(r["Qty"]), Text(r["Satuan"]),
                Number(r["HargaSatuan"]), Number(r["JumlahHarga"]), cost * Number(r["QtyK"]), Text(r["OpnameNo"]));
        }).ToList();
    }

    public async Task<List<ReportItem>> ItemsAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        return (await work.Rows("SELECT Kode, Nama FROM tbbarang WHERE KodeTipeBarang='BRG' ORDER BY Nama, Kode"))
            .Select(r => new ReportItem(Text(r["Kode"]), Text(r["Nama"]))).ToList();
    }

    public async Task<List<ReportWarehouse>> WarehousesAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        return (await work.Rows("SELECT Kode, Kode AS Nama FROM tbgudang ORDER BY Kode"))
            .Select(r => new ReportWarehouse(Text(r["Kode"]), Text(r["Nama"]))).ToList();
    }

    // Penulisan qty bersatuan memakai fungsi QTY_FORMAT milik database, sama seperti desktop.
    private static async Task<Dictionary<decimal, string>> FormatAsync(Work work, string item, List<decimal> values) =>
        (await FormatManyAsync(work, values.Select(v => (item, v)).ToList())).ToDictionary(p => p.Key.Value, p => p.Value);

    private static async Task<Dictionary<(string Item, decimal Value), string>> FormatManyAsync(Work work, List<(string Item, decimal Value)> values)
    {
        Dictionary<(string Item, decimal Value), string> texts = [];
        foreach (var chunk in values.Chunk(200))
        {
            Dictionary<string, object?> parameters = [];
            var selects = chunk.Select((pair, i) =>
            {
                parameters["k" + i] = pair.Item;
                parameters["q" + i] = pair.Value;
                return $"SELECT {i} i, QTY_FORMAT(@k{i},@q{i},NULL,' ',',') v";
            });
            foreach (var r in await work.Rows(string.Join(" UNION ALL ", selects), parameters))
                texts[chunk[Convert.ToInt32(r["i"], CultureInfo.InvariantCulture)]] = Text(r["v"]);
        }

        return texts;
    }

    private static string Text(object value) => value is DBNull ? "" : value is byte[] bytes ? System.Text.Encoding.UTF8.GetString(bytes) : Convert.ToString(value, CultureInfo.InvariantCulture)!;

    private static decimal Number(object value) => value is DBNull ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);

    private const string BeforeSql = """
        SELECT KodeBarang, IFNULL(SUM(QtyR),0) QtyR, IFNULL(SUM(QtyT),0) QtyT FROM (
        SELECT q.KodeBarang, q.QtyAwal QtyR, q.QtyAwal QtyT FROM tbqty q JOIN tbgudang g ON g.Kode=q.KodeGudang WHERE @start<@from AND (@wh='' OR q.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbfakturbeli h JOIN tbfakturbeli_item i ON h.NoForm=i.NoForm  WHERE h.TglForm<@from AND (@wh='' OR i.KodeGudang=@wh) AND h.TipeForm='FB'
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbfakturjual h JOIN tbfakturjual_item i ON h.NoForm=i.NoForm  WHERE h.TglForm<@from AND (@wh='' OR i.KodeGudang=@wh) AND h.TipeForm='FJ' AND h.Catatan<>'PENDING'
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbitemused h JOIN tbitemused_item i ON h.NoForm=i.NoForm  WHERE h.TglForm<@from AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbkirimbarang h JOIN tbkirimbarang_item i ON h.NoForm=i.NoForm  WHERE h.TglForm<@from AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbkonsinyasi h JOIN tbkonsinyasi_item i ON h.NoForm=i.NoForm  WHERE h.TglForm<@from AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbrepacking h JOIN tbrepacking_item i ON h.NoForm=i.NoForm  WHERE h.TglForm<@from AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbreturbeli h JOIN tbreturbeli_item i ON h.NoForm=i.NoForm  WHERE h.TglForm<@from AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbreturkonsinyasi h JOIN tbreturkonsinyasi_item i ON h.NoForm=i.NoForm  WHERE h.TglForm<@from AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbsampelproduk h JOIN tbsampelproduk_item i ON h.NoForm=i.NoForm  WHERE h.TglForm<@from AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbterimabarang h JOIN tbterimabarang_item i ON h.NoForm=i.NoForm  WHERE h.TglForm<@from AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbtukarbarang h JOIN tbtukarbarang_item i ON h.NoForm=i.NoForm  WHERE h.TglForm<@from AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbreturjual h JOIN tbreturjual_item i ON h.NoForm=i.NoForm  WHERE h.TglForm<@from AND (@wh='' OR i.KodeGudang=@wh) AND h.Catatan<>'PENDING'
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbkoreksistok h JOIN tbkoreksistok_item i ON h.NoForm=i.NoForm  WHERE h.TglForm<@from AND (@wh='' OR h.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbmutasigudang h JOIN tbmutasigudang_item i ON h.NoForm=i.NoForm JOIN tbgudang g ON g.Kode=h.KodeGudangTuju WHERE h.TglForm<@from AND (@wh='' OR h.KodeGudangTuju=@wh)
        UNION ALL SELECT i.KodeBarang, -i.QtyR QtyR, -i.QtyT QtyT FROM tbmutasigudang h JOIN tbmutasigudang_item i ON h.NoForm=i.NoForm JOIN tbgudang g ON g.Kode=h.KodeGudangDari WHERE h.TglForm<@from AND (@wh='' OR h.KodeGudangDari=@wh)
        UNION ALL SELECT h.KodeBarang, h.QtyR, h.QtyT FROM tbtukarpoin h WHERE h.TglForm<@from AND (@wh='' OR h.KodeGudang=@wh)) s GROUP BY KodeBarang
        """;

    private const string IncomingSql = """
        SELECT KodeBarang, IFNULL(SUM(QtyR),0) QtyR, IFNULL(SUM(QtyT),0) QtyT FROM (
        SELECT q.KodeBarang, q.QtyAwal QtyR, q.QtyAwal QtyT FROM tbqty q JOIN tbgudang g ON g.Kode=q.KodeGudang WHERE @start>=@from AND @start<=@to AND (@wh='' OR q.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbfakturbeli h JOIN tbfakturbeli_item i ON h.NoForm=i.NoForm  WHERE h.TglForm>=@from AND h.TglForm<=@to AND (@wh='' OR i.KodeGudang=@wh) AND h.TipeForm='FB' AND h.TipeKirim IN ('I','A') AND i.TB_Terproses IS NULL AND i.KN_Terproses IS NULL
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbterimabarang h JOIN tbterimabarang_item i ON h.NoForm=i.NoForm  WHERE h.TglForm>=@from AND h.TglForm<=@to AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbrepacking h JOIN tbrepacking_item i ON h.NoForm=i.NoForm  WHERE h.TglForm>=@from AND h.TglForm<=@to AND (@wh='' OR i.KodeGudang=@wh) AND i.QtyT>0
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbkonsinyasi h JOIN tbkonsinyasi_item i ON h.NoForm=i.NoForm  WHERE h.TglForm>=@from AND h.TglForm<=@to AND (@wh='' OR i.KodeGudang=@wh) AND h.TipeKonsinyasi='S') s GROUP BY KodeBarang
        """;

    private const string OutgoingSql = """
        SELECT KodeBarang, IFNULL(SUM(QtyR),0) QtyR, IFNULL(SUM(QtyT),0) QtyT FROM (
        SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbfakturjual h JOIN tbfakturjual_item i ON h.NoForm=i.NoForm  WHERE h.TglForm>=@from AND h.TglForm<=@to AND (@wh='' OR i.KodeGudang=@wh) AND h.TipeForm='FJ' AND h.Catatan<>'PENDING'
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbitemused h JOIN tbitemused_item i ON h.NoForm=i.NoForm  WHERE h.TglForm>=@from AND h.TglForm<=@to AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbkirimbarang h JOIN tbkirimbarang_item i ON h.NoForm=i.NoForm  WHERE h.TglForm>=@from AND h.TglForm<=@to AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbkonsinyasi h JOIN tbkonsinyasi_item i ON h.NoForm=i.NoForm  WHERE h.TglForm>=@from AND h.TglForm<=@to AND (@wh='' OR i.KodeGudang=@wh) AND h.TipeKonsinyasi='C'
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbrepacking h JOIN tbrepacking_item i ON h.NoForm=i.NoForm  WHERE h.TglForm>=@from AND h.TglForm<=@to AND (@wh='' OR i.KodeGudang=@wh) AND i.QtyK<0
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbreturbeli h JOIN tbreturbeli_item i ON h.NoForm=i.NoForm  WHERE h.TglForm>=@from AND h.TglForm<=@to AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbreturjual h JOIN tbreturjual_item i ON h.NoForm=i.NoForm  WHERE h.TglForm>=@from AND h.TglForm<=@to AND (@wh='' OR i.KodeGudang=@wh) AND h.Catatan<>'PENDING'
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbreturkonsinyasi h JOIN tbreturkonsinyasi_item i ON h.NoForm=i.NoForm  WHERE h.TglForm>=@from AND h.TglForm<=@to AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbsampelproduk h JOIN tbsampelproduk_item i ON h.NoForm=i.NoForm  WHERE h.TglForm>=@from AND h.TglForm<=@to AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbtukarbarang h JOIN tbtukarbarang_item i ON h.NoForm=i.NoForm  WHERE h.TglForm>=@from AND h.TglForm<=@to AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT h.KodeBarang, h.QtyR, h.QtyT FROM tbtukarpoin h WHERE h.TglForm>=@from AND h.TglForm<=@to AND (@wh='' OR h.KodeGudang=@wh)) s GROUP BY KodeBarang
        """;

    private const string CorrectionSql = """
        SELECT KodeBarang, IFNULL(SUM(QtyR),0) QtyR, IFNULL(SUM(QtyT),0) QtyT FROM (
        SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbkoreksistok h JOIN tbkoreksistok_item i ON h.NoForm=i.NoForm  WHERE h.TglForm>=@from AND h.TglForm<=@to AND (@wh='' OR h.KodeGudang=@wh)) s GROUP BY KodeBarang
        """;

    private const string TransferSql = """
        SELECT KodeBarang, IFNULL(SUM(QtyR),0) QtyR, IFNULL(SUM(QtyT),0) QtyT FROM (
        SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbmutasigudang h JOIN tbmutasigudang_item i ON h.NoForm=i.NoForm JOIN tbgudang g ON g.Kode=h.KodeGudangTuju WHERE h.TglForm>=@from AND h.TglForm<=@to AND (@wh='' OR h.KodeGudangTuju=@wh)
        UNION ALL SELECT i.KodeBarang, -i.QtyR QtyR, -i.QtyT QtyT FROM tbmutasigudang h JOIN tbmutasigudang_item i ON h.NoForm=i.NoForm JOIN tbgudang g ON g.Kode=h.KodeGudangDari WHERE h.TglForm>=@from AND h.TglForm<=@to AND (@wh='' OR h.KodeGudangDari=@wh)) s GROUP BY KodeBarang
        """;

    private const string EndingSql = """
        SELECT KodeBarang, IFNULL(SUM(QtyR),0) QtyR, IFNULL(SUM(QtyT),0) QtyT FROM (
        SELECT q.KodeBarang, q.QtyAwal QtyR, q.QtyAwal QtyT FROM tbqty q JOIN tbgudang g ON g.Kode=q.KodeGudang WHERE @start<=@to AND (@wh='' OR q.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbfakturbeli h JOIN tbfakturbeli_item i ON h.NoForm=i.NoForm  WHERE h.TglForm<=@to AND (@wh='' OR i.KodeGudang=@wh) AND h.TipeForm='FB'
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbfakturjual h JOIN tbfakturjual_item i ON h.NoForm=i.NoForm  WHERE h.TglForm<=@to AND (@wh='' OR i.KodeGudang=@wh) AND h.TipeForm='FJ' AND h.Catatan<>'PENDING'
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbitemused h JOIN tbitemused_item i ON h.NoForm=i.NoForm  WHERE h.TglForm<=@to AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbkirimbarang h JOIN tbkirimbarang_item i ON h.NoForm=i.NoForm  WHERE h.TglForm<=@to AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbkonsinyasi h JOIN tbkonsinyasi_item i ON h.NoForm=i.NoForm  WHERE h.TglForm<=@to AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbrepacking h JOIN tbrepacking_item i ON h.NoForm=i.NoForm  WHERE h.TglForm<=@to AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbreturbeli h JOIN tbreturbeli_item i ON h.NoForm=i.NoForm  WHERE h.TglForm<=@to AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbreturkonsinyasi h JOIN tbreturkonsinyasi_item i ON h.NoForm=i.NoForm  WHERE h.TglForm<=@to AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbsampelproduk h JOIN tbsampelproduk_item i ON h.NoForm=i.NoForm  WHERE h.TglForm<=@to AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbterimabarang h JOIN tbterimabarang_item i ON h.NoForm=i.NoForm  WHERE h.TglForm<=@to AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbtukarbarang h JOIN tbtukarbarang_item i ON h.NoForm=i.NoForm  WHERE h.TglForm<=@to AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbreturjual h JOIN tbreturjual_item i ON h.NoForm=i.NoForm  WHERE h.TglForm<=@to AND (@wh='' OR i.KodeGudang=@wh) AND h.Catatan<>'PENDING'
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbkoreksistok h JOIN tbkoreksistok_item i ON h.NoForm=i.NoForm  WHERE h.TglForm<=@to AND (@wh='' OR h.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbmutasigudang h JOIN tbmutasigudang_item i ON h.NoForm=i.NoForm JOIN tbgudang g ON g.Kode=h.KodeGudangTuju WHERE h.TglForm<=@to AND (@wh='' OR h.KodeGudangTuju=@wh)
        UNION ALL SELECT i.KodeBarang, -i.QtyR QtyR, -i.QtyT QtyT FROM tbmutasigudang h JOIN tbmutasigudang_item i ON h.NoForm=i.NoForm JOIN tbgudang g ON g.Kode=h.KodeGudangDari WHERE h.TglForm<=@to AND (@wh='' OR h.KodeGudangDari=@wh)
        UNION ALL SELECT h.KodeBarang, h.QtyR, h.QtyT FROM tbtukarpoin h WHERE h.TglForm<=@to AND (@wh='' OR h.KodeGudang=@wh)) s GROUP BY KodeBarang
        """;

    private const string SoldSql = """
        SELECT i.KodePelanggan, i.KodeBarang, i.QtyK FROM tbfakturjual h JOIN tbfakturjual_item i ON h.NoForm=i.NoForm
        WHERE h.TipeForm='FJ' AND h.TglForm>=@from AND h.TglForm<=@to AND i.KB_Terproses IS NULL AND i.KodePaket IS NULL
        UNION ALL
        SELECT h.KodePelanggan, i.KodeBarang, -i.QtyK FROM tbreturjual h JOIN tbreturjual_item i ON h.NoForm=i.NoForm
        WHERE h.TglForm>=@from AND h.TglForm<=@to AND i.KodePaket IS NULL
        """;

    private const string UnsoldSql = """
        SELECT t.*, QTY_FORMAT(Kode,QtyK,NULL,' ',',') QtyReady, QTY_FORMAT(Kode,QtyTotK,NULL,' ',',') QtyTotal FROM (
            SELECT b.Kode, b.Nama, b.RumusanSatuan,
                CAST((SELECT f.TglForm FROM tbfakturbeli f JOIN tbfakturbeli_item fi ON f.NoForm=fi.NoForm WHERE fi.KodeBarang=b.Kode AND f.TipeForm='FB' ORDER BY f.TglForm DESC, f.NoForm DESC, fi.NoItem DESC LIMIT 0,1) AS DATE) TglForm,
                (SELECT f.NoForm FROM tbfakturbeli f JOIN tbfakturbeli_item fi ON f.NoForm=fi.NoForm WHERE fi.KodeBarang=b.Kode AND f.TipeForm='FB' ORDER BY f.TglForm DESC, f.NoForm DESC, fi.NoItem DESC LIMIT 0,1) NoForm,
                (SELECT f.NotaPemasok FROM tbfakturbeli f JOIN tbfakturbeli_item fi ON f.NoForm=fi.NoForm WHERE fi.KodeBarang=b.Kode AND f.TipeForm='FB' ORDER BY f.TglForm DESC, f.NoForm DESC, fi.NoItem DESC LIMIT 0,1) NotaPemasok,
                (SELECT CONCAT(fi.Qty+'',' ',fi.Satuan) FROM tbfakturbeli f JOIN tbfakturbeli_item fi ON f.NoForm=fi.NoForm
                 WHERE fi.KodeBarang=b.Kode AND f.TipeForm='FB' ORDER BY f.TglForm DESC, f.NoForm DESC, fi.NoItem DESC LIMIT 0,1) QtyBeli,
                IF(@from>=hp.TglForm,DATEDIFF(@from,hp.TglForm),NULL) HariPasif,
                IF(hp.TipeJual='FB',NULL,DATE_FORMAT(hp.TglForm,'%d/%m/%Y')) TerakhirJual,
                fQtyK(b.Kode,'','R',@to) QtyK, fQtyK(b.Kode,'','T',@to) QtyTotK
            FROM tbbarang b LEFT JOIN (
                SELECT s.* FROM (
                    SELECT u.* FROM (
                        SELECT f.TglForm, i.KodeBarang, 'FB' TipeJual FROM tbfakturbeli f JOIN tbfakturbeli_item i ON f.NoForm=i.NoForm WHERE f.TipeForm='FB'
                        UNION ALL
                        SELECT f.TglForm, i.KodeBarang, 'FJ' FROM tbfakturjual f JOIN tbfakturjual_item i ON f.NoForm=i.NoForm WHERE f.TipeForm='FJ'
                        UNION ALL
                        SELECT f.TglForm, i.KodeBarang, 'KB' FROM tbkirimbarang f JOIN tbkirimbarang_item i ON f.NoForm=i.NoForm
                    ) u ORDER BY TglForm DESC
                ) s GROUP BY KodeBarang
            ) hp ON hp.KodeBarang=b.Kode
            WHERE b.KodeTipeBarang IN ('BRG','PKT') AND b.bNonAktif='0'
              AND b.Kode NOT IN (
                SELECT i.KodeBarang FROM tbkirimbarang h JOIN tbkirimbarang_item i ON h.NoForm=i.NoForm
                WHERE h.TglForm>=@from AND h.TglForm<=@to AND i.KodeBarang=b.Kode AND i.FJ_Terproses IS NULL
                UNION ALL
                SELECT i.KodeBarang FROM tbfakturjual h JOIN tbfakturjual_item i ON h.NoForm=i.NoForm
                WHERE h.TipeForm='FJ' AND h.TglForm>=@from AND h.TglForm<=@to AND i.KodeBarang=b.Kode AND i.KB_Terproses IS NULL)
        ) t WHERE QtyK+QtyTotK>0 ORDER BY Kode
        """;

    private const string TransferDetailSql = """
        SELECT i.NoForm, h.TglForm, h.KodeGudangDari, h.KodeGudangTuju, i.KodeBarang, i.NamaBarang, i.Qty, i.Satuan, i.TglExpired,
            IFNULL((SELECT q.Rak FROM tbqty q WHERE q.KodeGudang=h.KodeGudangDari AND q.KodeBarang=i.KodeBarang),'') DariRak,
            IFNULL((SELECT q.Rak FROM tbqty q WHERE q.KodeGudang=h.KodeGudangTuju AND q.KodeBarang=i.KodeBarang),'') KeRak
        FROM tbmutasigudang h JOIN tbmutasigudang_item i ON h.NoForm=i.NoForm JOIN tbbarang b ON b.Kode=i.KodeBarang
        WHERE h.TglForm>=@from AND h.TglForm<=@to AND i.KodePaket IS NULL
        GROUP BY i.NoForm, i.KodeBarang, i.NoItem ORDER BY i.KodeBarang, i.NoItem, i.NoForm
        """;

    private const string AdjustmentDetailSql = """
        SELECT i.NoForm, h.TglForm, i.KodeBarang, i.NamaBarang, i.Qty, i.QtyK, i.Satuan, i.HargaSatuan, i.JumlahHarga, o.NoForm OpnameNo
        FROM tbkoreksistok h JOIN tbkoreksistok_item i ON h.NoForm=i.NoForm JOIN tbbarang b ON b.Kode=i.KodeBarang
        LEFT JOIN tbopnamestok o ON h.O_NoForm=o.NoForm
        WHERE h.TglForm>=@from AND h.TglForm<=@to AND i.KodePaket IS NULL
        GROUP BY i.NoForm, i.KodeBarang, i.NoItem ORDER BY i.KodeBarang, i.NoItem, i.NoForm
        """;

    private const string CostSql = """
        (SELECT CAST('1900-01-01' AS DATE) TglForm, '0' NoForm, KodeBarang, HPPK FROM tbqty GROUP BY KodeBarang)
        UNION ALL (SELECT h.TglForm, CONCAT('9',h.NoForm) NoForm, i.KodeBarang, i.HPPK FROM tbfakturbeli h JOIN tbfakturbeli_item i ON h.NoForm=i.NoForm WHERE h.TglForm<=@to AND h.TipeForm='FB' AND h.TipeKirim IN ('I','A') AND i.TB_Terproses IS NULL AND i.KN_Terproses IS NULL)
        UNION ALL (SELECT h.TglForm, CONCAT('8',h.NoForm) NoForm, i.KodeBarang, i.HPPK FROM tbterimabarang h JOIN tbterimabarang_item i ON h.NoForm=i.NoForm WHERE h.TglForm<=@to)
        UNION ALL (SELECT h.TglForm, CONCAT('7',h.NoForm) NoForm, i.KodeBarang, i.HPPK FROM tbrepacking h JOIN tbrepacking_item i ON h.NoForm=i.NoForm WHERE h.TglForm<=@to AND i.QtyT>0)
        UNION ALL (SELECT h.TglForm, CONCAT('6',h.NoForm) NoForm, i.KodeBarang, i.HPPK FROM tbkonsinyasi h JOIN tbkonsinyasi_item i ON h.NoForm=i.NoForm WHERE h.TglForm<=@to AND h.TipeKonsinyasi='S')
        UNION ALL (SELECT h.TglForm, '1' NoForm, i.KodeBarang, i.HPPK FROM tbfakturbeli h JOIN tbfakturbeli_item i ON h.NoForm=i.NoForm WHERE h.TipeForm='DN' AND h.TipePilih='PD' AND h.TglForm<=@to)
        """;

    private const string ExpirySql = """
        SELECT CatatanItem, MAX(IF(TglExpired='9999-12-31',NULL,TglExpired)) TglExpired FROM (
        SELECT CatatanItem, TglExpired FROM tbfakturbeli_item WHERE CatatanItem<>'' AND QtyR>0 AND KodeBarang=@item AND (@wh='' OR KodeGudang=@wh)
        UNION SELECT CatatanItem, TglExpired FROM tbterimabarang_item WHERE CatatanItem<>'' AND QtyR>0 AND KodeBarang=@item AND (@wh='' OR KodeGudang=@wh)
        UNION SELECT CatatanItem, TglExpired FROM tbrepacking_item WHERE CatatanItem<>'' AND QtyR<>0 AND KodeBarang=@item AND (@wh='' OR KodeGudang=@wh)
        UNION SELECT CatatanItem, TglExpired FROM tbtukarbarang_item WHERE CatatanItem<>'' AND QtyR<>0 AND KodeBarang=@item AND (@wh='' OR KodeGudang=@wh)
        UNION SELECT CatatanItem, TglExpired FROM tbkonsinyasi_item WHERE CatatanItem<>'' AND QtyR<>0 AND KodeBarang=@item AND (@wh='' OR KodeGudang=@wh)
        UNION SELECT CatatanItem, TglExpired FROM tbreturjual_item WHERE CatatanItem<>'' AND QtyR>0 AND KodeBarang=@item AND (@wh='' OR KodeGudang=@wh)
        UNION SELECT i.CatatanItem, i.TglExpired FROM tbkoreksistok h JOIN tbkoreksistok_item i ON h.NoForm=i.NoForm WHERE i.CatatanItem<>'' AND i.QtyR>0 AND i.KodeBarang=@item AND (@wh='' OR h.KodeGudang=@wh)) d GROUP BY CatatanItem
        """;

    private const string OpeningSql = """
        SELECT IFNULL(SUM(QtyR),0) QtyR, IFNULL(SUM(QtyT),0) QtyT FROM (SELECT q.QtyAwal QtyR, q.QtyAwal QtyT FROM tbqty q JOIN tbgudang g ON g.Kode=q.KodeGudang WHERE q.KodeBarang=@item AND (@wh='' OR q.KodeGudang=@wh)
        UNION ALL SELECT tbitem.QtyR QtyR, tbitem.QtyT QtyT FROM tbfakturbeli t JOIN tbfakturbeli_item tbitem ON t.NoForm=tbitem.NoForm  WHERE tbitem.KodeBarang=@item AND (@wh='' OR tbitem.KodeGudang=@wh) AND t.TglForm<@from 
        UNION ALL SELECT tbitem.QtyR QtyR, tbitem.QtyT QtyT FROM tbitemused t JOIN tbitemused_item tbitem ON t.NoForm=tbitem.NoForm  WHERE tbitem.KodeBarang=@item AND (@wh='' OR tbitem.KodeGudang=@wh) AND t.TglForm<@from 
        UNION ALL SELECT tbitem.QtyR QtyR, tbitem.QtyT QtyT FROM tbkirimbarang t JOIN tbkirimbarang_item tbitem ON t.NoForm=tbitem.NoForm  WHERE tbitem.KodeBarang=@item AND (@wh='' OR tbitem.KodeGudang=@wh) AND t.TglForm<@from 
        UNION ALL SELECT tbitem.QtyR QtyR, tbitem.QtyT QtyT FROM tbkonsinyasi t JOIN tbkonsinyasi_item tbitem ON t.NoForm=tbitem.NoForm  WHERE tbitem.KodeBarang=@item AND (@wh='' OR tbitem.KodeGudang=@wh) AND t.TglForm<@from 
        UNION ALL SELECT tbitem.QtyR QtyR, tbitem.QtyT QtyT FROM tbreturbeli t JOIN tbreturbeli_item tbitem ON t.NoForm=tbitem.NoForm  WHERE tbitem.KodeBarang=@item AND (@wh='' OR tbitem.KodeGudang=@wh) AND t.TglForm<@from 
        UNION ALL SELECT tbitem.QtyR QtyR, tbitem.QtyT QtyT FROM tbreturkonsinyasi t JOIN tbreturkonsinyasi_item tbitem ON t.NoForm=tbitem.NoForm  WHERE tbitem.KodeBarang=@item AND (@wh='' OR tbitem.KodeGudang=@wh) AND t.TglForm<@from 
        UNION ALL SELECT tbitem.QtyR QtyR, tbitem.QtyT QtyT FROM tbsampelproduk t JOIN tbsampelproduk_item tbitem ON t.NoForm=tbitem.NoForm  WHERE tbitem.KodeBarang=@item AND (@wh='' OR tbitem.KodeGudang=@wh) AND t.TglForm<@from 
        UNION ALL SELECT tbitem.QtyR QtyR, tbitem.QtyT QtyT FROM tbterimabarang t JOIN tbterimabarang_item tbitem ON t.NoForm=tbitem.NoForm  WHERE tbitem.KodeBarang=@item AND (@wh='' OR tbitem.KodeGudang=@wh) AND t.TglForm<@from 
        UNION ALL SELECT tbitem.QtyR QtyR, tbitem.QtyT QtyT FROM tbtukarbarang t JOIN tbtukarbarang_item tbitem ON t.NoForm=tbitem.NoForm  WHERE tbitem.KodeBarang=@item AND (@wh='' OR tbitem.KodeGudang=@wh) AND t.TglForm<@from 
        UNION ALL SELECT tbitem.QtyR QtyR, tbitem.QtyT QtyT FROM tbrepacking t JOIN tbrepacking_item tbitem ON t.NoForm=tbitem.NoForm  WHERE tbitem.KodeBarang=@item AND (@wh='' OR tbitem.KodeGudang=@wh) AND t.TglForm<@from 
        UNION ALL SELECT tbitem.QtyR QtyR, tbitem.QtyT QtyT FROM tbfakturjual t JOIN tbfakturjual_item tbitem ON t.NoForm=tbitem.NoForm  WHERE tbitem.KodeBarang=@item AND (@wh='' OR tbitem.KodeGudang=@wh) AND t.TglForm<@from AND t.Catatan<>'PENDING'
        UNION ALL SELECT tbitem.QtyR QtyR, tbitem.QtyT QtyT FROM tbreturjual t JOIN tbreturjual_item tbitem ON t.NoForm=tbitem.NoForm  WHERE tbitem.KodeBarang=@item AND (@wh='' OR tbitem.KodeGudang=@wh) AND t.TglForm<@from AND t.Catatan<>'PENDING'
        UNION ALL SELECT tbitem.QtyR QtyR, tbitem.QtyT QtyT FROM tbkoreksistok t JOIN tbkoreksistok_item tbitem ON t.NoForm=tbitem.NoForm  WHERE tbitem.KodeBarang=@item AND (@wh='' OR t.KodeGudang=@wh) AND t.TglForm<@from 
        UNION ALL SELECT -tbitem.QtyR QtyR, -tbitem.QtyT QtyT FROM tbmutasigudang t JOIN tbmutasigudang_item tbitem ON t.NoForm=tbitem.NoForm JOIN tbgudang g ON g.Kode=t.KodeGudangDari WHERE tbitem.KodeBarang=@item AND (@wh='' OR t.KodeGudangDari=@wh) AND t.TglForm<@from 
        UNION ALL SELECT tbitem.QtyR QtyR, tbitem.QtyT QtyT FROM tbmutasigudang t JOIN tbmutasigudang_item tbitem ON t.NoForm=tbitem.NoForm JOIN tbgudang g ON g.Kode=t.KodeGudangTuju WHERE tbitem.KodeBarang=@item AND (@wh='' OR t.KodeGudangTuju=@wh) AND t.TglForm<@from 
        UNION ALL SELECT t.QtyR, t.QtyT FROM tbtukarpoin t WHERE t.KodeBarang=@item AND (@wh='' OR t.KodeGudang=@wh) AND t.TglForm<@from) s
        """;

    private const string MovementSql = """
        (SELECT 0 urut, 'FB' TipeForm, t.NoForm, t.TglForm, tbitem.NoItem NoItem, t.NoForm NoTransaksi, tbitem.CatatanItem, tbitem.TglExpired, CONCAT(REPLACE(tbitem.Qty+'','.',','),' ',tbitem.Satuan) Masuk, '' Keluar, tbitem.QtyR QtyR, tbitem.QtyT QtyT, CONCAT('Faktur Pembelian dari ',p.Nama) Keterangan FROM tbfakturbeli t JOIN tbfakturbeli_item tbitem ON t.NoForm=tbitem.NoForm JOIN tbpemasok p ON p.Kode=t.KodePemasok WHERE t.TglForm>=@from AND t.TglForm<=@to AND tbitem.KodeBarang=@item AND (@wh='' OR tbitem.KodeGudang=@wh) AND tbitem.QtyR+tbitem.QtyT<>0)
        UNION ALL (SELECT 0 urut, 'TB' TipeForm, t.NoForm, t.TglForm, tbitem.NoItem NoItem, t.NoForm NoTransaksi, tbitem.CatatanItem, tbitem.TglExpired, CONCAT(REPLACE(tbitem.Qty+'','.',','),' ',tbitem.Satuan) Masuk, '' Keluar, tbitem.QtyR QtyR, tbitem.QtyT QtyT, CONCAT('Terima Barang dari ',CONCAT(IFNULL(p.Nama,''),IFNULL(pi.Nama,''),IF(p.Nama IS NULL AND pi.Nama IS NULL,'?',''))) Keterangan FROM tbterimabarang t JOIN tbterimabarang_item tbitem ON t.NoForm=tbitem.NoForm LEFT JOIN tbpemasok p ON p.Kode=t.KodePemasok LEFT JOIN tbpemasok pi ON pi.Kode=tbitem.DariPemasok WHERE t.TglForm>=@from AND t.TglForm<=@to AND tbitem.KodeBarang=@item AND (@wh='' OR tbitem.KodeGudang=@wh) AND t.Status='P')
        UNION ALL (SELECT 0 urut, 'KN' TipeForm, t.NoForm, t.TglForm, tbitem.NoItem NoItem, t.NoForm NoTransaksi, tbitem.CatatanItem, tbitem.TglExpired, CONCAT(REPLACE(tbitem.Qty+'','.',','),' ',tbitem.Satuan) Masuk, '' Keluar, tbitem.QtyR QtyR, tbitem.QtyT QtyT, CONCAT('Konsinyasi dari ',p.Nama) Keterangan FROM tbkonsinyasi t JOIN tbkonsinyasi_item tbitem ON t.NoForm=tbitem.NoForm JOIN tbpemasok p ON p.Kode=t.KodePemasok WHERE t.TglForm>=@from AND t.TglForm<=@to AND tbitem.KodeBarang=@item AND (@wh='' OR tbitem.KodeGudang=@wh) AND t.TipeKonsinyasi='S')
        UNION ALL (SELECT 0 urut, 'R' TipeForm, t.NoForm, t.TglForm, tbitem.NoItem NoItem, t.NoForm NoTransaksi, tbitem.CatatanItem, tbitem.TglExpired, CONCAT(REPLACE(tbitem.QtyIN+'','.',','),' ',tbitem.SatuanIN) Masuk, '' Keluar, tbitem.QtyR QtyR, tbitem.QtyT QtyT, 'Assembling' Keterangan FROM tbrepacking t JOIN tbrepacking_item tbitem ON t.NoForm=tbitem.NoForm  WHERE t.TglForm>=@from AND t.TglForm<=@to AND tbitem.KodeBarang=@item AND (@wh='' OR tbitem.KodeGudang=@wh) AND tbitem.QtyR>0)
        UNION ALL (SELECT 1 urut, 'M' TipeForm, t.NoForm, t.TglForm, tbitem.NoItem NoItem, t.NoForm NoTransaksi, tbitem.CatatanItem, tbitem.TglExpired, CONCAT(REPLACE(tbitem.Qty+'','.',','),' ',tbitem.Satuan) Masuk, '' Keluar, tbitem.QtyR QtyR, tbitem.QtyT QtyT, CONCAT('Mutasi antar Gudang dari ',t.KodeGudangDari,' ke ',t.KodeGudangTuju,IF(tbitem.KodePaket IS NOT NULL,CONCAT(' *Paket ',tbitem.KodePaket),'')) Keterangan FROM tbmutasigudang t JOIN tbmutasigudang_item tbitem ON t.NoForm=tbitem.NoForm JOIN tbgudang g ON g.Kode=t.KodeGudangTuju WHERE t.TglForm>=@from AND t.TglForm<=@to AND tbitem.KodeBarang=@item AND (@wh='' OR t.KodeGudangTuju=@wh) AND tbitem.QtyK<>0)
        UNION ALL (SELECT 2 urut, 'M' TipeForm, t.NoForm, t.TglForm, tbitem.NoItem+1000 NoItem, t.NoForm NoTransaksi, tbitem.CatatanItem, tbitem.TglExpired, '' Masuk, CONCAT(REPLACE(tbitem.Qty+'','.',','),' ',tbitem.Satuan) Keluar, -tbitem.QtyR QtyR, -tbitem.QtyT QtyT, CONCAT('Mutasi antar Gudang dari ',t.KodeGudangDari,' ke ',t.KodeGudangTuju,IF(tbitem.KodePaket IS NOT NULL,CONCAT(' *Paket ',tbitem.KodePaket),'')) Keterangan FROM tbmutasigudang t JOIN tbmutasigudang_item tbitem ON t.NoForm=tbitem.NoForm JOIN tbgudang g ON g.Kode=t.KodeGudangDari WHERE t.TglForm>=@from AND t.TglForm<=@to AND tbitem.KodeBarang=@item AND (@wh='' OR t.KodeGudangDari=@wh) AND tbitem.QtyK<>0)
        UNION ALL (SELECT IF(tbitem.QtyR>0,3,4) urut, 'K' TipeForm, t.NoForm, t.TglForm, tbitem.NoItem NoItem, t.NoForm NoTransaksi, tbitem.CatatanItem, NULL TglExpired, IF(tbitem.Qty>0,CONCAT(REPLACE(tbitem.Qty+'','.',','),' ',tbitem.Satuan),'') Masuk, IF(tbitem.Qty<0,CONCAT(REPLACE(-tbitem.Qty+'','.',','),' ',tbitem.Satuan),'') Keluar, tbitem.QtyR QtyR, tbitem.QtyT QtyT, CONCAT('Koreksi Stok ',IF(tbitem.KodePaket IS NOT NULL,CONCAT(' *Paket ',tbitem.KodePaket),'')) Keterangan FROM tbkoreksistok t JOIN tbkoreksistok_item tbitem ON t.NoForm=tbitem.NoForm  WHERE t.TglForm>=@from AND t.TglForm<=@to AND tbitem.KodeBarang=@item AND (@wh='' OR t.KodeGudang=@wh) )
        UNION ALL (SELECT IF(tbitem.QtyR>0,3,4) urut, 'NB' TipeForm, t.NoForm, t.TglForm, tbitem.NoItem NoItem, t.NoForm NoTransaksi, tbitem.CatatanItem, NULL TglExpired, IF(tbitem.QtyIN>0,CONCAT(REPLACE(tbitem.QtyIN+'','.',','),' ',tbitem.SatuanIN),'') Masuk, IF(tbitem.QtyOUT>0,CONCAT(REPLACE(tbitem.QtyOUT+'','.',','),' ',tbitem.SatuanOUT),'') Keluar, tbitem.QtyR QtyR, tbitem.QtyT QtyT, CONCAT('Penukaran ',IFNULL(IF(t.TipeTukar='C',(SELECT CONCAT('dari ',Nama) FROM tbpelanggan WHERE Kode=t.KodePelanggan),(SELECT CONCAT('ke ',Nama) FROM tbpemasok WHERE Kode=t.KodePemasok)),''),IF(tbitem.KodePaket IS NOT NULL,CONCAT(' *Paket ',tbitem.KodePaket),'')) Keterangan FROM tbtukarbarang t JOIN tbtukarbarang_item tbitem ON t.NoForm=tbitem.NoForm  WHERE t.TglForm>=@from AND t.TglForm<=@to AND tbitem.KodeBarang=@item AND (@wh='' OR tbitem.KodeGudang=@wh) )
        UNION ALL (SELECT 3 urut, 'RJ' TipeForm, t.NoForm, t.TglForm, tbitem.NoItem NoItem, t.NoForm NoTransaksi, tbitem.CatatanItem, NULL TglExpired, CONCAT(REPLACE(tbitem.Qty+'','.',','),' ',tbitem.Satuan) Masuk, '' Keluar, tbitem.QtyR QtyR, tbitem.QtyT QtyT, CONCAT('Retur Penjualan dari ',p.Nama,IF(tbitem.KodePaket IS NOT NULL,CONCAT(' *Paket ',tbitem.KodePaket),'')) Keterangan FROM tbreturjual t JOIN tbreturjual_item tbitem ON t.NoForm=tbitem.NoForm JOIN tbpelanggan p ON p.Kode=t.KodePelanggan WHERE t.TglForm>=@from AND t.TglForm<=@to AND tbitem.KodeBarang=@item AND (@wh='' OR tbitem.KodeGudang=@wh) AND t.Catatan<>'PENDING' AND tbitem.QtyR<>0)
        UNION ALL (SELECT IF(tbitem.QtyR>0,3,4) urut, 'RN' TipeForm, t.NoForm, t.TglForm, tbitem.NoItem NoItem, t.NoForm NoTransaksi, tbitem.CatatanItem, NULL TglExpired, CONCAT(REPLACE(tbitem.Qty+'','.',','),' ',tbitem.Satuan) Masuk, '' Keluar, tbitem.QtyR QtyR, tbitem.QtyT QtyT, CONCAT('Retur Konsinyasi dari ',p.Nama,IF(tbitem.KodePaket IS NOT NULL,CONCAT(' *Paket ',tbitem.KodePaket),'')) Keterangan FROM tbreturkonsinyasi t JOIN tbreturkonsinyasi_item tbitem ON t.NoForm=tbitem.NoForm JOIN tbpelanggan p ON p.Kode=t.KodePelanggan WHERE t.TglForm>=@from AND t.TglForm<=@to AND tbitem.KodeBarang=@item AND (@wh='' OR tbitem.KodeGudang=@wh) AND t.TipeKonsinyasi='C')
        UNION ALL (SELECT 4 urut, 'FJ' TipeForm, t.NoForm, t.TglForm, tbitem.NoItem NoItem, IF(TRIM(tbitem.NoPacking)<>'',tbitem.NoPacking,t.NoForm) NoTransaksi, tbitem.CatatanItem, NULL TglExpired, '' Masuk, CONCAT(REPLACE(tbitem.Qty+'','.',','),' ',tbitem.Satuan) Keluar, tbitem.QtyR QtyR, tbitem.QtyT QtyT, CONCAT('Faktur Penjualan kpd ',p.Nama,IF(tbitem.KodePaket IS NOT NULL,CONCAT(' *Paket ',tbitem.KodePaket),'')) Keterangan FROM tbfakturjual t JOIN tbfakturjual_item tbitem ON t.NoForm=tbitem.NoForm JOIN tbpelanggan p ON p.Kode=t.KodePelanggan WHERE t.TglForm>=@from AND t.TglForm<=@to AND tbitem.KodeBarang=@item AND (@wh='' OR tbitem.KodeGudang=@wh) AND t.Catatan<>'PENDING' AND tbitem.QtyR+tbitem.QtyT<>0)
        UNION ALL (SELECT 4 urut, 'KB' TipeForm, t.NoForm, t.TglForm, tbitem.NoItem NoItem, t.NoForm NoTransaksi, tbitem.CatatanItem, NULL TglExpired, '' Masuk, CONCAT(REPLACE(tbitem.Qty+'','.',','),' ',tbitem.Satuan) Keluar, tbitem.QtyR QtyR, tbitem.QtyT QtyT, CONCAT('Pengiriman Barang kpd ',p.Nama,IF(tbitem.KodePaket IS NOT NULL,CONCAT(' *Paket ',tbitem.KodePaket),'')) Keterangan FROM tbkirimbarang t JOIN tbkirimbarang_item tbitem ON t.NoForm=tbitem.NoForm JOIN tbpelanggan p ON p.Kode=t.KodePelanggan WHERE t.TglForm>=@from AND t.TglForm<=@to AND tbitem.KodeBarang=@item AND (@wh='' OR tbitem.KodeGudang=@wh) )
        UNION ALL (SELECT IF(tbitem.QtyR>0,3,4) urut, 'KN' TipeForm, t.NoForm, t.TglForm, tbitem.NoItem NoItem, t.NoForm NoTransaksi, tbitem.CatatanItem, NULL TglExpired, '' Masuk, CONCAT(REPLACE(tbitem.Qty+'','.',','),' ',tbitem.Satuan) Keluar, tbitem.QtyR QtyR, tbitem.QtyT QtyT, CONCAT('Konsinyasi ke ',p.Nama,IF(tbitem.KodePaket IS NOT NULL,CONCAT(' *Paket ',tbitem.KodePaket),'')) Keterangan FROM tbkonsinyasi t JOIN tbkonsinyasi_item tbitem ON t.NoForm=tbitem.NoForm JOIN tbpelanggan p ON p.Kode=t.KodePelanggan WHERE t.TglForm>=@from AND t.TglForm<=@to AND tbitem.KodeBarang=@item AND (@wh='' OR tbitem.KodeGudang=@wh) AND t.TipeKonsinyasi='C')
        UNION ALL (SELECT 4 urut, 'RB' TipeForm, t.NoForm, t.TglForm, tbitem.NoItem NoItem, t.NoForm NoTransaksi, tbitem.CatatanItem, NULL TglExpired, '' Masuk, CONCAT(REPLACE(tbitem.Qty+'','.',','),' ',tbitem.Satuan) Keluar, tbitem.QtyR QtyR, tbitem.QtyT QtyT, CONCAT('Retur Pembelian ke ',p.Nama) Keterangan FROM tbreturbeli t JOIN tbreturbeli_item tbitem ON t.NoForm=tbitem.NoForm JOIN tbpemasok p ON p.Kode=t.KodePemasok WHERE t.TglForm>=@from AND t.TglForm<=@to AND tbitem.KodeBarang=@item AND (@wh='' OR tbitem.KodeGudang=@wh) AND tbitem.QtyR<>0)
        UNION ALL (SELECT IF(tbitem.QtyR>0,3,4) urut, 'RN' TipeForm, t.NoForm, t.TglForm, tbitem.NoItem NoItem, t.NoForm NoTransaksi, tbitem.CatatanItem, NULL TglExpired, '' Masuk, CONCAT(REPLACE(tbitem.Qty+'','.',','),' ',tbitem.Satuan) Keluar, tbitem.QtyR QtyR, tbitem.QtyT QtyT, CONCAT('Retur Konsinyasi ke ',p.Nama,IF(tbitem.KodePaket IS NOT NULL,CONCAT(' *Paket ',tbitem.KodePaket),'')) Keterangan FROM tbreturkonsinyasi t JOIN tbreturkonsinyasi_item tbitem ON t.NoForm=tbitem.NoForm JOIN tbpemasok p ON p.Kode=t.KodePemasok WHERE t.TglForm>=@from AND t.TglForm<=@to AND tbitem.KodeBarang=@item AND (@wh='' OR tbitem.KodeGudang=@wh) AND t.TipeKonsinyasi='S')
        UNION ALL (SELECT 4 urut, 'SP' TipeForm, t.NoForm, t.TglForm, tbitem.NoItem NoItem, t.NoForm NoTransaksi, tbitem.CatatanItem, NULL TglExpired, '' Masuk, CONCAT(REPLACE(tbitem.Qty+'','.',','),' ',tbitem.Satuan) Keluar, tbitem.QtyR QtyR, tbitem.QtyT QtyT, CONCAT('Sampel Produk kpd ',p.Nama,IF(tbitem.KodePaket IS NOT NULL,CONCAT(' *Paket ',tbitem.KodePaket),'')) Keterangan FROM tbsampelproduk t JOIN tbsampelproduk_item tbitem ON t.NoForm=tbitem.NoForm JOIN tbpelanggan p ON p.Kode=t.KodePelanggan WHERE t.TglForm>=@from AND t.TglForm<=@to AND tbitem.KodeBarang=@item AND (@wh='' OR tbitem.KodeGudang=@wh) )
        UNION ALL (SELECT 4 urut, 'U' TipeForm, t.NoForm, t.TglForm, tbitem.NoItem NoItem, t.NoForm NoTransaksi, tbitem.CatatanItem, NULL TglExpired, '' Masuk, CONCAT(REPLACE(tbitem.Qty+'','.',','),' ',tbitem.Satuan) Keluar, tbitem.QtyR QtyR, tbitem.QtyT QtyT, CONCAT('Item Used',IF(tbitem.KodePaket IS NOT NULL,CONCAT(' *Paket ',tbitem.KodePaket),'')) Keterangan FROM tbitemused t JOIN tbitemused_item tbitem ON t.NoForm=tbitem.NoForm  WHERE t.TglForm>=@from AND t.TglForm<=@to AND tbitem.KodeBarang=@item AND (@wh='' OR tbitem.KodeGudang=@wh) )
        UNION ALL (SELECT 4 urut, 'R' TipeForm, t.NoForm, t.TglForm, tbitem.NoItem NoItem, t.NoForm NoTransaksi, tbitem.CatatanItem, NULL TglExpired, '' Masuk, CONCAT(REPLACE(tbitem.QtyOUT+'','.',','),' ',tbitem.SatuanOUT) Keluar, tbitem.QtyR QtyR, tbitem.QtyT QtyT, 'Assembling' Keterangan FROM tbrepacking t JOIN tbrepacking_item tbitem ON t.NoForm=tbitem.NoForm  WHERE t.TglForm>=@from AND t.TglForm<=@to AND tbitem.KodeBarang=@item AND (@wh='' OR tbitem.KodeGudang=@wh) AND tbitem.QtyR<0)
        UNION ALL (SELECT 4 urut, 'TP' TipeForm, t.NoForm, t.TglForm, 0 NoItem, t.NoForm NoTransaksi, t.Catatan CatatanItem, NULL TglExpired, '' Masuk, CONCAT(REPLACE(t.Qty+'','.',','),' ',t.Satuan) Keluar, t.QtyR, t.QtyT, 'Penukaran Poin' Keterangan FROM tbtukarpoin t WHERE t.TglForm>=@from AND t.TglForm<=@to AND t.KodeBarang=@item AND (@wh='' OR t.KodeGudang=@wh))
        """;

    private const string ExpiringSql = """
        SELECT ttt.KodeGudang, tbqty.Rak, ttt.KodeBarang, tbbarang.Nama NamaBarang, MAX(ttt.KodePemasok) KodePemasok, CatatanItem,
          CAST(MAX(IF(ttt.TglExpired='9999-12-31',NULL,ttt.TglExpired)) AS DATE) TglExpired,
          QTY_FORMAT(ttt.KodeBarang,IFNULL(SUM(QtyR),0),NULL,' ',',') QtySisa, IFNULL(SUM(QtyR),0) QtySisaK,
          KodeTipeBarang, KodeDivisi, KodeGrup, KodeMerk, RumusanSatuan, Ukuran,
          (SELECT Nama FROM tbpemasok WHERE Kode=MAX(ttt.KodePemasok)) NamaPemasok
        FROM (
        SELECT KodeBarang, KodeGudang, NoBatch CatatanItem, TglExpired, QtyK QtyR, '' KodePemasok FROM tbbatchawal
        UNION ALL SELECT i.KodeBarang, i.KodeGudang, i.CatatanItem, i.TglExpired, i.QtyR, h.KodePemasok FROM tbfakturbeli h JOIN tbfakturbeli_item i ON i.NoForm=h.NoForm WHERE h.TipeForm='FB' AND i.CatatanItem<>'~~~@@@~~~'
        UNION ALL SELECT i.KodeBarang, i.KodeGudang, i.CatatanItem, NULL, i.QtyR, '' FROM tbfakturjual h JOIN tbfakturjual_item i ON i.NoForm=h.NoForm WHERE h.TipeForm='FJ' AND i.CatatanItem<>'~~~@@@~~~'
        UNION ALL SELECT KodeBarang, KodeGudang KodeGudang, CatatanItem, NULL TglExpired, QtyR QtyR, '' KodePemasok FROM tbitemused_item WHERE CatatanItem<>'~~~@@@~~~'
        UNION ALL SELECT KodeBarang, KodeGudang KodeGudang, CatatanItem, NULL TglExpired, QtyR QtyR, '' KodePemasok FROM tbkirimbarang_item WHERE CatatanItem<>'~~~@@@~~~'
        UNION ALL SELECT KodeBarang, KodeGudang KodeGudang, CatatanItem, IF(QtyR>0,TglExpired,NULL) TglExpired, QtyR QtyR, '' KodePemasok FROM tbkonsinyasi_item WHERE CatatanItem<>'~~~@@@~~~'
        UNION ALL SELECT i.KodeBarang, h.KodeGudang, i.CatatanItem, IF(i.QtyR>0,i.TglExpired,NULL), i.QtyR, '' FROM tbkoreksistok h JOIN tbkoreksistok_item i ON i.NoForm=h.NoForm WHERE i.CatatanItem<>'~~~@@@~~~'
        UNION ALL SELECT i.KodeBarang, h.KodeGudangTuju, i.CatatanItem, NULL, i.QtyR, '' FROM tbmutasigudang h JOIN tbmutasigudang_item i ON i.NoForm=h.NoForm WHERE i.CatatanItem<>'~~~@@@~~~'
        UNION ALL SELECT i.KodeBarang, h.KodeGudangDari, i.CatatanItem, NULL, -i.QtyR, '' FROM tbmutasigudang h JOIN tbmutasigudang_item i ON i.NoForm=h.NoForm WHERE i.CatatanItem<>'~~~@@@~~~'
        UNION ALL SELECT KodeBarang, KodeGudang KodeGudang, CatatanItem, IF(QtyR>0,TglExpired,NULL) TglExpired, QtyR QtyR, '' KodePemasok FROM tbrepacking_item WHERE CatatanItem<>'~~~@@@~~~'
        UNION ALL SELECT KodeBarang, KodeGudang KodeGudang, CatatanItem, NULL TglExpired, QtyR QtyR, '' KodePemasok FROM tbreturbeli_item WHERE CatatanItem<>'~~~@@@~~~'
        UNION ALL SELECT KodeBarang, KodeGudang KodeGudang, CatatanItem, IF(QtyR>0,TglExpired,NULL) TglExpired, QtyR QtyR, '' KodePemasok FROM tbreturjual_item WHERE CatatanItem<>'~~~@@@~~~'
        UNION ALL SELECT KodeBarang, KodeGudang KodeGudang, CatatanItem, NULL TglExpired, QtyR QtyR, '' KodePemasok FROM tbreturkonsinyasi_item WHERE CatatanItem<>'~~~@@@~~~'
        UNION ALL SELECT KodeBarang, KodeGudang KodeGudang, CatatanItem, NULL TglExpired, Qty QtyR, '' KodePemasok FROM tbsampelproduk_item WHERE CatatanItem<>'~~~@@@~~~'
        UNION ALL SELECT KodeBarang, KodeGudang KodeGudang, CatatanItem, TglExpired TglExpired, QtyR QtyR, '' KodePemasok FROM tbterimabarang_item WHERE CatatanItem<>'~~~@@@~~~'
        UNION ALL SELECT KodeBarang, KodeGudang KodeGudang, CatatanItem, IF(QtyR>0,TglExpired,NULL) TglExpired, QtyR QtyR, '' KodePemasok FROM tbtukarbarang_item WHERE CatatanItem<>'~~~@@@~~~'
        ) ttt, tbbarang, tbqty
        WHERE ttt.KodeBarang=tbbarang.Kode AND ttt.KodeGudang=tbqty.KodeGudang AND ttt.KodeBarang=tbqty.KodeBarang
        GROUP BY ttt.KodeBarang, ttt.KodeGudang, ttt.CatatanItem
        HAVING QtySisaK>0 AND NOW() + INTERVAL @hari DAY >= TglExpired
        ORDER BY TglExpired, ttt.KodeBarang
        """;
}

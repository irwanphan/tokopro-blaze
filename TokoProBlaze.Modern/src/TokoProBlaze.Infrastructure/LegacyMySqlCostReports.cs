using System.Globalization;

namespace TokoProBlaze.Infrastructure;

public sealed record CostRow(
    string Kode, string Nama, string IsiSatuan, string Grup, decimal Hpp, decimal HppFbk, decimal HargaBeli1, string Diskon,
    decimal HargaBeli2, decimal SelisihHpp, decimal Selisih12, decimal Selisih2Avg);

public sealed record CostTableRow(
    DateTime? Tanggal, string Keterangan, string NamaBarang, string Tipe, string NoForm, string Masuk, string Keluar,
    string QtyReady, string QtyTotal, decimal HargaSatuan, decimal Hpp, decimal Fbk, decimal HppFbk);

public sealed record StockValueRow(
    string Kode, string Nama, string IsiSatuan, string Catatan, string Grup, decimal Hpp, decimal HppFbk,
    string Qty, decimal Nilai, decimal NilaiFbk, string QtyTotal, decimal NilaiTotal, decimal NilaiTotalFbk);

public sealed record StockValue2Row(
    string Kode, string Nama, string IsiSatuan, string Grup, decimal HppFbk, string Qty, decimal Nilai);

/// <summary>Laporan harga pokok dan nilai persediaan TokoPro.</summary>
public sealed partial class LegacyMySqlCostReports(string connectionString)
{
    public async Task<List<CostRow>> CostAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var start = await StartAsync(work);
        date = date.Date < start ? start : date.Date;
        var sql = CostSql;
        // Tanpa pilihan satu barang, penanda {ONE:...} dibuang, seperti desktop.
        while (sql.IndexOf("{ONE:", StringComparison.Ordinal) is var at and >= 0)
            sql = sql.Remove(at, sql.IndexOf('}', at) - at + 1);

        var rows = await work.RowsFirstColumn(sql, new() { ["date"] = date, ["start"] = start });
        return rows.Select(r => new CostRow(
            Text(r["Kode"]), Text(r["Nama"]), Text(r["RumusanSatuan"]), Text(r["KodeGrup"]), Number(r["HPPK"]), Number(r["AvgHargaBeliK"]),
            Number(r["HargaBeli_I"]), Text(r["Diskon"]), Number(r["HargaBeli_VI"]),
            Number(r["SelisihHB"]), Number(r["Selisih12"]), Number(r["Selisih1HPP"]))).ToList();
    }

    public async Task<List<CostTableRow>> CostTableAsync(string item, DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        if (item.Trim() == "") throw new PurchaseRejectedException("Pilih barang dulu.");
        if (from.Date > to.Date) throw new PurchaseRejectedException("Rentang tanggal terbalik.");
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var start = await StartAsync(work);
        from = from.Date < start ? start : from.Date;
        to = to.Date < start ? start : to.Date;
        var previous = from.AddDays(-1);
        var label = previous <= start
            ? FormattableString.Invariant($"Stok Awal per {start:dd'/'MM'/'yyyy}")
            : FormattableString.Invariant($"Saldo per {previous:dd'/'MM'/'yyyy}");
        Dictionary<string, object?> parameters = new()
        {
            ["item"] = item.Trim(), ["from"] = from, ["to"] = to, ["prev"] = previous, ["start"] = start, ["label"] = label,
        };
        if (await work.Row("SELECT 1 FROM tbbarang WHERE Kode=@item AND KodeTipeBarang='BRG'", parameters) is null)
            throw new PurchaseRejectedException("Tabel Perhitungan HPP hanya untuk barang bertipe BRG.");

        // Tabel sementara hanya hidup di koneksi ini; tidak mengubah data.
        await work.Run("DROP TEMPORARY TABLE IF EXISTS tmp_tabel_hpp", parameters);
        await work.Run(TableHistorySql, parameters);
        var rows = await work.RowsFirstColumn(TableSql, parameters);
        await work.Run("DROP TEMPORARY TABLE IF EXISTS tmp_tabel_hpp", parameters);
        return rows.Select(r => new CostTableRow(
            r["TglForm"] is DBNull ? null : Convert.ToDateTime(r["TglForm"], CultureInfo.InvariantCulture),
            Text(r["Keterangan"]), Text(r["NamaBarang"]), Text(r["strTipeForm"]), Text(r["NoForm"]),
            Text(r["QtySatuanIN"]), Text(r["QtySatuanOUT"]), Text(r["QtyReady"]), Text(r["QtyTotal"]),
            Number(r["HargaSatuan"]), Number(r["HPPK"]), Number(r["FBKK"]), Number(r["AvgHargaBeliK"]))).ToList();
    }

    public async Task<List<StockValueRow>> StockValueAsync(DateTime date, string warehouse, bool matchAccount, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var start = await StartAsync(work);
        date = date.Date < start ? start : date.Date;
        Dictionary<string, object?> parameters = new() { ["date"] = date, ["start"] = start };

        // Tanpa pilihan, semua gudang aktif dipakai, seperti daftar centang di desktop.
        var warehouses = warehouse.Trim() != ""
            ? [warehouse.Trim()]
            : (await work.Rows("SELECT Kode FROM tbgudang WHERE bNonAktif='0' ORDER BY Kode")).Select(r => Text(r["Kode"])).ToList();
        if (warehouses.Count == 0) return [];
        for (var i = 0; i < warehouses.Count; i++) parameters["g" + i] = warehouses[i];
        var list = string.Join(",", warehouses.Select((_, i) => "@g" + i));

        var rows = (await work.RowsFirstColumn(ValueSql.Replace("{GUDANG}", list), parameters)).Select(r => new StockValueRow(
            Text(r["Kode"]), Text(r["Nama"]), Text(r["RumusanSatuan"]), Text(r["Catatan"]), Text(r["KodeGrup"]),
            Number(r["HPPK"]), Number(r["AvgHargaBeliK"]),
            Text(r["Ready_Qty"]), Number(r["Ready_HPPK"]), Number(r["Ready_NilaiPersediaan"]),
            Text(r["Total_Qty"]), Number(r["Total_HPPK"]), Number(r["Total_NilaiPersediaan"]))).ToList();

        return matchAccount ? await MatchAccountAsync(work, date, rows) : rows;
    }

    // Tombol "Sesuai Akun Persediaan": HPP dan nilai disebar proporsional supaya jumlahnya sama dengan saldo akun.
    private static async Task<List<StockValueRow>> MatchAccountAsync(Work work, DateTime date, List<StockValueRow> rows)
    {
        var closed = await work.Row(
            "SELECT TingkatTutup FROM tbtutupbuku WHERE ThnBln=@period",
            new() { ["period"] = date.ToString("yyyyMM", CultureInfo.InvariantCulture) });
        if (closed is null || Text(closed["TingkatTutup"]) == "0")
            throw new PurchaseRejectedException($"Belum Posting Tutup Buku {date.ToString("MMMM yyyy", CultureInfo.GetCultureInfo("id-ID"))}.");

        var balance = Number((await work.Row("""
            SELECT IFNULL(SUM(i.DebetIDR-i.KreditIDR),0) Saldo
            FROM tbju h, tbju_item i, (SELECT KodeAkunInventori FROM tbbarang WHERE KodeAkunInventori IS NOT NULL GROUP BY KodeAkunInventori) a
            WHERE h.NoForm=i.NoForm AND h.TglForm<=@date AND i.KodeAkun=a.KodeAkunInventori
            """, new() { ["date"] = date }))!["Saldo"]);
        var total = rows.Sum(r => r.Nilai);
        if (total == 0) throw new PurchaseRejectedException("Nilai persediaan nol, tidak bisa disesuaikan dengan akun.");
        var factor = 1 + (balance - total) / total;
        return rows.Select(r => r with { Hpp = r.Hpp * factor, Nilai = r.Nilai * factor }).ToList();
    }

    public async Task<List<StockValue2Row>> StockValue2Async(DateTime date, string warehouse, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var start = await StartAsync(work);
        date = date.Date < start ? start : date.Date;
        Dictionary<string, object?> parameters = new() { ["date"] = date, ["start"] = start, ["wh"] = warehouse.Trim() };

        var items = await work.Rows(Value2Sql, parameters);
        var costs = (await work.Rows(Value2CostSql, parameters))
            .GroupBy(r => Text(r["KodeBarang"]), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                g => g.Key,
                g => Number(g.OrderByDescending(r => Convert.ToDateTime(r["TglForm"], CultureInfo.InvariantCulture))
                    .ThenByDescending(r => Text(r["NoForm"]), StringComparer.OrdinalIgnoreCase)
                    .First()["AvgHargaBeliK"]),
                StringComparer.OrdinalIgnoreCase);

        return items.Select(r =>
        {
            var quantity = Number(r["QtyK"]);
            var cost = costs.GetValueOrDefault(Text(r["Kode"]));
            var unit = Number(r["QtyBagi1"]) == 0 ? 1 : Number(r["QtyBagi1"]);
            return new StockValue2Row(Text(r["Kode"]), Text(r["Nama"]), Text(r["RumusanSatuan"]), Text(r["KodeGrup"]),
                cost * unit, Text(r["Ready_Qty"]), cost * quantity);
        }).ToList();
    }

    private static async Task<DateTime> StartAsync(Work work) =>
        Convert.ToDateTime((await work.Row("SELECT dtStartingPeriod FROM tbumum LIMIT 1"))!["dtStartingPeriod"], CultureInfo.InvariantCulture).Date;

    private static string Text(object value) => value is DBNull ? "" : value is byte[] bytes ? System.Text.Encoding.UTF8.GetString(bytes) : Convert.ToString(value, CultureInfo.InvariantCulture)!;

    private static decimal Number(object value) => value switch
    {
        DBNull => 0,
        byte[] bytes => decimal.Parse(System.Text.Encoding.UTF8.GetString(bytes), NumberStyles.Float, CultureInfo.InvariantCulture),
        string text => decimal.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture),
        _ => Convert.ToDecimal(value, CultureInfo.InvariantCulture),
    };
}

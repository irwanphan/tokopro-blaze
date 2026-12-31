using System.Globalization;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

public sealed record PurchaseSupplier(string Kode, string Nama, string? KodeSyaratBayar, string? KodePajak, bool Inclusive, string? KodeJasaKirim = null);
public sealed record PurchaseUnit(string Satuan, decimal Harga);
public sealed record PurchaseItemOption(string Kode, string Nama, bool Pajak, string Satuan, List<PurchaseUnit> Units);
public sealed record PurchaseOptions(
    List<PurchaseSupplier> Suppliers, List<string> Warehouses, List<string> PaymentTerms, List<string> Taxes, string Warehouse, DiscountColumns Kolom);

public sealed record PurchaseOrderLine(int NoItem, string KodeBarang, decimal Sisa, string Satuan, decimal Harga, decimal DiskonRp, bool Pajak, DateTime? TglExpired = null, string Gudang = "", string Diskon = "", decimal DiskonJumlah = 0);
public sealed record PurchaseOrder(
    string NoForm, DateTime TglForm, string KodeGudang, string? KodePajak, decimal Diskon,
    List<PurchaseOrderLine> Lines, List<PurchaseItemOption> Items);

/// <summary>Data pilihan untuk layar input faktur beli. Hanya SELECT.</summary>
public sealed class LegacyMySqlPurchaseLookup(string connectionString)
{
    public async Task<PurchaseOptions> OptionsAsync(CancellationToken cancellationToken)
    {
        var suppliers = await QueryAsync(
            "SELECT Kode, Nama, KodeSB, KodePajak, bInclusive, KodeJasaKirim FROM tbpemasok WHERE IFNULL(bNonAktif,'0')<>'1' ORDER BY Nama",
            r => new PurchaseSupplier(Text(r, 0), Text(r, 1), Optional(r, 2), Optional(r, 3), Flag(r, 4), Optional(r, 5)), cancellationToken);
        var warehouses = await QueryAsync("SELECT Kode FROM tbgudang WHERE IFNULL(bNonAktif,'0')<>'1' ORDER BY Kode", r => Text(r, 0), cancellationToken);
        var terms = await QueryAsync("SELECT Kode FROM tbsyaratbayar ORDER BY HariJT, Kode", r => Text(r, 0), cancellationToken);
        var taxes = await QueryAsync("SELECT Kode FROM tbpajak ORDER BY Kode", r => Text(r, 0), cancellationToken);
        var warehouse = await QueryAsync("SELECT KodeGudang FROM tbumum LIMIT 1", r => Text(r, 0), cancellationToken);
        var columns = await QueryAsync(DiscountColumns.Sql("bBeli"), DiscountColumns.From, cancellationToken);
        return new PurchaseOptions(suppliers, warehouses, terms, taxes, warehouse.FirstOrDefault() ?? "", columns[0]);
    }

    /// <summary>Usulan nomor berikutnya; user boleh menggantinya.</summary>
    public async Task<string> NextNumberAsync(DateTime date, CancellationToken cancellationToken)
    {
        var prefix = "FB/" + date.ToString("yy/MM/", CultureInfo.InvariantCulture);
        var last = await QueryAsync(
            "SELECT IFNULL(MAX(CAST(SUBSTRING(NoForm, 10) AS UNSIGNED)), 0) FROM tbfakturbeli WHERE NoForm LIKE @prefix",
            r => Convert.ToInt64(r.GetValue(0), CultureInfo.InvariantCulture), cancellationToken, ("prefix", prefix + "%"));
        return prefix + (last[0] + 1).ToString("000000", CultureInfo.InvariantCulture);
    }

    public Task<List<string>> CouriersAsync(CancellationToken cancellationToken) =>
        QueryAsync("SELECT Kode FROM tbjasakirim ORDER BY Kode", r => Text(r, 0), cancellationToken);

    public Task<List<PurchaseItemOption>> ItemsAsync(string search, CancellationToken cancellationToken) =>
        QueryAsync(
            ItemColumns + " WHERE IFNULL(bNonAktif,'0')<>'1' AND (Kode LIKE @q OR Nama LIKE @q) ORDER BY Kode=@exact DESC, Nama LIMIT 30",
            MapItem, cancellationToken, ("q", "%" + search.Trim() + "%"), ("exact", search.Trim()));

    /// <summary>Pesanan pemasok yang masih terbuka, dengan sisa qty tiap barisnya.</summary>
    public async Task<List<PurchaseOrder>> OpenOrdersAsync(string supplier, CancellationToken cancellationToken)
    {
        var rows = await QueryAsync(
            """
            SELECT p.NoForm, p.TglForm, p.KodeGudang, p.KodePajak, p.TotalDiskon2,
              i.NoItem, i.KodeBarang, i.Qty, i.QtyK, i.QtyTerprosesK, i.Satuan, i.HargaSatuan, i.DiskonRp, i.bPajak, i.bClosed, i.Diskon, i.DiskonRp2
            FROM tbpesanbeli p JOIN tbpesanbeli_item i ON i.NoForm=p.NoForm
            WHERE p.KodePemasok=@pemasok AND p.Status IN ('A','U') AND p.bInclusive<>'1' AND IFNULL(p.Diskon2,'')=''
            ORDER BY p.TglForm DESC, p.NoForm DESC, i.NoItem
            """,
            r =>
            {
                var qty = Number(r, 7);
                var qtyK = Number(r, 8);
                var factor = qty == 0 || qtyK == 0 ? 1 : qtyK / qty;
                var line = new PurchaseOrderLine((int)Number(r, 5), Text(r, 6), Flag(r, 14) ? 0 : (qtyK - Number(r, 9)) / factor,
                    Text(r, 10), Number(r, 11), Number(r, 12), Flag(r, 13),
                    Diskon: Text(r, 15) is "0" ? "" : Text(r, 15), DiskonJumlah: Number(r, 16));
                return (NoForm: Text(r, 0), Date: r.GetDateTime(1), Warehouse: Text(r, 2), Tax: Optional(r, 3), Discount: Number(r, 4),
                    Processed: Number(r, 9) != 0, Line: line);
            },
            cancellationToken, ("pemasok", supplier));

        var orders = new List<PurchaseOrder>();
        foreach (var group in rows.GroupBy(r => r.NoForm))
        {
            var first = group.First();
            var lines = group.Select(r => r.Line).Where(l => l.Sisa > 0).ToList();
            if (lines.Count == 0) continue;
            // Diskon pesanan hanya ikut pada faktur pertama, seperti TokoPro lama.
            orders.Add(new PurchaseOrder(first.NoForm, first.Date, first.Warehouse, first.Tax, group.Any(r => r.Processed) ? 0 : first.Discount,
                lines, await ItemsByCodeAsync(lines.Select(l => l.KodeBarang), cancellationToken)));
        }

        return orders;
    }

    /// <summary>Penerimaan pemasok yang masih punya barang belum difaktur. Saat ubah, barang faktur ini ikut tampil.</summary>
    public async Task<List<PurchaseOrder>> OpenReceiptsAsync(string supplier, string noForm, CancellationToken cancellationToken)
    {
        var rows = await QueryAsync(
            """
            SELECT t.NoForm, t.TglForm, t.KodeGudang, t.KodePajak,
              i.NoItem, i.KodeBarang, i.Qty, i.Satuan, i.HargaSatuan, i.DiskonRp, i.bPajak, i.TglExpired, i.KodeGudang, i.Diskon, i.DiskonRp2
            FROM tbterimabarang t JOIN tbterimabarang_item i ON i.NoForm=t.NoForm
            WHERE t.KodePemasok=@pemasok AND IFNULL(t.TipePilih,'')<>'FB' AND t.bInclusive<>'1' AND IFNULL(t.TotalDiskon2,0)=0
              AND IFNULL(i.FB_Terproses,'')='' AND (IFNULL(i.FB_Pemroses,'')='' OR i.FB_Pemroses=@faktur) AND IFNULL(i.QtyReturK,0)=0
              AND NOT EXISTS(SELECT 1 FROM tbreturbeli r WHERE r.TB_Teretur=t.NoForm)
            ORDER BY t.TglForm DESC, t.NoForm DESC, i.NoItem
            """,
            r => (NoForm: Text(r, 0), Date: r.GetDateTime(1), Warehouse: Text(r, 2), Tax: Optional(r, 3),
                Line: new PurchaseOrderLine((int)Number(r, 4), Text(r, 5), Number(r, 6), Text(r, 7), Number(r, 8), Number(r, 9), Flag(r, 10), LegacyMySqlExpiry.FromDb(r.GetValue(11)), Text(r, 12),
                    Text(r, 13) is "0" ? "" : Text(r, 13), Number(r, 14))),
            cancellationToken, ("pemasok", supplier), ("faktur", noForm));

        var receipts = new List<PurchaseOrder>();
        foreach (var group in rows.GroupBy(r => r.NoForm))
        {
            var first = group.First();
            var lines = group.Select(r => r.Line).ToList();
            receipts.Add(new PurchaseOrder(first.NoForm, first.Date, first.Warehouse, first.Tax, 0,
                lines, await ItemsByCodeAsync(lines.Select(l => l.KodeBarang), cancellationToken)));
        }

        return receipts;
    }

    /// <summary>Barang pada faktur tersimpan, termasuk yang sekarang sudah nonaktif.</summary>
    public async Task<List<PurchaseItemOption>> ItemsByCodeAsync(IEnumerable<string> codes, CancellationToken cancellationToken)
    {
        var items = new List<PurchaseItemOption>();
        foreach (var code in codes.Distinct())
        {
            items.AddRange(await QueryAsync(ItemColumns + " WHERE Kode=@kode", MapItem, cancellationToken, ("kode", code)));
        }

        return items;
    }

    private const string ItemColumns =
        "SELECT Kode, Nama, bPajakBeli, SatuanDef, HargaBeli_I, Satuan1, Satuan2, Satuan3, Satuan4, QtyBagi1, QtyBagi2, QtyBagi3 FROM tbbarang";

    private static PurchaseItemOption MapItem(MySqlDataReader r)
    {
        decimal[] factors = [Number(r, 9), Number(r, 10), Number(r, 11), 1];
        var largest = factors[0] == 0 ? 1 : factors[0];
        var price = Number(r, 4);
        var units = Enumerable.Range(0, 4)
            .Where(i => Text(r, 5 + i) != "")
            .Select(i => new PurchaseUnit(Text(r, 5 + i), Math.Round(price * (factors[i] == 0 ? 1 : factors[i]) / largest, 2)))
            .ToList();
        var preferred = units.FirstOrDefault(u => u.Satuan.Equals(Text(r, 3), StringComparison.OrdinalIgnoreCase)) ?? units.FirstOrDefault();
        return new PurchaseItemOption(Text(r, 0), Text(r, 1), Flag(r, 2), preferred?.Satuan ?? "", units);
    }

    private async Task<List<T>> QueryAsync<T>(string sql, Func<MySqlDataReader, T> map, CancellationToken cancellationToken, params (string, object)[] parameters)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new MySqlCommand(sql, connection);
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue("@" + name, value);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<T>();
        while (await reader.ReadAsync(cancellationToken)) rows.Add(map(reader));
        return rows;
    }

    private static string Text(MySqlDataReader r, int i) => r.IsDBNull(i) ? "" : Convert.ToString(r.GetValue(i), CultureInfo.InvariantCulture) ?? "";
    private static string? Optional(MySqlDataReader r, int i) => Text(r, i) is { Length: > 0 } value ? value : null;
    private static bool Flag(MySqlDataReader r, int i) => Text(r, i) is "1" or "True";
    private static decimal Number(MySqlDataReader r, int i) => r.IsDBNull(i) ? 0 : Convert.ToDecimal(r.GetValue(i), CultureInfo.InvariantCulture);
}

using System.Globalization;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

public sealed record SalesCustomer(
    string Kode, string Nama, string? KodeSyaratBayar, string? KodePajak, bool Inclusive, string Salesman, string? KodeJasaKirim, string KodeHarga);
public sealed record SalesUnit(string Satuan, decimal Harga, string Diskon, decimal DiskonRp);
public sealed record SalesItemOption(string Kode, string Nama, bool Pajak, string Satuan, List<SalesUnit> Units);
public sealed record SalesOptions(
    List<SalesCustomer> Customers, List<string> Salesmen, List<string> Warehouses, List<string> PaymentTerms, List<string> Taxes,
    List<string> Couriers, string Warehouse, DiscountColumns Kolom, SalesExtras Fitur, List<ChargeAccount> Akun);

public sealed record SalesOrderLine(int NoItem, string KodeBarang, decimal Sisa, string Satuan, decimal Harga, string Diskon, decimal DiskonRp, bool Pajak, decimal DiskonJumlah = 0);
public sealed record SalesOrder(
    string NoForm, DateTime TglForm, string Salesman, string? KodeJasaKirim, string? KodeSyaratBayar, string? KodePajak,
    decimal Diskon, string Catatan, List<SalesOrderLine> Lines, List<SalesItemOption> Items);

public sealed record SalesDeliveryLine(int NoItem, string KodeBarang, decimal Qty, string Satuan, decimal Harga, string Diskon, decimal DiskonRp, bool Pajak, string Gudang = "", decimal DiskonJumlah = 0, string NoPacking = "");
public sealed record SalesDelivery(
    string NoForm, DateTime TglForm, string Salesman, string Gudang, string? KodeJasaKirim, string? KodeSyaratBayar, string? KodePajak,
    string Catatan, List<SalesDeliveryLine> Lines, List<SalesItemOption> Items, decimal BiayaKirim = 0);

/// <summary>Data pilihan untuk layar input faktur jual. Hanya SELECT.</summary>
public sealed class LegacyMySqlSalesLookup(string connectionString)
{
    public async Task<SalesOptions> OptionsAsync(CancellationToken cancellationToken)
    {
        var customers = await QueryAsync(
            "SELECT Kode, Nama, KodeSB, KodePajak, bInclusive, KodeSalesman, KodeJasaKirim, KodeHargaJual FROM tbpelanggan WHERE IFNULL(bNonAktif,'0')<>'1' ORDER BY Nama",
            r => new SalesCustomer(Text(r, 0), Text(r, 1), Optional(r, 2), Optional(r, 3), Flag(r, 4), Text(r, 5), Optional(r, 6), Text(r, 7)),
            cancellationToken);
        Task<List<string>> Codes(string sql) => QueryAsync(sql, r => Text(r, 0), cancellationToken);
        var warehouse = await Codes("SELECT KodeGudang FROM tbumum LIMIT 1");
        return new SalesOptions(
            customers,
            await Codes("SELECT Kode FROM tbsalesman ORDER BY Kode"),
            await Codes("SELECT Kode FROM tbgudang WHERE IFNULL(bNonAktif,'0')<>'1' ORDER BY Kode"),
            await Codes("SELECT Kode FROM tbsyaratbayar ORDER BY HariJT, Kode"),
            await Codes("SELECT Kode FROM tbpajak ORDER BY Kode"),
            await Codes("SELECT Kode FROM tbjasakirim ORDER BY Kode"),
            warehouse.FirstOrDefault() ?? "",
            (await QueryAsync(DiscountColumns.Sql("bJual"), DiscountColumns.From, cancellationToken))[0],
            await ReadExtrasAsync(cancellationToken),
            await QueryAsync("SELECT Kode, Nama FROM tbakun WHERE bMaster='0' ORDER BY Kode", r => new ChargeAccount(Text(r, 0), Text(r, 1)), cancellationToken));
    }

    private async Task<SalesExtras> ReadExtrasAsync(CancellationToken cancellationToken)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        return await SalesExtras.ReadAsync(work);
    }

    /// <summary>Usulan nomor berikutnya; user boleh menggantinya.</summary>
    public async Task<string> NextNumberAsync(DateTime date, CancellationToken cancellationToken)
    {
        var prefix = "FJ/" + date.ToString("yy/MM/", CultureInfo.InvariantCulture);
        var last = await QueryAsync(
            "SELECT IFNULL(MAX(CAST(SUBSTRING(NoForm, 10) AS UNSIGNED)), 0) FROM tbfakturjual WHERE NoForm LIKE @prefix",
            r => Convert.ToInt64(r.GetValue(0), CultureInfo.InvariantCulture), cancellationToken, ("prefix", prefix + "%"));
        return prefix + (last[0] + 1).ToString("000000", CultureInfo.InvariantCulture);
    }

    /// <summary>Pesanan pelanggan yang masih terbuka, dengan sisa qty tiap barisnya.</summary>
    public async Task<List<SalesOrder>> OpenOrdersAsync(string customer, string priceCode, CancellationToken cancellationToken)
    {
        var rows = await QueryAsync(
            """
            SELECT p.NoForm, p.TglForm, p.KodeSalesman, p.KodeJasaKirim, p.KodeSB, p.KodePajak, p.TotalDiskon2, p.Catatan,
              i.NoItem, i.KodeBarang, i.Qty, i.QtyK, i.QtyTerprosesK, i.Satuan, i.HargaSatuan, i.Diskon, i.DiskonRp, i.bPajak, i.bClosed, i.DiskonRp2
            FROM tbpesanjual p JOIN tbpesanjual_item i ON i.NoForm=p.NoForm
            WHERE p.KodePelanggan=@pelanggan AND p.Status IN ('A','U') AND p.bInclusive<>'1' AND IFNULL(p.Diskon2,'')=''
              AND NOT EXISTS (SELECT 1 FROM tbpesanjual_item x WHERE x.NoForm=p.NoForm AND IFNULL(x.KodePaket,'')<>'')
            ORDER BY p.TglForm DESC, p.NoForm DESC, i.NoItem
            """,
            r =>
            {
                var factor = Number(r, 10) == 0 ? 1 : Number(r, 11) / Number(r, 10);
                var line = new SalesOrderLine((int)Number(r, 8), Text(r, 9),
                    Flag(r, 18) ? 0 : (Number(r, 11) - Number(r, 12)) / (factor == 0 ? 1 : factor),
                    Text(r, 13), Number(r, 14), Text(r, 15) is "0" ? "" : Text(r, 15), Number(r, 16), Flag(r, 17), Number(r, 19));
                return (NoForm: Text(r, 0), Date: r.GetDateTime(1), Salesman: Text(r, 2), Courier: Optional(r, 3), Term: Optional(r, 4),
                    Tax: Optional(r, 5), Discount: Number(r, 6), Remark: Text(r, 7), Line: line);
            },
            cancellationToken, ("pelanggan", customer));

        var codes = rows.Select(r => r.Line.KodeBarang).Distinct().ToList();
        var items = codes.Count == 0 ? [] : await ItemsByCodeAsync(codes, priceCode, cancellationToken);
        return rows.GroupBy(r => r.NoForm)
            .Select(g =>
            {
                var first = g.First();
                var lines = g.Select(r => r.Line).Where(l => l.Sisa > 0).ToList();
                return new SalesOrder(g.Key, first.Date, first.Salesman, first.Courier, first.Term, first.Tax, first.Discount, first.Remark,
                    lines, items.Where(i => lines.Any(l => l.KodeBarang == i.Kode)).ToList());
            })
            .Where(o => o.Lines.Count > 0)
            .ToList();
    }

    /// <summary>Pengiriman pelanggan yang belum difaktur. Saat ubah, pengiriman milik faktur ini ikut tampil.</summary>
    public async Task<List<SalesDelivery>> OpenDeliveriesAsync(string customer, string priceCode, string invoice, CancellationToken cancellationToken)
    {
        var rows = await QueryAsync(
            """
            SELECT h.NoForm, h.TglForm, h.KodeSalesman, h.KodeGudang, h.KodeJasaKirim, h.KodeSB, h.KodePajak, h.Catatan,
              i.NoItem, i.KodeBarang, i.Qty*(i.QtyK-i.QtyReturK)/i.QtyK, i.Satuan, i.HargaSatuan, i.Diskon, i.DiskonRp, i.bPajak, i.KodeGudang, i.DiskonRp2,
              h.BiayaKirim, i.NoPacking
            FROM tbkirimbarang h JOIN tbkirimbarang_item i ON i.NoForm=h.NoForm
            WHERE h.KodePelanggan=@pelanggan AND IFNULL(h.TipePilih,'')<>'FJ' AND h.bInclusive<>'1' AND IFNULL(h.Diskon2,'')='' AND i.QtyK>i.QtyReturK
              AND NOT EXISTS (SELECT 1 FROM tbfakturjual_item u WHERE u.KB_Terproses=h.NoForm AND u.NoForm<>@faktur)
              AND NOT EXISTS (SELECT 1 FROM tbkirimbarang_item x WHERE x.NoForm=h.NoForm AND IFNULL(x.KodePaket,'')<>'')
            ORDER BY h.TglForm DESC, h.NoForm DESC, i.NoItem
            """,
            r => (NoForm: Text(r, 0), Date: r.GetDateTime(1), Salesman: Text(r, 2), Warehouse: Text(r, 3), Courier: Optional(r, 4),
                Term: Optional(r, 5), Tax: Optional(r, 6), Remark: Text(r, 7), Shipping: Number(r, 18),
                Line: new SalesDeliveryLine((int)Number(r, 8), Text(r, 9), Number(r, 10), Text(r, 11), Number(r, 12),
                    Text(r, 13) is "0" ? "" : Text(r, 13), Number(r, 14), Flag(r, 15), Text(r, 16), Number(r, 17), Text(r, 19))),
            cancellationToken, ("pelanggan", customer), ("faktur", invoice));

        var codes = rows.Select(r => r.Line.KodeBarang).Distinct().ToList();
        var items = codes.Count == 0 ? [] : await ItemsByCodeAsync(codes, priceCode, cancellationToken);
        return rows.GroupBy(r => r.NoForm)
            .Select(g =>
            {
                var first = g.First();
                var lines = g.Select(r => r.Line).ToList();
                return new SalesDelivery(g.Key, first.Date, first.Salesman, first.Warehouse, first.Courier, first.Term, first.Tax, first.Remark,
                    lines, items.Where(i => lines.Any(l => l.KodeBarang == i.Kode)).ToList(), first.Shipping);
            })
            .ToList();
    }

    /// <summary>Harga dan diskon bawaan mengikuti kode harga pelanggan.</summary>
    private const string ItemColumns = """
        SELECT b.Kode, b.Nama, b.bPajakJual, b.SatuanDef, b.Satuan1, b.Satuan2, b.Satuan3, b.Satuan4,
          h.HargaSatuan1, h.HargaSatuan2, h.HargaSatuan3, h.HargaSatuan4,
          h.DiskonSatuan1, h.DiskonSatuan2, h.DiskonSatuan3, h.DiskonSatuan4,
          h.DiskonRp_Jual1, h.DiskonRp_Jual2, h.DiskonRp_Jual3, h.DiskonRp_Jual4
        FROM tbbarang b LEFT JOIN tbhargajual h ON h.KodeBarang=b.Kode AND h.KodeHargaJual=@harga
        """;

    public Task<List<SalesItemOption>> ItemsAsync(string search, string priceCode, CancellationToken cancellationToken) =>
        QueryAsync(
            ItemColumns + " WHERE IFNULL(b.bNonAktif,'0')<>'1' AND (b.Kode LIKE @q OR b.Nama LIKE @q) ORDER BY b.Kode=@exact DESC, b.Nama LIMIT 30",
            MapItem, cancellationToken, ("q", "%" + search.Trim() + "%"), ("exact", search.Trim()), ("harga", priceCode));

    public Task<List<SalesItemOption>> ItemsByCodeAsync(List<string> codes, string priceCode, CancellationToken cancellationToken) =>
        QueryAsync(
            ItemColumns + $" WHERE b.Kode IN ({string.Join(",", codes.Select((_, i) => "@k" + i))})",
            MapItem, cancellationToken, [.. codes.Select((code, i) => ("k" + i, (object)code)), ("harga", (object)priceCode)]);

    private static SalesItemOption MapItem(MySqlDataReader r)
    {
        var units = Enumerable.Range(0, 4)
            .Where(i => Text(r, 4 + i) != "")
            .Select(i =>
            {
                var discount = Text(r, 12 + i) is "0" ? "" : Text(r, 12 + i);
                return new SalesUnit(Text(r, 4 + i), Number(r, 8 + i), discount, discount == "" ? Number(r, 16 + i) : 0);
            })
            .ToList();
        var preferred = units.FirstOrDefault(u => u.Satuan.Equals(Text(r, 3), StringComparison.OrdinalIgnoreCase)) ?? units.FirstOrDefault();
        return new SalesItemOption(Text(r, 0), Text(r, 1), Flag(r, 2), preferred?.Satuan ?? "", units);
    }

    private async Task<List<T>> QueryAsync<T>(string sql, Func<MySqlDataReader, T> map, CancellationToken cancellationToken, params (string, object)[] parameters)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new MySqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue("@" + name, value);
        }

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<T>();
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(map(reader));
        }

        return rows;
    }

    private static string Text(MySqlDataReader r, int i) => r.IsDBNull(i) ? "" : Convert.ToString(r.GetValue(i), CultureInfo.InvariantCulture) ?? "";
    private static string? Optional(MySqlDataReader r, int i) => Text(r, i) is { Length: > 0 } text ? text : null;
    private static decimal Number(MySqlDataReader r, int i) => Text(r, i) == "" ? 0 : Convert.ToDecimal(r.GetValue(i), CultureInfo.InvariantCulture);
    private static bool Flag(MySqlDataReader r, int i) => Text(r, i) is "1" or "True";
}

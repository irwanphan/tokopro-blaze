using System.Globalization;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

public sealed record PurchaseSupplier(string Kode, string Nama, string? KodeSyaratBayar, string? KodePajak, bool Inclusive);
public sealed record PurchaseUnit(string Satuan, decimal Harga);
public sealed record PurchaseItemOption(string Kode, string Nama, bool Pajak, string Satuan, List<PurchaseUnit> Units);
public sealed record PurchaseOptions(
    List<PurchaseSupplier> Suppliers, List<string> Warehouses, List<string> PaymentTerms, List<string> Taxes, string Warehouse);

/// <summary>Data pilihan untuk layar input faktur beli. Hanya SELECT.</summary>
public sealed class LegacyMySqlPurchaseLookup(string connectionString)
{
    public async Task<PurchaseOptions> OptionsAsync(CancellationToken cancellationToken)
    {
        var suppliers = await QueryAsync(
            "SELECT Kode, Nama, KodeSB, KodePajak, bInclusive FROM tbpemasok WHERE IFNULL(bNonAktif,'0')<>'1' ORDER BY Nama",
            r => new PurchaseSupplier(Text(r, 0), Text(r, 1), Optional(r, 2), Optional(r, 3), Flag(r, 4)), cancellationToken);
        var warehouses = await QueryAsync("SELECT Kode FROM tbgudang WHERE IFNULL(bNonAktif,'0')<>'1' ORDER BY Kode", r => Text(r, 0), cancellationToken);
        var terms = await QueryAsync("SELECT Kode FROM tbsyaratbayar ORDER BY HariJT, Kode", r => Text(r, 0), cancellationToken);
        var taxes = await QueryAsync("SELECT Kode FROM tbpajak ORDER BY Kode", r => Text(r, 0), cancellationToken);
        var warehouse = await QueryAsync("SELECT KodeGudang FROM tbumum LIMIT 1", r => Text(r, 0), cancellationToken);
        return new PurchaseOptions(suppliers, warehouses, terms, taxes, warehouse.FirstOrDefault() ?? "");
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

    public Task<List<PurchaseItemOption>> ItemsAsync(string search, CancellationToken cancellationToken) =>
        QueryAsync(
            ItemColumns + " WHERE IFNULL(bNonAktif,'0')<>'1' AND (Kode LIKE @q OR Nama LIKE @q) ORDER BY Kode=@exact DESC, Nama LIMIT 30",
            MapItem, cancellationToken, ("q", "%" + search.Trim() + "%"), ("exact", search.Trim()));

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

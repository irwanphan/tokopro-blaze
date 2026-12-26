using System.Globalization;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

public sealed record SalesCustomer(
    string Kode, string Nama, string? KodeSyaratBayar, string? KodePajak, bool Inclusive, string Salesman, string? KodeJasaKirim, string KodeHarga);
public sealed record SalesUnit(string Satuan, decimal Harga, string Diskon, decimal DiskonRp);
public sealed record SalesItemOption(string Kode, string Nama, bool Pajak, string Satuan, List<SalesUnit> Units);
public sealed record SalesOptions(
    List<SalesCustomer> Customers, List<string> Salesmen, List<string> Warehouses, List<string> PaymentTerms, List<string> Taxes,
    List<string> Couriers, string Warehouse);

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
            warehouse.FirstOrDefault() ?? "");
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

    /// <summary>Harga dan diskon bawaan mengikuti kode harga pelanggan.</summary>
    public Task<List<SalesItemOption>> ItemsAsync(string search, string priceCode, CancellationToken cancellationToken) =>
        QueryAsync(
            """
            SELECT b.Kode, b.Nama, b.bPajakJual, b.SatuanDef, b.Satuan1, b.Satuan2, b.Satuan3, b.Satuan4,
              h.HargaSatuan1, h.HargaSatuan2, h.HargaSatuan3, h.HargaSatuan4,
              h.DiskonSatuan1, h.DiskonSatuan2, h.DiskonSatuan3, h.DiskonSatuan4,
              h.DiskonRp_Jual1, h.DiskonRp_Jual2, h.DiskonRp_Jual3, h.DiskonRp_Jual4
            FROM tbbarang b LEFT JOIN tbhargajual h ON h.KodeBarang=b.Kode AND h.KodeHargaJual=@harga
            WHERE IFNULL(b.bNonAktif,'0')<>'1' AND (b.Kode LIKE @q OR b.Nama LIKE @q)
            ORDER BY b.Kode=@exact DESC, b.Nama LIMIT 30
            """,
            r =>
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
            },
            cancellationToken, ("q", "%" + search.Trim() + "%"), ("exact", search.Trim()), ("harga", priceCode));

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

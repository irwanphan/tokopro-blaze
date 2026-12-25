using System.Globalization;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

public sealed record SalesInvoiceSummary(string NoForm, string TglForm, string NamaPelanggan, string TotalNET);

public sealed record SalesInvoiceDocument(
    Dictionary<string, string> Header,
    List<Dictionary<string, string>> Items);

/// <summary>Membaca faktur jual dari database legacy. Hanya SELECT; SQL mengikuti notaFakturJual.vb.</summary>
public sealed class LegacyMySqlSalesInvoiceRepository(string connectionString)
{
    private static readonly CultureInfo Id = CultureInfo.GetCultureInfo("id-ID");

    public async Task<List<SalesInvoiceSummary>> SearchAsync(string? keyword, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT t.NoForm, t.TglForm, p.Nama AS NamaPelanggan, t.TotalNET
            FROM tbfakturjual t LEFT JOIN tbpelanggan p ON t.KodePelanggan = p.Kode
            WHERE t.TipeForm = 'FJ' AND t.bPiutangAwal = '0'
              AND (@q = '' OR t.NoForm LIKE CONCAT('%', @q, '%') OR p.Nama LIKE CONCAT('%', @q, '%'))
            ORDER BY t.TglForm DESC, t.NoForm DESC
            LIMIT 30
            """;
        var rows = await QueryAsync(sql, ("@q", keyword?.Trim() ?? ""), cancellationToken);
        return rows.Select(r => new SalesInvoiceSummary(
            r.GetValueOrDefault("NoForm", ""), r.GetValueOrDefault("TglForm", ""),
            r.GetValueOrDefault("NamaPelanggan", ""), r.GetValueOrDefault("TotalNET", ""))).ToList();
    }

    public async Task<SalesInvoiceDocument?> GetAsync(string noForm, CancellationToken cancellationToken)
    {
        // Kolom item ditulis setelah kolom faktur, jadi nama yang sama mengambil nilai per item.
        const string sql = """
            SELECT t.*, i.*,
                   p.Nama AS NamaPelanggan, s.Nama AS NamaSalesman, j.Nama AS NamaJasaKirim,
                   i.KodeGudang AS GudangPerItem, t.KodeGudang AS KodeGudang,
                   b.KodeTipeBarang, b.KodeDivisi, b.KodeMerk, b.KodeGrup, b.RumusanSatuan, b.Ukuran,
                   b.KodePemasok, b.Add1, b.Add2, b.Add3, b.Add4, b.Add5
            FROM tbfakturjual t
            LEFT JOIN tbfakturjual_item i ON t.NoForm = i.NoForm
            LEFT JOIN tbbarang b ON i.KodeBarang = b.Kode
            LEFT JOIN tbpelanggan p ON t.KodePelanggan = p.Kode
            LEFT JOIN tbsalesman s ON t.KodeSalesman = s.Kode
            LEFT JOIN tbjasakirim j ON t.KodeJasaKirim = j.Kode
            WHERE t.NoForm = @noForm AND t.TipeForm = 'FJ'
            ORDER BY i.NoItem
            """;
        var items = await QueryAsync(sql, ("@noForm", noForm), cancellationToken);
        if (items.Count == 0) return null;

        var header = new Dictionary<string, string>(items[0], StringComparer.OrdinalIgnoreCase);
        var company = await QueryAsync("SELECT * FROM tbumum LIMIT 1", ("@unused", ""), cancellationToken);
        foreach (var (key, value) in company.FirstOrDefault() ?? [])
        {
            if (key.EndsWith("Perusahaan", StringComparison.OrdinalIgnoreCase)) header[key] = value;
        }

        return new SalesInvoiceDocument(header, items);
    }

    private async Task<List<Dictionary<string, string>>> QueryAsync(
        string sql, (string Name, string Value) parameter, CancellationToken cancellationToken)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue(parameter.Name, parameter.Value);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        var rows = new List<Dictionary<string, string>>();
        while (await reader.ReadAsync(cancellationToken))
        {
            var row = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < reader.FieldCount; i++)
            {
                row[reader.GetName(i)] = reader.IsDBNull(i) ? "" : Format(reader.GetValue(i));
            }

            rows.Add(row);
        }

        return rows;
    }

    private static string Format(object value) => value switch
    {
        DateTime date => date == default ? "" : date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
        decimal number => number.ToString("#,##0.##", Id),
        double number => number.ToString("#,##0.##", Id),
        float number => number.ToString("#,##0.##", Id),
        byte[] bytes => System.Text.Encoding.UTF8.GetString(bytes),
        _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? "",
    };
}

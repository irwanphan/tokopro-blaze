using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

public sealed record PurchaseInvoiceRow(
    string NoForm, DateTime? TglForm, DateTime? JatuhTempo, string Pemasok, string Gudang,
    string TipeKirim, string StatusKirim, bool Lunas, string Catatan,
    decimal? SubTotal, decimal? Diskon, decimal? DPP, decimal? Pajak, decimal? TotalNet);

/// <summary>Daftar faktur pembelian dari database legacy. Hanya SELECT.</summary>
public sealed class LegacyMySqlPurchaseRepository(string connectionString)
{
    public const int MaxRows = 5000;

    public async Task<List<PurchaseInvoiceRow>> ListAsync(
        DateTime from, DateTime to, bool canSeePrices, CancellationToken cancellationToken)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new MySqlCommand(
            $"""
            SELECT t.NoForm, t.TglForm, t.JatuhTempo, p.Nama, t.KodeGudang, t.TipeKirim, t.StatusKirim,
                   t.bLunas, t.Catatan, t.SubTotal, t.TotalDiskon2, t.DPP, t.TotalPajak, t.TotalNET
            FROM tbfakturbeli t LEFT JOIN tbpemasok p ON t.KodePemasok = p.Kode
            WHERE t.TipeForm = 'FB' AND t.bHutangAwal = '0' AND t.TglForm BETWEEN @from AND @to
            ORDER BY t.TglForm DESC, t.NoForm DESC
            LIMIT {MaxRows}
            """, connection);
        command.Parameters.AddWithValue("@from", from.Date);
        command.Parameters.AddWithValue("@to", to.Date);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        string Text(int i) => reader.IsDBNull(i) ? "" : Convert.ToString(reader.GetValue(i)) ?? "";
        DateTime? Date(int i) => reader.IsDBNull(i) ? null : Convert.ToDateTime(reader.GetValue(i));
        decimal? Money(int i) => !canSeePrices || reader.IsDBNull(i) ? null : Convert.ToDecimal(reader.GetValue(i));

        var rows = new List<PurchaseInvoiceRow>();
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(new PurchaseInvoiceRow(
                Text(0), Date(1), Date(2), Text(3), Text(4), Delivery(Text(5)), Progress(Text(6)),
                Text(7) is "1" or "True", Text(8),
                Money(9), Money(10), Money(11), Money(12), Money(13)));
        }

        return rows;
    }

    private static string Delivery(string code) => code switch
    {
        "I" => "Diterima dengan faktur",
        "L" or "XL" => "Terima menyusul",
        "A" => "Sudah diterima",
        _ => code,
    };

    private static string Progress(string code) => code switch
    {
        "A" => "Belum",
        "U" => "Sebagian",
        "P" => "Selesai",
        _ => code,
    };
}

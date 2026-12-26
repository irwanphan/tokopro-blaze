using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

public sealed record SalesInvoiceRow(
    string NoForm, DateTime? TglForm, DateTime? JatuhTempo, string Pelanggan, string Salesman, string Gudang,
    string TipeKirim, string StatusKirim, bool Lunas, string Catatan,
    decimal? SubTotal, decimal? Diskon, decimal? DPP, decimal? Pajak, decimal? TotalNet);

/// <summary>Daftar faktur penjualan dari database legacy. Hanya SELECT.</summary>
public sealed class LegacyMySqlSalesRepository(string connectionString)
{
    public const int MaxRows = 5000;

    public async Task<List<SalesInvoiceRow>> ListAsync(
        DateTime from, DateTime to, CancellationToken cancellationToken)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new MySqlCommand(
            $"""
            SELECT t.NoForm, t.TglForm, t.JatuhTempo, p.Nama, s.Nama, t.KodeGudang, t.TipeKirim, t.StatusKirim,
                   t.bLunas, t.Catatan, t.SubTotal, t.TotalDiskon2, t.DPP, t.TotalPajak, t.TotalNET
            FROM tbfakturjual t
            LEFT JOIN tbpelanggan p ON t.KodePelanggan = p.Kode
            LEFT JOIN tbsalesman s ON t.KodeSalesman = s.Kode
            WHERE t.TipeForm = 'FJ' AND t.bPiutangAwal = '0' AND t.TglForm BETWEEN @from AND @to
            ORDER BY t.TglForm DESC, t.NoForm DESC
            LIMIT {MaxRows}
            """, connection);
        command.Parameters.AddWithValue("@from", from.Date);
        command.Parameters.AddWithValue("@to", to.Date);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        string Text(int i) => reader.IsDBNull(i) ? "" : Convert.ToString(reader.GetValue(i)) ?? "";
        DateTime? Date(int i) => reader.IsDBNull(i) ? null : Convert.ToDateTime(reader.GetValue(i));
        decimal? Money(int i) => reader.IsDBNull(i) ? null : Convert.ToDecimal(reader.GetValue(i));

        var rows = new List<SalesInvoiceRow>();
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(new SalesInvoiceRow(
                Text(0), Date(1), Date(2), Text(3), Text(4), Text(5), Delivery(Text(6)), Progress(Text(7)),
                Text(8) is "1" or "True", Text(9),
                Money(10), Money(11), Money(12), Money(13), Money(14)));
        }

        return rows;
    }

    private static string Delivery(string code) => code switch
    {
        "I" => "Dikirim dengan faktur",
        "L" or "XL" => "Kirim menyusul",
        "A" => "Sudah dikirim",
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

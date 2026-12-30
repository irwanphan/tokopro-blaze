using System.Globalization;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

public sealed record DocumentSummary(string NoForm, string TglForm, string NamaMitra, string TotalNET);

public sealed record LegacyDocument(
    Dictionary<string, string> Header,
    List<Dictionary<string, string>> Items);

/// <summary>
/// Membaca dokumen transaksi dari database legacy. Hanya SELECT; SQL mengikuti nota*.vb.
/// Jenis dokumen baru cukup ditambahkan di <see cref="Sources"/>.
/// </summary>
public sealed class LegacyMySqlDocumentRepository(string connectionString)
{
    // Untuk user tanpa LL_HARGABELI, hanya kolom ini yang boleh keluar dari faktur beli.
    // Daftar izin, bukan daftar larangan, supaya kolom harga yang belum dikenal ikut tertutup.
    private static readonly HashSet<string> PurchaseWithoutPrice = new(StringComparer.OrdinalIgnoreCase)
    {
        "NoForm", "TglForm", "JatuhTempo", "NamaPemasok", "KotaPemasok", "KodeGudang", "GudangPerItem",
        "NamaJasaKirim", "Catatan", "TipeKirim", "NoItem", "KodeBarang", "NamaBarang", "Qty", "Satuan",
        "KodeMerk", "KodeGrup", "TglExpired",
    };

    private static void HidePrices(string type, Dictionary<string, string> row, bool canSeePrices)
    {
        if (canSeePrices || type != "faktur-beli") return;
        foreach (var key in row.Keys.ToList())
        {
            // Dikosongkan, bukan dihapus, supaya {tag} di layout tidak tercetak apa adanya.
            if (!PurchaseWithoutPrice.Contains(key)) row[key] = "";
        }
    }

    private sealed record Source(string Search, string Detail);

    private static readonly Dictionary<string, Source> Sources = new()
    {
        ["faktur-jual"] = new(
            """
            SELECT t.NoForm, t.TglForm, p.Nama AS NamaMitra, t.TotalNET
            FROM tbfakturjual t LEFT JOIN tbpelanggan p ON t.KodePelanggan = p.Kode
            WHERE t.TipeForm = 'FJ' AND t.bPiutangAwal = '0'
              AND (@q = '' OR t.NoForm LIKE CONCAT('%', @q, '%') OR p.Nama LIKE CONCAT('%', @q, '%'))
            ORDER BY t.TglForm DESC, t.NoForm DESC
            LIMIT 30
            """,
            // Kolom item ditulis setelah kolom faktur, jadi nama yang sama mengambil nilai per item.
            """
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
            """),
        ["faktur-beli"] = new(
            """
            SELECT t.NoForm, t.TglForm, p.Nama AS NamaMitra, t.TotalNET
            FROM tbfakturbeli t LEFT JOIN tbpemasok p ON t.KodePemasok = p.Kode
            WHERE t.TipeForm = 'FB' AND t.bHutangAwal = '0'
              AND (@q = '' OR t.NoForm LIKE CONCAT('%', @q, '%') OR p.Nama LIKE CONCAT('%', @q, '%'))
            ORDER BY t.TglForm DESC, t.NoForm DESC
            LIMIT 30
            """,
            """
            SELECT t.*, i.*,
                   p.Nama AS NamaPemasok, p.Kota AS KotaPemasok, j.Nama AS NamaJasaKirim,
                   i.KodeGudang AS GudangPerItem, t.KodeGudang AS KodeGudang,
                   b.KodeTipeBarang, b.KodeDivisi, b.KodeMerk, b.KodeGrup, b.RumusanSatuan, b.Ukuran,
                   b.KodePemasok AS KodePemasokItem, b.Add1, b.Add2, b.Add3, b.Add4, b.Add5
            FROM tbfakturbeli t
            LEFT JOIN tbfakturbeli_item i ON t.NoForm = i.NoForm
            LEFT JOIN tbbarang b ON i.KodeBarang = b.Kode
            LEFT JOIN tbpemasok p ON t.KodePemasok = p.Kode
            LEFT JOIN tbjasakirim j ON t.KodeJasaKirim = j.Kode
            WHERE t.NoForm = @noForm AND t.TipeForm = 'FB'
            ORDER BY i.NoItem
            """),
        ["surat-jalan"] = new(
            """
            SELECT t.NoForm, t.TglForm, p.Nama AS NamaMitra, t.TotalJenis AS TotalNET
            FROM tbsj t LEFT JOIN tbpelanggan p ON t.KodePelanggan = p.Kode
            WHERE @q = '' OR t.NoForm LIKE CONCAT('%', @q, '%') OR p.Nama LIKE CONCAT('%', @q, '%')
            ORDER BY t.TglForm DESC, t.NoForm DESC
            LIMIT 30
            """,
            """
            SELECT t.*, i.NoItem, i.NamaBarang, i.Qty, i.CatatanItem, p.Nama AS NamaPelanggan, t.KodeJasaKirim AS NamaJasaKirim
            FROM tbsj t
            LEFT JOIN tbsj_item i ON t.NoForm = i.NoForm
            LEFT JOIN tbpelanggan p ON t.KodePelanggan = p.Kode
            WHERE t.NoForm = @noForm
            ORDER BY i.NoItem
            """),
        ["daftar-tagihan"] = new(
            """
            SELECT IF(@q LIKE '%|%', @q, t.NoForm) AS NoForm, t.TglForm, k.Nama AS NamaMitra,
                   (SELECT IFNULL(SUM(x.JumlahPiutang),0) FROM tbtagihjual_item x WHERE x.NoForm = t.NoForm) AS TotalNET
            FROM tbtagihjual t LEFT JOIN tbkolektor k ON t.KodeKolektor = k.Kode
            WHERE (@q = '' OR t.NoForm LIKE CONCAT('%', SUBSTRING_INDEX(@q, '|', 1), '%') OR k.Nama LIKE CONCAT('%', @q, '%'))
            ORDER BY t.TglForm DESC, t.NoForm DESC
            LIMIT 30
            """,
            """
            SELECT t.*, i.NoItem, i.TipeForm, COALESCE(i.NoFaktur, i.NoRetur, i.NoTagih) AS NoDokumen,
                   COALESCE(f.TglForm, r.TglForm, a.TglForm) AS TglDokumen, IF(i.TipeForm = 'FJ', f.JatuhTempo, NULL) AS JatuhTempo,
                   p.Kode AS KodePelanggan, p.Nama AS NamaPelanggan,
                   CONCAT_WS(', ', NULLIF(TRIM(REPLACE(REPLACE(p.Alamat,'\r',''),'\n',' ')),''), NULLIF(p.Kota,'')) AS AlamatPelanggan,
                   i.JumlahPiutang, '' AS JumlahBayar, k.Nama AS NamaKolektor, s.Nama AS NamaSalesman,
                   (SELECT IFNULL(SUM(x.JumlahPiutang),0) FROM tbtagihjual_item x WHERE x.NoForm = t.NoForm) AS TotalNET
            FROM tbtagihjual t
            JOIN tbtagihjual_item i ON t.NoForm = i.NoForm
            LEFT JOIN tbfakturjual f ON f.NoForm = i.NoFaktur
            LEFT JOIN tbreturjual r ON r.NoForm = i.NoRetur
            LEFT JOIN tbtagihjual a ON a.NoForm = i.NoTagih
            LEFT JOIN tbpelanggan p ON p.Kode = COALESCE(f.KodePelanggan, r.KodePelanggan, i.TGRekap_KodePelanggan)
            LEFT JOIN tbkolektor k ON k.Kode = t.KodeKolektor
            LEFT JOIN tbsalesman s ON s.Kode = t.KodeSalesman
            -- "nomor|kode,kode" membatasi ke pelanggan terpilih (bukti penitipan).
            WHERE t.NoForm = SUBSTRING_INDEX(@noForm, '|', 1)
              AND (@noForm NOT LIKE '%|%' OR FIND_IN_SET(p.Kode, SUBSTRING_INDEX(@noForm, '|', -1)))
            ORDER BY i.NoItem
            """),
    };

    private static string SourceOf(string type) => type == "bukti-titip" ? "daftar-tagihan" : type;

    public static bool Supports(string type) => Sources.ContainsKey(SourceOf(type));

    private static readonly CultureInfo Id = CultureInfo.GetCultureInfo("id-ID");

    public async Task<List<DocumentSummary>> SearchAsync(string type, string? keyword, bool canSeePrices, CancellationToken cancellationToken)
    {
        var sql = Sources[SourceOf(type)].Search;
        var rows = await QueryAsync(sql, ("@q", keyword?.Trim() ?? ""), cancellationToken);
        return rows.Select(r => new DocumentSummary(
            r.GetValueOrDefault("NoForm", ""), r.GetValueOrDefault("TglForm", ""),
            r.GetValueOrDefault("NamaMitra", ""),
            canSeePrices || type != "faktur-beli" ? r.GetValueOrDefault("TotalNET", "") : "")).ToList();
    }

    public async Task<LegacyDocument?> GetAsync(string type, string noForm, bool canSeePrices, CancellationToken cancellationToken)
    {
        var sql = Sources[SourceOf(type)].Detail;
        var items = await QueryAsync(sql, ("@noForm", noForm), cancellationToken);
        if (items.Count == 0) return null;
        foreach (var item in items) HidePrices(type, item, canSeePrices);

        var header = new Dictionary<string, string>(items[0], StringComparer.OrdinalIgnoreCase);
        var company = await QueryAsync("SELECT * FROM tbumum LIMIT 1", ("@unused", ""), cancellationToken);
        foreach (var (key, value) in company.FirstOrDefault() ?? [])
        {
            if (key.EndsWith("Perusahaan", StringComparison.OrdinalIgnoreCase)) header[key] = value;
        }

        return new LegacyDocument(header, items);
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

using System.Globalization;

namespace TokoProBlaze.Infrastructure;

public sealed record FinanceLineRow(string NoForm, DateTime TglForm, DateTime? TglEfektif, string KodePihak, string Pihak, string Petugas, string Tipe, string NoDokumen, string Kode, string Nama, decimal Qty, string Satuan, decimal Harga, decimal Nilai, decimal Bayar, decimal Diskon, decimal Debet, decimal Kredit, string Keterangan, string Catatan);

/// <summary>Daftar Detail pelunasan, kas masuk/keluar, debet/credit note, dan jurnal umum: satu baris per item.</summary>
public sealed class LegacyMySqlFinanceDetails(string connectionString)
{
    private const int MaxRows = 30000;

    // Tiap jenis hanya menyebut kolom yang dimilikinya; sisanya kosong.
    private static readonly Dictionary<string, (string From, string Where, string Columns)> Kinds = new()
    {
        ["piutang"] = Payment("tblunasjual", "tbpelanggan", "KodePelanggan", "JumlahPiutang", "tbkolektor k ON k.Kode=t.KodeKolektor", "k.Nama"),
        ["hutang"] = Payment("tblunasbeli", "tbpemasok", "KodePemasok", "JumlahHutang", null, null),
        ["kas-masuk"] = Cash("tbkasmasuk", "Dari"),
        ["kas-keluar"] = Cash("tbkaskeluar", "Kepada"),
        ["debit-note"] = Note("tbfakturbeli", "tbpemasok", "KodePemasok", "DN"),
        ["credit-note"] = Note("tbfakturjual", "tbpelanggan", "KodePelanggan", "CN"),
        ["jurnal"] = ("tbju t JOIN tbju_item i ON i.NoForm=t.NoForm LEFT JOIN tbakun a ON a.Kode=i.KodeAkun", "", """
            i.KodeAkun Kode, a.Nama Nama, i.DebetIDR Debet, i.KreditIDR Kredit, i.Keterangan Keterangan
            """),
    };

    private static (string, string, string) Payment(string table, string party, string code, string owed, string? join, string? officer) => (
        $"{table} t JOIN {table}_item i ON i.NoForm=t.NoForm LEFT JOIN {party} p ON p.Kode=t.{code}" + (join is null ? "" : $" LEFT JOIN {join}"),
        "",
        $"""
        t.TglEfektif TglEfektif, t.{code} KodePihak, p.Nama Pihak, {officer ?? "NULL"} Petugas, i.TipeForm Tipe,
        CONCAT(IFNULL(i.NoFaktur,''),IFNULL(i.NoRetur,''),IFNULL(i.NoServis,''),IFNULL(i.KodeAset,''),
          IFNULL((SELECT CONCAT(NamaBank,' ',NoBG) FROM tbbg WHERE NoForm=i.NoGiro),'')) NoDokumen,
        i.{owed} Nilai, i.JumlahBayar Bayar, i.JumlahDiskon Diskon
        """);

    private static (string, string, string) Cash(string table, string party) => (
        $"{table} t JOIN {table}_item i ON i.NoForm=t.NoForm LEFT JOIN tbakun a ON a.Kode=i.KodeAkun",
        "",
        $"t.{party} Pihak, i.KodeAkun Kode, a.Nama Nama, i.Jumlah Nilai, i.Keterangan Keterangan");

    private static (string, string, string) Note(string table, string party, string code, string type) => (
        $"{table} t JOIN {table}_item i ON i.NoForm=t.NoForm LEFT JOIN {party} p ON p.Kode=t.{code}",
        $"AND t.TipeForm='{type}'",
        $"t.{code} KodePihak, p.Nama Pihak, i.KodeBarang Kode, i.NamaBarang Nama, i.Qty Qty, i.Satuan Satuan, i.HargaSatuan Harga, i.JumlahHarga Nilai");

    public async Task<List<FinanceLineRow>> LinesAsync(string kind, DateTime from, DateTime to, bool automatic = false, CancellationToken cancellationToken = default)
    {
        if (!Kinds.TryGetValue(kind, out var definition)) throw new PurchaseRejectedException("Daftar tidak dikenal.");
        if (from.Date > to.Date) throw new PurchaseRejectedException("Rentang tanggal terbalik.");
        var where = kind == "jurnal" && !automatic ? "AND IFNULL(t.bAuto,'0')='0'" : definition.Where;
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows($"""
            SELECT t.NoForm, t.TglForm, t.Catatan, {definition.Columns}
            FROM {definition.From}
            WHERE t.TglForm BETWEEN @from AND @to {where}
            ORDER BY t.TglForm, t.NoForm, i.NoItem
            LIMIT {MaxRows + 1}
            """, new() { ["from"] = from.Date, ["to"] = to.Date });
        if (rows.Count > MaxRows) throw new PurchaseRejectedException($"Lebih dari {MaxRows} baris. Persempit rentang tanggalnya.");
        return rows.Select(r =>
        {
            object Value(string name) => r.TryGetValue(name, out var value) ? value : DBNull.Value;
            string Text(string name) => Value(name) switch
            {
                DBNull => "",
                byte[] bytes => System.Text.Encoding.UTF8.GetString(bytes),
                var other => Convert.ToString(other, CultureInfo.InvariantCulture) ?? "",
            };
            decimal Number(string name) => Value(name) is DBNull ? 0 : Convert.ToDecimal(Value(name), CultureInfo.InvariantCulture);
            return new FinanceLineRow(Text("NoForm"), Convert.ToDateTime(r["TglForm"], CultureInfo.InvariantCulture), Value("TglEfektif") is DateTime date ? date : null, Text("KodePihak"), Text("Pihak"), Text("Petugas"), Text("Tipe"), Text("NoDokumen"), Text("Kode"), Text("Nama"), Number("Qty"), Text("Satuan"), Number("Harga"), Number("Nilai"), Number("Bayar"), Number("Diskon"), Number("Debet"), Number("Kredit"), Text("Keterangan"), Text("Catatan"));
        }).ToList();
    }
}

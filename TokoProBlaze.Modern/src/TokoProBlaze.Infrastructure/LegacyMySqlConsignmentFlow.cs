using System.Globalization;

namespace TokoProBlaze.Infrastructure;

/// <summary>Baris konsinyasi yang masih bisa difaktur atau diretur.</summary>
public sealed record ConsignmentOutstanding(
    string NoForm, DateTime TglForm, int NoItem, string KodeBarang, string Nama, string Gudang, string Satuan, decimal Titip, decimal Terjual,
    decimal Teretur, decimal Sisa, decimal Harga, string Diskon, decimal DiskonRp, bool Pajak, string? KodePajak, decimal DiskonFaktur);

/// <summary>
/// Pemakaian konsinyasi oleh faktur jual, faktur beli, dan retur konsinyasi: sisa per baris dan status konsinyasinya.
/// </summary>
internal static class ConsignmentFlow
{
    /// <summary>Qty (satuan terkecil) baris ini yang berasal dari dokumen yang sedang diubah.</summary>
    private const string Own = """
        (IFNULL((SELECT SUM(x.QtyK) FROM tbfakturjual_item x WHERE x.NoForm=@kecuali AND x.KN_Terproses=i.NoForm AND x.KN_NoItem=i.NoItem),0)
        +IFNULL((SELECT SUM(x.QtyK) FROM tbfakturbeli_item x WHERE x.NoForm=@kecuali AND x.KN_Terproses=i.NoForm AND x.KN_NoItem=i.NoItem),0)
        +IFNULL((SELECT SUM(x.QtyK) FROM tbreturkonsinyasi_item x WHERE x.NoForm=@kecuali AND x.KN_Terproses=i.NoForm AND x.KN_NoItem=i.NoItem),0))
        """;

    /// <summary>Konsinyasi yang bisa diproses di web; yang memakai fitur lain harus lewat TokoPro lama.</summary>
    private const string Supported = """
        h.Status<>'C' AND h.Status NOT LIKE 'X%' AND IFNULL(h.bClosed,0)=0 AND IFNULL(h.bInclusive,0)=0 AND IFNULL(h.Diskon2,'')=''
        AND h.KursMU=1 AND i.KodePaket IS NULL AND IFNULL(i.DiskonRp2,0)=0 AND i.Qty<>0 AND i.QtyK<>0
        AND NOT EXISTS(SELECT 1 FROM tbsn s WHERE s.TipeForm='KN' AND s.NoForm=h.NoForm)
        """;

    public static async Task<List<ConsignmentOutstanding>> OutstandingAsync(Work work, bool supplier, string party, string except)
    {
        var rows = await work.Rows($"""
            SELECT h.NoForm, h.TglForm, h.KodePajak, h.TotalDiskon2, i.NoItem, i.KodeBarang, i.NamaBarang, i.KodeGudang, i.Satuan, i.Qty, i.QtyK,
              i.QtyTerjualK, i.QtyReturK, i.HargaSatuan, IFNULL(i.Diskon,'') Diskon, i.DiskonRp, i.bPajak, {Own} Sendiri
            FROM tbkonsinyasi h JOIN tbkonsinyasi_item i ON i.NoForm=h.NoForm
            WHERE h.TipeKonsinyasi=@tipe AND IF(@tipe='S', h.KodePemasok, h.KodePelanggan)=@pihak AND {Supported}
            ORDER BY h.TglForm, h.NoForm, i.NoItem LIMIT 2000
            """, new() { ["tipe"] = supplier ? "S" : "C", ["pihak"] = party, ["kecuali"] = except });
        return rows.Select(r =>
        {
            var perUnit = Number(r["QtyK"]) / Number(r["Qty"]);
            var left = Number(r["QtyK"]) - Number(r["QtyTerjualK"]) - Number(r["QtyReturK"]) + Number(r["Sendiri"]);
            return new ConsignmentOutstanding(Text(r["NoForm"]), Date(r["TglForm"]), (int)Number(r["NoItem"]), Text(r["KodeBarang"]), Text(r["NamaBarang"]),
                Text(r["KodeGudang"]), Text(r["Satuan"]), Number(r["Qty"]), Number(r["QtyTerjualK"]) / perUnit, Number(r["QtyReturK"]) / perUnit,
                left / perUnit, Number(r["HargaSatuan"]), Text(r["Diskon"]), Number(r["DiskonRp"]), Text(r["bPajak"]) is "1" or "True",
                Text(r["KodePajak"]) is { Length: > 0 } tax ? tax : null, Number(r["TotalDiskon2"]));
        }).Where(line => line.Sisa > 0).ToList();
    }

    /// <summary>Memastikan baris konsinyasi masih cocok dan sisanya cukup; konsinyasinya dikunci selama transaksi.</summary>
    /// <returns>Baris konsinyasi, ditambah "Ambil": qty dalam satuan terkecil.</returns>
    public static async Task<Dictionary<string, object>> RequireAsync(
        Work work, bool supplier, string party, DateTime date, string noForm, int noItem, string code, string unit, decimal qty, string except)
    {
        var row = await work.Row($"""
            SELECT i.KodeBarang, i.NamaBarang, i.KodeGudang, i.Satuan, i.Qty, i.QtyK, i.QtyTerjualK, i.QtyReturK, IFNULL(i.Diskon,'') Diskon, i.DiskonRp,
              h.TglForm, {Own} Sendiri
            FROM tbkonsinyasi h JOIN tbkonsinyasi_item i ON i.NoForm=h.NoForm
            WHERE h.NoForm=@konsinyasi AND i.NoItem=@baris AND h.TipeKonsinyasi=@tipe AND IF(@tipe='S', h.KodePemasok, h.KodePelanggan)=@pihak AND {Supported}
            FOR UPDATE
            """, new() { ["konsinyasi"] = noForm, ["baris"] = noItem, ["tipe"] = supplier ? "S" : "C", ["pihak"] = party, ["kecuali"] = except })
            ?? throw new PurchaseRejectedException($"Baris konsinyasi {noForm} sudah berubah. Ambil ulang barangnya.");
        Require(Text(row["KodeBarang"]) == code && Text(row["Satuan"]).Equals(unit, StringComparison.OrdinalIgnoreCase),
            $"Baris konsinyasi {noForm} sudah berubah. Ambil ulang barangnya.");
        Require(Date(row["TglForm"]).Date <= date, $"Tanggal sebelum tanggal konsinyasi {noForm}.");
        var taken = qty * Number(row["QtyK"]) / Number(row["Qty"]);
        var left = Number(row["QtyK"]) - Number(row["QtyTerjualK"]) - Number(row["QtyReturK"]) + Number(row["Sendiri"]);
        Require(taken <= left, $"Qty '{Text(row["NamaBarang"])}' melebihi sisa konsinyasi {noForm}.");
        row["Ambil"] = taken;
        return row;
    }

    /// <summary>Baris konsinyasi yang dipakai dokumen @noForm pada tabel item tertentu.</summary>
    public static async Task<HashSet<(string NoForm, int NoItem)>> ReadLinesAsync(Work work, string itemTable) =>
        (await work.Rows($"SELECT KN_Terproses, KN_NoItem FROM {itemTable} WHERE NoForm=@noForm AND KN_Terproses IS NOT NULL AND KN_Terproses<>''"))
            .Select(r => (Text(r["KN_Terproses"]), (int)Number(r["KN_NoItem"])))
            .ToHashSet();

    /// <summary>Menghitung ulang qty terjual atau teretur, lalu status konsinyasinya, seperti TokoPro lama.</summary>
    public static async Task RefreshAsync(Work work, IReadOnlyCollection<(string NoForm, int NoItem)> lines, bool returned)
    {
        var column = returned
            ? "QtyReturK=(SELECT IFNULL(SUM(QtyK),0) FROM tbreturkonsinyasi_item WHERE KN_Terproses=@konsinyasi AND KN_NoItem=@baris AND KodePaket IS NULL)"
            : """
              QtyTerjualK=(SELECT IFNULL(SUM(QtyK),0) FROM tbfakturjual_item WHERE KN_Terproses=@konsinyasi AND KN_NoItem=@baris)
                +(SELECT IFNULL(SUM(QtyK),0) FROM tbfakturbeli_item WHERE KN_Terproses=@konsinyasi AND KN_NoItem=@baris)
              """;
        foreach (var (noForm, noItem) in lines)
        {
            var values = new Dictionary<string, object?> { ["konsinyasi"] = noForm, ["baris"] = noItem };
            await work.Run($"UPDATE tbkonsinyasi_item SET {column} WHERE NoForm=@konsinyasi AND NoItem=@baris AND KodePaket IS NULL", values);
            await work.Run("UPDATE tbkonsinyasi_item SET bClosed=IF(QtyTerjualK+QtyReturK>=QtyK,1,0) WHERE NoForm=@konsinyasi AND NoItem=@baris AND KodePaket IS NULL", values);
        }

        foreach (var noForm in lines.Select(l => l.NoForm).Distinct())
        {
            await work.Run("""
                UPDATE tbkonsinyasi SET Status=(SELECT IF(SUM(bClosed)=COUNT(NoItem),'P',IF(SUM(bClosed)=0,'A','U')) FROM tbkonsinyasi_item WHERE NoForm=@konsinyasi)
                WHERE NoForm=@konsinyasi AND Status<>'C' AND Status NOT LIKE 'X%'
                """, new() { ["konsinyasi"] = noForm });
        }
    }

    private static string Text(object value) => value is DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    private static decimal Number(object value) => value is DBNull || Text(value) == "" ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
    private static DateTime Date(object value) => Convert.ToDateTime(value, CultureInfo.InvariantCulture);

    private static void Require(bool ok, string message)
    {
        if (!ok) throw new PurchaseRejectedException(message);
    }
}

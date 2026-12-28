using System.Globalization;

namespace TokoProBlaze.Infrastructure;

public sealed record PayableRow(
    string Tipe, string KodePemasok, string NamaPemasok, string NoForm, string NoTampil, DateTime TglForm, DateTime? JatuhTempo, int Umur,
    string NotaPemasok, DateTime? TglPemasok, DateTime? TglTiba, string MataUang, decimal Total, decimal Terutang);

public sealed record PayableCardRow(
    DateTime? Tanggal, string Tipe, string NoForm, string Keterangan, decimal? Debet, decimal? Kredit, decimal Saldo, string NoFakturPajak);

public sealed record ReportSupplier(string Kode, string Nama);

/// <summary>Laporan hutang TokoPro: Lap_DaftarHutang2 (juga sumber Aging) dan Lap_KartuHutang.</summary>
public sealed class LegacyMySqlPayableReports(string connectionString)
{
    public async Task<List<PayableRow>> PayablesAsync(DateTime asOf, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var currency = await CurrencyAsync(work);
        var rows = await work.Rows(OpenPayablesSql, new() { ["asOf"] = asOf.Date, ["mu"] = "", ["muDef"] = currency });
        return rows.Select(r =>
        {
            var date = Date(r["TglForm"]) ?? asOf.Date;
            return new PayableRow(Text(r["Tipe"]), Text(r["KodePemasok"]), Text(r["NamaPemasok"]), Text(r["NoForm"]), Text(r["NoTampil"]), date,
                Date(r["JatuhTempo"]), (asOf.Date - date.Date).Days, Text(r["NotaPemasok"]), Date(r["TglPemasok"]), Date(r["TglTiba"]),
                Text(r["KodeMU"]), Number(r["Total"]), Number(r["Terutang"]));
        }).ToList();
    }

    public async Task<List<PayableCardRow>> PayableCardAsync(string supplier, DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        if (supplier.Trim() == "") throw new PurchaseRejectedException("Pilih pemasok dulu.");
        if (from.Date > to.Date) throw new PurchaseRejectedException("Rentang tanggal terbalik.");
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var currency = await CurrencyAsync(work);
        Dictionary<string, object?> parameters = new()
        {
            ["supplier"] = supplier.Trim(), ["from"] = from.Date, ["to"] = to.Date, ["mu"] = currency, ["muDef"] = currency
        };
        var balance = Number((await work.Row(OpeningSql, parameters))!["Saldo"]);
        // Seperti desktop, saldo awal hanya tampil di kolom Saldo.
        List<PayableCardRow> card = [new(null, "", "", FormattableString.Invariant($"Saldo Hutang per {from.AddDays(-1):dd'/'MM'/'yyyy}"), null, null, balance, "")];
        foreach (var r in await work.Rows(CardSql, parameters))
        {
            decimal? debit = r["Debet"] is DBNull ? null : Number(r["Debet"]);
            decimal? credit = r["Kredit"] is DBNull ? null : Number(r["Kredit"]);
            balance += (debit ?? 0) - (credit ?? 0);
            card.Add(new(Date(r["Tanggal"]), Text(r["Tipe"]), Text(r["NoForm"]), Text(r["Keterangan"]), debit, credit, balance, Text(r["NoFakturPajak"])));
        }

        return card;
    }

    public async Task<List<ReportSupplier>> SuppliersAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        return (await work.Rows("SELECT Kode, Nama FROM tbpemasok ORDER BY Nama, Kode"))
            .Select(r => new ReportSupplier(Text(r["Kode"]), Text(r["Nama"]))).ToList();
    }

    private static async Task<string> CurrencyAsync(Work work) =>
        Text((await work.Row("SELECT IFNULL(KodeMU,'') KodeMU FROM tbumum LIMIT 1")
            ?? throw new PurchaseRejectedException("Pengaturan perusahaan tidak ditemukan."))["KodeMU"]);

    private static string Text(object value) => value is DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    private static decimal Number(object value) => value is DBNull || Text(value) == "" ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
    private static DateTime? Date(object value) => value is DBNull || Text(value) == "" ? null : Convert.ToDateTime(value, CultureInfo.InvariantCulture);

    private const string OpenPayablesSql = """
SELECT 'Z' Urut, IF(t.bHutangAwal='1','Awal','FB') Tipe, t.KodePemasok, p.Nama NamaPemasok, t.NoForm, t.NoForm NoTampil, t.TglForm,
  t.NotaPemasok, t.TglPemasok, t.JatuhTempo, CAST(IF(t.TipeKirim='I', t.TglForm, IF(t.TipeKirim='L',
    (SELECT r.TglForm FROM tbterimabarang r JOIN tbterimabarang_item ri ON r.NoForm=ri.NoForm WHERE ri.FB_Terproses=t.NoForm ORDER BY r.NoForm LIMIT 1),
    (SELECT r.TglForm FROM tbterimabarang r WHERE r.FB_Pemroses=t.NoForm ORDER BY r.TglForm LIMIT 1))) AS DATE) TglTiba, t.KodeMU, t.TotalNET Total,
  (t.TotalNET-(t.JumlahVia1+t.JumlahVia2-t.JumlahSaldo))-(SELECT IFNULL(SUM(x.JumlahBayar0+x.JumlahDiskon0),0) FROM tblunasbeli h JOIN tblunasbeli_item x ON x.NoForm=h.NoForm WHERE h.TglForm<=@asOf AND x.NoFaktur=t.NoForm AND x.TipeForm=t.TipeForm) Terutang
FROM tbfakturbeli t JOIN tbpemasok p ON p.Kode=t.KodePemasok
WHERE t.TglForm<=@asOf AND t.TipeForm='FB' AND (@mu='' OR t.KodeMU=@mu)
HAVING Terutang<>0
UNION ALL
SELECT 'DN', 'DN', t.KodePemasok, p.Nama NamaPemasok, t.NoForm, t.NoForm, t.TglForm, '', NULL, NULL, NULL, t.KodeMU, -t.TotalNET Total,
  -(t.TotalNET-(t.JumlahVia1+t.JumlahVia2-t.JumlahSaldo))-(SELECT IFNULL(SUM(x.JumlahBayar0+x.JumlahDiskon0),0) FROM tblunasbeli h JOIN tblunasbeli_item x ON x.NoForm=h.NoForm WHERE h.TglForm<=@asOf AND x.NoFaktur=t.NoForm AND x.TipeForm=t.TipeForm) Terutang
FROM tbfakturbeli t JOIN tbpemasok p ON p.Kode=t.KodePemasok
WHERE t.TglForm<=@asOf AND t.TipeForm='DN' AND (@mu='' OR t.KodeMU=@mu)
  AND NOT EXISTS (SELECT 1 FROM tbfbdn f WHERE f.NoFormDN=t.NoForm)
HAVING IF(Total<0, Terutang<0, Terutang>0)
UNION ALL
SELECT 'RJ', 'RB', t.KodePemasok, p.Nama NamaPemasok, t.NoForm, t.NoForm, t.TglForm,
  CONCAT(IFNULL(f.NotaPemasok,''), IF(r.NotaPemasok IS NOT NULL, CONCAT('TB ',r.NotaPemasok), '')), IFNULL(f.TglPemasok,r.TglPemasok),
  NULL, NULL, t.KodeMU, -t.TotalNET,
  -(t.TotalNET-(t.JumlahVia1+t.JumlahVia2-t.JumlahSaldo))-(SELECT IFNULL(SUM(x.JumlahBayar0+x.JumlahDiskon0),0) FROM tblunasbeli h JOIN tblunasbeli_item x ON x.NoForm=h.NoForm WHERE h.TglForm<=@asOf AND x.NoRetur=t.NoForm) Terutang
FROM tbreturbeli t LEFT JOIN tbfakturbeli f ON t.FB_Teretur=f.NoForm LEFT JOIN tbterimabarang r ON t.TB_Teretur=r.NoForm
  JOIN tbpemasok p ON p.Kode=t.KodePemasok
WHERE t.TglForm<=@asOf AND t.SubTotal<>0 AND (@mu='' OR t.KodeMU=@mu)
  AND NOT EXISTS (SELECT 1 FROM tbfbdn f2 WHERE f2.NoFormRB=t.NoForm)
HAVING Terutang<0
UNION ALL
SELECT 'SSVB', 'SSVB', t.KodePemasok, p.Nama NamaPemasok, t.NoForm, t.NoForm, t.TglSelesai, '', NULL, NULL, NULL, @muDef, t.TotalBiaya,
  (t.TotalBiaya-(t.JumlahVia1+t.JumlahVia2-t.JumlahSaldo))-(SELECT IFNULL(SUM(x.JumlahBayar0+x.JumlahDiskon0),0) FROM tblunasbeli h JOIN tblunasbeli_item x ON x.NoForm=h.NoForm WHERE h.TglForm<=@asOf AND x.NoServis=t.NoForm) Terutang
FROM tbservispemasok t JOIN tbpemasok p ON p.Kode=t.KodePemasok
WHERE t.TglSelesai<=@asOf AND (@mu='' OR @mu=@muDef)
HAVING Terutang>0
UNION ALL
SELECT 'TA', 'TA', t.T_KodePemasok, p.Nama NamaPemasok, t.Kode, t.Kode, t.T_TglRef, '', NULL, NULL, NULL, t.T_KodeMU, t.T_HargaBeli,
  (t.T_HargaBeli-(t.T_JumlahVia1+t.T_JumlahVia2-t.T_JumlahSaldo))-(SELECT IFNULL(SUM(x.JumlahBayar0+x.JumlahDiskon0),0) FROM tblunasbeli h JOIN tblunasbeli_item x ON x.NoForm=h.NoForm WHERE h.TglForm<=@asOf AND x.KodeAset=t.Kode) Terutang
FROM tbaset t JOIN tbpemasok p ON p.Kode=t.T_KodePemasok
WHERE t.T_TglRef<=@asOf AND (@mu='' OR t.T_KodeMU=@mu)
HAVING Terutang>0
UNION ALL
SELECT 'BG', 'BG', t.KodePemasok, p.Nama NamaPemasok, t.NoForm, CONCAT(t.NamaBank,' ',t.NoBG), t.JatuhTempo, '', NULL, t.JatuhTempo, NULL, @muDef, t.Jumlah,
  t.Jumlah-(SELECT IFNULL(SUM(x.JumlahBayar0+x.JumlahDiskon0),0) FROM tblunasbeli h JOIN tblunasbeli_item x ON x.NoForm=h.NoForm WHERE h.TglForm<=@asOf AND x.NoGiro=t.NoForm) Terutang
FROM tbbg t JOIN tbpemasok p ON p.Kode=t.KodePemasok
WHERE t.JatuhTempo<=@asOf AND t.bTolak='1' AND (@mu='' OR @mu=@muDef)
HAVING Terutang>0
ORDER BY KodePemasok, Urut DESC, NoForm
""";

    private const string OpeningSql = """
SELECT IFNULL(SUM(Nilai),0) Saldo FROM (
SELECT (t.TotalNET-(t.JumlahVia1+t.JumlahVia2-t.JumlahSaldo)) Nilai FROM tbfakturbeli t WHERE t.TipeForm='FB' AND t.KodeMU=@mu AND t.KodePemasok=@supplier AND t.TglForm<@from
UNION ALL
SELECT -(t.TotalNET-(t.JumlahVia1+t.JumlahVia2-t.JumlahSaldo)) Nilai FROM tbfakturbeli t WHERE t.TipeForm='DN' AND t.KodeMU=@mu AND t.KodePemasok=@supplier AND NOT EXISTS (SELECT 1 FROM tbfbdn f WHERE f.NoFormDN=t.NoForm) AND t.TglForm<@from
UNION ALL
SELECT t.TotalBiaya-(t.JumlahVia1+t.JumlahVia2-t.JumlahSaldo) Nilai FROM tbservispemasok t WHERE @mu=@muDef AND t.KodePemasok=@supplier AND t.TglSelesai<@from
UNION ALL
SELECT -(t.TotalNET-(t.JumlahVia1+t.JumlahVia2-t.JumlahSaldo)) Nilai FROM tbreturbeli t WHERE t.KodeMU=@mu AND t.KodePemasok=@supplier AND t.SubTotal<>0 AND NOT EXISTS (SELECT 1 FROM tbfbdn f WHERE f.NoFormRB=t.NoForm) AND t.TglForm<@from
UNION ALL
SELECT t.T_HargaBeli-(t.T_JumlahVia1+t.T_JumlahVia2-t.T_JumlahSaldo) Nilai FROM tbaset t WHERE t.T_KodeMU=@mu AND t.T_KodePemasok=@supplier AND t.T_TglRef<@from
UNION ALL
SELECT t.Jumlah Nilai FROM tbbg t WHERE @mu=@muDef AND t.KodePemasok=@supplier AND t.bTolak='1' AND t.JatuhTempo<@from
UNION ALL
SELECT -(x.JumlahBayar0+x.JumlahDiskon0) FROM tblunasbeli h JOIN tblunasbeli_item x ON x.NoForm=h.NoForm JOIN tbfakturbeli t ON x.NoFaktur=t.NoForm WHERE t.TipeForm='FB' AND t.KodeMU=@mu AND t.KodePemasok=@supplier AND h.TglForm<@from
UNION ALL
SELECT -(x.JumlahBayar0+x.JumlahDiskon0) FROM tblunasbeli h JOIN tblunasbeli_item x ON x.NoForm=h.NoForm JOIN tbfakturbeli t ON x.NoFaktur=t.NoForm WHERE t.TipeForm='DN' AND t.KodeMU=@mu AND t.KodePemasok=@supplier AND h.TglForm<@from
UNION ALL
SELECT -(x.JumlahBayar0+x.JumlahDiskon0) FROM tblunasbeli h JOIN tblunasbeli_item x ON x.NoForm=h.NoForm JOIN tbservispemasok t ON x.NoServis=t.NoForm WHERE @mu=@muDef AND t.KodePemasok=@supplier AND h.TglForm<@from
UNION ALL
SELECT -(x.JumlahBayar0+x.JumlahDiskon0) FROM tblunasbeli h JOIN tblunasbeli_item x ON x.NoForm=h.NoForm JOIN tbreturbeli t ON x.NoRetur=t.NoForm WHERE t.KodeMU=@mu AND t.KodePemasok=@supplier AND t.SubTotal<>0 AND h.TglForm<@from
UNION ALL
SELECT -(x.JumlahBayar0+x.JumlahDiskon0) FROM tblunasbeli h JOIN tblunasbeli_item x ON x.NoForm=h.NoForm JOIN tbaset t ON x.KodeAset=t.Kode WHERE t.T_KodeMU=@mu AND t.T_KodePemasok=@supplier AND h.TglForm<@from
UNION ALL
SELECT -(x.JumlahBayar0+x.JumlahDiskon0) FROM tblunasbeli h JOIN tblunasbeli_item x ON x.NoForm=h.NoForm JOIN tbbg t ON x.NoGiro=t.NoForm WHERE @mu=@muDef AND t.KodePemasok=@supplier AND t.bTolak='1' AND h.TglForm<@from
) awal
""";

    private const string CardSql = """
SELECT 'FB' Tipe, t.NoForm NoForm, t.TglForm Tanggal, '01' Urut, CONCAT('Faktur Pembelian ',t.NoForm) Keterangan, (t.TotalNET-(t.JumlahVia1+t.JumlahVia2-t.JumlahSaldo)) Debet, NULL Kredit, t.NoFakturPajak NoFakturPajak
  FROM tbfakturbeli t WHERE t.TipeForm='FB' AND t.KodeMU=@mu AND t.KodePemasok=@supplier AND t.TglForm BETWEEN @from AND @to HAVING Debet<>0
UNION ALL
SELECT 'DN' Tipe, t.NoForm NoForm, t.TglForm Tanggal, '02' Urut, CONCAT('Debet Note ',t.NoForm,IF(t.TotalNET<0,' (rafaksi)','')) Keterangan, -(t.TotalNET-(t.JumlahVia1+t.JumlahVia2-t.JumlahSaldo)) Debet, NULL Kredit, '' NoFakturPajak
  FROM tbfakturbeli t WHERE t.TipeForm='DN' AND t.KodeMU=@mu AND t.KodePemasok=@supplier AND NOT EXISTS (SELECT 1 FROM tbfbdn f WHERE f.NoFormDN=t.NoForm) AND t.TglForm BETWEEN @from AND @to HAVING Debet<>0
UNION ALL
SELECT 'SSVB' Tipe, t.NoForm NoForm, t.TglSelesai Tanggal, '03' Urut, CONCAT('Service Customer ',t.NoForm) Keterangan, t.TotalBiaya-(t.JumlahVia1+t.JumlahVia2-t.JumlahSaldo) Debet, NULL Kredit, '' NoFakturPajak
  FROM tbservispemasok t WHERE @mu=@muDef AND t.KodePemasok=@supplier AND t.TglSelesai BETWEEN @from AND @to HAVING Debet<>0
UNION ALL
SELECT 'RB' Tipe, t.NoForm NoForm, t.TglForm Tanggal, '04' Urut, CONCAT('Retur Pembelian ',t.NoForm) Keterangan, -(t.TotalNET-(t.JumlahVia1+t.JumlahVia2-t.JumlahSaldo)) Debet, NULL Kredit, (SELECT MIN(CONCAT('RET: ',p.NoTeretur)) FROM tbfakturpajak p WHERE p.NoForm=t.NoForm AND p.TipeForm='RB') NoFakturPajak
  FROM tbreturbeli t WHERE t.KodeMU=@mu AND t.KodePemasok=@supplier AND t.SubTotal<>0 AND NOT EXISTS (SELECT 1 FROM tbfbdn f WHERE f.NoFormRB=t.NoForm) AND t.TglForm BETWEEN @from AND @to HAVING Debet<>0
UNION ALL
SELECT 'TA' Tipe, t.Kode NoForm, t.T_TglRef Tanggal, '05' Urut, CONCAT('Perolehan aset ',t.Kode) Keterangan, t.T_HargaBeli-(t.T_JumlahVia1+t.T_JumlahVia2-t.T_JumlahSaldo) Debet, NULL Kredit, '' NoFakturPajak
  FROM tbaset t WHERE t.T_KodeMU=@mu AND t.T_KodePemasok=@supplier AND t.T_TglRef BETWEEN @from AND @to HAVING Debet<>0
UNION ALL
SELECT 'BG' Tipe, t.NoForm NoForm, t.JatuhTempo Tanggal, '06' Urut, CONCAT('Giro Ditolak ',t.NamaBank,' ',t.NoBG) Keterangan, t.Jumlah Debet, NULL Kredit, '' NoFakturPajak
  FROM tbbg t WHERE @mu=@muDef AND t.KodePemasok=@supplier AND t.bTolak='1' AND t.JatuhTempo BETWEEN @from AND @to HAVING Debet<>0
UNION ALL
SELECT 'LB', h.NoForm, h.TglForm, '07', CONCAT('Pelunasan Pembelian ',h.NoForm,': Faktur ',t.NoForm), NULL, x.JumlahBayar0+x.JumlahDiskon0, ''
  FROM tblunasbeli h JOIN tblunasbeli_item x ON x.NoForm=h.NoForm JOIN tbfakturbeli t ON x.NoFaktur=t.NoForm WHERE t.TipeForm='FB' AND t.KodeMU=@mu AND t.KodePemasok=@supplier AND h.TglForm BETWEEN @from AND @to
UNION ALL
SELECT 'LB', h.NoForm, h.TglForm, '08', CONCAT('Pelunasan Pembelian ',h.NoForm,': Debet Note ',t.NoForm), NULL, x.JumlahBayar0+x.JumlahDiskon0, ''
  FROM tblunasbeli h JOIN tblunasbeli_item x ON x.NoForm=h.NoForm JOIN tbfakturbeli t ON x.NoFaktur=t.NoForm WHERE t.TipeForm='DN' AND t.KodeMU=@mu AND t.KodePemasok=@supplier AND h.TglForm BETWEEN @from AND @to
UNION ALL
SELECT 'LB', h.NoForm, h.TglForm, '09', CONCAT('Pelunasan Pembelian ',h.NoForm,': Service ',t.NoForm), NULL, x.JumlahBayar0+x.JumlahDiskon0, ''
  FROM tblunasbeli h JOIN tblunasbeli_item x ON x.NoForm=h.NoForm JOIN tbservispemasok t ON x.NoServis=t.NoForm WHERE @mu=@muDef AND t.KodePemasok=@supplier AND h.TglForm BETWEEN @from AND @to
UNION ALL
SELECT 'LB', h.NoForm, h.TglForm, '10', CONCAT('Pelunasan Pembelian ',h.NoForm,': Retur ',t.NoForm), NULL, x.JumlahBayar0+x.JumlahDiskon0, ''
  FROM tblunasbeli h JOIN tblunasbeli_item x ON x.NoForm=h.NoForm JOIN tbreturbeli t ON x.NoRetur=t.NoForm WHERE t.KodeMU=@mu AND t.KodePemasok=@supplier AND t.SubTotal<>0 AND h.TglForm BETWEEN @from AND @to
UNION ALL
SELECT 'LB', h.NoForm, h.TglForm, '11', CONCAT('Pelunasan Pembelian ',h.NoForm,': aset ',t.Kode), NULL, x.JumlahBayar0+x.JumlahDiskon0, ''
  FROM tblunasbeli h JOIN tblunasbeli_item x ON x.NoForm=h.NoForm JOIN tbaset t ON x.KodeAset=t.Kode WHERE t.T_KodeMU=@mu AND t.T_KodePemasok=@supplier AND h.TglForm BETWEEN @from AND @to
UNION ALL
SELECT 'LB', h.NoForm, h.TglForm, '12', CONCAT('Pelunasan Pembelian ',h.NoForm,': Giro Ditolak ',CONCAT(t.NamaBank,' ',t.NoBG)), NULL, x.JumlahBayar0+x.JumlahDiskon0, ''
  FROM tblunasbeli h JOIN tblunasbeli_item x ON x.NoForm=h.NoForm JOIN tbbg t ON x.NoGiro=t.NoForm WHERE @mu=@muDef AND t.KodePemasok=@supplier AND t.bTolak='1' AND h.TglForm BETWEEN @from AND @to
ORDER BY Tanggal, Urut, NoForm
""";
}

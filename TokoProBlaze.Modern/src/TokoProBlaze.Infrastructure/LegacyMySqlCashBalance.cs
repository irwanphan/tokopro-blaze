using System.Globalization;

namespace TokoProBlaze.Infrastructure;

public sealed record CashBalanceRow(string Kode, string Nama, decimal SaldoAwal, decimal Masuk, decimal Keluar, decimal SaldoAkhir, string Keterangan);

/// <summary>
/// Saldo Kas per tanggal, memakai query Lap_SaldoKas milik TokoPro. Saldo awal sebelum tanggal itu;
/// masuk dan keluar hanya pada tanggal itu. Rekening mata uang asing dihitung dalam mata uangnya.
/// </summary>
public sealed class LegacyMySqlCashBalance(string connectionString)
{
    public async Task<List<CashBalanceRow>> ListAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var company = await work.Row("SELECT KodeMU FROM tbumum LIMIT 1") ?? throw new PurchaseRejectedException("Pengaturan perusahaan tidak ditemukan.");
        work.Parameters["mu"] = company["KodeMU"];
        work.Parameters["tgl"] = date.Date;

        // Jumlah jurnal per rekening; rekening giro selalu dalam rupiah, seperti di TokoPro.
        static string Sum(string when, string local, string foreign, string giro) => $"""
            (SELECT a.Kode, IF(a.Init_KodeMU=@mu, IFNULL(SUM({local}),0), IFNULL(SUM({foreign}),0)) Saldo
               FROM tbakun a, tbju j, tbju_item i
              WHERE a.bRekeningKas='1' AND a.bMaster='0' AND j.NoForm=i.NoForm AND j.TglForm{when}@tgl AND i.KodeAkun=a.Kode
              GROUP BY a.Kode
             UNION ALL
             SELECT a.Kode, IFNULL(SUM({giro}),0) Saldo
               FROM tbakun a, tbju j, tbju_item i
              WHERE a.bGiro='1' AND j.NoForm=i.NoForm AND j.TglForm{when}@tgl AND i.KodeAkun=a.Kode
              GROUP BY a.Kode)
            """;

        // Rincian kartu EDC yang diterima pada tanggal itu.
        var cards = string.Join(" UNION ALL ", new[]
        {
            ("tbfakturjual", "TglForm", "FJ"), ("tblunasjual", "TglForm", "LJ"), ("tbservispelanggan", "TglSelesai", "SVJ"),
        }.SelectMany(t => new[] { "KodeAkunVia1", "KodeAkunVia2" }.Select(via =>
            $"SELECT e.* FROM {t.Item1} h, tbbayaredc e WHERE h.{t.Item2}=@tgl AND h.NoForm=e.NoForm AND e.TipeForm='{t.Item3}' AND h.{via}=e.KodeAkunVia")));

        var rows = await work.Rows($"""
            SELECT a.Kode, a.Nama, IFNULL(awal.Saldo,0) Awal, IFNULL(masuk.Saldo,0) Masuk, IFNULL(keluar.Saldo,0) Keluar,
              IFNULL(edc.Keterangan,'') Keterangan
            FROM tbakun a
            LEFT JOIN {Sum("<", "i.DebetIDR-i.KreditIDR", "i.Debet-i.Kredit", "i.DebetIDR-i.KreditIDR")} awal ON a.Kode=awal.Kode
            LEFT JOIN {Sum("=", "i.DebetIDR", "i.Debet", "i.DebetIDR")} masuk ON a.Kode=masuk.Kode
            LEFT JOIN {Sum("=", "i.KreditIDR", "i.Kredit", "i.DebetIDR-i.KreditIDR")} keluar ON a.Kode=keluar.Kode
            LEFT JOIN
              (SELECT KodeAkunVia, GROUP_CONCAT(CONCAT(KartuEDC,' Rp',DEC_FORMAT(Jumlah, 0, 'IND')) SEPARATOR '; ') Keterangan
                 FROM (SELECT t0.KodeAkunVia, t0.KartuEDC, IFNULL(SUM(t0.JumlahAlokasi),0) Jumlah FROM ({cards}) t0 GROUP BY t0.KartuEDC) t1
                GROUP BY KodeAkunVia) edc ON a.Kode=edc.KodeAkunVia
            WHERE a.bRekeningKas='1' AND a.bMaster='0' AND a.KodeTipeAkun<'05'
            ORDER BY a.Kode
            """);

        static string Text(object value) => value is null or DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
        static decimal Number(object value) => value is null or DBNull ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
        return rows.Select(r => new CashBalanceRow(Text(r["Kode"]), Text(r["Nama"]), Number(r["Awal"]), Number(r["Masuk"]), Number(r["Keluar"]),
            Number(r["Awal"]) + Number(r["Masuk"]) - Number(r["Keluar"]), Text(r["Keterangan"]))).ToList();
    }
}

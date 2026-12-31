using System.Globalization;

namespace TokoProBlaze.Infrastructure;

public sealed record AssetRow(
    string Kode, string Nama, string Jenis, string Merk, string Tipe, string SN, string Operator, string Kelompok,
    decimal NilaiBuku, string AkunAset, string AkunAkumulasi, string AkunBiaya, string Catatan, bool AsetAwal,
    string NoRef, DateTime? TglPerolehan, string KodePemasok, string NamaPemasok, decimal HargaBeli, decimal NilaiPengakuan,
    string Metode, int? MasaPakai, decimal? Persentase, decimal? NilaiSisa, string Posting, string SusutPer,
    string Status, DateTime? TglPelepasan, string Pelanggan, decimal HargaJual);
public sealed record DepreciationRow(
    string Kode, string Nama, int BulanKe, DateTime? TglPosting, DateTime? TglBeli, decimal HargaBeli, decimal NilaiPengakuan,
    decimal Jumlah, decimal Total, decimal NilaiBuku, string Jenis, string Merk, string Tipe, string SN, string Operator, string Kelompok);
public sealed record DepreciationLine(DateTime? Tgl, string Keterangan, decimal? Jumlah, decimal NilaiBuku, bool Awal);
public sealed record AssetDepreciation(string Kode, string Nama, string Uraian, List<DepreciationLine> Baris);

/// <summary>Daftar aset tetap dan jadwal penyusutannya, hanya baca (frmDaftarAset dan frmAsetSusut).</summary>
public sealed record AssetCardRow(
    DateTime TglForm, string NoForm, string TipeForm, string Keterangan, string KodeBarang, string NamaBarang, decimal? Qty, string Satuan,
    decimal? HargaSatuan, string Diskon, string DiskonRp, bool Pajak, decimal? JumlahHarga, string KodeProyek);

public sealed class LegacyMySqlAssets(string connectionString)
{
    /// <summary>Kartu Transaksi Aset: baris transaksi yang menunjuk satu aset.</summary>
    public async Task<List<AssetCardRow>> CardAsync(string kode, DateTime dari, DateTime sampai, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        using var stream = typeof(LegacyMySqlAssets).Assembly.GetManifestResourceStream("AssetCard.sql")!;
        var sql = await new StreamReader(stream).ReadToEndAsync(cancellationToken);
        // Kolom proyek hanya ada kalau modul Proyek aktif, seperti desktop.
        var settings = await work.Row("SELECT SettingLain FROM tbumum LIMIT 1");
        var project = Convert.ToString(settings!["SettingLain"])!.Contains("|Proyek|", StringComparison.OrdinalIgnoreCase);
        sql = System.Text.RegularExpressions.Regex.Replace(sql, @"\[IF_ENABLED_PROYEK:([^\]]*)\]", project ? "$1" : "");
        var rows = await work.Rows(sql, new() { ["aset"] = kode, ["dari"] = dari.Date, ["sampai"] = sampai.Date });

        static string Text(Dictionary<string, object> row, string column) =>
            row.TryGetValue(column, out var value) && value is not DBNull ? Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? "" : "";
        static decimal? Number(object value) => value is DBNull ? null : Convert.ToDecimal(value, System.Globalization.CultureInfo.InvariantCulture);
        return rows.Select(r => new AssetCardRow(
            Convert.ToDateTime(r["TglForm"]), Text(r, "NoForm"), Text(r, "TipeForm"), Text(r, "Keterangan"), Text(r, "KodeBarang"),
            Text(r, "NamaBarang"), Number(r["Qty"]), Text(r, "Satuan"), Number(r["HargaSatuan"]), Text(r, "Diskon"), Text(r, "DiskonRp"),
            Text(r, "bPajak") == "1", Number(r["JumlahHarga"]), Text(r, "KodeProyek"))).ToList();
    }

    public async Task<List<AssetRow>> ListAsync(DateTime perTanggal, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows("""
            SELECT a.*,
                   DATE_FORMAT(a.T_TglRef, '%Y-%m-%d') TglPerolehan, DATE_FORMAT(a.K_TglRef, '%Y-%m-%d') TglPelepasan,
                   IF(a.K_Status<>'', 0, a.T_NilaiAset - (SELECT IFNULL(SUM(s.JumlahSusut),0) FROM tbasetsusut s
                       WHERE s.KodeAset=a.Kode AND s.TglSusut<=@tgl)) NilaiBuku,
                   (SELECT Nama FROM tbakun WHERE Kode=a.KodeAkunAset) Kelompok,
                   (SELECT Nama FROM tbpemasok WHERE Kode=a.T_KodePemasok) NamaPemasok,
                   (SELECT Nama FROM tbpelanggan WHERE Kode=a.K_KodePelanggan) NamaPelanggan
            FROM tbaset a
            WHERE a.T_TglRef<=@tgl
            ORDER BY a.Kode
            """, new() { ["tgl"] = perTanggal.Date });

        return rows.Select(r =>
        {
            var method = Text(r["MetodeSusut"]);
            var none = method == "TP";
            var day = Text(r["SusutPerTgl"]) == "32" ? "Akhir Bulan" : Text(r["SusutPerTgl"]);
            var month = Text(r["SusutPerBln"]);
            return new AssetRow(
                Text(r["Kode"]), Text(r["Nama"]), Text(r["Jenis"]), Text(r["Merk"]), Text(r["Tipe"]), Text(r["SN"]), Text(r["Operator"]),
                Text(r["Kelompok"]), Number(r["NilaiBuku"]), Text(r["KodeAkunAset"]), Text(r["KodeAkunAkumulasi"]), Text(r["KodeAkunBiaya"]),
                Text(r["Catatan"]), Text(r["bAsetAwal"]) == "1", Text(r["T_NoRef"]), Date(r["TglPerolehan"]), Text(r["T_KodePemasok"]),
                Text(r["NamaPemasok"]), Number(r["T_HargaBeli"]), Number(r["T_NilaiAset"]), Method(method),
                none ? null : (int)Number(r["MasaPakai"]), none ? null : Number(r["PersentaseSusut"]), none ? null : Number(r["NilaiResidu"]),
                none ? "" : Text(r["PostingSusut"]) == "T" ? "Per Tahun" : "Per Bulan",
                month == "" ? day : $"{day}/{month}",
                Release(Text(r["K_Status"])), Date(r["TglPelepasan"]), Text(r["NamaPelanggan"]), Number(r["K_HargaJual"]));
        }).ToList();
    }

    /// <summary>Penyusutan yang jatuh pada satu bulan, semua aset.</summary>
    public async Task<List<DepreciationRow>> MonthAsync(int tahun, int bulan, CancellationToken cancellationToken = default)
    {
        var from = new DateTime(tahun, bulan, 1);
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows("""
            SELECT a.Kode, a.Nama, a.Jenis, a.Merk, a.Tipe, a.SN, a.Operator, a.T_HargaBeli, a.T_NilaiAset,
                   DATE_FORMAT(a.T_TglRef, '%Y-%m-%d') TglBeli, s.NoSusut, DATE_FORMAT(s.TglSusut, '%Y-%m-%d') TglPosting,
                   s.JumlahSusut, s.JumlahSisa,
                   (SELECT SUM(x.JumlahSusut) FROM tbasetsusut x WHERE x.KodeAset=a.Kode AND x.TglSusut<=s.TglSusut) Total,
                   (SELECT Nama FROM tbakun WHERE Kode=a.KodeAkunAset) Kelompok
            FROM tbasetsusut s JOIN tbaset a ON a.Kode=s.KodeAset
            WHERE s.TglSusut>=@dari AND s.TglSusut<@sampai
            ORDER BY a.Kode, s.NoSusut
            """, new() { ["dari"] = from, ["sampai"] = from.AddMonths(1) });

        return rows.Select(r => new DepreciationRow(
            Text(r["Kode"]), Text(r["Nama"]), (int)Number(r["NoSusut"]), Date(r["TglPosting"]), Date(r["TglBeli"]),
            Number(r["T_HargaBeli"]), Number(r["T_NilaiAset"]), Number(r["JumlahSusut"]), Number(r["Total"]), Number(r["JumlahSisa"]),
            Text(r["Jenis"]), Text(r["Merk"]), Text(r["Tipe"]), Text(r["SN"]), Text(r["Operator"]), Text(r["Kelompok"]))).ToList();
    }

    /// <summary>Perjalanan satu aset: perolehan, tiap penyusutan, lalu pelepasan.</summary>
    public async Task<AssetDepreciation?> DetailAsync(string kode, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var key = new Dictionary<string, object?> { ["kode"] = kode };
        var asset = await work.Row("""
            SELECT a.*, DATE_FORMAT(a.T_TglRef, '%Y-%m-%d') TglPerolehan, DATE_FORMAT(a.K_TglRef, '%Y-%m-%d') TglPelepasan,
                   (SELECT DATE_FORMAT(dtStartingPeriod, '%Y-%m-%d') FROM tbumum LIMIT 1) AwalPeriode
            FROM tbaset a WHERE a.Kode=@kode
            """, key);
        if (asset is null)
        {
            return null;
        }

        var acquired = Date(asset["TglPerolehan"]);
        var lines = new List<DepreciationLine>
        {
            new(acquired, $"Perolehan Aset dari {Text(asset["T_KodePemasok"])}", null, Number(asset["T_NilaiAset"]),
                acquired < Date(asset["AwalPeriode"]))
        };
        lines.AddRange((await work.Rows("""
            SELECT NoSusut, DATE_FORMAT(TglSusut, '%Y-%m-%d') Tgl, JumlahSusut, JumlahSisa, bSusutAwal
            FROM tbasetsusut WHERE KodeAset=@kode ORDER BY NoSusut
            """, key)).Select(r => new DepreciationLine(Date(r["Tgl"]), $"Penyusutan - {(int)Number(r["NoSusut"])}",
                Number(r["JumlahSusut"]), Number(r["JumlahSisa"]), Text(r["bSusutAwal"]) == "1")));
        var status = Text(asset["K_Status"]);
        if (status != "")
        {
            var note = status == "J" ? $"Dijual ke {Text(asset["K_KodePelanggan"])}" : Release(status);
            lines.Add(new(Date(asset["TglPelepasan"]), $"Pelepasan Aset: {note}", null, 0, false));
        }

        var method = Text(asset["MetodeSusut"]);
        var yearly = Text(asset["PostingSusut"]) == "T";
        var day = Text(asset["SusutPerTgl"]) == "32" ? "Akhir Bulan" : Text(asset["SusutPerTgl"]).PadLeft(2, '0');
        var names = string.Join("/", new[] { "Jenis", "Merk", "Tipe", "SN", "Operator" }.Select(c => Text(asset[c])));
        var description = method == "TP"
            ? $"{names}; Tanpa Penyusutan"
            : $"{names}; {Method(method)}; {(int)Number(asset["MasaPakai"])} thn; " +
              $"{Number(asset["PersentaseSusut"]).ToString("0.##", CultureInfo.GetCultureInfo("id-ID"))}% p.a.; " +
              $"Posting {(yearly ? "Tahunan" : "Bulanan")} per Tgl {day}" +
              (yearly ? $"/{Text(asset["SusutPerBln"]).PadLeft(2, '0')}" : "");

        return new AssetDepreciation(Text(asset["Kode"]), Text(asset["Nama"]), description, lines);
    }

    private static string Method(string code) => code == "GL" ? "Garis Lurus" : code == "ST" ? "Saldo Menurun" : "Tanpa Penyusutan";

    private static string Release(string code) => code switch
    {
        "J" => "Dijual", "R" => "Rusak", "H" => "Hilang", "K" => "Kadaluarsa", "T" => "Jatuh Tempo", _ => ""
    };

    private static string Text(object? value) => value is null or DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";

    private static decimal Number(object? value) => value is null or DBNull ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);

    private static DateTime? Date(object? value) =>
        DateTime.TryParseExact(Text(value), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;
}

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

/// <summary>Satu tingkat syarat dan bonus. Jumlah berupa teks karena diskon bisa ditulis bertingkat ("10+5").</summary>
public sealed record PromoTier(
    string SyaratJenis = "", decimal Dari = 0, decimal Sampai = 0, string Kelipatan = "0", decimal PerKelipatan = 0, string SyaratSatuan = "",
    string BonusJenis = "", string BonusValue = "", string BonusJumlah = "0", string BonusSatuan = "");

public sealed record PromoDraft(
    string Kode, DateTime TglDari, DateTime TglSampai, bool OtomatisHapus, string JenisKepada, List<string> Kepada,
    string JenisTerjual, List<string> Terjual, string Gabung, List<PromoTier> Tiers);
public sealed record StoredPromo(PromoDraft Draft, string Versi);
public sealed record PromoRow(string Kode, DateTime TglDari, DateTime TglSampai, string Kepada, string Penjualan, string Keterangan);
public sealed record PromoOption(string Kode, string Nama);
public sealed record PromoItemOption(string Kode, string Nama, string Tipe, List<string> Satuan);
public sealed record PromoChoices(
    Dictionary<string, List<PromoOption>> Kepada, Dictionary<string, List<PromoOption>> Terjual, List<PromoItemOption> Items,
    int TingkatanSatuan);

/// <summary>
/// Promo Penjualan (fInput_Promosi): aturan di tbbatasanpromosi yang dipakai tombol Promosi di faktur. Bonus berkuota, poin,
/// harga tebus, kolom diskon tambahan, field custom, dan syarat tambahan "[2]" belum didukung.
/// </summary>
public sealed class LegacyMySqlPromoWriter(string connectionString)
{
    private const string ChangedByOther = "Promo sudah diubah atau dihapus user lain. Buka ulang.";

    /// <summary>Jenis bonus yang berupa barang tertentu.</summary>
    private static readonly string[] ItemBonus = ["BRG", "JAS", "NON", "PKT", "<DISC GABUNGAN>"];
    private static readonly string[] PercentBonus = ["<DISC %>", "<+ DISC>", "<DISC +>", "<DISC FAKTUR>"];
    private static readonly string[] AmountBonus = ["<KUANTITAS>", "<HARGA SPESIAL>", "<DISC HARGA>", "<DISC JUMLAH>", "<DISC TOTAL>"];

    public async Task<List<PromoRow>> ListAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        using var stream = typeof(LegacyMySqlPromoWriter).Assembly.GetManifestResourceStream("PromoList.sql")!;
        var rows = await work.Rows(await new StreamReader(stream).ReadToEndAsync(cancellationToken));
        return rows.Select(r => new PromoRow(Text(r["Kode"]), Date(r["TglDari"]), Date(r["TglSampai"]),
            $"{Text(r["JenisKepada"])} {string.Join(", ", Values(Text(r["ValueKepada"])))}".Trim(),
            $"{Text(r["JenisTerjual"])} {string.Join(", ", Values(Text(r["ValueTerjual"])))}".Trim(), Text(r["Nama"]))).ToList();
    }

    public async Task<PromoChoices> ChoicesAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        async Task<List<PromoOption>> Options(string sql) =>
            (await work.Rows(sql)).Select(r => new PromoOption(Text(r["Kode"]), Text(r["Nama"]))).ToList();

        var recipients = new Dictionary<string, List<PromoOption>>
        {
            ["KODE PELANGGAN"] = await Options("SELECT Kode, Nama FROM tbpelanggan WHERE bNonAktif='0' ORDER BY Kode"),
            ["TIPE PELANGGAN"] = await Options("SELECT Kode, '' Nama FROM tbtipepelanggan ORDER BY Kode"),
            ["AREA PELANGGAN"] = await Options("SELECT Kode, '' Nama FROM tbareapelanggan ORDER BY Kode"),
            ["RUTE PELANGGAN"] = await Options("SELECT Kode, '' Nama FROM tbrutepelanggan ORDER BY Kode"),
            ["KODE SALESMAN"] = await Options("SELECT Kode, Nama FROM tbsalesman WHERE bNonAktif='0' ORDER BY Kode"),
            ["SYARAT BAYAR"] = await Options("SELECT Kode, '' Nama FROM tbsyaratbayar ORDER BY Kode"),
        };
        var items = (await work.Rows(
            "SELECT Kode, Nama, KodeTipeBarang, Satuan1, Satuan2, Satuan3, Satuan4 FROM tbbarang WHERE bNonAktif='0' ORDER BY Kode"))
            .Select(r => new PromoItemOption(Text(r["Kode"]), Text(r["Nama"]), Text(r["KodeTipeBarang"]),
                new[] { Text(r["Satuan1"]), Text(r["Satuan2"]), Text(r["Satuan3"]), Text(r["Satuan4"]) }.Where(u => u != "").ToList())).ToList();
        var sold = new Dictionary<string, List<PromoOption>>
        {
            ["KODE ITEM"] = items.Select(i => new PromoOption(i.Kode, i.Nama)).ToList(),
            ["NAMA ITEM"] = items.Select(i => new PromoOption(i.Nama, "")).OrderBy(o => o.Kode).ToList(),
            ["TIPE ITEM"] = await Options("SELECT Kode, '' Nama FROM tbtipebarang ORDER BY Kode"),
            ["DIVISI"] = await Options("SELECT Kode, '' Nama FROM tbdivisi ORDER BY Kode"),
            ["MERK"] = await Options("SELECT Kode, '' Nama FROM tbmerk ORDER BY Kode"),
            ["GRUP"] = await Options("SELECT Kode, '' Nama FROM tbgrup ORDER BY Kode"),
            ["PEMASOK UTAMA"] = await Options("SELECT Kode, Nama FROM tbpemasok WHERE bNonAktif='0' ORDER BY Kode"),
        };
        var levels = await work.Row("SELECT TingkatanSatuan N FROM tbumum LIMIT 1");
        return new PromoChoices(recipients, sold, items, (int)Number(levels!["N"]));
    }

    public async Task<StoredPromo> LoadAsync(string kode, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, kode, cancellationToken);
        var row = await ReadEditableAsync(work, kode);
        return new StoredPromo(Draft(row), Version(row));
    }

    public Task SaveAsync(PromoDraft draft, string userId, string workstation, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, null, null, userId, workstation, cancellationToken);

    public Task UpdateAsync(string oldKode, PromoDraft draft, string versi, string userId, string workstation,
        CancellationToken cancellationToken = default) => WriteAsync(draft, oldKode, versi, userId, workstation, cancellationToken);

    public async Task DeleteAsync(string kode, string versi, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, kode, cancellationToken);
        var row = await ReadEditableAsync(work, kode);
        Require(Version(row) == versi, ChangedByOther);
        var log = string.Join('|', kode, Text(row["JenisKepada"]), Text(row["ValueKepada"]), Text(row["JenisTerjual"]), Text(row["ValueTerjual"]));
        await work.Run("DELETE FROM tbbatasanpromosi WHERE Kode=@kode", new() { ["kode"] = kode });
        await LogAsync(work, userId, workstation, "HAPUS", kode, Cut(log), "");
        await work.CommitAsync();
    }

    private async Task WriteAsync(PromoDraft draft, string? oldKode, string? versi, string userId, string workstation,
        CancellationToken cancellationToken)
    {
        try
        {
            await using var work = await Work.OpenAsync(connectionString, draft.Kode, cancellationToken);
            await RunAsync(work, draft, oldKode, versi, userId, workstation);
            await work.CommitAsync();
        }
        catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            throw new PurchaseRejectedException("Kode ini sudah digunakan.");
        }
    }

    private static async Task RunAsync(Work work, PromoDraft draft, string? oldKode, string? versi, string userId, string workstation)
    {
        var kode = draft.Kode;
        var edit = oldKode is not null;
        Require(kode.Length is > 0 and <= 96, "Kode belum diisi (paling panjang 96 huruf).");
        Require(!kode.Contains("[2]"), "Syarat tambahan \"[2]\" belum didukung; buat lewat TokoPro lama.");
        Require(draft.Terjual.Count > 0, "\"untuk Penjualan\" belum diisi.");
        Require(draft.JenisKepada != "", "Kepada belum diisi.");
        Require(draft.JenisTerjual != "", "Jenis Penjualan belum diisi.");
        Require(draft.Tiers.Count is > 0 and <= 5 && draft.Tiers[0].BonusJenis != "", "Jenis Bonus belum diisi.");
        Require(draft.Kepada.Count > 0, "\"kepada\" belum diisi.");
        Require(draft.Kepada.Concat(draft.Terjual).All(v => !v.Contains(';')), "Pilihan tidak boleh memakai tanda titik koma.");
        Require(draft.Gabung is "0" or "1" or "2" or "3" or "4" or "5" or "6" or "7", "Pilihan kolektif tidak dikenal.");

        var sql = new List<string> { "TglDari=@dari", "TglSampai=@sampai", "bOtomatisHapus=@hapus", "JenisKepada=@jenisKepada",
            "ValueKepada=@kepada", "JenisTerjual=@jenisTerjual", "ValueTerjual=@terjual", "bGabung=@gabung" };
        var values = new Dictionary<string, object?>
        {
            ["kode"] = kode, ["lama"] = oldKode ?? kode, ["dari"] = draft.TglDari.Date, ["sampai"] = draft.TglSampai.Date,
            ["hapus"] = draft.OtomatisHapus ? "1" : "0", ["jenisKepada"] = draft.JenisKepada, ["kepada"] = Stored(draft.Kepada),
            ["jenisTerjual"] = draft.JenisTerjual, ["terjual"] = Stored(draft.Terjual), ["gabung"] = draft.Gabung,
        };

        for (var n = 1; n <= 5; n++)
        {
            var tier = n <= draft.Tiers.Count ? draft.Tiers[n - 1] : new PromoTier();
            var type = tier.BonusJenis;
            Require(type == "" || ItemBonus.Contains(type) || PercentBonus.Contains(type) || AmountBonus.Contains(type),
                $"Jenis bonus {type} belum didukung.");
            Require(tier.SyaratJenis is "" or "KUANTITAS" or "JUMLAH" or "TOTAL NET", "Jenis syarat tidak dikenal.");
            Require(tier.Kelipatan is "" or "0" or "1" or "2", "Pilihan kelipatan tidak dikenal.");
            var multiple = tier.Kelipatan == "" ? "0" : tier.Kelipatan;
            Require(tier.SyaratJenis == "" || tier.Dari != 0, "Minimal dari 1 (satu).");
            Require(multiple != "1" || tier.PerKelipatan != 0, "Tidak boleh Per Kelipatan 0 (nol).");

            var item = ItemBonus.Contains(type) ? tier.BonusValue : "";
            if (item != "")
            {
                var found = await work.Row("SELECT bSerialNumber, KodeTipeBarang FROM tbbarang WHERE Kode=@k", new() { ["k"] = item })
                    ?? throw new PurchaseRejectedException($"Barang '{item}' tidak ditemukan.");
                Require(!Flag(found["bSerialNumber"]) || Text(found["KodeTipeBarang"]) == "NON",
                    "Tidak dapat menggunakan barang ber-Serial Number sebagai bonus.");
            }

            var amount = tier.BonusJumlah.Trim();
            if (!PercentBonus.Contains(type))
            {
                Require(amount == "" || decimal.TryParse(amount, NumberStyles.Number, CultureInfo.InvariantCulture, out _), "Jumlah bonus harus angka.");
                amount = Plain(amount == "" ? 0 : decimal.Parse(amount, CultureInfo.InvariantCulture));
            }
            Require(amount.Length <= 100, "Jumlah bonus terlalu panjang.");

            // Kotak yang tersembunyi di desktop disimpan kosong.
            var unit = ItemBonus.Contains(type) || type is "<KUANTITAS>" or "<HARGA SPESIAL>" or "<DISC HARGA>" ? tier.BonusSatuan : "";
            var conditionUnit = tier.SyaratJenis == "KUANTITAS" || (tier.SyaratJenis == "JUMLAH" && multiple == "2") ? tier.SyaratSatuan : "";
            foreach (var (column, value) in new (string, object)[]
            {
                ($"Bonus{n}_Jenis", type), ($"Bonus{n}_Value", item), ($"Bonus{n}_Jumlah", amount), ($"Bonus{n}_Satuan", unit),
                ($"Syarat{n}_Jenis", tier.SyaratJenis), ($"Syarat{n}_Dari", tier.Dari), ($"Syarat{n}_Sampai", tier.Sampai),
                ($"Syarat{n}_bKelipatan", multiple), ($"Syarat{n}_PerKelipatan", multiple == "0" ? 0m : tier.PerKelipatan),
                ($"Syarat{n}_Satuan", conditionUnit), ($"Jatah{n}_Value", 0m), ($"Jatah{n}_Satuan", ""),
            })
            {
                sql.Add($"{column}=@{column}");
                values[column] = value;
            }
        }

        var log = Cut(string.Join('|', kode, draft.JenisKepada, string.Join("; ", draft.Kepada), draft.JenisTerjual, string.Join("; ", draft.Terjual)));
        var beforeLog = "";
        if (edit)
        {
            var row = await ReadEditableAsync(work, oldKode!);
            Require(Version(row) == versi, ChangedByOther);
            var old = Draft(row);
            beforeLog = Cut(string.Join('|', oldKode, old.JenisKepada, string.Join("; ", old.Kepada), old.JenisTerjual, string.Join("; ", old.Terjual)));
            if (!kode.Equals(oldKode, StringComparison.OrdinalIgnoreCase))
            {
                Require(await work.Row("SELECT Kode FROM tbbatasanpromosi WHERE Kode=@kode", values) is null, "Kode ini sudah digunakan.");
            }
            await work.Run("UPDATE tbfakturjual_item SET KodePromo=@kode WHERE KodePromo=@lama", values);
        }
        else
        {
            Require(await work.Row("SELECT Kode FROM tbbatasanpromosi WHERE Kode=@kode", values) is null, "Kode ini sudah digunakan.");
            await work.Run("INSERT INTO tbbatasanpromosi (Kode) VALUES (@kode)", values);
        }

        await work.Run($"UPDATE tbbatasanpromosi SET Kode=@kode, {string.Join(", ", sql)} WHERE Kode=@lama", values);
        await LogAsync(work, userId, workstation, edit ? "UBAH" : "BARU", kode, edit ? beforeLog : log, edit ? log : "");
    }

    private static async Task<Dictionary<string, object>> ReadEditableAsync(Work work, string kode)
    {
        var row = await work.Row("SELECT * FROM tbbatasanpromosi WHERE Kode=@kode FOR UPDATE", new() { ["kode"] = kode })
            ?? throw new PurchaseRejectedException("Promo tidak ditemukan.");
        var second = await work.Row("SELECT Kode FROM tbbatasanpromosi WHERE Kode=CONCAT(@kode,' [2]')", new() { ["kode"] = kode });
        var supported = second is null && !kode.Contains("[2]")
            && Enumerable.Range(1, 5).All(n =>
            {
                var type = Text(row[$"Bonus{n}_Jenis"]);
                return (type == "" || ItemBonus.Contains(type) || PercentBonus.Contains(type) || AmountBonus.Contains(type))
                    && Number(row[$"Jatah{n}_Value"]) == 0 && Number(row[$"Bonus{n}_HargaTebus"]) == 0;
            })
            && !Text(row["JenisKepada"]).StartsWith("CUSTOM") && !Text(row["JenisTerjual"]).StartsWith("CUSTOM");
        Require(supported, "Promo ini memakai fitur yang belum didukung; ubah atau hapus lewat TokoPro lama.");
        return row;
    }

    private static decimal Trimmed(object value) => Number(value) / 1.0000000000000000000000000000m;

    private static PromoDraft Draft(Dictionary<string, object> row) => new(
        Text(row["Kode"]), Date(row["TglDari"]), Date(row["TglSampai"]), Flag(row["bOtomatisHapus"]), Text(row["JenisKepada"]),
        Values(Text(row["ValueKepada"])), Text(row["JenisTerjual"]), Values(Text(row["ValueTerjual"])), Text(row["bGabung"]),
        Enumerable.Range(1, 5).Select(n => new PromoTier(
            Text(row[$"Syarat{n}_Jenis"]), Trimmed(row[$"Syarat{n}_Dari"]), Trimmed(row[$"Syarat{n}_Sampai"]), Text(row[$"Syarat{n}_bKelipatan"]),
            Trimmed(row[$"Syarat{n}_PerKelipatan"]), Text(row[$"Syarat{n}_Satuan"]), Text(row[$"Bonus{n}_Jenis"]), Text(row[$"Bonus{n}_Value"]),
            Text(row[$"Bonus{n}_Jumlah"]), Text(row[$"Bonus{n}_Satuan"]))).ToList());

    // Tersimpan sebagai "; A; B;".
    private static List<string> Values(string stored) =>
        stored.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
    private static string Stored(List<string> values) => $"; {string.Join("; ", values)};";

    private static string Version(Dictionary<string, object> row) => Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(
        string.Join('\u001f', row.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => Text(p.Value))))));

    private static Task LogAsync(Work work, string userId, string workstation, string type, string kode, string before, string after) =>
        work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, 'Promosi Penjualan', @nomor, @tipe, CURDATE(), CURTIME(), @awal, @akhir)
            """,
            new() { ["user"] = userId, ["komputer"] = workstation, ["nomor"] = kode, ["tipe"] = type, ["awal"] = before, ["akhir"] = after });

    private static string Cut(string text) => text.Length <= 255 ? text : text[..255];
    private static string Plain(decimal value) => value.ToString("0.########", CultureInfo.InvariantCulture);
    private static string Text(object value) => value is DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    private static decimal Number(object value) => value is DBNull || Text(value) == "" ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
    private static DateTime Date(object value) => value is DBNull ? DateTime.Today : Convert.ToDateTime(value, CultureInfo.InvariantCulture).Date;
    private static bool Flag(object value) => Text(value) is "1" or "True";

    private static void Require(bool ok, string message)
    {
        if (!ok) throw new PurchaseRejectedException(message);
    }
}

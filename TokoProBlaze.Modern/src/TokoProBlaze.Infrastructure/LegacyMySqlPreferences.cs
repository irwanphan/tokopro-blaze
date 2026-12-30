using System.Security.Cryptography;
using System.Text;

namespace TokoProBlaze.Infrastructure;

/// <summary>Kolom: 0 kiri, 1 kanan, 2 akun default (Grup, Tipe Pelanggan, Pemasok).</summary>
public sealed record PostingField(string Kolom, string Label, int Bagian);
public sealed record AccountChoice(string Kode, string Nama);
public sealed record PostingSettings(List<PostingField> Fields, Dictionary<string, string> Values, List<AccountChoice> Accounts, string Versi);
public sealed record PostingDraft(Dictionary<string, string> Values, string Versi);
public sealed record SettingChoice(string Kode, string Nama);
/// <summary>Pilihan null berarti isian teks bebas.</summary>
public sealed record SettingField(string Kunci, string Label, string Grup, int Maks, string? Contoh, List<SettingChoice>? Pilihan);
public sealed record DefaultSettings(List<SettingField> Fields, Dictionary<string, string> Values, string Versi);

/// <summary>
/// Preferensi tab Posting GL dan Setting Default, meniru frmPreferensi.vb, lihat docs/preferensi.md. Hanya isian yang berubah yang ditulis;
/// setelan lain di tbumum dibiarkan.
/// </summary>
public sealed class LegacyMySqlPreferences(string connectionString)
{
    private static readonly List<PostingField> Fields =
    [
        new("KodeAkunHPP", "Harga Pokok Penjualan", 0),
        new("KodeAkunBarangKonsinyasiKePelanggan", "Barang Konsinyasi ke Pelanggan", 0),
        new("KodeAkunBarangKonsinyasiDariPemasok", "Barang Konsinyasi dari Pemasok", 0),
        new("KodeAkunPurchaseOnShipping", "Purchase On Shipping", 0),
        new("KodeAkunPiutangTemp", "Piutang Temp", 0),
        new("KodeAkunHutangTemp", "Hutang Temp", 0),
        new("KodeAkunPendapatanTemp", "Pendapatan Temp", 0),
        new("KodeAkunPendapatanKirim", "Pendapatan Kirim", 0),
        new("KodeAkunBiayaKirim", "Biaya Kirim", 0),
        new("KodeAkunDiskonPenjualan", "Diskon Penjualan", 0),
        new("KodeAkunDiskonPembelian", "Diskon Pembelian Konsinyasi", 0),
        new("KodeAkunDiskonLunasPiutang", "Diskon Pelunasan Piutang", 0),
        new("KodeAkunDiskonLunasHutang", "Diskon Pelunasan Hutang", 0),
        new("KodeAkunDPPelanggan", "Down Payment Pelanggan", 0),
        new("KodeAkunDPPemasok", "Down Payment Pemasok", 0),
        new("KodeAkunOverpayPelanggan", "Overpay Pelanggan", 0),
        new("KodeAkunOverpayPemasok", "Overpay Pemasok", 0),
        new("KodeAkunCN", "Credit Note", 0),
        new("KodeAkunDN", "Debet Note", 0),
        new("KodeAkunBG", "Giro Cek", 0),
        new("KodeAkunHutangBG", "Hutang Giro", 0),
        new("KodeAkunPendapatanServis", "Pendapatan Servis", 0),
        new("KodeAkunPendapatanParts", "Pendapatan Parts", 0),
        new("KodeAkunBiayaServis", "Biaya Servis", 1),
        new("KodeAkunPendapatanVisitServis", "Pendapatan Visit Servis", 1),
        new("KodeAkunHutangBiayaAssembling", "Hutang Assembling", 1),
        new("KodeAkunPPNDipungutBendaharawan", "PPN Dipungut Bendaharawan", 1),
        new("KodeAkunPPNDibebaskan", "PPN Dibebaskan", 1),
        new("KodeAkunPoinTukarBarang", "Poin Tukar Barang", 1),
        new("KodeAkunHistoricalBalance", "Historical Balance", 1),
        new("KodeAkunLRKurs", "LR Kurs", 1),
        new("KodeAkunLRPembulatan", "LR Pembulatan", 1),
        new("KodeAkunLabaBerjalan", "Laba Tahun Berjalan", 1),
        new("KodeAkunInventori", "Inventori", 2),
        new("KodeAkunPenjualan", "Penjualan", 2),
        new("KodeAkunReturItem", "Retur Penjualan", 2),
        new("KodeAkunDiskonItem", "Diskon Penjualan", 2),
        new("KodeAkunPiutang", "Piutang Usaha", 2),
        new("KodeAkunHutang", "Hutang Usaha", 2),
    ];

    public async Task<PostingSettings> LoadPostingAsync(string actorId, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        await RequireRightAsync(work, actorId);
        var values = await ValuesAsync(work, "");
        var accounts = await work.Rows("SELECT Kode, Nama FROM tbakun WHERE bMaster='0' ORDER BY Kode");
        return new PostingSettings(Fields, values,
            accounts.Select(r => new AccountChoice(Text(r["Kode"]), Text(r["Nama"]))).ToList(), Version(values));
    }

    public async Task SavePostingAsync(PostingDraft draft, string actorId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        await RequireRightAsync(work, actorId);
        var current = await ValuesAsync(work, " FOR UPDATE");
        Require(Version(current) == draft.Versi, "Preferensi sudah diubah user lain. Buka ulang.");

        var changed = new Dictionary<string, string>();
        foreach (var field in Fields)
        {
            if (!draft.Values.TryGetValue(field.Kolom, out var code) || code == current[field.Kolom]) continue;
            Require(code.Length > 0, $"Akun {field.Label} tidak boleh dikosongkan.");
            var account = await work.Row("SELECT Kode FROM tbakun WHERE Kode=@kode AND bMaster='0'", new() { ["kode"] = code });
            Require(account is not null, $"Akun {field.Label} ({code}) tidak ditemukan atau akun induk.");
            changed[field.Kolom] = Text(account!["Kode"]);
        }

        // Nama kolom berasal dari Fields, bukan dari kiriman.
        foreach (var (column, code) in changed)
        {
            await work.Run($"UPDATE tbumum SET {column}=@kode", new() { ["kode"] = code });
        }

        // Penanda akun giro, lebih bayar, dan uang muka disusun ulang setiap simpan, seperti desktop.
        await work.Run("UPDATE tbakun SET bGiro='0', bOverpay='0', bDownPayment='0'");
        await work.Run("UPDATE tbakun a, tbumum u SET a.bGiro='1' WHERE a.Kode=u.KodeAkunBG");
        await work.Run("UPDATE tbakun a, tbumum u SET a.bOverpay='1' WHERE a.Kode IN (u.KodeAkunOverpayPelanggan, u.KodeAkunOverpayPemasok)");
        await work.Run("UPDATE tbakun a, tbumum u SET a.bDownPayment='1' WHERE a.Kode IN (u.KodeAkunDPPelanggan, u.KodeAkunDPPemasok)");

        await LogAsync(work, actorId, workstation);
        await work.CommitAsync();
    }

    // Disimpan di dalam tbumum.SettingLain ("|Kunci=nilai|"), bukan di kolom sendiri.
    private static readonly string[] OtherSettings = ["FormatItemSJ", "TipeKirimFJ", "TipeKirimFB"];

    public async Task<DefaultSettings> LoadDefaultsAsync(string actorId, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        await RequireRightAsync(work, actorId);
        var fields = await DefaultFieldsAsync(work);
        var values = await DefaultValuesAsync(work, fields, "");
        return new DefaultSettings(fields, values, Version(fields, values));
    }

    public async Task SaveDefaultsAsync(PostingDraft draft, string actorId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        await RequireRightAsync(work, actorId);
        var fields = await DefaultFieldsAsync(work);
        var current = await DefaultValuesAsync(work, fields, " FOR UPDATE");
        Require(Version(fields, current) == draft.Versi, "Preferensi sudah diubah user lain. Buka ulang.");

        var changed = new List<(SettingField Field, string Value)>();
        foreach (var field in fields)
        {
            // Tidak di-trim: pemisah satuan boleh berupa spasi.
            if (!draft.Values.TryGetValue(field.Kunci, out var value) || value is null || value == current[field.Kunci]) continue;
            Require(value.Length <= field.Maks, $"{field.Label} paling panjang {field.Maks} karakter.");
            Require(field.Pilihan is null || field.Pilihan.Any(c => c.Kode == value), $"Pilihan {field.Label} tidak dikenal.");
            Require(field.Kunci is not ("CurFormatString" or "QtyFormatString" or "PemisahDecimal") || value.Trim().Length > 0,
                $"{field.Label} harus diisi.");
            changed.Add((field, value));
        }

        foreach (var (field, value) in changed)
        {
            if (field.Kunci == "TingkatanSatuan" && int.Parse(value) is var levels && levels < 4)
            {
                var used = await work.Row($"SELECT Kode FROM tbbarang WHERE Satuan{levels + 1}<>'' LIMIT 1");
                Require(used is null, $"Tidak dapat menyimpan Tingkatan Satuan, sudah ada barang yang menggunakan Satuan {levels + 1}.");
            }

            if (OtherSettings.Contains(field.Kunci))
            {
                Require(!value.Contains('|'), $"{field.Label} tidak boleh memakai tanda |.");
                var row = await work.Row("SELECT SettingLain FROM tbumum");
                await work.Run("UPDATE tbumum SET SettingLain=@nilai",
                    new() { ["nilai"] = SetOther(Text(row!["SettingLain"]), field.Kunci, value) });
            }
            else
            {
                await work.Run($"UPDATE tbumum SET {field.Kunci}=@nilai", new() { ["nilai"] = value });
            }
        }

        await LogAsync(work, actorId, workstation);
        await work.CommitAsync();
    }

    private static async Task<List<SettingField>> DefaultFieldsAsync(Work work)
    {
        async Task<List<SettingChoice>> Choices(string sql) =>
            (await work.Rows(sql)).Select(r => new SettingChoice(Text(r["Kode"]), Text(r["Nama"]))).ToList();

        var currencies = await Choices("SELECT Kode, Kode AS Nama FROM tbmu ORDER BY Kode");
        var warehouses = await Choices("SELECT Kode, Kode AS Nama FROM tbgudang WHERE bNonAktif='0' ORDER BY Kode");
        var taxIn = await Choices("SELECT Kode, Nama FROM tbtipepajakmasukan ORDER BY Kode");
        var taxOut = await Choices("SELECT Kode, Nama FROM tbtipepajakkeluaran ORDER BY Kode");
        List<SettingChoice> levels = [new("1", "1"), new("2", "2"), new("3", "3"), new("4", "4")];
        List<SettingChoice> Shipping(string withInvoice, string later, string already) =>
            [new("I", withInvoice), new("L", later), new("A", already), new("N", "- Tidak digunakan -")];

        return
        [
            new("KodeMU", "Mata Uang default", "Currency", 100, null, currencies),
            new("CurFormatString", "Format Currency", "Currency", 255, null, null),
            new("KodeGudang", "Gudang Default", "Pergudangan", 100, null, warehouses),
            new("GudangBeli", "Gudang Pembelian", "Pergudangan", 100, null, warehouses),
            new("QtyFormatString", "Format Kuantitas", "Pergudangan", 255, null, null),
            new("PemisahSatuan", "Pemisah Satuan", "Pergudangan", 15, null, null),
            new("PemisahDecimal", "Pemisah Decimal", "Pergudangan", 15, null, null),
            new("TingkatanSatuan", "Tingkatan Satuan", "Pergudangan", 1, null, levels),
            new("DefaultTipePajakMasukan", "Tipe Pajak Masukan", "Perpajakan", 100, null, taxIn),
            new("DefaultTipePajakKeluaran", "Tipe Pajak Keluaran", "Perpajakan", 100, null, taxOut),
            new("FormatKodeBarang", "Kode Barang", "Pengkodean", 255, "[TIPE][DIVISI][MERK][GRUP][PEMASOKUTAMA][Nx]", null),
            new("FormatKodePelanggan", "Kode Pelanggan", "Pengkodean", 255,
                "[TIPEPELANGGAN][AREAPELANGGAN][RUTEPELANGGAN][KODEHARGA][SALESMAN][KOLEKTOR][MU][Nx]", null),
            new("FormatItemSJ", "Item impor Surat Jalan", "Pengkodean", 255, "[KODEBARANG] - [NAMABARANG] [UKURAN]", null),
            new("TipeKirimFJ", "Faktur Penjualan", "Tipe Kirim", 1, null,
                Shipping("Delivery /w Invoice", "Delivery Later", "Already Deliver")),
            new("TipeKirimFB", "Faktur Pembelian", "Tipe Kirim", 1, null,
                Shipping("Received /w Invoice", "Receive Later", "Already Received")),
        ];
    }

    private static async Task<Dictionary<string, string>> DefaultValuesAsync(Work work, List<SettingField> fields, string suffix)
    {
        var columns = fields.Select(f => f.Kunci).Where(k => !OtherSettings.Contains(k));
        var row = await work.Row($"SELECT {string.Join(", ", columns)}, SettingLain FROM tbumum{suffix}");
        Require(row is not null, "Data perusahaan (tbumum) kosong.");
        var other = Text(row!["SettingLain"]).Split('|');
        return fields.ToDictionary(f => f.Kunci, f => OtherSettings.Contains(f.Kunci)
            ? other.FirstOrDefault(p => p.StartsWith(f.Kunci + "=", StringComparison.Ordinal))?[(f.Kunci.Length + 1)..] ?? ""
            : Text(row[f.Kunci]));
    }

    /// <summary>Mengganti satu "Kunci=nilai" tanpa menyentuh bagian lain.</summary>
    private static string SetOther(string settings, string key, string value)
    {
        var parts = settings.Split('|').ToList();
        var found = false;
        for (var i = 0; i < parts.Count; i++)
        {
            if (!parts[i].StartsWith(key + "=", StringComparison.Ordinal)) continue;
            parts[i] = key + "=" + value;
            found = true;
        }

        var result = string.Join("|", parts);
        return found ? result : result.TrimEnd('|') + (result.Length == 0 ? "" : "|") + $"{key}={value}|";
    }

    private static string Version(List<SettingField> fields, Dictionary<string, string> values) => Convert.ToHexString(
        SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\u001f", fields.Select(f => values[f.Kunci])))))[..24];

    private static Task LogAsync(Work work, string actorId, string workstation) => work.Run("""
        INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
        VALUES (@user, @komputer, 'Preferensi', '', 'PERSIAPAN', CURDATE(), CURTIME(), '', '')
        """, new() { ["user"] = actorId, ["komputer"] = workstation });

    private static async Task<Dictionary<string, string>> ValuesAsync(Work work, string suffix)
    {
        var row = await work.Row($"SELECT {string.Join(", ", Fields.Select(f => f.Kolom))} FROM tbumum{suffix}");
        Require(row is not null, "Data perusahaan (tbumum) kosong.");
        return Fields.ToDictionary(f => f.Kolom, f => Text(row![f.Kolom]));
    }

    private static async Task RequireRightAsync(Work work, string actorId)
    {
        var actor = await work.Row("SELECT HakAkses FROM tbuser WHERE IDUser=@cari", new() { ["cari"] = actorId });
        Require(actor is not null && Text(actor["HakAkses"]).Contains("|PREFER|", StringComparison.OrdinalIgnoreCase),
            "User ini tidak berhak membuka Preferensi.");
    }

    private static string Version(Dictionary<string, string> values) => Convert.ToHexString(SHA256.HashData(
        Encoding.UTF8.GetBytes(string.Join("\u001f", Fields.Select(f => values[f.Kolom])))))[..24];

    private static string Text(object? value) => value is null or DBNull ? "" : Convert.ToString(value) ?? "";

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new PurchaseRejectedException(message);
    }
}

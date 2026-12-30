using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace TokoProBlaze.Infrastructure;

/// <summary>Kolom: 0 kiri, 1 kanan, 2 akun default (Grup, Tipe Pelanggan, Pemasok).</summary>
public sealed record PostingField(string Kolom, string Label, int Bagian);
public sealed record AccountChoice(string Kode, string Nama);
public sealed record PostingSettings(List<PostingField> Fields, Dictionary<string, string> Values, List<AccountChoice> Accounts, string Versi);
public sealed record PostingDraft(Dictionary<string, string> Values, string Versi);
public sealed record SettingChoice(string Kode, string Nama);
/// <summary>Kolom sendiri di tbumum, pasangan "|Kunci=nilai|" atau penanda "|Kunci|" di tbumum.SettingLain.</summary>
public enum SettingStorage { Column, Pair, Flag }
/// <summary>Jenis: teks, angka, pilih, atau centang. Terkunci berarti hanya ditampilkan.</summary>
public sealed record SettingField(string Kunci, string Label, string Grup, string Jenis = "teks", int Maks = 1, string? Contoh = null,
    List<SettingChoice>? Pilihan = null, SettingStorage Simpan = SettingStorage.Column, bool Terkunci = false);
public sealed record DefaultSettings(List<SettingField> Fields, Dictionary<string, string> Values, string Versi);

/// <summary>
/// Preferensi tab Posting GL, Setting Default, Kontrol, dan Fitur (hanya lihat), meniru frmPreferensi.vb, lihat docs/preferensi.md. Hanya isian yang berubah yang ditulis;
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

    public async Task<DefaultSettings> LoadPageAsync(string page, string actorId, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        await RequireRightAsync(work, actorId);
        var fields = await FieldsAsync(work, page);
        var values = await PageValuesAsync(work, fields, "");
        return new DefaultSettings(fields, values, Version(fields, values));
    }

    public async Task SavePageAsync(string page, PostingDraft draft, string actorId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        await RequireRightAsync(work, actorId);
        var fields = await FieldsAsync(work, page);
        var current = await PageValuesAsync(work, fields, " FOR UPDATE");
        Require(Version(fields, current) == draft.Versi, "Preferensi sudah diubah user lain. Buka ulang.");

        var changed = new List<(SettingField Field, string Value)>();
        foreach (var field in fields)
        {
            // Tidak di-trim: pemisah satuan boleh berupa spasi.
            if (!draft.Values.TryGetValue(field.Kunci, out var value) || value is null || value == current[field.Kunci]) continue;
            Require(!field.Terkunci, $"{field.Label} hanya bisa diubah dari TokoPro desktop.");
            switch (field.Jenis)
            {
                case "centang":
                    Require(value is "0" or "1", $"{field.Label} harus dicentang atau tidak.");
                    break;
                case "angka":
                    Require(decimal.TryParse(value.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number)
                        && number <= 1000, $"{field.Label} harus angka 0 sampai 1000.");
                    value = number.ToString(CultureInfo.InvariantCulture);
                    break;
                case "pilih":
                    Require(field.Pilihan!.Any(c => c.Kode == value), $"Pilihan {field.Label} tidak dikenal.");
                    break;
                default:
                    Require(value.Length <= field.Maks, $"{field.Label} paling panjang {field.Maks} karakter.");
                    Require(field.Kunci is not ("CurFormatString" or "QtyFormatString" or "PemisahDecimal") || value.Trim().Length > 0,
                        $"{field.Label} harus diisi.");
                    break;
            }

            changed.Add((field, value));
        }

        foreach (var (field, value) in changed)
        {
            if (field.Kunci == "TingkatanSatuan" && int.Parse(value) is var levels && levels < 4)
            {
                var used = await work.Row($"SELECT Kode FROM tbbarang WHERE Satuan{levels + 1}<>'' LIMIT 1");
                Require(used is null, $"Tidak dapat menyimpan Tingkatan Satuan, sudah ada barang yang menggunakan Satuan {levels + 1}.");
            }

            if (field.Simpan == SettingStorage.Column)
            {
                await work.Run($"UPDATE tbumum SET {field.Kunci}=@nilai", new() { ["nilai"] = value });
                continue;
            }

            Require(!value.Contains('|'), $"{field.Label} tidak boleh memakai tanda |.");
            var settings = Text((await work.Row("SELECT SettingLain FROM tbumum"))!["SettingLain"]);
            settings = field.Simpan == SettingStorage.Flag
                ? SetFlag(settings, field.Kunci, value == "1")
                : SetPair(settings, field.Kunci, value);
            await work.Run("UPDATE tbumum SET SettingLain=@nilai", new() { ["nilai"] = settings });
        }

        await LogAsync(work, actorId, workstation);
        await work.CommitAsync();
    }

    private static async Task<List<SettingField>> FieldsAsync(Work work, string page)
    {
        if (page == "controls") return Controls();
        if (page == "features") return Features();
        Require(page == "defaults", "Halaman preferensi tidak dikenal.");

        async Task<List<SettingChoice>> Choices(string sql) =>
            (await work.Rows(sql)).Select(r => new SettingChoice(Text(r["Kode"]), Text(r["Nama"]))).ToList();

        var currencies = await Choices("SELECT Kode, Kode AS Nama FROM tbmu ORDER BY Kode");
        var warehouses = await Choices("SELECT Kode, Kode AS Nama FROM tbgudang WHERE bNonAktif='0' ORDER BY Kode");
        var taxIn = await Choices("SELECT Kode, Nama FROM tbtipepajakmasukan ORDER BY Kode");
        var taxOut = await Choices("SELECT Kode, Nama FROM tbtipepajakkeluaran ORDER BY Kode");

        static SettingField Pick(string key, string label, string group, List<SettingChoice> choices,
            SettingStorage storage = SettingStorage.Column) => new(key, label, group, "pilih", Pilihan: choices, Simpan: storage);
        static SettingField Box(string key, string label, string group, int max, string? example = null,
            SettingStorage storage = SettingStorage.Column) => new(key, label, group, Maks: max, Contoh: example, Simpan: storage);

        return
        [
            Pick("KodeMU", "Mata Uang default", "Currency", currencies),
            Box("CurFormatString", "Format Currency", "Currency", 255),
            Pick("KodeGudang", "Gudang Default", "Pergudangan", warehouses),
            Pick("GudangBeli", "Gudang Pembelian", "Pergudangan", warehouses),
            Box("QtyFormatString", "Format Kuantitas", "Pergudangan", 255),
            Box("PemisahSatuan", "Pemisah Satuan", "Pergudangan", 15),
            Box("PemisahDecimal", "Pemisah Decimal", "Pergudangan", 15),
            Pick("TingkatanSatuan", "Tingkatan Satuan", "Pergudangan", Numbered("1", "2", "3", "4")),
            Pick("DefaultTipePajakMasukan", "Tipe Pajak Masukan", "Perpajakan", taxIn),
            Pick("DefaultTipePajakKeluaran", "Tipe Pajak Keluaran", "Perpajakan", taxOut),
            Box("FormatKodeBarang", "Kode Barang", "Pengkodean", 255, "[TIPE][DIVISI][MERK][GRUP][PEMASOKUTAMA][Nx]"),
            Box("FormatKodePelanggan", "Kode Pelanggan", "Pengkodean", 255,
                "[TIPEPELANGGAN][AREAPELANGGAN][RUTEPELANGGAN][KODEHARGA][SALESMAN][KOLEKTOR][MU][Nx]"),
            Box("FormatItemSJ", "Item impor Surat Jalan", "Pengkodean", 255, "[KODEBARANG] - [NAMABARANG] [UKURAN]", SettingStorage.Pair),
            Pick("TipeKirimFJ", "Faktur Penjualan", "Tipe Kirim",
                Shipping("Delivery /w Invoice", "Delivery Later", "Already Deliver"), SettingStorage.Pair),
            Pick("TipeKirimFB", "Faktur Pembelian", "Tipe Kirim",
                Shipping("Received /w Invoice", "Receive Later", "Already Received"), SettingStorage.Pair),
        ];
    }

    private static List<SettingChoice> Numbered(params string[] names) =>
        names.Select((name, i) => new SettingChoice((i + 1).ToString(CultureInfo.InvariantCulture), name)).ToList();

    private static List<SettingChoice> Shipping(string withInvoice, string later, string already) =>
        [new("I", withInvoice), new("L", later), new("A", already), new("N", "- Tidak digunakan -")];

    /// <summary>Hanya setelan yang dibaca TokoProBlaze; yang terkunci membuat Blaze menolak transaksi terkait bila aktif.</summary>
    private static List<SettingField> Controls()
    {
        var onProblem = Numbered("lanjutkan dgn konfirmasi", "lanjutkan dgn password", "lanjutkan tanpa konfirmasi", "tidak dapat melanjutkan");
        static SettingField Check(string key, string label, string group = "Lainnya", bool locked = false,
            SettingStorage storage = SettingStorage.Flag) => new(key, label, group, "centang", Simpan: storage, Terkunci: locked);
        static SettingField Locked(string key, string label) => Check(key, label, "Belum didukung TokoProBlaze", true);

        return
        [
            new("iTransaksi_SaatCekStok", "Cek ketersediaan pada waktu", "Kontrol Transaksi", "pilih",
                Pilihan: Numbered("input", "simpan", "input & simpan")),
            Check("ProteksiPJ", "Perhitungkan Pesanan Penjualan belum diproses", "Kontrol Transaksi"),
            new("iTransaksi_BilaOverlimitPiutang", "Bila piutang overlimit", "Kontrol Transaksi", "pilih", Pilihan: onProblem),
            Check("bOverlimitCekBG", "Perhitungkan Giro Cek belum cair", "Kontrol Transaksi", storage: SettingStorage.Column),
            new("BilaOverduePiutang", "Bila piutang jatuh tempo", "Kontrol Transaksi", "pilih", Pilihan: onProblem, Simpan: SettingStorage.Pair),
            new("MarginBased", "Default Margin min berdasarkan", "Khusus Penjualan", "pilih",
                Pilihan: Numbered("Hrg Beli", "Hrg Beli (Disc)", "HPP+FBK (Avg)", "Terakhir Beli Net", "Terakhir Beli (FBK)", "Harga Jual"),
                Simpan: SettingStorage.Pair),
            new("MarginMinimal", "Margin min (%)", "Khusus Penjualan", "angka"),
            Check("bJual_HarusInputSalesman", "Harus input salesman", "Khusus Penjualan", storage: SettingStorage.Column),
            Check("PenjualanHarusAdaNPWPNIK", "[Penjualan]: Pelanggan harus punya NPWP / NIK"),
            Check("REQALAMATPELANGGAN", "[Pelanggan]: Harus isi alamat lengkap dan telepon pelanggan"),
            Check("PelunasanSebelumTglFormFaktur", "[Pelunasan]: Bisa melunasi Faktur sebelum Tgl Formnya"),
            Check("PJCekStok", "[Pesanan Penjualan]: Cek Stok"),
            Check("FPMTglPemasok", "[Faktur Pajak Masukan]: berdasarkan Tgl Pemasok"),
            Check("bRekapFakturTitip", "[Daftar Penagihan]: Rekap Faktur yang dititipkan"),
            Check("bTGNonFL", "[Daftar Penagihan]: Tidak termasuk Faktur Delivery Later belum Terkirim"),
            Locked("TBStatus", "[Penerimaan Barang]: Status Menunggu / Diterima"),
            Locked("FJLTidakKurangiQtyReady", "[Penjualan Delivery Later]: Tidak mengurangi Qty Ready"),
            Locked("HPPMinus", "[Kalkulasi HPP]: Stok minus tidak dihitung (jadi nol)"),
            Locked("HargaFBNolTidakDihitung", "[Kalkulasi HPP]: Harga Satuan nol pada Faktur Pembelian tidak dihitung"),
            Locked("CNHarusPilihFJ", "[Credit Note]: Harus memilih Faktur Penjualan"),
            Locked("DNHarusPilihFB", "[Debet Note]: Harus memilih Faktur Pembelian"),
            Locked("bDPPPPNDesimal", "[Transaksi Pajak]: dengan pecahan desimal"),
        ];
    }

    private static List<SettingField> Features()
    {
        static SettingField Column(string group, string key, string label) => new(key, label, group, "centang", Terkunci: true);
        static SettingField Flag(string group, string key, string label) =>
            new(key, label, group, "centang", Simpan: SettingStorage.Flag, Terkunci: true);

        return
        [
            Column("Currency", "bPakaiMataUang", "Multi Currency"),
            Flag("Cabang", "bPakaiCabang", "Pakai Cabang"),
            Flag("Memo", "bPakaiMemo", "Pakai Memo"),
            Column("Gudang", "bPakaiGudang", "Pakai Gudang"),
            Column("Gudang", "bGudangPerItem", "Gudang Per Item"),
            Column("Inventori", "bPakaiSerialNumber", "Pakai Serial Number"),
            Column("Inventori", "bPakaiTanggalKadaluarsa", "Pakai Tanggal Kadaluarsa"),
            Flag("Inventori", "MRUBatchNum", "Pakai Batch Number"),
            Column("Pembelian", "bBeli_PakaiDiskon", "Pakai Diskon %"),
            Column("Pembelian", "bBeli_PakaiDiskonRp", "Pakai Diskon Harga"),
            Column("Pembelian", "bBeli_PakaiDiskonRp2", "Pakai Diskon Jumlah"),
            Column("Pembelian", "bBeli_PakaiDiskonFaktur", "Pakai Diskon Faktur"),
            Column("Penjualan", "bPakaiSalesman", "Pakai Salesman"),
            Column("Penjualan", "bJual_PakaiDiskon", "Pakai Diskon %"),
            Column("Penjualan", "bJual_PakaiDiskonRp", "Pakai Diskon Harga"),
            Column("Penjualan", "bJual_PakaiDiskonRp2", "Pakai Diskon Jumlah"),
            Column("Penjualan", "bJual_PakaiDiskonFaktur", "Pakai Diskon Faktur"),
            Column("Penjualan", "bJual_PakaiBiayaKirim", "Pakai Biaya-Biaya"),
            Column("Penjualan", "bJual_PakaiNoPacking", "Pakai No Packing"),
            Column("Penjualan", "bJual_PakaiHargaSales", "Pakai Harga Sales"),
            Column("Penjualan", "bPakaiKolektor", "Pakai Kolektor"),
            Flag("Penjualan", "PakaiPoin", "Pakai Poin"),
            Flag("Penjualan", "PakaiHargaPerPelanggan", "Pakai Harga Barang Per Pelanggan"),
            Flag("Penjualan", "PakaiNoPOManual", "Pakai No PO"),
            Column("Modul Tambahan", "bModulItemUsed", "Item Used"),
            Column("Modul Tambahan", "bModulTukarBarang", "Penukaran Barang"),
            Column("Modul Tambahan", "bModulRepacking", "Assembling"),
            Column("Modul Tambahan", "bModulKonsinyasi", "Konsinyasi"),
            Column("Modul Tambahan", "bModulSampelProduk", "Sampel Produk"),
            Column("Modul Tambahan", "bModulDNCN", "Debet & Credit Note"),
            Flag("Modul Tambahan", "bPakaiAsetTetap", "Aset Tetap"),
            Flag("Modul Tambahan", "Proyek", "Proyek"),
            Column("Perpajakan", "bPakaiPajak", "Pakai Pajak"),
            Flag("Perpajakan", "bPPNDibebaskan", "PPN Dibebaskan"),
            Column("Servis", "bModulServis", "Servis"),
        ];
    }

    private static async Task<Dictionary<string, string>> PageValuesAsync(Work work, List<SettingField> fields, string suffix)
    {
        var columns = fields.Where(f => f.Simpan == SettingStorage.Column).Select(f => f.Kunci).Append("SettingLain");
        var row = await work.Row($"SELECT {string.Join(", ", columns)} FROM tbumum{suffix}");
        Require(row is not null, "Data perusahaan (tbumum) kosong.");
        var parts = Text(row!["SettingLain"]).Split('|');
        return fields.ToDictionary(f => f.Kunci, f => f.Simpan switch
        {
            SettingStorage.Flag => parts.Contains(f.Kunci, StringComparer.OrdinalIgnoreCase) ? "1" : "0",
            SettingStorage.Pair => parts.FirstOrDefault(p => p.StartsWith(f.Kunci + "=", StringComparison.Ordinal))?[(f.Kunci.Length + 1)..] ?? "",
            _ when f.Jenis == "centang" => Text(row[f.Kunci]) == "1" ? "1" : "0",
            _ when f.Jenis == "angka" => Convert.ToDecimal(row[f.Kunci] is DBNull ? 0 : row[f.Kunci]).ToString("0.########", CultureInfo.InvariantCulture),
            _ => Text(row[f.Kunci]),
        });
    }

    /// <summary>Menambah atau membuang satu penanda tanpa menyentuh bagian lain.</summary>
    private static string SetFlag(string settings, string key, bool on)
    {
        var parts = settings.Split('|').ToList();
        if (!on)
        {
            parts.RemoveAll(p => p.Equals(key, StringComparison.OrdinalIgnoreCase));
            return string.Join("|", parts);
        }

        if (parts.Contains(key, StringComparer.OrdinalIgnoreCase)) return settings;
        return Append(settings, key);
    }

    /// <summary>Mengganti satu "Kunci=nilai" tanpa menyentuh bagian lain.</summary>
    private static string SetPair(string settings, string key, string value)
    {
        var parts = settings.Split('|').ToList();
        var found = false;
        for (var i = 0; i < parts.Count; i++)
        {
            if (!parts[i].StartsWith(key + "=", StringComparison.Ordinal)) continue;
            parts[i] = key + "=" + value;
            found = true;
        }

        return found ? string.Join("|", parts) : Append(settings, $"{key}={value}");
    }

    private static string Append(string settings, string part) =>
        (settings.Length == 0 ? "|" : settings.TrimEnd('|') + "|") + part + "|";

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

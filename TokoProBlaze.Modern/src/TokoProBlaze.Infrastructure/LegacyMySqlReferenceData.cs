using System.Globalization;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

public sealed record ReferenceChoice(string Value, string Text);
public sealed record ReferenceField(string Key, string Label, string Type, bool Required, List<ReferenceChoice> Choices, string Default, string Hint);
public sealed record ReferenceList(string Title, List<ReferenceField> Fields, List<Dictionary<string, string>> Rows);
public sealed record ReferenceSave(string? OriginalCode, Dictionary<string, string> Values);

/// <summary>Data induk menu "Informasi Pelengkap" TokoPro. Satu definisi per tabel; aturan khususnya ada di bawah.</summary>
public sealed class LegacyMySqlReferenceData(string connectionString)
{
    private sealed record Column(string Name, string Label, string Type = "text", bool Required = false, string? Source = null, string Default = "", string Hint = "");
    private sealed record Table(string Name, string Title, string LogName, Column[] Columns, string[] LogColumns);

    private const string Account = "SELECT Kode, CONCAT(Kode,' - ',Nama) FROM tbakun WHERE bMaster='0' ORDER BY Kode";
    private static readonly string[] ItemAccounts = ["KodeAkunInventori", "KodeAkunHPP", "KodeAkunPenjualan", "KodeAkunDiskonPenjualan", "KodeAkunReturPenjualan"];
    private static readonly string[] ServiceAccounts = ["KodeAkunPenjualanServis", "KodeAkunBiayaServis"];

    private static Column Code(string label = "Kode") => new("Kode", label, Required: true);
    private static Column Name(bool required = true) => new("Nama", "Nama", Required: required);
    private static readonly Column Active = new("bNonAktif", "Non-Aktif", "bool");

    private static Table Simple(string table, string title, string log) => new(table, title, log, [Code(), Name()], ["Kode", "Nama"]);
    private static Table Person(string table, string title, params Column[] extra) => new(table, title, title,
        [Code(), Name(false), new("Alamat", "Alamat"), new("Telp", "Telp"), .. extra], ["Kode", "Nama"]);

    private static readonly Dictionary<string, Table> Tables = new()
    {
        ["divisi"] = Simple("tbdivisi", "Divisi", "Divisi"),
        ["merk"] = Simple("tbmerk", "Merk", "Merk"),
        ["grup"] = new("tbgrup", "Grup", "Grup",
        [
            Code(), Name(),
            new("KodeAkunInventori", "Akun Inventori", "choice", Source: Account),
            new("KodeAkunHPP", "Akun HPP", "choice", Source: Account),
            new("KodeAkunPenjualan", "Akun Penjualan", "choice", Source: Account),
            new("KodeAkunDiskonPenjualan", "Akun Diskon Penjualan", "choice", Source: Account),
            new("KodeAkunReturPenjualan", "Akun Retur Penjualan", "choice", Source: Account),
            new("KodeAkunPenjualanServis", "Akun Penjualan Servis", "choice", Source: Account, Hint: "Untuk grup jasa; kosongkan akun barang."),
            new("KodeAkunBiayaServis", "Akun Biaya Servis", "choice", Source: Account),
        ], ["Kode", "Nama"]),
        ["gudang"] = new("tbgudang", "Gudang", "Gudang",
        [
            Code(), new("Alamat", "Alamat"), new("Kepala", "Kepala Gudang"), new("Telp", "Telp"), new("Catatan", "Catatan"),
            Active, new("bTidakReady", "Gudang Bad Stock", "bool", Hint: "Gudang penyimpanan barang rusak."),
        ], ["Kode", "Alamat", "Kepala", "Telp"]),
        ["kode-harga"] = new("tbkodehargajual", "Kode Harga", "Kode Harga",
        [
            Code(), Name(), new("NoUrut", "No. Urut", "number", Hint: "Urutan 0 = harga utama, hanya satu."),
            new("KodePajak", "Kode Pajak", "choice", Source: "SELECT Kode, Kode AS Teks FROM tbpajak ORDER BY Kode", Hint: "Kosong = tidak kena pajak."),
            new("bInclusive", "Harga termasuk pajak", "bool"),
        ], ["Kode", "Nama"]),
        ["tipe-pelanggan"] = new("tbtipepelanggan", "Tipe Pelanggan", "Tipe Pelanggan",
        [
            Code(), Name(),
            new("KodeAkunPiutang", "Akun Piutang", "choice", true, Account),
            new("KodeAkunUangMuka", "Akun Uang Muka", "choice", true, Account),
        ], ["Kode", "Nama"]),
        ["area-pelanggan"] = Simple("tbareapelanggan", "Area Pelanggan", "Area Pelanggan"),
        ["rute-pelanggan"] = Simple("tbrutepelanggan", "Rute Pelanggan", "Rute Pelanggan"),
        ["salesman"] = Person("tbsalesman", "Salesman", new("Email", "Email"), new("Catatan", "Catatan"), Active),
        ["kolektor"] = Person("tbkolektor", "Kolektor", new("Catatan", "Catatan"), Active),
        ["jasa-pengiriman"] = Person("tbjasakirim", "Jasa Kirim"),
        ["pajak"] = new("tbpajak", "Pajak", "Pajak",
        [
            Code(), Name(), new("PersenPajak", "% Pajak"),
            new("FaktorNilaiLain", "Faktor Nilai Lain", "number", Default: "1"),
            new("KodeAkunPajakKeluaran", "Akun Pajak Penjualan", "choice", true, Account),
            new("KodeAkunKredit", "Akun Kredit", "choice", Source: Account, Hint: "Hanya bila akun pajak penjualan berupa akun biaya."),
            new("KodeAkunPajakMasukan", "Akun Pajak Pembelian", "choice", true, Account),
            new("KodeTipePajakKeluaran", "Tipe Pajak", "choice", Source: "SELECT Kode, Nama FROM tbtipepajakkeluaran ORDER BY Kode", Default: "01"),
        ], ["Kode", "Nama"]),
        ["syarat-bayar"] = new("tbsyaratbayar", "Syarat Bayar", "Syarat Bayar",
        [
            new("Kode", "Kode", "auto"), new("Diskon", "Diskon (%)", Default: "0"),
            new("HariDiskon", "Hari Diskon", "number", Default: "0"), new("HariJT", "Jatuh Tempo (hari)", "number", Default: "0"),
        ], ["Kode"]),
        ["kartu-edc"] = new("tbkartuedc", "Kartu EDC", "Kartu EDC",
        [
            Code("Nama Kartu"),
            new("KodeAkunBankDef", "Bank Issuer", "choice", true,
                "SELECT Kode, CONCAT(Kode,' - ',Nama) FROM tbakun WHERE bMaster='0' AND bRekeningKas='1' AND bGiro='0' AND bOverpay='0' AND bDownPayment='0' ORDER BY Kode"),
            new("FeeBankSama", "Fee Bank Sama", "number", Default: "0"), new("FeeBankBeda", "Fee Bank Beda", "number", Default: "0"),
            new("KodeAkunBiaya", "Akun Biaya", "choice", true, Account),
            new("ChargeCustomer", "Charge Customer", "number", Default: "0"),
            new("KodeAkunPendapatan", "Akun Pendapatan", "choice", true, Account),
            Active,
        ], ["Kode", "FeeBankSama", "FeeBankBeda", "ChargeCustomer"]),
    };

    public async Task<ReferenceList> ListAsync(string slug, CancellationToken cancellationToken = default)
    {
        var table = Find(slug);
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var defaults = await DefaultsAsync(work, slug);
        var fields = new List<ReferenceField>();
        foreach (var column in table.Columns)
        {
            var choices = column.Source is null ? [] : (await work.Rows(column.Source))
                .Select(r => r.Values.ToArray()).Select(v => new ReferenceChoice(Text(v[0]), Text(v[1]))).ToList();
            fields.Add(new ReferenceField(column.Name, column.Label, column.Type, column.Required, choices,
                defaults.GetValueOrDefault(column.Name, column.Default), column.Hint));
        }

        var rows = (await work.Rows($"SELECT * FROM {table.Name} ORDER BY {(slug == "kode-harga" ? "NoUrut, Kode" : "Kode")}"))
            .Select(r => table.Columns.ToDictionary(c => c.Name, c => Show(c, r[c.Name]))).ToList();
        return new ReferenceList(table.Title, fields, rows);
    }

    public async Task SaveAsync(string slug, ReferenceSave request, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        var table = Find(slug);
        var original = request.OriginalCode ?? "";
        var values = table.Columns.ToDictionary(c => c.Name, c => (request.Values.GetValueOrDefault(c.Name) ?? "").Trim());

        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        Dictionary<string, object>? old = null;
        if (original != "")
        {
            old = await work.Row($"SELECT * FROM {table.Name} WHERE Kode=@kode FOR UPDATE", new() { ["kode"] = original })
                ?? throw Fail($"{original} sudah tidak ada.");
        }

        if (slug == "syarat-bayar") values["Kode"] = TermCode(values, original);
        await ValidateAsync(work, slug, table, values, original);

        var parameters = table.Columns.ToDictionary(c => c.Name, c => Store(c, values[c.Name]));
        parameters["asal"] = original;
        var names = table.Columns.Select(c => c.Name).ToList();
        try
        {
            if (old is null)
            {
                var extraName = slug == "salesman" ? ", FirebaseId" : "";
                var extraValue = slug == "salesman" ? ", ''" : "";
                await work.Run($"INSERT INTO {table.Name} ({string.Join(", ", names)}{extraName}) VALUES ({string.Join(", ", names.Select(n => "@" + n))}{extraValue})", parameters);
            }
            else
            {
                await work.Run($"UPDATE {table.Name} SET {string.Join(", ", names.Select(n => $"{n}=@{n}"))} WHERE Kode=@asal", parameters);
            }
        }
        catch (MySqlException ex) when (ex.Number is 1406 or 1264)
        {
            throw Fail("Isian terlalu panjang atau angkanya terlalu besar.");
        }

        await AfterSaveAsync(work, slug, parameters, original);

        var after = string.Join("|", table.LogColumns.Select(n => values[n]));
        var before = old is null ? after : string.Join("|", table.LogColumns.Select(n => Show(table.Columns.First(c => c.Name == n), old[n])));
        await LogAsync(work, table, userId, workstation, values["Kode"], old is null ? "BARU" : "UBAH", before, old is null ? "" : after);
        await work.CommitAsync();
    }

    public async Task DeleteAsync(string slug, string code, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        var table = Find(slug);
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var parameters = new Dictionary<string, object?> { ["kode"] = code };
        var old = await work.Row($"SELECT * FROM {table.Name} WHERE Kode=@kode FOR UPDATE", parameters) ?? throw Fail($"{code} sudah tidak ada.");
        // Log hapus desktop selalu "Kode|Nama", kosong bila tabelnya tidak punya Nama.
        var before = $"{code}|{(old.TryGetValue("Nama", out var name) ? Text(name) : "")}";

        try
        {
            if (slug == "gudang")
            {
                if (await work.Row("SELECT 1 x FROM tbqty WHERE KodeGudang=@kode AND QtyAwal<>0 LIMIT 1", parameters) is not null)
                    throw Fail($"Tidak dapat menghapus {code}, kecuali Stok Awal gudang ini dikosongkan dahulu.");
                await work.Run("DELETE FROM tbqty WHERE KodeGudang=@kode", parameters);
            }

            await work.Run($"DELETE FROM {table.Name} WHERE Kode=@kode", parameters);
        }
        catch (MySqlException ex) when (ex.Number is 1451)
        {
            throw Fail($"Tidak dapat menghapus {code}: sudah ada data yang menggunakannya.");
        }

        if (slug == "divisi")
            await work.Run("UPDATE tbuser SET Catatan=REPLACE(Catatan,CONCAT('{',@kode,'}'),'') WHERE LOCATE(CONCAT('{',@kode,'}'),Catatan)>0", parameters);
        await LogAsync(work, table, userId, workstation, code, "HAPUS", before, "");
        await work.CommitAsync();
    }

    private static async Task ValidateAsync(Work work, string slug, Table table, Dictionary<string, string> values, string original)
    {
        foreach (var column in table.Columns)
        {
            var value = values[column.Name];
            if (column.Required && value == "") throw Fail($"{column.Label} belum diisi.");
            if (column.Type == "number" && value != "" && !decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out _))
                throw Fail($"{column.Label} bukan angka.");
            if (value.Length > (column.Name == "Kode" ? 100 : 255)) throw Fail($"{column.Label} terlalu panjang.");
            if (column.Type == "choice" && value != "" && !(await work.Rows(column.Source!)).Any(r => Text(r.Values.First()) == value))
                throw Fail($"{column.Label} tidak ditemukan.");
        }

        if (!string.Equals(values["Kode"], original, StringComparison.OrdinalIgnoreCase)
            && await work.Row($"SELECT 1 x FROM {table.Name} WHERE Kode=@kode", new() { ["kode"] = values["Kode"] }) is not null)
            throw Fail(slug == "syarat-bayar" ? $"{values["Kode"]} sudah ada." : "Kode ini sudah digunakan.");

        if (slug == "grup")
        {
            foreach (var group in new[] { ItemAccounts, ServiceAccounts })
                if (group.Any(n => values[n] != "") && group.FirstOrDefault(n => values[n] == "") is { } missing)
                    throw Fail($"{table.Columns.First(c => c.Name == missing).Label} belum diisi.");
            if (values[ItemAccounts[0]] != "" && values[ServiceAccounts[0]] != "")
                throw Fail("Isi akun barang atau akun servis saja, tidak keduanya.");
        }
        else if (slug == "kode-harga")
        {
            if (values["NoUrut"] == "") values["NoUrut"] = "0";
            if (decimal.Parse(values["NoUrut"], CultureInfo.InvariantCulture) == 0
                && await work.Row("SELECT Kode FROM tbkodehargajual WHERE NoUrut=0 AND Kode<>@asal LIMIT 1", new() { ["asal"] = original }) is { } main)
                throw Fail($"Nomor Urut 0 sudah digunakan {Text(main["Kode"])}.");
        }
        else if (slug == "pajak")
        {
            if (values["PersenPajak"] != "" && !System.Text.RegularExpressions.Regex.IsMatch(values["PersenPajak"], @"^\d+([.,]\d+)?(\+\d+([.,]\d+)?)*$"))
                throw Fail("Penulisan % Pajak salah.");
            if (values["FaktorNilaiLain"] == "") values["FaktorNilaiLain"] = "1";
            var expense = await work.Row("SELECT 1 x FROM tbakun WHERE Kode=@akun AND KodeTipeAkun LIKE '07%'", new() { ["akun"] = values["KodeAkunPajakKeluaran"] });
            if (expense is null) values["KodeAkunKredit"] = "";
        }
        else if (slug == "kartu-edc")
        {
            foreach (var name in new[] { "FeeBankSama", "FeeBankBeda", "ChargeCustomer" })
                if (values[name] == "") values[name] = "0";
        }
    }

    // Kode syarat bayar dibentuk dari isinya, sama dengan desktop: C.O.D, JT n, atau "diskon/hari n/jt".
    private static string TermCode(Dictionary<string, string> values, string original)
    {
        var discount = values["Diskon"] == "" ? values["Diskon"] = "0" : values["Diskon"];
        int Days(string name, string label)
        {
            if (values[name] == "") values[name] = "0";
            return int.TryParse(values[name], out var days) && days is >= 0 and <= 32000 ? days : throw Fail($"{label} harus angka bulat.");
        }

        var discountDays = Days("HariDiskon", "Hari Diskon");
        var due = Days("HariJT", "Jatuh Tempo");
        if (discountDays == 0)
        {
            if (discount != "0") throw Fail("Hari Diskon harus lebih besar dari nol.");
            return due == 0 ? (original == "C.B.D" ? original : "C.O.D") : $"JT {due}";
        }

        if (discount == "0") throw Fail("Jika ada Hari Diskon, Diskon harus lebih besar dari nol.");
        if (discountDays > due) throw Fail("Hari Diskon harus kurang dari Jatuh Tempo.");
        return $"{discount}/{discountDays} n/{due}";
    }

    private static async Task AfterSaveAsync(Work work, string slug, Dictionary<string, object?> values, string original)
    {
        var isNew = original == "";
        switch (slug)
        {
            case "divisi" when !isNew:
                await work.Run("UPDATE tbuser SET Catatan=REPLACE(Catatan,CONCAT('{',@asal,'}'),CONCAT('{',@Kode,'}')) WHERE LOCATE(CONCAT('{',@asal,'}'),Catatan)>0", values);
                break;
            case "grup" when !isNew:
                await work.Run($"UPDATE tbbarang SET {string.Join(", ", ItemAccounts.Concat(ServiceAccounts).Select(n => $"{n}=@{n}"))} WHERE KodeGrup=@Kode", values);
                break;
            case "tipe-pelanggan" when !isNew:
                await work.Run("UPDATE tbpelanggan SET KodeAkunPiutang=@KodeAkunPiutang, KodeAkunUangMuka=@KodeAkunUangMuka WHERE KodeTipePelanggan=@Kode", values);
                break;
            case "kode-harga" when isNew:
                await work.Run("INSERT INTO tbhargajual (KodeBarang, KodeHargaJual) SELECT Kode, @Kode FROM tbbarang", values);
                break;
            case "kode-harga":
                await work.Run("UPDATE tbuser_aksesbatas SET KodeHargaJual=REPLACE(KodeHargaJual,CONCAT('|',@asal,'|'),CONCAT('|',@Kode,'|')) WHERE LOCATE(CONCAT('|',@asal,'|'),KodeHargaJual)>0", values);
                await work.Run("UPDATE tbpelanggan SET KodePajak=@KodePajak, bInclusive=IFNULL(@bInclusive,'0') WHERE KodeHargaJual=@Kode", values);
                break;
            case "gudang" when isNew:
                // Gudang baru mendapat baris stok kosong untuk semua barang, dengan HPP awal dari gudang utama.
                await work.Run("""
                    INSERT INTO tbqty (KodeGudang, KodeBarang, Qty, QtyReady, QtyAwal, TglExpired, Init_KodeMU, Init_Kurs, Init_Satuan1, Init_Satuan2, Init_Satuan3, Init_Satuan4)
                    SELECT @Kode, b.Kode, 0, 0, 0, '2000-01-01', u.KodeMU, 1, b.Satuan1, b.Satuan2, b.Satuan3, b.Satuan4
                    FROM tbbarang b, (SELECT KodeMU FROM tbumum LIMIT 1) u WHERE b.KodeTipeBarang='BRG'
                    """, values);
                await work.Run("""
                    UPDATE tbbarang, tbqty SET tbbarang.HargaBeli_IV=tbqty.Init_HargaSatuan, tbbarang.HargaBeli_II=tbqty.HPPK, tbbarang.HargaBeli_III=tbqty.AvgHargaBeliK
                    WHERE tbbarang.Kode=tbqty.KodeBarang AND tbqty.KodeGudang=(SELECT KodeGudang FROM tbumum LIMIT 1)
                    """, values);
                await work.Run("""
                    UPDATE tbbarang, tbqty SET tbqty.Init_HargaSatuan=tbbarang.HargaBeli_IV, tbqty.HPPK=tbbarang.HargaBeli_II, tbqty.AvgHargaBeliK=tbbarang.HargaBeli_III
                    WHERE tbbarang.Kode=tbqty.KodeBarang AND tbqty.KodeGudang=@Kode
                    """, values);
                break;
        }
    }

    private static async Task<Dictionary<string, string>> DefaultsAsync(Work work, string slug)
    {
        if (slug == "kode-harga")
        {
            var next = await work.Row("SELECT IFNULL(MAX(NoUrut)+1,0) n FROM tbkodehargajual");
            return new() { ["NoUrut"] = Text(next!["n"]) };
        }

        if (slug is not ("grup" or "tipe-pelanggan")) return [];
        var general = await work.Row("SELECT * FROM tbumum LIMIT 1");
        if (general is null) return [];
        return slug == "grup"
            ? new()
            {
                ["KodeAkunInventori"] = Text(general["KodeAkunInventori"]), ["KodeAkunHPP"] = Text(general["KodeAkunHPP"]),
                ["KodeAkunPenjualan"] = Text(general["KodeAkunPenjualan"]), ["KodeAkunDiskonPenjualan"] = Text(general["KodeAkunDiskonItem"]),
                ["KodeAkunReturPenjualan"] = Text(general["KodeAkunReturItem"]),
            }
            : new() { ["KodeAkunPiutang"] = Text(general["KodeAkunPiutang"]), ["KodeAkunUangMuka"] = Text(general["KodeAkunDPPelanggan"]) };
    }

    private static Task LogAsync(Work work, Table table, string userId, string workstation, string code, string type, string before, string after) =>
        work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, @form, @kode, @tipe, CURDATE(), CURTIME(), @awal, @akhir)
            """,
            new() { ["user"] = userId, ["komputer"] = workstation, ["form"] = table.LogName, ["kode"] = code, ["tipe"] = type, ["awal"] = before, ["akhir"] = after });

    private static Table Find(string slug) => Tables.TryGetValue(slug, out var table) ? table : throw Fail("Data induk tidak dikenal.");
    private static PurchaseRejectedException Fail(string message) => new(message);
    private static string Text(object value) => value is DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";

    private static string Show(Column column, object value) => column.Type switch
    {
        "bool" => Text(value) is "1" or "True" ? "1" : "0",
        "number" when value is not DBNull => Convert.ToDecimal(value, CultureInfo.InvariantCulture).ToString("0.################", CultureInfo.InvariantCulture),
        _ => Text(value),
    };

    private static object? Store(Column column, string value) => column.Type switch
    {
        "bool" => value == "1" ? "1" : "0",
        "choice" => value == "" ? null : value,
        "number" => value == "" ? 0m : decimal.Parse(value, NumberStyles.Number, CultureInfo.InvariantCulture),
        _ => value,
    };
}

using System.Globalization;
using ClosedXML.Excel;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

/// <param name="Jenis">barang, pelanggan, atau pemasok.</param>
/// <param name="Simpan">False hanya membuat pratinjau.</param>
public sealed record MasterImportRequest(string Jenis, byte[] Isi, string? Sheet, bool Simpan);
/// <param name="Status">Baru, Sudah ada, atau Gagal.</param>
public sealed record MasterImportRow(int Baris, string Kode, string Nama, string Status, string? Masalah);
public sealed record MasterImportResult(List<string> Sheets, string Sheet, List<MasterImportRow> Baris, List<string> Referensi, bool Tersimpan);

/// <summary>
/// "Import Master from Excel" TokoPro (zMENU.vb). Kolom dikenali dari urutannya, data mulai baris 3, berhenti di
/// baris pertama tanpa kode. Kode yang sudah ada tidak diubah.
/// </summary>
public sealed class LegacyMySqlMasterImport(string connectionString)
{
    private const string Npwp = "000.000.000.0-000.000";
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    private static readonly string[] ItemColumns =
    [
        "Kode Barang", "Nama Barang", "Tipe (BRG/JAS/NON)", "Divisi", "Merk", "Grup (wajib)", "Ukuran",
        "Satuan 1", "Satuan 2", "Satuan 3", "Satuan 4", "Isi Satuan 2", "Isi Satuan 3", "Isi Satuan 4",
        "Barcode 1", "Barcode 2", "Barcode 3", "Barcode 4", "Pakai Serial Number (0/1)", "Kode Pemasok",
        "Mata Uang Beli", "Harga Beli", "Diskon Beli", "Pajak Beli (0/1)", "Mata Uang Jual", "Margin Minimal",
        "Harga Jual 1", "Harga Jual 2", "Harga Jual 3", "Harga Jual 4", "Diskon Jual 1", "Diskon Jual 2", "Diskon Jual 3", "Diskon Jual 4",
        "Pajak Jual (0/1)", "Tambahan 1", "Tambahan 2", "Tambahan 3", "Tambahan 4", "Tambahan 5",
    ];

    private static readonly string[] CustomerColumns =
    [
        "Kode Pelanggan", "Nama", "Alamat (; = baris baru)", "Kota", "Telp", "No HP", "Email", "Contact Person", "Mata Uang",
        "Tipe Pelanggan (wajib)", "Area", "Rute", "Kode Harga Jual", "Salesman", "Syarat Bayar", "Limit Piutang", "Diskon",
        "Kode Pajak", "Harga Termasuk Pajak (0/1)", "NPWP", "Nama Pajak", "Alamat Pajak", "Kode Tipe Pajak",
        "Tambahan 1", "Tambahan 2", "Tambahan 3", "Tambahan 4", "Tambahan 5",
    ];

    private static readonly string[] SupplierColumns =
    [
        "Kode Pemasok", "Nama", "Alamat (; = baris baru)", "Kota", "Telp", "No HP", "Email", "Contact Person", "Mata Uang",
        "Syarat Bayar", "Limit Hutang", "Diskon", "Nama Bank", "No Rekening", "Nama Rekening",
        "Kode Pajak", "Harga Termasuk Pajak (0/1)", "NPWP", "Nama Pajak", "Alamat Pajak", "Kode Tipe Pajak",
        "Akun Hutang", "Akun Uang Muka", "Tambahan 1", "Tambahan 2", "Tambahan 3", "Tambahan 4", "Tambahan 5",
    ];

    private static string[] Columns(string kind) => kind switch
    {
        "barang" => ItemColumns,
        "pelanggan" => CustomerColumns,
        "pemasok" => SupplierColumns,
        _ => throw new PurchaseRejectedException("Jenis import tidak dikenal."),
    };

    /// <summary>File contoh kosong: dua baris judul, seperti Barang.xlsx, Pelanggan.xlsx, dan Pemasok.xlsx desktop.</summary>
    public ExcelFile Template(string kind)
    {
        var columns = Columns(kind);
        var name = char.ToUpperInvariant(kind[0]) + kind[1..];
        using var book = new XLWorkbook();
        var sheet = book.AddWorksheet("Sheet1");
        sheet.Cell(1, 1).Value = $"Import Master {name}. Isi mulai baris 3; urutan kolom jangan diubah.";
        for (var i = 0; i < columns.Length; i++)
        {
            sheet.Cell(2, i + 1).Value = columns[i];
            sheet.Column(i + 1).Width = 18;
            // Kode dan barcode sebagai teks supaya nol di depan tidak hilang.
            sheet.Column(i + 1).Style.NumberFormat.Format = "@";
        }
        sheet.Row(2).Style.Font.Bold = true;
        sheet.SheetView.FreezeRows(2);
        using var stream = new MemoryStream();
        book.SaveAs(stream);
        return new ExcelFile($"{name}.xlsx", stream.ToArray());
    }

    public async Task<MasterImportResult> ImportAsync(MasterImportRequest request, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        var width = Columns(request.Jenis).Length;
        if (request.Isi is not { Length: > 0 }) throw new PurchaseRejectedException("File kosong.");
        List<string> sheets;
        string sheetName;
        var lines = new List<(int Number, string[] Cells)>();
        try
        {
            using var book = new XLWorkbook(new MemoryStream(request.Isi));
            sheets = book.Worksheets.Select(s => s.Name).ToList();
            sheetName = sheets.FirstOrDefault(s => s == request.Sheet) ?? sheets.FirstOrDefault(s => s == "Sheet1") ?? sheets[0];
            var sheet = book.Worksheet(sheetName);
            for (var row = 3; Text(sheet.Cell(row, 1)) != ""; row++)
            {
                lines.Add((row, Enumerable.Range(1, width).Select(i => Text(sheet.Cell(row, i))).ToArray()));
                if (lines.Count > 20000) throw new PurchaseRejectedException("Lebih dari 20.000 baris. Pecah filenya.");
            }
        }
        catch (Exception ex) when (ex is not (OutOfMemoryException or PurchaseRejectedException))
        {
            throw new PurchaseRejectedException("File tidak bisa dibaca. Gunakan file Excel .xlsx.");
        }
        if (lines.Count == 0) throw new PurchaseRejectedException("Tidak ada data. Data dibaca mulai baris 3 dan kolom pertama harus berisi kode.");

        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var defaults = (await work.Row("SELECT * FROM tbumum LIMIT 1"))!;
        var priceCode = await work.Row("SELECT Kode FROM tbkodehargajual ORDER BY NoUrut LIMIT 1");
        var context = new Context(work, defaults, priceCode?["Kode"].ToString() ?? "", userId, workstation);

        var rows = new List<MasterImportRow>();
        var references = new List<string>();
        foreach (var (number, cells) in lines)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var code = cells[0].ToUpperInvariant();
            var table = request.Jenis == "barang" ? "tbbarang" : request.Jenis == "pelanggan" ? "tbpelanggan" : "tbpemasok";
            if (await context.Exists(table, code))
            {
                rows.Add(new(number, code, cells[1], "Sudah ada", null));
                continue;
            }

            var created = new List<string>();
            await work.Run("SAVEPOINT baris");
            try
            {
                await (request.Jenis switch
                {
                    "barang" => ItemAsync(context, cells, code, created),
                    "pelanggan" => CustomerAsync(context, cells, code, created),
                    _ => SupplierAsync(context, cells, code),
                });
                references.AddRange(created);
                rows.Add(new(number, code, cells[1], "Baru", null));
            }
            // Deadlock dan lock timeout membatalkan seluruh transaksi, jadi tidak bisa dilanjutkan per baris.
            catch (Exception ex) when (ex is PurchaseRejectedException || ex is MySqlException { Number: not (1205 or 1213) })
            {
                await work.Run("ROLLBACK TO SAVEPOINT baris");
                rows.Add(new(number, code, cells[1], "Gagal", ex.Message));
            }
        }

        if (request.Simpan) await work.CommitAsync();
        return new(sheets, sheetName, rows, references, request.Simpan);
    }

    private sealed record Context(Work Work, Dictionary<string, object> Defaults, string PriceCode, string UserId, string Workstation)
    {
        public string Default(string column) => Defaults[column] is DBNull ? "" : Convert.ToString(Defaults[column], Invariant)!;

        public async Task<bool> Exists(string table, string code) =>
            await Work.Row($"SELECT Kode FROM {table} WHERE Kode=@kode LIMIT 1", new() { ["kode"] = code }) is not null;

        public Task Run(string sql, Dictionary<string, object?> values) => Work.Run(sql, values);

        public Task Log(string form, string code, params string[] parts) => Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, @form, @kode, 'BARU', CURDATE(), CURTIME(), @awal, '')
            """, new() { ["user"] = UserId, ["komputer"] = Workstation, ["form"] = form, ["kode"] = code, ["awal"] = string.Join('|', parts) });

        /// <summary>Kode induk yang belum ada dibuat dengan nama sama dengan kodenya, seperti desktop.</summary>
        public async Task<string?> Reference(string table, string label, string value, List<string> created, Func<string, Task>? insert = null)
        {
            if (value == "") return null;
            var code = value.ToUpperInvariant();
            if (!await Exists(table, code))
            {
                if (insert is null) await Run($"INSERT INTO {table} VALUES (@kode, @nama)", new() { ["kode"] = code, ["nama"] = value });
                else await insert(code);
                created.Add($"{label} {code}");
            }
            return code;
        }
    }

    private async Task ItemAsync(Context c, string[] x, string code, List<string> created)
    {
        string At(int column) => x[column - 1];
        decimal Amount(int column) => Number(At(column), ItemColumns[column - 1]);
        string Currency(int column) => At(column) == "" ? c.Default("KodeMU") : At(column);

        var type = At(3) == "" ? "BRG" : At(3).ToUpperInvariant();
        if (At(6) == "") throw new PurchaseRejectedException("Grup belum diisi.");

        var division = await c.Reference("tbdivisi", "Divisi", At(4), created);
        var brand = await c.Reference("tbmerk", "Merk", At(5), created);
        var group = await c.Reference("tbgrup", "Grup", At(6), created, async key =>
        {
            var service = type is "JAS" or "NON";
            var accounts = service
                ? new[] { "", "", "", "", "", "KodeAkunPendapatanServis", "KodeAkunBiayaServis" }
                : ["KodeAkunInventori", "KodeAkunHPP", "KodeAkunPenjualan", "KodeAkunDiskonPenjualan", "KodeAkunReturItem", "", ""];
            var values = new Dictionary<string, object?> { ["kode"] = key, ["nama"] = At(6) };
            for (var i = 0; i < accounts.Length; i++)
                values[$"a{i}"] = accounts[i] == "" || c.Default(accounts[i]) == "" ? null : c.Default(accounts[i]);
            await c.Run("""
                INSERT INTO tbgrup (Kode, Nama, KodeAkunInventori, KodeAkunHPP, KodeAkunPenjualan, KodeAkunDiskonPenjualan,
                                    KodeAkunReturPenjualan, KodeAkunPenjualanServis, KodeAkunBiayaServis)
                VALUES (@kode, @nama, @a0, @a1, @a2, @a3, @a4, @a5, @a6)
                """, values);
        });
        var supplier = await c.Reference("tbpemasok", "Pemasok", At(20), created, key => c.Run("""
            INSERT INTO tbpemasok (Kode, KodeLama, Nama, Alamat, Kota, Telp, NoHP, Fax, Email, ContactPerson, Catatan,
                KodeMU, KodeJasaKirim, Diskon, JatuhTempo, KodeSB, LimitHutang, KodePajak, bInclusive, NamaPajak, AlamatPajak,
                NPWP, bNonNPWP, KodeTipePajak, NamaBank, NoRek, NamaRek, bNonAktif, KodeAkunHutang, KodeAkunUangMuka,
                Add1, Add2, Add3, Add4, Add5, TglBuat, TglUpdate)
            VALUES (@kode, '', @nama, '', '', '', '', '', '', '', '', @mu, NULL, '', 0, NULL, 0, NULL, 0, '', '',
                '', 0, @tipePajak, '', '', '', '0', @hutang, @muka, '', '', '', '', '', CURDATE(), CURDATE())
            """, new()
            {
                ["kode"] = key, ["nama"] = At(20), ["mu"] = c.Default("KodeMU"), ["tipePajak"] = c.Default("DefaultTipePajakMasukan"),
                ["hutang"] = c.Default("KodeAkunHutang"), ["muka"] = c.Default("KodeAkunDPPemasok"),
            }));

        var units = new[] { At(8), At(9), At(10), At(11) };
        var contents = new[] { Amount(12), Amount(13), Amount(14) };
        if (units[0] == "") throw new PurchaseRejectedException("Satuan 1 belum diisi.");

        var formula = units[0];
        var smallest = 1;
        if (units[1] != "" || units[2] != "" || units[3] != "") formula += " = ";
        for (var i = 1; i < 4; i++)
        {
            if (units[i] == "") continue;
            if (i > 1 && units[i - 1] != "") formula += " x ";
            formula += $"{contents[i - 1].ToString("0.########", Invariant)} {units[i]}";
            smallest = i + 1;
        }
        decimal Factor(int from)
        {
            var factor = contents.Skip(from).Aggregate(1m, (total, q) => total * (q != 0 ? q : 1));
            return factor == 1 ? 0 : factor;
        }

        var values = new Dictionary<string, object?>
        {
            ["kode"] = code, ["nama"] = At(2), ["tipe"] = type, ["divisi"] = division, ["merk"] = brand, ["grup"] = group,
            ["ukuran"] = At(7), ["s1"] = units[0], ["s2"] = units[1], ["s3"] = units[2], ["s4"] = units[3],
            ["q2"] = contents[0], ["q3"] = contents[1], ["q4"] = contents[2],
            ["b1"] = At(15).ToUpperInvariant(), ["b2"] = At(16).ToUpperInvariant(), ["b3"] = At(17).ToUpperInvariant(), ["b4"] = At(18).ToUpperInvariant(),
            ["sn"] = Amount(19), ["pemasok"] = supplier, ["muBeli"] = Currency(21), ["beli"] = Amount(22), ["diskonBeli"] = At(23),
            ["pajakBeli"] = Amount(24), ["muJual"] = Currency(25), ["margin"] = Amount(26), ["pajakJual"] = Amount(35),
            ["a1"] = At(36), ["a2"] = At(37), ["a3"] = At(38), ["a4"] = At(39), ["a5"] = At(40),
        };
        await c.Run("""
            INSERT INTO tbbarang (Kode, Nama, KodeTipeBarang, KodeDivisi, KodeMerk, KodeGrup, Ukuran,
                Satuan1, Satuan2, Satuan3, Satuan4, Qty2, Qty3, Qty4, Barcode1, Barcode2, Barcode3, Barcode4,
                bSerialNumber, KodePemasok, KodeMUHargaBeli, HargaBeli_I, Diskon_Beli, bPajakBeli,
                KodeMUHargaJual, MarginMinimal, bPajakJual, Add1, Add2, Add3, Add4, Add5)
            VALUES (@kode, @nama, @tipe, @divisi, @merk, @grup, @ukuran,
                @s1, @s2, @s3, @s4, @q2, @q3, @q4, @b1, @b2, @b3, @b4,
                @sn, @pemasok, @muBeli, @beli, @diskonBeli, @pajakBeli,
                @muJual, @margin, @pajakJual, @a1, @a2, @a3, @a4, @a5)
            """, values);

        await c.Run("""
            UPDATE tbbarang b, tbgrup g
            SET b.TglBuat=CURDATE(), b.TglUpdate=CURDATE(), b.TglHarga=CURDATE(),
                b.KodeAkunInventori=g.KodeAkunInventori, b.KodeAkunHPP=g.KodeAkunHPP, b.KodeAkunPenjualan=g.KodeAkunPenjualan,
                b.KodeAkunDiskonPenjualan=g.KodeAkunDiskonPenjualan, b.KodeAkunReturPenjualan=g.KodeAkunReturPenjualan,
                b.KodeAkunPenjualanServis=g.KodeAkunPenjualanServis, b.KodeAkunBiayaServis=g.KodeAkunBiayaServis,
                b.RumusanSatuan=@rumus, b.QtyBagi1=@f1, b.QtyBagi2=@f2, b.QtyBagi3=@f3, b.idxSatuanTerkecil=@kecil,
                b.HargaBeli_VI=b.HargaBeli_I, b.Catatan='', b.TipeMarkUp='T', b.QtyMin_Satuan=b.Satuan1,
                b.QtyReorder_Satuan=b.Satuan1, b.SatuanDef=b.Satuan1, b.SatuanKolom1=b.Satuan1, b.SatuanKolom2=b.Satuan2,
                b.SatuanKolom3=b.Satuan3, b.SatuanKolom4=b.Satuan4, b.FileGambar=''
            WHERE b.KodeGrup=g.Kode AND b.Kode=@kode
            """, new() { ["kode"] = code, ["rumus"] = formula, ["f1"] = Factor(0), ["f2"] = Factor(1), ["f3"] = Factor(2), ["kecil"] = smallest });

        await c.Run("DELETE FROM tbhargajual WHERE KodeBarang=@kode", new() { ["kode"] = code });
        await c.Run("INSERT INTO tbhargajual (KodeBarang, KodeHargaJual) SELECT @kode, Kode FROM tbkodehargajual", new() { ["kode"] = code });

        var price = new Dictionary<string, object?> { ["kode"] = code, ["harga"] = c.PriceCode };
        var sets = new List<string>();
        for (var u = 1; u <= 4; u++)
        {
            var discount = At(30 + u);
            price[$"h{u}"] = Amount(26 + u);
            price[$"d{u}"] = discount;
            price[$"r{u}"] = u > 1 && contents[u - 2] == 0 ? 0 : DiscountRupiah(discount);
            sets.Add($"HargaSatuan{u}=@h{u}, DiskonSatuan{u}=@d{u}, HargaLama{u}=0, DiskonLama{u}='', DiskonRp_Jual{u}=@r{u}, DiskonNET{u}=@h{u}-fDiskon(@h{u},@d{u})");
        }
        await c.Run($"UPDATE tbhargajual SET {string.Join(", ", sets)} WHERE KodeBarang=@kode AND KodeHargaJual=@harga", price);

        if (type == "BRG")
        {
            // Harga beli sesudah diskon; HPP per satuan terkecil.
            await c.Run("""
                INSERT INTO tbqty (KodeGudang, KodeBarang, TglExpired, Init_KodeMU, Init_Kurs, Init_HargaSatuan, HPPK, FBKK, AvgHargaBeliK)
                SELECT g.Kode, @kode, '2000-01-01', @mu, 1, fDiskon(@beli,@diskon), fDiskon(@beli,@diskon)/@bagi, 0, fDiskon(@beli,@diskon)/@bagi
                FROM tbgudang g
                WHERE NOT EXISTS (SELECT 1 FROM tbqty q WHERE q.KodeGudang=g.Kode AND q.KodeBarang=@kode)
                """, new()
                {
                    ["kode"] = code, ["mu"] = c.Default("KodeMU"), ["beli"] = Amount(22), ["diskon"] = At(23),
                    ["bagi"] = Factor(0) == 0 ? 1 : Factor(0),
                });
            await c.Run("UPDATE tbqty SET Init_Satuan1=@s1, Init_Satuan2=@s2, Init_Satuan3=@s3, Init_Satuan4=@s4 WHERE KodeBarang=@kode",
                new() { ["kode"] = code, ["s1"] = units[0], ["s2"] = units[1], ["s3"] = units[2], ["s4"] = units[3] });
        }

        await c.Log("Barang Jasa", code, code, At(2), At(4), At(5), At(6), At(3));
    }

    private async Task CustomerAsync(Context c, string[] x, string code, List<string> created)
    {
        string At(int column) => x[column - 1];
        string Or(int column, string fallback) => At(column) == "" ? fallback : At(column);

        if (At(10) == "") throw new PurchaseRejectedException("Tipe Pelanggan belum diisi.");
        var priceCode = Or(13, c.PriceCode).ToUpperInvariant();
        if (!await c.Exists("tbkodehargajual", priceCode)) throw new PurchaseRejectedException($"Kode harga {At(13)} tidak ditemukan.");

        var type = await c.Reference("tbtipepelanggan", "Tipe Pelanggan", At(10), created, key => c.Run(
            "INSERT INTO tbtipepelanggan (Kode, Nama, KodeAkunPiutang, KodeAkunUangMuka) VALUES (@kode, @nama, @piutang, @muka)",
            new() { ["kode"] = key, ["nama"] = At(10), ["piutang"] = c.Default("KodeAkunPiutang"), ["muka"] = c.Default("KodeAkunDPPelanggan") }));
        var area = await c.Reference("tbareapelanggan", "Area", At(11), created);
        var route = await c.Reference("tbrutepelanggan", "Rute", At(12), created);
        var salesman = await c.Reference("tbsalesman", "Salesman", At(14), created, key => c.Run(
            "INSERT INTO tbsalesman (Kode, Nama, Alamat, Telp, Catatan, bNonAktif) VALUES (@kode, @nama, '', '', '', '0')",
            new() { ["kode"] = key, ["nama"] = At(14) }));

        var values = new Dictionary<string, object?>
        {
            ["kode"] = code, ["nama"] = At(2), ["alamat"] = Lines(At(3)), ["kota"] = At(4), ["telp"] = At(5), ["hp"] = At(6),
            ["email"] = At(7), ["kontak"] = At(8), ["mu"] = Or(9, c.Default("KodeMU")), ["tipe"] = type, ["area"] = area,
            ["rute"] = route, ["harga"] = priceCode, ["sales"] = salesman, ["sb"] = Or(15, "C.O.D"),
            ["limit"] = Number(At(16), CustomerColumns[15]), ["diskon"] = At(17),
            ["pajak"] = At(18) == "" ? null : At(18).ToUpperInvariant(), ["inklusif"] = Number(At(19), CustomerColumns[18]),
            ["npwp"] = Or(20, Npwp), ["namaPajak"] = At(21), ["alamatPajak"] = Lines(At(22)), ["tipePajak"] = Or(23, "04"),
            ["a1"] = At(24), ["a2"] = At(25), ["a3"] = At(26), ["a4"] = At(27), ["a5"] = At(28),
        };
        await c.Run("""
            INSERT INTO tbpelanggan (Kode, Nama, Alamat, Kota, Telp, NoHP, Email, ContactPerson, KodeMU,
                KodeTipePelanggan, KodeAreaPelanggan, KodeRutePelanggan, KodeHargaJual, KodeSalesman, KodeSB, LimitPiutang, Diskon,
                KodePajak, bInclusive, NPWP, NamaPajak, AlamatPajak, KodeTipePajak, Add1, Add2, Add3, Add4, Add5)
            VALUES (@kode, @nama, @alamat, @kota, @telp, @hp, @email, @kontak, @mu,
                @tipe, @area, @rute, @harga, @sales, @sb, @limit, @diskon,
                @pajak, @inklusif, @npwp, @namaPajak, @alamatPajak, @tipePajak, @a1, @a2, @a3, @a4, @a5)
            """, values);
        await c.Run("""
            UPDATE tbpelanggan p, tbtipepelanggan t
            SET p.TglBuat=CURDATE(), p.TglUpdate=CURDATE(), p.KodeAkunPiutang=t.KodeAkunPiutang,
                p.KodeAkunUangMuka=t.KodeAkunUangMuka, p.Catatan=''
            WHERE p.KodeTipePelanggan=t.Kode AND p.Kode=@kode
            """, new() { ["kode"] = code });
        await c.Run("DELETE FROM tblimitpiutang WHERE KodePelanggan=@kode", new() { ["kode"] = code });
        await c.Run("INSERT INTO tblimitpiutang (KodePelanggan, KodeMU, LimitPiutang) SELECT @kode, Kode, 0 FROM tbmu", new() { ["kode"] = code });
        await c.Run("UPDATE tblimitpiutang SET LimitPiutang=@limit WHERE KodePelanggan=@kode AND KodeMU=@mu",
            new() { ["kode"] = code, ["limit"] = values["limit"], ["mu"] = c.Default("KodeMU") });
        await c.Log("Pelanggan", code, code, At(2), At(10), At(11), At(12), At(13));
    }

    private async Task SupplierAsync(Context c, string[] x, string code)
    {
        string At(int column) => x[column - 1];
        string Or(int column, string fallback) => At(column) == "" ? fallback : At(column);

        var values = new Dictionary<string, object?>
        {
            ["kode"] = code, ["nama"] = At(2), ["alamat"] = Lines(At(3)), ["kota"] = At(4), ["telp"] = At(5), ["hp"] = At(6),
            ["email"] = At(7), ["kontak"] = At(8), ["mu"] = Or(9, c.Default("KodeMU")), ["sb"] = Or(10, "C.O.D"),
            ["limit"] = Number(At(11), SupplierColumns[10]), ["diskon"] = At(12), ["bank"] = At(13), ["rek"] = At(14), ["namaRek"] = At(15),
            ["pajak"] = At(16) == "" ? null : At(16).ToUpperInvariant(), ["inklusif"] = Number(At(17), SupplierColumns[16]),
            ["npwp"] = Or(18, Npwp), ["namaPajak"] = At(19), ["alamatPajak"] = Lines(At(20)), ["tipePajak"] = Or(21, "04"),
            ["hutang"] = Or(22, c.Default("KodeAkunHutang")), ["muka"] = Or(23, c.Default("KodeAkunDPPemasok")),
            ["a1"] = At(24), ["a2"] = At(25), ["a3"] = At(26), ["a4"] = At(27), ["a5"] = At(28),
        };
        await c.Run("""
            INSERT INTO tbpemasok (Kode, Nama, Alamat, Kota, Telp, NoHP, Email, ContactPerson, KodeMU, KodeSB, LimitHutang, Diskon,
                NamaBank, NoRek, NamaRek, KodePajak, bInclusive, NPWP, NamaPajak, AlamatPajak, KodeTipePajak,
                KodeAkunHutang, KodeAkunUangMuka, Add1, Add2, Add3, Add4, Add5)
            VALUES (@kode, @nama, @alamat, @kota, @telp, @hp, @email, @kontak, @mu, @sb, @limit, @diskon,
                @bank, @rek, @namaRek, @pajak, @inklusif, @npwp, @namaPajak, @alamatPajak, @tipePajak,
                @hutang, @muka, @a1, @a2, @a3, @a4, @a5)
            """, values);
        await c.Run("UPDATE tbpemasok SET TglBuat=CURDATE(), TglUpdate=CURDATE() WHERE Kode=@kode", new() { ["kode"] = code });
        await c.Run("DELETE FROM tblimithutang WHERE KodePemasok=@kode", new() { ["kode"] = code });
        await c.Run("INSERT INTO tblimithutang (KodePemasok, KodeMU, LimitHutang) SELECT @kode, Kode, 0 FROM tbmu", new() { ["kode"] = code });
        await c.Run("UPDATE tblimithutang SET LimitHutang=@limit WHERE KodePemasok=@kode AND KodeMU=@mu",
            new() { ["kode"] = code, ["limit"] = values["limit"], ["mu"] = c.Default("KodeMU") });
        await c.Log("Pemasok", code, code, At(2));
    }

    private static string Text(IXLCell cell) => cell.Value.IsNumber
        ? ((decimal)cell.Value.GetNumber()).ToString(Invariant)
        : cell.GetString().Trim();

    private static string Lines(string value) => value.Replace("; ", ";").Replace(";", "\r\n");

    private static decimal Number(string text, string column)
    {
        if (text == "") return 0;
        return decimal.TryParse(text, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, Invariant, out var value)
            ? value
            : throw new PurchaseRejectedException($"Kolom {column} harus angka tanpa pemisah ribuan, bukan '{text}'.");
    }

    /// <summary>fDiskonStrToDec: diskon rupiah, yaitu bertanda rp/$/[] atau lebih dari 100.</summary>
    private static decimal DiscountRupiah(string discount)
    {
        if (discount.Contains('+')) return 0;
        var text = discount.Trim().ToLowerInvariant().Replace(',', '.').Split(';')[0];
        var marked = text.Contains('|') || text.Contains('[') || text.Contains(']') || text.Contains("rp") || text.Contains('$');
        text = text.Replace("|", "").Replace("[", "").Replace("]", "").Replace("rp", "").Replace("$", "");
        if (!decimal.TryParse(text, NumberStyles.AllowDecimalPoint, Invariant, out var value)) return 0;
        return marked || value > 100 ? value : 0;
    }
}

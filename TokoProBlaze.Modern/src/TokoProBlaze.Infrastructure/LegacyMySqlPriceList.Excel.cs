using System.Globalization;
using System.Text.RegularExpressions;
using ClosedXML.Excel;

namespace TokoProBlaze.Infrastructure;

public sealed record ExcelFile(string Nama, byte[] Isi);
/// <param name="Simpan">False hanya membuat pratinjau.</param>
public sealed record PriceImportRequest(byte[] Isi, string? Sheet, bool Simpan);
public sealed record PriceImportRow(int Baris, string Kode, string Nama, string KodeHarga, List<string> Perubahan, string? Masalah);
public sealed record PriceImportResult(List<string> Sheets, string Sheet, List<string> Kolom, List<PriceImportRow> Baris, bool Tersimpan);

/// <summary>Export dan Import Excel Price List, meniru ImportHargaDariExcel di modMain.vb.</summary>
public sealed partial class LegacyMySqlPriceList
{
    private static readonly CultureInfo Indonesia = CultureInfo.GetCultureInfo("id-ID");

    public async Task<ExcelFile> ExportAsync(bool aktifSaja, List<string> tanpaKodeHarga, string cari, string userId, CancellationToken cancellationToken = default)
    {
        var data = await ListAsync(aktifSaja, "", userId, cancellationToken);
        var lines = data.Baris.Where(l => !tanpaKodeHarga.Contains(l.KodeHarga)
            && (l.Kode.Contains(cari, StringComparison.OrdinalIgnoreCase) || l.Nama.Contains(cari, StringComparison.OrdinalIgnoreCase))).ToList();
        var units = Units.Where(u => u == 1 || lines.Any(l => Quantity(l, u) != 0)).ToList();

        using var book = new XLWorkbook();
        var sheet = book.AddWorksheet("Sheet1");
        // Judul kolom sama dengan export desktop supaya bisa diimpor di keduanya.
        var titles = new List<string> { "Kode Barang", "Nama Barang", "Kode Harga Jual" };
        foreach (var unit in units) titles.AddRange([$"Hrg Jual #{unit}", $"Disc #{unit}"]);
        for (var i = 0; i < titles.Count; i++) sheet.Cell(1, i + 1).Value = titles[i];
        var row = 2;
        foreach (var line in lines)
        {
            sheet.Cell(row, 1).Value = line.Kode;
            sheet.Cell(row, 2).Value = line.Nama;
            sheet.Cell(row, 3).Value = line.KodeHarga;
            var column = 4;
            foreach (var unit in units)
            {
                var used = unit == 1 || Quantity(line, unit) != 0;
                if (used) sheet.Cell(row, column).Value = line.Harga[unit - 1];
                column++;
                sheet.Cell(row, column).Style.NumberFormat.Format = "@";
                if (used) sheet.Cell(row, column).Value = line.Diskon[unit - 1];
                column++;
            }
            row++;
        }
        sheet.Row(1).Style.Font.Bold = true;
        sheet.SheetView.FreezeRows(1);
        sheet.Column(1).Width = 14;
        sheet.Column(2).Width = 48;
        sheet.Columns(3, titles.Count).Width = 16;

        using var stream = new MemoryStream();
        book.SaveAs(stream);
        return new ExcelFile("PriceList.xlsx", stream.ToArray());

        static decimal Quantity(PriceLine line, int unit) => unit == 2 ? line.Qty2 : unit == 3 ? line.Qty3 : line.Qty4;
    }

    public Task<PriceImportResult> ImportAsync(PriceImportRequest request, string userId, CancellationToken cancellationToken = default) =>
        ImportCoreAsync(request, userId, cancellationToken);

    /// <summary>Untuk jadwal: hak sudah diperiksa waktu file diunggah.</summary>
    internal Task<PriceImportResult> ImportScheduledAsync(byte[] file, CancellationToken cancellationToken) =>
        ImportCoreAsync(new PriceImportRequest(file, "Sheet1", true), null, cancellationToken);

    private async Task<PriceImportResult> ImportCoreAsync(PriceImportRequest request, string? userId, CancellationToken cancellationToken)
    {
        Require(request.Isi is { Length: > 0 }, "File kosong.");
        XLWorkbook book;
        try
        {
            book = new XLWorkbook(new MemoryStream(request.Isi));
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            throw new PurchaseRejectedException("File tidak bisa dibaca. Gunakan file Excel .xlsx.");
        }

        using var _ = book;
        var names = book.Worksheets.Select(w => w.Name).ToList();
        var sheet = book.Worksheets.FirstOrDefault(w => w.Name == request.Sheet) ?? book.Worksheet(1);

        var columns = new Dictionary<string, int>();
        var recognized = new List<string>();
        for (var i = 1; i <= 30; i++)
        {
            var title = sheet.Cell(1, i).GetString();
            if (FieldOf(title) is not { } field) continue;
            columns[field] = i;
            recognized.Add(title.Trim());
        }
        var salesColumns = columns.Keys.Any(k => Units.Any(u => k == $"HargaSatuan{u}" || k == $"DiskonSatuan{u}" || k == $"MarginTetap{u}" || k == $"MarkupTetap{u}"));
        var buyColumns = columns.ContainsKey("HargaBeli") || columns.ContainsKey("DiskonBeli");
        Require(salesColumns || buyColumns, "Tidak ada kolom harga atau diskon yang dikenali di baris pertama sheet ini.");
        Require(columns.ContainsKey("Kode") || columns.ContainsKey("Nama"), "Kolom 'Kode Barang' atau 'Nama Barang' tidak ada.");

        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rights = userId is null ? "" : await RightsAsync(work, userId);
        if (userId is null) await RequireSupportedAsync(work);
        else await RequireEditAsync(work, rights);

        var result = new List<PriceImportRow>();
        // Sama dengan desktop: berhenti di baris pertama yang kolom A-nya kosong.
        for (var number = 2; sheet.Cell(number, 1).GetString().Trim() != ""; number++)
        {
            Require(number <= 20001, "Paling banyak 20.000 baris per file.");
            var code = columns.TryGetValue("Kode", out var k) ? sheet.Cell(number, k).GetString().Trim() : "";
            var name = columns.TryGetValue("Nama", out var n) ? sheet.Cell(number, n).GetString().Trim() : "";
            var priceCode = columns.TryGetValue("KodeHarga", out var h) ? sheet.Cell(number, h).GetString().Trim() : "";
            var changes = new List<string>();
            try
            {
                var item = await work.Row($"""
                    SELECT Kode, Nama, Satuan2, Satuan3, Satuan4, HargaBeli_I, Diskon_Beli FROM tbbarang
                    WHERE {(code != "" ? "Kode" : "Nama")}=@cari LIMIT 1 FOR UPDATE
                    """, new() { ["cari"] = code != "" ? code : name })
                    ?? throw new PurchaseRejectedException("Barang tidak ditemukan.");
                (code, name) = (Text(item["Kode"]), Text(item["Nama"]));

                var set = new Dictionary<string, object?>();
                Dictionary<string, object>? price = null;
                if (salesColumns)
                {
                    Require(priceCode != "", "Kode harga jual kosong.");
                    price = await work.Row("SELECT * FROM tbhargajual WHERE KodeBarang=@kode AND KodeHargaJual=@harga FOR UPDATE",
                        new() { ["kode"] = code, ["harga"] = priceCode })
                        ?? throw new PurchaseRejectedException("Barang tidak punya kode harga jual ini.");
                    priceCode = Text(price["KodeHargaJual"]);
                    Require(Allowed(rights, priceCode), "User ini tidak berhak atas kode harga ini.");
                    foreach (var unit in Units.Where(u => u == 1 || Text(item[$"Satuan{u}"]) != ""))
                    {
                        ReadUnit(sheet, number, columns, unit, price, set, changes);
                    }
                }

                var buy = new Dictionary<string, object?>();
                if (Amount(sheet, number, columns, "HargaBeli") is { } cost)
                {
                    buy["HargaBeli_I"] = cost;
                    Note(changes, "Harga beli", Number(item["HargaBeli_I"]), cost);
                }
                if (Discount(sheet, number, columns, "DiskonBeli") is { } costDiscount)
                {
                    buy["Diskon_Beli"] = costDiscount;
                    Note(changes, "Diskon beli", Text(item["Diskon_Beli"]), costDiscount);
                }

                if (request.Simpan)
                {
                    if (set.Count > 0)
                    {
                        var values = new Dictionary<string, object?>(set) { ["kode"] = code, ["harga"] = priceCode };
                        await work.Run($"UPDATE tbhargajual SET {string.Join(", ", set.Keys.Select(f => $"{f}=@{f}"))} WHERE KodeBarang=@kode AND KodeHargaJual=@harga", values);
                    }
                    await work.Run($"UPDATE tbbarang SET {string.Concat(buy.Keys.Select(f => $"{f}=@{f}, "))}TglHarga=CURDATE() WHERE Kode=@kode",
                        new Dictionary<string, object?>(buy) { ["kode"] = code });
                }
                result.Add(new PriceImportRow(number, code, name, priceCode, changes, null));
            }
            catch (PurchaseRejectedException ex)
            {
                result.Add(new PriceImportRow(number, code, name, priceCode, [], ex.Message));
            }
        }

        Require(result.Count > 0, "Tidak ada baris data di bawah judul kolom.");
        if (request.Simpan) await work.CommitAsync();
        return new PriceImportResult(names, sheet.Name, recognized, result, request.Simpan);
    }

    /// <summary>Sel kosong berarti tidak diubah.</summary>
    private static void ReadUnit(IXLWorksheet sheet, int row, Dictionary<string, int> columns, int unit,
        Dictionary<string, object> current, Dictionary<string, object?> set, List<string> changes)
    {
        var price = Amount(sheet, row, columns, $"HargaSatuan{unit}");
        var discount = Discount(sheet, row, columns, $"DiskonSatuan{unit}");
        if (price is { } value)
        {
            set[$"HargaSatuan{unit}"] = value;
            Note(changes, $"Harga #{unit}", Number(current[$"HargaSatuan{unit}"]), value);
        }
        if (discount is not null)
        {
            set[$"DiskonSatuan{unit}"] = discount;
            Note(changes, $"Diskon #{unit}", Text(current[$"DiskonSatuan{unit}"]), discount);
        }
        if (price is not null || discount is not null)
        {
            var total = price ?? Number(current[$"HargaSatuan{unit}"]);
            try
            {
                set[$"DiskonNET{unit}"] = LegacyMySqlSalesWriter.DiscountAmount(total, discount ?? Text(current[$"DiskonSatuan{unit}"]));
            }
            catch (PurchaseRejectedException) when (discount is null)
            {
                // Diskon lama berbentuk lain (mis. rupiah) dibiarkan apa adanya.
            }
        }

        foreach (var (field, title) in new[] { ("MarginTetap", "Margin tetap"), ("MarkupTetap", "Markup tetap") })
        {
            if (Amount(sheet, row, columns, $"{field}{unit}") is not { } fixedValue) continue;
            if (field == "MarginTetap" && fixedValue >= 100) fixedValue = 99.99m;
            set[$"{field}{unit}"] = fixedValue;
            Note(changes, $"{title} #{unit}", Number(current[$"{field}{unit}"]), fixedValue);
        }
    }

    private static void Note(List<string> changes, string title, decimal before, decimal after)
    {
        if (before != after) changes.Add($"{title}: {before.ToString("#,##0.##", Indonesia)} → {after.ToString("#,##0.##", Indonesia)}");
    }

    private static void Note(List<string> changes, string title, string before, string after)
    {
        if (before != after) changes.Add($"{title}: {(before == "" ? "-" : before)} → {after}");
    }

    private static decimal? Amount(IXLWorksheet sheet, int row, Dictionary<string, int> columns, string field)
    {
        if (!columns.TryGetValue(field, out var column)) return null;
        var cell = sheet.Cell(row, column);
        var text = cell.GetString().Trim();
        if (text == "") return null;
        decimal value;
        if (cell.Value.IsNumber)
        {
            var number = cell.Value.GetNumber();
            Require(number is >= 0 and < 1e15, $"Angka '{text}' tidak boleh minus atau terlalu besar.");
            value = Math.Round((decimal)number, 8);
        }
        else
        {
            // Teks "55.000" dibaca cara Indonesia; bentuk yang meragukan ditolak.
            Require(PlainAmount().IsMatch(text), $"'{text}' bukan angka. Isi sel sebagai angka.");
            value = decimal.Parse(text, NumberStyles.Number, Indonesia);
        }
        return value;
    }

    private static string? Discount(IXLWorksheet sheet, int row, Dictionary<string, int> columns, string field)
    {
        if (!columns.TryGetValue(field, out var column)) return null;
        var cell = sheet.Cell(row, column);
        var text = cell.Value.IsNumber
            ? ((decimal)cell.Value.GetNumber()).ToString("0.########", Indonesia)
            : cell.GetString().Trim();
        if (text == "") return null;
        Require(text.Length <= 100, "Diskon terlalu panjang.");
        LegacyMySqlSalesWriter.DiscountAmount(1000, text);
        return text;
    }

    private static string? FieldOf(string title)
    {
        var text = title.ToLowerInvariant().Replace("#", "").Replace("%", "").Trim().Replace('_', ' ');
        if (text is "kodebarang" or "kode barang" or "kodebrg" or "kode brg") return "Kode";
        if (text is "nama" or "namabarang" or "nama barang" or "namabrg" or "nama brg") return "Nama";
        if (text is "kodehargajual" or "kodehrgjual" or "kode harga jual" or "kode harga" or "kode hrg jual" or "kode hrg") return "KodeHarga";
        if (text is "hargabeli" or "harga beli" or "hrg beli" or "hrg beli 1") return "HargaBeli";
        if (text is "diskonbeli" or "diskon beli" or "disc beli" or "discb") return "DiskonBeli";
        foreach (var unit in Units)
        {
            if (text == $"hargasatuan{unit}" || text == $"harga satuan {unit}" || text == $"harga sat {unit}" || text == $"hrg satuan {unit}"
                || text == $"hrg sat {unit}" || text == $"harga jual {unit}" || text == $"hrg jual {unit}") return $"HargaSatuan{unit}";
            if (text == $"diskonsatuan{unit}" || text == $"diskon satuan {unit}" || text == $"diskon sat {unit}" || text == $"disc satuan {unit}"
                || text == $"disc sat {unit}" || text == $"disc {unit}") return $"DiskonSatuan{unit}";
            if (text == $"margintetap{unit}" || text == $"margin tetap {unit}") return $"MarginTetap{unit}";
            if (text == $"markuptetap{unit}" || text == $"markup tetap {unit}") return $"MarkupTetap{unit}";
        }
        return null;
    }

    [GeneratedRegex(@"^(\d+|\d{1,3}(\.\d{3})+)(,\d+)?$")]
    private static partial Regex PlainAmount();
}

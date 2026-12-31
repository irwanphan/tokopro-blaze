using System.Globalization;
using System.Text.RegularExpressions;

namespace TokoProBlaze.Infrastructure;

public sealed record PrintItem(string Name, string Type, double X, double Y, double Width, double Height,
    string Font, double FontSize, bool Bold, bool Italic, string Align, bool Border, bool Visible, string Text, string Tag, string Symbology, bool Ellipse, double PaddingLeft, double PaddingRight);

/// <summary>Ukuran dalam milimeter.</summary>
public sealed record PrintLayout(double PageWidth, double PageHeight, List<PrintItem> Items);

public sealed record PrintProduct(string Kode, string Nama, string MataUang);
public sealed record PrintUnit(int Tingkat, string Satuan, string Barcode, decimal Harga);
public sealed record PrintProductDetail(PrintProduct Barang, List<PrintUnit> Satuan, List<string> Rak, Dictionary<string, string> Kolom);
public sealed record PrintSettings(string TipeBarcode, string KodeHarga, List<string> DaftarHarga);
public sealed record PrintPartner(string Kode, string Nama, string Alamat, string Kota, string Telp, Dictionary<string, string> Kolom);
public sealed record PrintReceipt(string NoForm, Dictionary<string, string> Kolom);

/// <summary>
/// Membaca layout .repx TokoPro (kode C# hasil designer DevExpress) tanpa DevExpress.
/// Hanya XRLabel, XRBarCode, dan XRShape; cukup untuk layout cetak di folder Rancangan/Lainnya.
/// </summary>
public static class LegacyPrintLayout
{
    private static readonly string[] Bands =
        ["TopMargin", "ReportHeader", "PageHeader", "GroupHeader1", "GroupHeader2", "Detail", "GroupFooter1", "GroupFooter2", "ReportFooter", "PageFooter"];

    public static PrintLayout Parse(string source)
    {
        var text = source.Replace("\r", "");
        // Satuan bawaan 1/100 inci; selain itu 1/10 milimeter.
        var unit = text.Contains("ReportUnit.TenthsOfAMillimeter") ? 0.1 : 0.254;
        var margins = Regex.Match(text, @"this\.Margins = new System\.Drawing\.Printing\.Margins\((\d+), (\d+), (\d+), (\d+)\)");
        var left = margins.Success ? Number(margins.Groups[1].Value) : 100;
        var top = margins.Success ? Number(margins.Groups[3].Value) : 100;

        var items = new List<PrintItem>();
        var offset = 0.0;
        foreach (var band in Bands)
        {
            var controls = Regex.Match(text, @"this\." + band + @"\.Controls\.AddRange\([^{]*\{([^}]*)\}");
            foreach (Match reference in Regex.Matches(controls.Groups[1].Value, @"this\.(\w+)"))
            {
                var item = Read(text, reference.Groups[1].Value, unit, left, offset);
                if (item is not null) items.Add(item);
            }

            offset += band == "TopMargin" ? top : Number(Value(text, band, "HeightF") ?? "0");
        }

        return new PrintLayout(
            Number(Regex.Match(text, @"this\.PageWidth = (\d+)").Groups[1].Value, 850) * unit,
            Number(Regex.Match(text, @"this\.PageHeight = (\d+)").Groups[1].Value, 1100) * unit,
            items);
    }

    private static PrintItem? Read(string text, string name, double unit, double left, double top)
    {
        var type = Regex.Match(text, @"private DevExpress\.XtraReports\.UI\.(XR\w+) " + name + ";").Groups[1].Value;
        var location = Regex.Match(Value(text, name, "LocationFloat") ?? "", @"PointFloat\(([\d.E+-]+)F, ([\d.E+-]+)F\)");
        var size = Regex.Match(Value(text, name, "SizeF") ?? "", @"SizeF\(([\d.E+-]+)F, ([\d.E+-]+)F\)");
        if (type == "" || !location.Success || !size.Success) return null;

        var font = Value(text, name, "Font") ?? "";
        var fontParts = Regex.Match(font, @"Font\(""([^""]+)"", ([\d.]+)F");
        var generator = (Value(text, name, "Symbology") ?? "").Trim();
        var symbology = generator == "" ? "" : Regex.Match(text, @"BarCode\.(\w+)Generator " + generator + " =").Groups[1].Value;
        var borders = Value(text, name, "Borders") ?? "";
        var shape = (Value(text, name, "Shape") ?? "").Trim();
        // Padding ditulis (kiri, kanan, atas, bawah, dpi); bawaan DevExpress 2/100 inci.
        var padding = Regex.Match(Value(text, name, "Padding") ?? "", @"PaddingInfo\((\d+), (\d+), \d+, \d+, ([\d.]+)F\)");
        var dot = padding.Success ? 25.4 / Number(padding.Groups[3].Value, 100) : 0.254;
        return new PrintItem(name, type,
            (left + Number(location.Groups[1].Value)) * unit, (top + Number(location.Groups[2].Value)) * unit,
            Number(size.Groups[1].Value) * unit, Number(size.Groups[2].Value) * unit,
            fontParts.Success ? fontParts.Groups[1].Value : "Times New Roman",
            fontParts.Success ? Number(fontParts.Groups[2].Value) : 9.75,
            font.Contains("FontStyle.Bold"), font.Contains("FontStyle.Italic"),
            (Value(text, name, "TextAlignment") ?? "TopLeft").Split('.')[^1],
            borders != "" && !borders.EndsWith("None", StringComparison.Ordinal),
            Value(text, name, "Visible") != "false",
            Literal(Value(text, name, "Text")), Literal(Value(text, name, "Tag")),
            symbology, type == "XRShape" && !shape.Contains("Rectangle", StringComparison.OrdinalIgnoreCase),
            (padding.Success ? Number(padding.Groups[1].Value) : 2) * dot, (padding.Success ? Number(padding.Groups[2].Value) : 2) * dot);
    }

    private static string? Value(string text, string name, string property)
    {
        var match = Regex.Match(text, @"this\." + name + @"\." + property + @" = (.+);\n");
        return match.Success ? match.Groups[1].Value : null;
    }

    private static string Literal(string? value) =>
        value is ['"', .., '"'] ? Regex.Unescape(value[1..^1]) : "";

    private static double Number(string value, double fallback = 0) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : fallback;
}

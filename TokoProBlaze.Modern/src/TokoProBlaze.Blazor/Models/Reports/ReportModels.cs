namespace TokoProBlaze.Blazor.Models.Reports;

/// <summary>Satu kolom query yang bisa dipasang di laporan. Tag sama dengan Property Tag di laporan lama.</summary>
public sealed record ReportField(string Tag, string Label, bool PerItem);

public sealed record ReportData(
    Dictionary<string, string> Header,
    List<Dictionary<string, string>> Items);

public sealed record DocumentSummary(string NoForm, string TglForm, string NamaMitra, string TotalNET);

public sealed record PurchaseInvoiceRow(
    string NoForm, DateTime? TglForm, DateTime? JatuhTempo, string Pemasok, string Gudang,
    string TipeKirim, string StatusKirim, bool Lunas, string Catatan,
    decimal? SubTotal, decimal? Diskon, decimal? DPP, decimal? Pajak, decimal? TotalNet);

public sealed class ReportColumn
{
    public string Tag { get; set; } = "";
    public string Title { get; set; } = "";
    public double Width { get; set; } = 10;
    public string Align { get; set; } = "left";
}

public sealed record ReportPreview(string Pdf, string[] Pages);

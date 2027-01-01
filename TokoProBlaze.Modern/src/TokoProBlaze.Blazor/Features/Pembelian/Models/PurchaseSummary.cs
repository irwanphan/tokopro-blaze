namespace TokoProBlaze.Blazor.Features.Pembelian.Models;

public sealed record SummaryColumn(string Slot, string Title, string Type, bool Total, bool Hidden);

public sealed record SummaryRow(string Key,
    string? T1, string? T2, string? T3, string? T4, string? T5, string? T6, string? T7, string? T8, string? T9, string? T10, string? T11, string? T12,
    DateTime? D1, DateTime? D2, DateTime? D3,
    decimal? N1, decimal? N2, decimal? N3, decimal? N4, decimal? N5, decimal? N6, decimal? N7, decimal? N8);

public sealed record SummaryResult(List<SummaryColumn> Columns, List<SummaryRow> Rows, List<SummaryColumn> DetailColumns, List<SummaryRow> Details);

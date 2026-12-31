namespace TokoProBlaze.Blazor.Features.Pengaturan.Models;

public sealed record CheckRow(string C1, string C2, string C3, string C4, string C5, string C6);

public sealed record CheckResult(List<string> Titles, List<CheckRow> Rows);

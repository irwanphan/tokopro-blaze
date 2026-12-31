namespace TokoProBlaze.Blazor.Features.Pengaturan.Models;

public sealed record CheckRow(string C1, string C2, string C3, string C4, string C5, string C6);

public sealed record CheckResult(List<string> Titles, List<CheckRow> Rows);

public sealed record RecalculationStatus(bool Running, bool Paused, int Step, int Total, string Form, string Result, string Error);

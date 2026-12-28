namespace TokoProBlaze.Blazor.Features.Umum.Services;

public sealed record ReferenceChoice(string Value, string Text);
public sealed record ReferenceField(string Key, string Label, string Type, bool Required, List<ReferenceChoice> Choices, string Default, string Hint);
public sealed record ReferenceList(string Title, List<ReferenceField> Fields, List<Dictionary<string, string>> Rows);
public sealed record ReferenceSave(string? OriginalCode, Dictionary<string, string> Values);

/// <summary>Satu baris grid. Kolom grid harus berupa properti supaya susunannya bisa disimpan.</summary>
public sealed record ReferenceRow(List<string> Cells, Dictionary<string, string> Values)
{
    public string F0 => Cells.Count > 0 ? Cells[0] : "";
    public string F1 => Cells.Count > 1 ? Cells[1] : "";
    public string F2 => Cells.Count > 2 ? Cells[2] : "";
    public string F3 => Cells.Count > 3 ? Cells[3] : "";
    public string F4 => Cells.Count > 4 ? Cells[4] : "";
    public string F5 => Cells.Count > 5 ? Cells[5] : "";
    public string F6 => Cells.Count > 6 ? Cells[6] : "";
    public string F7 => Cells.Count > 7 ? Cells[7] : "";
    public string F8 => Cells.Count > 8 ? Cells[8] : "";
    public string F9 => Cells.Count > 9 ? Cells[9] : "";
}

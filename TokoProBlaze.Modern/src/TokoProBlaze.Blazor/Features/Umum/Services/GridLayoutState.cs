using MudBlazor;

namespace TokoProBlaze.Blazor.Features.Umum.Services;

/// <summary>
/// Keadaan susunan satu grid di halaman. Kolom dikenali dari nama propertinya, jadi pakai
/// PropertyColumn (TemplateColumn mendapat nama acak setiap kali halaman dibuka).
/// </summary>
public sealed class GridLayoutState
{
    private readonly Dictionary<string, bool> hidden = [];
    private readonly HashSet<string> grouped = [];
    private GridLayout? saved;
    private bool applyPending;

    public bool IsHidden(string column, bool byDefault = false) => hidden.GetValueOrDefault(column, byDefault);
    public void SetHidden(string column, bool value) => hidden[column] = value;
    public bool IsGrouped(string column) => grouped.Contains(column);

    public void SetGrouped(string column, bool value)
    {
        if (value) grouped.Add(column);
        else grouped.Remove(column);
    }

    public void Use(GridLayout? layout)
    {
        saved = layout;
        hidden.Clear();
        grouped.Clear();
        foreach (var (column, value) in layout?.Hidden ?? [])
        {
            hidden[column] = value;
        }
        grouped.UnionWith(layout?.Grouped ?? []);
        applyPending = true;
    }

    /// <summary>Panggil setelah data dimuat ulang: kolom yang baru muncul perlu diurutkan lagi.</summary>
    public void Reapply() => applyPending = true;

    /// <summary>Menerapkan urutan dan sort; hanya bisa setelah kolom terdaftar di grid.</summary>
    public async Task<bool> ApplyAsync<T>(MudDataGrid<T> grid)
    {
        if (!applyPending || grid.RenderedColumns.Count == 0)
        {
            return false;
        }

        applyPending = false;
        if (saved is null)
        {
            return false;
        }

        var ordered = grid.RenderedColumns
            .OrderBy(c => saved.Order.IndexOf(c.PropertyName ?? "") is var i && i >= 0 ? i : int.MaxValue)
            .ToList();
        grid.RenderedColumns.Clear();
        grid.RenderedColumns.AddRange(ordered);

        foreach (var sort in saved.Sorts)
        {
            if (ordered.FirstOrDefault(c => c.PropertyName == sort.Column) is { } column)
            {
                await grid.ExtendSortAsync(sort.Column,
                    sort.Descending ? SortDirection.Descending : SortDirection.Ascending,
                    column.SortBy, column.Comparer);
            }
        }

        return true;
    }

    public GridLayout Capture<T>(MudDataGrid<T> grid)
    {
        var present = grid.RenderedColumns.Select(c => c.PropertyName ?? "").ToList();
        // Kolom yang sedang tidak tampil (mis. harga saat datanya kosong) tidak boleh hilang dari simpanan.
        var absent = saved?.Order.Except(present) ?? [];
        saved = new GridLayout(
            [.. present, .. absent],
            new Dictionary<string, bool>(hidden),
            [.. grouped],
            grid.SortDefinitions.Values.OrderBy(s => s.Index).Select(s => new GridSort(s.SortBy, s.Descending)).ToList());
        return saved;
    }
}

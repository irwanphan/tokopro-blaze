using System.Reflection;
using MudBlazor;

namespace TokoProBlaze.Blazor.Features.Umum.Services;

public static class GridTotals
{
    /// <summary>
    /// MudDataGrid memberi baris di halaman aktif saja ke total bawah tabel. Total itu harus dari semua baris
    /// yang lolos filter, seperti desktop; subtotal grup tetap dari baris grupnya.
    /// </summary>
    public static IEnumerable<T> AllRows<T>(MudDataGrid<T>? grid, IEnumerable<T> shown) =>
        grid is not null && shown.SequenceEqual((IEnumerable<T>)Page<T>.Items.GetValue(grid)!) ? grid.FilteredItems : shown;

    // CurrentPageItems internal di MudBlazor; kalau namanya berubah saat upgrade, gagal dengan jelas di sini.
    private static class Page<T>
    {
        public static readonly PropertyInfo Items =
            typeof(MudDataGrid<T>).GetProperty("CurrentPageItems", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("MudDataGrid.CurrentPageItems tidak ditemukan.");
    }
}

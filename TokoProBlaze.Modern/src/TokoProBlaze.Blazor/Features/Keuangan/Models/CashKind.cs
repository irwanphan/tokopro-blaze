namespace TokoProBlaze.Blazor.Features.Keuangan.Models;

/// <summary>Teks dan alamat yang membedakan layar kas keluar dan kas masuk.</summary>
public sealed record CashKind(bool IsOut, string Route, string Api, string Title, string Party, string Cash)
{
    private static readonly CashKind Out = new(true, "keuangan/kas-keluar", "/api/cash-out", "Pengeluaran Lainnya", "Dibayar kepada", "Dibayar dari");
    private static readonly CashKind In = new(false, "keuangan/kas-masuk", "/api/cash-in", "Penerimaan Lainnya", "Diterima dari", "Masuk ke");

    public static CashKind FromUri(string uri) => uri.Contains("/kas-masuk", StringComparison.OrdinalIgnoreCase) ? In : Out;
}

namespace TokoProBlaze.Blazor.Features.Inventori.Models;

public sealed record AssemblingDraftItem(
    string KodeBarang, bool Terbentuk, decimal Qty, string Satuan, decimal? Harga = null, string Catatan = "",
    DateTime? TglExpired = null, string? KodeGudang = null);
public sealed record AssemblingDraft(
    string NoForm, DateTime TglForm, string KodeGudang, string? KodeAkun, string Catatan, List<AssemblingDraftItem> Items);
public sealed record StoredAssembling(AssemblingDraft Draft, int Versi);
public sealed record AssemblingTotals(List<decimal> Harga, decimal Total, string? Peringatan);
public sealed record AssemblingRow(string NoForm, DateTime TglForm, string Gudang, string Terbentuk, int Jenis, string Catatan);
public sealed record AssemblingOptions(List<string> Warehouses, string Warehouse, List<ExchangeAccount> Accounts, bool PerItem, bool Expiry);

/// <summary>Satu baris di layar input.</summary>
public sealed class AssemblingLine
{
    public TransferItemOption? Item { get; set; }
    public bool Terbentuk { get; set; }
    public decimal Qty { get; set; } = 1;
    public string Satuan { get; set; } = "";
    public decimal? Harga { get; set; }
    public string Catatan { get; set; } = "";
    public DateTime? TglExpired { get; set; }
    public string? Gudang { get; set; }
}

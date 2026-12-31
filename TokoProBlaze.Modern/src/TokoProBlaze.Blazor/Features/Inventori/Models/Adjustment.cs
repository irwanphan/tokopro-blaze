namespace TokoProBlaze.Blazor.Features.Inventori.Models;

public sealed record AdjustmentDraftItem(string KodeBarang, decimal Qty, string Satuan, string Catatan = "", DateTime? TglExpired = null);
public sealed record AdjustmentDraft(
    string NoForm, DateTime TglForm, string KodeGudang, string Catatan, List<AdjustmentDraftItem> Items, string? KodeAkun = null,
    string NoOpname = "");
public sealed record StoredAdjustment(AdjustmentDraft Draft, int Versi);
public sealed record AdjustmentRow(string NoForm, DateTime TglForm, string Gudang, string Qty, decimal Total, string Catatan);
public sealed record AdjustmentAccount(string Kode, string Nama);

namespace TokoProBlaze.Blazor.Features.Pembelian.Models;

public sealed record StoredPurchaseOrder(PurchaseDraft Draft, string Versi, List<PurchaseItemOption> Items);
public sealed record PurchaseOrderRow(string NoForm, DateTime TglForm, string Pemasok, string Gudang, decimal Total, string Status, string Catatan);

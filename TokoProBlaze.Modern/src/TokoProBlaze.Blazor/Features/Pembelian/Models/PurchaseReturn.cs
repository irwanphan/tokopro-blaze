namespace TokoProBlaze.Blazor.Features.Pembelian.Models;

public sealed record PurchaseReturnItem(int NoItem, decimal Qty, decimal? DiskonJumlah = null);
public sealed record PurchaseReturnDraft(
    string NoForm, DateTime TglForm, string KodePemasok, string NoFaktur, string KodeGudang, string Diskon, string Catatan,
    List<PurchaseReturnItem> Items);
public sealed record ReturnableInvoice(string NoFaktur, DateTime TglForm, string NotaPemasok, decimal Total, string? Halangan);
public sealed record ReturnableLine(
    int NoItem, string KodeBarang, string NamaBarang, string Satuan, decimal HargaSatuan, decimal DiskonRp, bool Pajak,
    decimal QtyFaktur, decimal QtySisa, string? Halangan, decimal DiskonJumlah = 0);
public sealed record ReturnableDetail(string KodeGudang, string Diskon, List<ReturnableLine> Lines);
public sealed record ReturnSupplier(string Kode, string Nama);
public sealed record ReturnWarehouse(string Kode, string Nama);
public sealed record PurchaseReturnOptions(List<ReturnSupplier> Suppliers, List<ReturnWarehouse> Warehouses);
public sealed record PurchaseReturnRow(string NoForm, DateTime TglForm, string Pemasok, string NoFaktur, string Gudang, decimal Total, bool Lunas, string Catatan);
public sealed record StoredPurchaseReturn(PurchaseReturnDraft Draft, string Versi, ReturnableDetail Detail);
public sealed record PurchaseReturnTotals(decimal SubTotal, decimal Diskon, decimal Dpp, decimal Pajak, decimal Total);

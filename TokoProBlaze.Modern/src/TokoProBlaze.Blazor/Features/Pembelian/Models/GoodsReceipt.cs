namespace TokoProBlaze.Blazor.Features.Pembelian.Models;

public sealed record GoodsReceiptSupplier(string Kode, string Nama);
public sealed record GoodsReceiptOptions(List<GoodsReceiptSupplier> Suppliers, List<string> Warehouses, string Warehouse);
public sealed record GoodsReceiptDraftItem(string Pesanan, int PesananItem, decimal Qty);
public sealed record GoodsReceiptDraft(
    string NoForm, DateTime TglForm, string KodePemasok, string KodeGudang, string NotaPemasok, string Catatan,
    List<GoodsReceiptDraftItem> Items);
public sealed record StoredGoodsReceipt(GoodsReceiptDraft Draft, int Versi);
public sealed record GoodsReceiptRow(string NoForm, DateTime TglForm, string Pemasok, string Gudang, string Pesanan, string Qty);
public sealed record GoodsReceiptOrderLine(
    string Pesanan, DateTime TglPesanan, int PesananItem, string KodeBarang, string Nama, decimal Dipesan, decimal Sisa, string Satuan);

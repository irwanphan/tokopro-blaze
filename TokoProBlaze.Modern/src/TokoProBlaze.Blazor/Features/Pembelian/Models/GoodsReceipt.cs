namespace TokoProBlaze.Blazor.Features.Pembelian.Models;

public sealed record GoodsReceiptSupplier(string Kode, string Nama, string? KodePajak, string? KodeJasaKirim);
public sealed record GoodsReceiptOptions(
    List<GoodsReceiptSupplier> Suppliers, List<string> Warehouses, string Warehouse, List<string> Taxes, List<string> Couriers);
public sealed record GoodsReceiptDraftItem(string Pesanan, int PesananItem, decimal Qty, string? KodeBarang = null, string? Satuan = null,
    string? Faktur = null, int FakturItem = 0, DateTime? TglExpired = null);
public sealed record GoodsReceiptItemOption(string Kode, string Nama, string Satuan, List<string> Units);

public sealed class GoodsReceiptManualLine
{
    public GoodsReceiptItemOption? Item { get; set; }
    public decimal Qty { get; set; } = 1;
    public string Satuan { get; set; } = "";
    public DateTime? TglExpired { get; set; }
}
public sealed record GoodsReceiptDraft(
    string NoForm, DateTime TglForm, string KodePemasok, string KodeGudang, string NotaPemasok, string Catatan,
    List<GoodsReceiptDraftItem> Items, string? KodeJasaKirim = null, string? KodePajak = null);
public sealed record StoredGoodsReceipt(GoodsReceiptDraft Draft, int Versi);
public sealed record GoodsReceiptRow(string NoForm, DateTime TglForm, string Pemasok, string Gudang, string Pesanan, string Qty);
public sealed record GoodsReceiptOrderLine(
    string Pesanan, DateTime TglPesanan, int PesananItem, string KodeBarang, string Nama, decimal Dipesan, decimal Sisa, string Satuan, DateTime? TglExpired = null);

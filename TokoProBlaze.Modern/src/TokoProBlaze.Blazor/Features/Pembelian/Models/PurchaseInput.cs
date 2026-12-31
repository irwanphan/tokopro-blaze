namespace TokoProBlaze.Blazor.Features.Pembelian.Models;

public sealed record PurchaseSupplier(string Kode, string Nama, string? KodeSyaratBayar, string? KodePajak, bool Inclusive);
public sealed record PurchaseUnit(string Satuan, decimal Harga);
public sealed record PurchaseItemOption(string Kode, string Nama, bool Pajak, string Satuan, List<PurchaseUnit> Units);
/// <summary>Kolom diskon menurut Preferensi.</summary>
public sealed record DiscountColumns(bool Persen, bool Harga, bool Jumlah, bool Faktur);
public sealed record PurchaseOptions(
    List<PurchaseSupplier> Suppliers, List<string> Warehouses, List<string> PaymentTerms, List<string> Taxes, string Warehouse, DiscountColumns Kolom);

public sealed record PurchaseDraftItem(string KodeBarang, decimal Qty, string Satuan, decimal HargaSatuan, decimal DiskonRp, bool? Pajak,
    string? Pesanan = null, int PesananItem = 0, string? Penerimaan = null, int PenerimaanItem = 0, DateTime? TglExpired = null, string? KodeGudang = null, string? Konsinyasi = null, int KonsinyasiItem = 0, string Diskon = "", decimal DiskonJumlah = 0);
public sealed record PurchaseDraft(
    string NoForm, DateTime TglForm, string KodePemasok, string KodeGudang, string? KodeSyaratBayar,
    string? KodePajak, decimal Diskon, string NotaPemasok, string Catatan, List<PurchaseDraftItem> Items, string NoFakturPajak = "", bool TerimaNanti = false);
public sealed record PurchaseTotals(decimal SubTotal, decimal Diskon, decimal Dpp, decimal Pajak, decimal Total, List<decimal> Jumlah, List<decimal>? Potongan = null);

public sealed record StoredPurchase(PurchaseDraft Draft, int Versi, List<PurchaseItemOption> Items);

public sealed record PurchaseOrderLine(int NoItem, string KodeBarang, decimal Sisa, string Satuan, decimal Harga, decimal DiskonRp, bool Pajak, DateTime? TglExpired = null, string Gudang = "", string Diskon = "", decimal DiskonJumlah = 0);
public sealed record PurchaseOrder(
    string NoForm, DateTime TglForm, string KodeGudang, string? KodePajak, decimal Diskon,
    List<PurchaseOrderLine> Lines, List<PurchaseItemOption> Items);

/// <summary>Satu baris di layar input.</summary>
public sealed class PurchaseLine
{
    public PurchaseItemOption? Item { get; set; }
    public decimal Qty { get; set; } = 1;
    public string Satuan { get; set; } = "";
    public decimal Harga { get; set; }
    public string Diskon { get; set; } = "";
    public decimal DiskonRp { get; set; }
    public decimal DiskonJumlah { get; set; }
    public bool Pajak { get; set; }
    public string? Pesanan { get; set; }
    public int PesananItem { get; set; }
    public string? Penerimaan { get; set; }
    public int PenerimaanItem { get; set; }
    public string? Konsinyasi { get; set; }
    public int KonsinyasiItem { get; set; }
    public DateTime? TglExpired { get; set; }
    /// <summary>Kosong berarti gudang bawaan faktur.</summary>
    public string? Gudang { get; set; }
}

public sealed record PurchaseConsignments(List<TokoProBlaze.Blazor.Features.Inventori.Models.ConsignmentOutstanding> Lines, List<PurchaseItemOption> Items);

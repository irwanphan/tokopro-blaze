namespace TokoProBlaze.Blazor.Features.Inventori.Models;

public sealed record ConsignmentDraftItem(
    string KodeBarang, decimal Qty, string Satuan, decimal HargaSatuan, string Diskon = "", decimal DiskonRp = 0, bool? Pajak = null,
    string Catatan = "", DateTime? TglExpired = null, string? KodeGudang = null);
public sealed record ConsignmentDraft(
    string NoForm, DateTime TglForm, bool DariPemasok, string KodePihak, string KodeGudang, string? KodePajak, decimal Diskon, string Catatan,
    List<ConsignmentDraftItem> Items);
public sealed record StoredConsignment(ConsignmentDraft Draft, int Versi);
public sealed record ConsignmentTotals(List<decimal> Jumlah, decimal SubTotal, decimal Diskon, decimal Dpp, decimal Pajak, decimal Total);
public sealed record ConsignmentRow(
    string NoForm, DateTime TglForm, string Jenis, string Pihak, string Gudang, string Qty, decimal Total, string Catatan);
public sealed record ConsignmentParty(string Kode, string Nama, string? KodePajak, string KodeHarga);
public sealed record ConsignmentOptions(
    List<ConsignmentParty> Customers, List<ConsignmentParty> Suppliers, List<string> Warehouses, string Warehouse, List<string> Taxes,
    bool PerItem, bool Expiry);
public sealed record ConsignmentUnit(string Satuan, decimal Harga, string Diskon, decimal DiskonRp);
public sealed record ConsignmentItemOption(string Kode, string Nama, string Satuan, bool Pajak, List<ConsignmentUnit> Units);

/// <summary>Satu baris di layar input.</summary>
public sealed class ConsignmentLine
{
    public ConsignmentItemOption? Item { get; set; }
    public decimal Qty { get; set; } = 1;
    public string Satuan { get; set; } = "";
    public decimal Harga { get; set; }
    public string Diskon { get; set; } = "";
    public decimal DiskonRp { get; set; }
    public bool Pajak { get; set; }
    public string Catatan { get; set; } = "";
    public DateTime? TglExpired { get; set; }
    public string? Gudang { get; set; }
}

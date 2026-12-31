namespace TokoProBlaze.Blazor.Features.Inventori.Models;

public sealed record ExchangeDraftItem(
    string KodeBarang, bool Masuk, decimal Qty, string Satuan, decimal? Harga = null, string Catatan = "",
    DateTime? TglExpired = null, string? KodeGudang = null);
public sealed record ExchangeDraft(
    string NoForm, DateTime TglForm, bool KePemasok, string KodePihak, string GudangMasuk, string GudangKeluar, string KodeAkun,
    string Catatan, List<ExchangeDraftItem> Items);
public sealed record StoredExchange(ExchangeDraft Draft, int Versi);
public sealed record ExchangeTotals(List<decimal> Harga, decimal Total, string? Peringatan);
public sealed record ExchangeRow(string NoForm, DateTime TglForm, string Jenis, string Pihak, string GudangMasuk, string GudangKeluar, decimal Total, string Catatan);
public sealed record ExchangeAccount(string Kode, string Nama);
public sealed record ExchangeParty(string Kode, string Nama);
public sealed record ExchangeOptions(
    List<ExchangeParty> Customers, List<ExchangeParty> Suppliers, List<string> Warehouses, string Warehouse,
    List<ExchangeAccount> Accounts, bool PerItem, bool Expiry);

/// <summary>Satu baris di layar input.</summary>
public sealed class ExchangeLine
{
    public TransferItemOption? Item { get; set; }
    public bool Masuk { get; set; } = true;
    public decimal Qty { get; set; } = 1;
    public string Satuan { get; set; } = "";
    /// <summary>Kosong berarti harga pokok.</summary>
    public decimal? Harga { get; set; }
    public string Catatan { get; set; } = "";
    public DateTime? TglExpired { get; set; }
    public string? Gudang { get; set; }
}

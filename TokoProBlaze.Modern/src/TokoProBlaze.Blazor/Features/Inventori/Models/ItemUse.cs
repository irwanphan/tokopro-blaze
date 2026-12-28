namespace TokoProBlaze.Blazor.Features.Inventori.Models;

/// <summary>Qty positif berarti dipakai (stok berkurang).</summary>
public sealed record ItemUseDraftItem(string KodeBarang, decimal Qty, string Satuan, string Catatan = "", string KodeAset = "");

/// <param name="KodeAkun">Kosong berarti biayanya diposting ke Harga Pokok Penjualan.</param>
public sealed record ItemUseDraft(
    string NoForm, DateTime TglForm, string KodeGudang, string Catatan, List<ItemUseDraftItem> Items, string? KodeAkun = null);
public sealed record StoredItemUse(ItemUseDraft Draft, int Versi);
public sealed record ItemUseRow(
    string NoForm, DateTime TglForm, string Gudang, string TotalJenis, string Catatan, int Cetak, bool Hpp, string Akun, decimal Total);
public sealed record ItemUseDetailRow(
    string NoForm, DateTime Tanggal, string Gudang, string Kode, string Nama, decimal Qty, string Satuan, decimal HargaSatuan,
    decimal JumlahHarga, string AsetTetap, string CatatanItem, string Catatan, string Rak);
public sealed record ItemUseOption(string Kode, string Nama);
public sealed record ItemUseChoices(List<ItemUseOption> Accounts, List<ItemUseOption> Assets);

public sealed class ItemUseLine
{
    public TransferItemOption? Item { get; set; }
    public decimal Qty { get; set; } = 1;
    public string Satuan { get; set; } = "";
    public string Catatan { get; set; } = "";
    public string Aset { get; set; } = "";
    public List<TransferStock> Stock { get; set; } = [];
}

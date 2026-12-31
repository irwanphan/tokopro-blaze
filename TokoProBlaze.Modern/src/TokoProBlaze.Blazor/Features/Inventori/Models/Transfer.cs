namespace TokoProBlaze.Blazor.Features.Inventori.Models;

public sealed record TransferOptions(List<string> Warehouses, string Warehouse);
public sealed record TransferItemOption(string Kode, string Nama, string Satuan, List<string> Units);
public sealed record TransferDraftItem(string KodeBarang, decimal Qty, string Satuan, string Catatan = "");
public sealed record TransferDraft(
    string NoForm, DateTime TglForm, string GudangDari, string GudangTuju, string Catatan, List<TransferDraftItem> Items);
public sealed record StoredTransfer(TransferDraft Draft, int Versi);
public sealed record TransferRow(string NoForm, DateTime TglForm, string Dari, string Tuju, string Qty, string Catatan);
public sealed record TransferStock(string Gudang, decimal Qty, decimal QtyReady);

public sealed class TransferLine
{
    public TransferItemOption? Item { get; set; }
    public decimal Qty { get; set; } = 1;
    public string Satuan { get; set; } = "";
    public string Catatan { get; set; } = "";
    public DateTime? TglExpired { get; set; }
    public List<TransferStock> Stock { get; set; } = [];
}

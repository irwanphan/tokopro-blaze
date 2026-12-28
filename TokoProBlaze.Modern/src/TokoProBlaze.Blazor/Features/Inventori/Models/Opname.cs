namespace TokoProBlaze.Blazor.Features.Inventori.Models;

public sealed record OpnameDraftItem(string KodeBarang, decimal Qty1, decimal Qty2, decimal Qty3, decimal Qty4, string Catatan = "", string Catatan2 = "");
public sealed record OpnameDraft(string NoForm, DateTime TglForm, string KodeGudang, string Catatan, List<OpnameDraftItem> Items);
public sealed record StoredOpname(OpnameDraft Draft, int Versi, string NoKoreksi, List<decimal> QtyReady);
public sealed record OpnameRow(string NoForm, DateTime TglForm, string Gudang, string TotalJenis, string Catatan, int Cetak, string NoKoreksi);
public sealed record OpnameDetailRow(
    string NoForm, DateTime Tanggal, string Gudang, string Kode, string Nama, string QtyOpname, string QtyReady, string QtySelisih,
    string Rak, string CatatanItem, string Catatan, string NoKoreksi);
public sealed record OpnameStock(string Gudang, decimal QtyReady);
/// <param name="Satuan">Empat posisi satuan; kosong berarti tidak dipakai.</param>
public sealed record OpnameItem(string Kode, string Nama, List<string> Satuan, List<decimal> Isi, List<OpnameStock> Stok);

public sealed class OpnameLine
{
    public TransferItemOption? Item { get; set; }
    public OpnameItem? Info { get; set; }
    public decimal[] Qty { get; } = new decimal[4];
    public string Catatan { get; set; } = "";
    public string Catatan2 { get; set; } = "";
    /// <summary>Stok sistem yang sudah tersimpan untuk opname yang sedang diubah.</summary>
    public decimal? RecordedReady { get; set; }
}

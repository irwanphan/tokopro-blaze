namespace TokoProBlaze.Blazor.Features.Inventori.Models;

/// <summary>Baris konsinyasi yang masih bisa difaktur atau diretur.</summary>
public sealed record ConsignmentOutstanding(
    string NoForm, DateTime TglForm, int NoItem, string KodeBarang, string Nama, string Gudang, string Satuan, decimal Titip, decimal Terjual,
    decimal Teretur, decimal Sisa, decimal Harga, string Diskon, decimal DiskonRp, bool Pajak, string? KodePajak, decimal DiskonFaktur);

public sealed record ConsignmentReturnItem(string Konsinyasi, int KonsinyasiItem, string KodeBarang, string Satuan, decimal Qty, string Catatan = "");
public sealed record ConsignmentReturnDraft(
    string NoForm, DateTime TglForm, bool DariPemasok, string KodePihak, string KodeGudang, string Catatan, List<ConsignmentReturnItem> Items);
public sealed record StoredConsignmentReturn(ConsignmentReturnDraft Draft, int Versi);
public sealed record ConsignmentReturnRow(string NoForm, DateTime TglForm, string Jenis, string Pihak, string Gudang, string Konsinyasi, string Qty, string Catatan);

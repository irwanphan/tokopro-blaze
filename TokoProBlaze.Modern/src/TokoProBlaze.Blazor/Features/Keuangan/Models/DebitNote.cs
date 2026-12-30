namespace TokoProBlaze.Blazor.Features.Keuangan.Models;

public sealed record DebitNoteItem(string KodeBarang, decimal Qty, decimal Harga);
public sealed record DebitNoteDraft(string NoForm, DateTime TglForm, string KodePemasok, string Catatan, List<DebitNoteItem> Items);
public sealed record StoredDebitNote(DebitNoteDraft Draft, string? Halangan, int Versi);
public sealed record DebitNoteRow(string NoForm, DateTime TglForm, string KodePemasok, string Pemasok, decimal Total, string Lunas, string Dipakai, string Catatan);
public sealed record DebitNoteProduct(string Kode, string Nama, string Satuan, string KodeAkun, string NamaAkun);
public sealed record DebitNoteOptions(List<CashAccount> Pemasok, List<DebitNoteProduct> Barang);

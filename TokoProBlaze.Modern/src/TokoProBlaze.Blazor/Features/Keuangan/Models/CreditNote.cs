namespace TokoProBlaze.Blazor.Features.Keuangan.Models;

public sealed record CreditNoteItem(string KodeBarang, decimal Qty, decimal Harga);
public sealed record CreditNoteDraft(string NoForm, DateTime TglForm, string KodePelanggan, string Catatan, List<CreditNoteItem> Items);
public sealed record StoredCreditNote(CreditNoteDraft Draft, string? Halangan, int Versi);
public sealed record CreditNoteRow(string NoForm, DateTime TglForm, string KodePelanggan, string Pelanggan, decimal Total, string Lunas, string Dipakai, string Catatan);
public sealed record CreditNoteProduct(string Kode, string Nama, string Satuan, string KodeAkun, string NamaAkun);
public sealed record CreditNoteOptions(List<CashAccount> Pelanggan, List<CreditNoteProduct> Barang);

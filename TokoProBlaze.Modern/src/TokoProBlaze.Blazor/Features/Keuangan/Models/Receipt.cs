namespace TokoProBlaze.Blazor.Features.Keuangan.Models;

public sealed record ReceiptItem(string NoFaktur, decimal Bayar, decimal Diskon);
public sealed record ReceiptDraft(
    string NoForm, DateTime TglForm, DateTime TglSetor, string KodePelanggan, string? KodeKolektor, string KodeAkun, string Catatan, List<ReceiptItem> Items, decimal LebihBayar = 0);
public sealed record OpenInvoice(string NoFaktur, DateTime TglForm, DateTime JatuhTempo, string Salesman, decimal Total, decimal Sisa, string? Halangan);
public sealed record ReceiptCustomer(string Kode, string Nama);
public sealed record ReceiptAccount(string Kode, string Nama);
public sealed record ReceiptRow(string NoForm, DateTime TglForm, DateTime TglSetor, string Pelanggan, string Kolektor, string Akun, decimal Total, decimal Diskon, string Catatan);
public sealed record StoredReceipt(ReceiptDraft Draft, int Versi, List<OpenInvoice> Invoices);
public sealed record ReceiptOptions(List<ReceiptCustomer> Customers, List<ReceiptAccount> Accounts, List<string> Collectors, bool WajibKolektor);

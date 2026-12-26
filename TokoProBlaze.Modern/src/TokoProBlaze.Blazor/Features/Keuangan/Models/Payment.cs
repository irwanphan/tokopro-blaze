namespace TokoProBlaze.Blazor.Features.Keuangan.Models;

public sealed record PaymentItem(string Tipe, string NoFaktur, decimal Bayar, decimal Diskon);
public sealed record PaymentDraft(
    string NoForm, DateTime TglForm, DateTime TglSetor, string KodePemasok, string KodeAkun, string Catatan, List<PaymentItem> Items);
public sealed record OpenBill(string Tipe, string NoFaktur, DateTime TglForm, DateTime? JatuhTempo, string NotaPemasok, decimal Total, decimal Sisa, string? Halangan);
public sealed record PaymentSupplier(string Kode, string Nama);
public sealed record PaymentRow(string NoForm, DateTime TglForm, DateTime TglSetor, string Pemasok, string Akun, decimal Total, decimal Diskon, string Catatan);
public sealed record StoredPayment(PaymentDraft Draft, int Versi, List<OpenBill> Bills);
public sealed record PaymentOptions(List<PaymentSupplier> Suppliers, List<ReceiptAccount> Accounts);

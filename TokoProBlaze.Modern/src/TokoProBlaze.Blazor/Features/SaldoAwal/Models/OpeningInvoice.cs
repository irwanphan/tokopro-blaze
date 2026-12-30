using TokoProBlaze.Blazor.Features.Keuangan.Models;

namespace TokoProBlaze.Blazor.Features.SaldoAwal.Models;

public sealed record OpeningInvoiceDraft(
    string NoForm, DateTime Tanggal, int Termin, string KodeSyaratBayar, string KodeSalesman, string NotaPemasok, decimal Total);
/// <param name="Terkunci">Alasan baris tidak bisa diubah atau dihapus.</param>
public sealed record OpeningInvoice(OpeningInvoiceDraft Draft, string Terkunci);
public sealed record OpeningTerm(string Kode, string Nama, int Hari);
public sealed record OpeningInvoiceList(
    DateTime AwalPeriode, List<CashAccount> Pihak, List<OpeningTerm> Syarat, List<CashAccount> Salesman, List<OpeningInvoice> Rows);

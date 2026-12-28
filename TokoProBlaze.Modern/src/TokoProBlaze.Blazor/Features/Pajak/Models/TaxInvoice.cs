namespace TokoProBlaze.Blazor.Features.Pajak.Models;

public sealed record TaxInvoiceRow(string TipeForm, string NoForm, DateTime TglForm, string Pelanggan, string NamaPajak, string Npwp, string Nik,
    string NoFakturPajak, decimal Dpp, decimal Ppn, bool Tersimpan, bool Selisih, int Ekspor, string NotaPemasok);
public sealed record TaxInvoiceItem(string TipeForm, string NoForm, string NoFakturPajak);
public sealed record TaxInvoiceSave(int Year, int Month, bool Recalculate, List<TaxInvoiceItem> Items, bool Input = false);
public sealed record TaxExportRequest(DateTime From, DateTime To, List<string>? NoForms, bool Reference, bool LongName, bool Uppercase, bool SkipNumbered);
public sealed record TaxExportFile(string FileName, string Xml, int Count);

namespace TokoProBlaze.Blazor.Features.Pembelian.Models;

public sealed record PurchaseInvoiceRow(
    string NoForm, DateTime? TglForm, DateTime? JatuhTempo, string Pemasok, string Gudang,
    string TipeKirim, string StatusKirim, bool Lunas, string Catatan,
    decimal? SubTotal, decimal? Diskon, decimal? DPP, decimal? Pajak, decimal? TotalNet);

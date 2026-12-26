namespace TokoProBlaze.Blazor.Features.Penjualan.Models;

public sealed record SalesInvoiceRow(
    string NoForm, DateTime? TglForm, DateTime? JatuhTempo, string Pelanggan, string Salesman, string Gudang,
    string TipeKirim, string StatusKirim, bool Lunas, string Catatan,
    decimal? SubTotal, decimal? Diskon, decimal? DPP, decimal? Pajak, decimal? TotalNet);

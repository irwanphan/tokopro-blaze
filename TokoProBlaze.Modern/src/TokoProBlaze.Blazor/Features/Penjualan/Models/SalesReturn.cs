namespace TokoProBlaze.Blazor.Features.Penjualan.Models;

public sealed record SalesReturnItem(int NoItem, decimal Qty, DateTime? TglExpired = null, decimal? DiskonJumlah = null);
public sealed record SalesReturnDraft(
    string NoForm, DateTime TglForm, string KodePelanggan, string NoFaktur, string KodeGudang, string KodeSalesman, string Diskon,
    string Catatan, List<SalesReturnItem> Items);
public sealed record SalesReturnDetail(string KodeGudang, string KodeSalesman, string Diskon, List<TokoProBlaze.Blazor.Features.Pembelian.Models.ReturnableLine> Lines);
public sealed record ReturnCustomer(string Kode, string Nama);
public sealed record SalesReturnOptions(
    List<ReturnCustomer> Customers, List<TokoProBlaze.Blazor.Features.Pembelian.Models.ReturnWarehouse> Warehouses, List<string> Salesmen);
public sealed record SalesReturnRow(string NoForm, DateTime TglForm, string Pelanggan, string NoFaktur, string Gudang, string Salesman, decimal Total, bool Lunas, string Catatan);
public sealed record StoredSalesReturn(SalesReturnDraft Draft, string Versi, SalesReturnDetail Detail);
public sealed record SalesReturnTotals(decimal SubTotal, decimal Diskon, decimal Dpp, decimal Pajak, decimal Total);

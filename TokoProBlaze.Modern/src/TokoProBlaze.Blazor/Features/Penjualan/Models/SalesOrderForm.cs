namespace TokoProBlaze.Blazor.Features.Penjualan.Models;

public sealed record SalesOrderTotals(decimal SubTotal, decimal Diskon, decimal Dpp, decimal Pajak, decimal Total, List<decimal> Jumlah);
public sealed record StoredSalesOrder(SalesDraft Draft, string Versi, List<SalesItemOption> Items);
public sealed record SalesOrderRow(string NoForm, DateTime TglForm, string Pelanggan, string Salesman, string NoPO, decimal Total, string Status, string Catatan);

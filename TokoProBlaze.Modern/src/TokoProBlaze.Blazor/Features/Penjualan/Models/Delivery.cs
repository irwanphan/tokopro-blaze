namespace TokoProBlaze.Blazor.Features.Penjualan.Models;

public sealed record DeliveryCustomer(string Kode, string Nama);
public sealed record DeliveryOptions(List<DeliveryCustomer> Customers, List<string> Warehouses, string Warehouse);
public sealed record DeliveryDraftItem(string Pesanan, int PesananItem, decimal Qty);
public sealed record DeliveryDraft(
    string NoForm, DateTime TglForm, string KodePelanggan, string KodeGudang, string Catatan, List<DeliveryDraftItem> Items);
public sealed record StoredDelivery(DeliveryDraft Draft, int Versi);
public sealed record DeliveryRow(string NoForm, DateTime TglForm, string Pelanggan, string Salesman, string Gudang, string Pesanan, string Qty, decimal Total);
public sealed record DeliveryOrderLine(
    string Pesanan, DateTime TglPesanan, int PesananItem, string KodeBarang, string Nama, decimal Dipesan, decimal Sisa, string Satuan);

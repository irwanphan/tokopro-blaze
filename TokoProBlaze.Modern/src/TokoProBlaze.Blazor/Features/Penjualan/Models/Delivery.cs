namespace TokoProBlaze.Blazor.Features.Penjualan.Models;

public sealed record DeliveryCustomer(string Kode, string Nama, string Salesman, string? KodeJasaKirim, string? KodePajak);
public sealed record DeliveryOptions(
    List<DeliveryCustomer> Customers, List<string> Warehouses, string Warehouse, List<string> Salesmen, List<string> Couriers, List<string> Taxes, SalesExtras Fitur);
public sealed record DeliveryDraftItem(string Pesanan, int PesananItem, decimal Qty, string? KodeBarang = null, string? Satuan = null,
    string? Faktur = null, int FakturItem = 0, string NoPacking = "");
public sealed record DeliveryItemOption(string Kode, string Nama, string Satuan, List<string> Units);

public sealed class DeliveryManualLine
{
    public DeliveryItemOption? Item { get; set; }
    public decimal Qty { get; set; } = 1;
    public string Satuan { get; set; } = "";
    public string NoPacking { get; set; } = "";
}
public sealed record DeliveryDraft(
    string NoForm, DateTime TglForm, string KodePelanggan, string KodeGudang, string Catatan, List<DeliveryDraftItem> Items,
    string? KodeSalesman = null, string? KodeJasaKirim = null, string? KodePajak = null, string? Alamat = null, decimal BiayaKirim = 0);
public sealed record StoredDelivery(DeliveryDraft Draft, int Versi);
public sealed record DeliveryRow(string NoForm, DateTime TglForm, string Pelanggan, string Salesman, string Gudang, string Pesanan, string Qty, decimal Total);
public sealed record DeliveryOrderLine(
    string Pesanan, DateTime TglPesanan, int PesananItem, string KodeBarang, string Nama, decimal Dipesan, decimal Sisa, string Satuan);

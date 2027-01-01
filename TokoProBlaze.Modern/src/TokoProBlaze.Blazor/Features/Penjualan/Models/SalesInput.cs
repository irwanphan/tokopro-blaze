namespace TokoProBlaze.Blazor.Features.Penjualan.Models;

public sealed record SalesCustomer(
    string Kode, string Nama, string? KodeSyaratBayar, string? KodePajak, bool Inclusive, string Salesman, string? KodeJasaKirim, string KodeHarga);
public sealed record SalesUnit(string Satuan, decimal Harga, string Diskon, decimal DiskonRp);
public sealed record SalesItemOption(string Kode, string Nama, bool Pajak, string Satuan, List<SalesUnit> Units);
public sealed record SalesOptions(
    List<SalesCustomer> Customers, List<string> Salesmen, List<string> Warehouses, List<string> PaymentTerms, List<string> Taxes,
    List<string> Couriers, string Warehouse, TokoProBlaze.Blazor.Features.Pembelian.Models.DiscountColumns Kolom, SalesExtras Fitur, List<ChargeAccount> Akun);

public sealed record SalesExtras(bool Biaya, bool Packing, bool NoPO);
public sealed record ChargeAccount(string Kode, string Nama);
public sealed record SalesCharge(string KodeAkun, decimal Jumlah, string Catatan = "", string? KodePajak = null, string PersenPajak = "");

/// <summary>Satu baris Biaya-Biaya di layar.</summary>
public sealed class ChargeLine
{
    public string Akun { get; set; } = "";
    public decimal Jumlah { get; set; }
    public string Catatan { get; set; } = "";
    public string? KodePajak { get; set; }
    public string PersenPajak { get; set; } = "";
}

public sealed record SalesDraftItem(string KodeBarang, decimal Qty, string Satuan, decimal HargaSatuan, string Diskon, decimal DiskonRp, bool? Pajak, string? Pesanan, int PesananItem,
    string? Pengiriman = null, int PengirimanItem = 0, string? KodeGudang = null, string? Konsinyasi = null, int KonsinyasiItem = 0, decimal DiskonJumlah = 0, string NoPacking = "");
public sealed record SalesDraft(
    string NoForm, DateTime TglForm, string KodePelanggan, string KodeSalesman, string KodeGudang, string? KodeSyaratBayar,
    string? KodePajak, string? KodeJasaKirim, decimal Diskon, string Catatan, List<SalesDraftItem> Items, bool Promo = false, string NoPO = "", bool KirimNanti = false,
    List<SalesCharge>? Biaya = null);
public sealed record SalesTotals(
    decimal SubTotal, decimal Diskon, decimal Dpp, decimal Pajak, decimal Total, List<decimal> Jumlah, string? Peringatan,
    bool PerluPassword, List<string> DiskonBaris, List<SalesBonus> Bonus, string DiskonPromo, List<decimal> Potongan, decimal Biaya = 0);
public sealed record SalesBonus(string KodeBarang, string Nama, decimal Qty, string Satuan, string Promo);

public sealed record SalesOrderLine(int NoItem, string KodeBarang, decimal Sisa, string Satuan, decimal Harga, string Diskon, decimal DiskonRp, bool Pajak, decimal DiskonJumlah = 0);
public sealed record SalesOrder(
    string NoForm, DateTime TglForm, string Salesman, string? KodeJasaKirim, string? KodeSyaratBayar, string? KodePajak,
    decimal Diskon, string Catatan, List<SalesOrderLine> Lines, List<SalesItemOption> Items);

public sealed record StoredSales(SalesDraft Draft, int Versi, List<SalesItemOption> Items);

/// <summary>Satu baris di layar input.</summary>
public sealed class SalesLine
{
    public SalesItemOption? Item { get; set; }
    public decimal Qty { get; set; } = 1;
    public string Satuan { get; set; } = "";
    public decimal Harga { get; set; }
    public string Diskon { get; set; } = "";
    public decimal DiskonRp { get; set; }
    public decimal DiskonJumlah { get; set; }
    public bool Pajak { get; set; }
    public string? Pesanan { get; set; }
    public int PesananItem { get; set; }
    public string? Pengiriman { get; set; }
    public int PengirimanItem { get; set; }
    public string? Konsinyasi { get; set; }
    public int KonsinyasiItem { get; set; }
    /// <summary>Kosong berarti gudang bawaan faktur.</summary>
    public string? Gudang { get; set; }
    public string NoPacking { get; set; } = "";
}

public sealed record SalesDeliveryLine(int NoItem, string KodeBarang, decimal Qty, string Satuan, decimal Harga, string Diskon, decimal DiskonRp, bool Pajak, string Gudang = "", decimal DiskonJumlah = 0, string NoPacking = "");
public sealed record SalesDelivery(
    string NoForm, DateTime TglForm, string Salesman, string Gudang, string? KodeJasaKirim, string? KodeSyaratBayar, string? KodePajak,
    string Catatan, List<SalesDeliveryLine> Lines, List<SalesItemOption> Items, decimal BiayaKirim = 0);

public sealed record SalesConsignments(List<TokoProBlaze.Blazor.Features.Inventori.Models.ConsignmentOutstanding> Lines, List<SalesItemOption> Items);

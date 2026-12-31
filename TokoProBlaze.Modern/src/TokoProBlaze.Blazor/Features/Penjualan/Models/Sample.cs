using TokoProBlaze.Blazor.Features.Inventori.Models;

namespace TokoProBlaze.Blazor.Features.Penjualan.Models;

/// <summary>Qty positif berarti diberikan sebagai sampel (stok berkurang).</summary>
public sealed record SampleDraftItem(string KodeBarang, decimal Qty, string Satuan, string Catatan = "");

/// <param name="KodeAkun">Kosong berarti biayanya diposting ke Harga Pokok Penjualan.</param>
public sealed record SampleDraft(
    string NoForm, DateTime TglForm, string KodePelanggan, string Alamat, string KodeSalesman, string KodeGudang, string KodeJasaKirim,
    string Catatan, List<SampleDraftItem> Items, string? KodeAkun = null);
public sealed record StoredSample(SampleDraft Draft, int Versi);
public sealed record SampleRow(
    string NoForm, DateTime TglForm, string Pelanggan, string Salesman, string Gudang, string TotalJenis, string TotalQty, string Catatan,
    string Akun, decimal Total);
public sealed record SampleOption(string Kode, string Nama);
public sealed record SampleCustomer(string Kode, string Nama, string Alamat, string KodeJasaKirim, string KodeSalesman);
public sealed record SampleChoices(List<SampleOption> Accounts, List<SampleCustomer> Customers, List<string> Salesmen, List<string> Couriers, Dictionary<string, string> MataUang);

public sealed class SampleLine
{
    public TransferItemOption? Item { get; set; }
    public decimal Qty { get; set; } = 1;
    public string Satuan { get; set; } = "";
    public string Catatan { get; set; } = "";
    public List<TransferStock> Stock { get; set; } = [];
}

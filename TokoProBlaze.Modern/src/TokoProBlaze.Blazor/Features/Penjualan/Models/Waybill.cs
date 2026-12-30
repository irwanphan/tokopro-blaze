namespace TokoProBlaze.Blazor.Features.Penjualan.Models;

public sealed record WaybillSourceRef(string Tipe, string NoForm);

public sealed record WaybillSource(string Tipe, string NoForm, DateTime TglForm, string KodePelanggan, string Pelanggan, string TotalJenis, bool Selected);

public sealed class WaybillLine
{
    public string NamaBarang { get; set; } = "";
    public string Qty { get; set; } = "";
    public string Catatan { get; set; } = "";
}

public sealed record WaybillDraft(
    string NoForm, DateTime TglForm, string KodePelanggan, string Alamat, string KodeJasaKirim, string NoKB, string Catatan,
    bool Impor, List<WaybillSourceRef> Sources, List<WaybillLine> Lines);

public sealed record StoredWaybill(WaybillDraft Draft, string Versi);

public sealed record WaybillRow(string NoForm, DateTime TglForm, string Pelanggan, string JasaKirim, string NoKB, string TotalJenis, string Sumber, string Catatan);

public sealed record WaybillCustomer(string Kode, string Nama, string Alamat, string KodeJasaKirim);

public sealed record WaybillOptions(List<WaybillCustomer> Customers, List<string> Couriers, bool BolehUbahImpor);

namespace TokoProBlaze.Blazor.Features.Penjualan.Models;

public sealed record CollectionRef(string Tipe, string NoForm);
public sealed record CollectionDraft(
    string NoForm, DateTime TglForm, string KodeKolektor, string Catatan,
    string? KodeSalesman, string? KodeTipePelanggan, string? KodeAreaPelanggan, string? KodeRutePelanggan,
    bool HanyaJatuhTempo, List<CollectionRef> Items);
public sealed record CollectionInvoice(
    string Tipe, string NoForm, DateTime TglForm, DateTime? JatuhTempo, string KodePelanggan, string NamaPelanggan,
    string Alamat, string KodeSalesman, string KodeTipePelanggan, string KodeAreaPelanggan, string KodeRutePelanggan,
    decimal TotalNet, decimal DiskonSB, decimal Piutang, int Titip = 0)
{
    /// <summary>Baris rekap menyimpan "nomor daftar asal#kode pelanggan"; yang ditampilkan hanya nomornya.</summary>
    public string Nomor => Tipe == "TG" ? $"{NoForm.Split('#')[0]} (rekap titip)" : NoForm;
}
public sealed record StoredCollection(CollectionDraft Draft, string Status, string Versi, List<CollectionInvoice> Invoices);
public sealed record CollectionRow(string NoForm, DateTime TglForm, string Kolektor, int JumlahNota, decimal Total, string Status, string Catatan)
{
    public string StatusName => Status == "T" ? "Kembali" : "Menunggu";
}
public sealed record CollectionOption(string Kode, string Nama);
public sealed record CollectionOptions(
    List<CollectionOption> Kolektor, List<CollectionOption> Salesman, List<CollectionOption> TipePelanggan,
    List<CollectionOption> AreaPelanggan, List<CollectionOption> RutePelanggan);

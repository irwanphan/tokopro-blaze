namespace TokoProBlaze.Blazor.Features.Pembelian.Models;

public sealed record PayableRow(
    string Tipe, string KodePemasok, string NamaPemasok, string NoForm, string NoTampil, DateTime TglForm, DateTime? JatuhTempo, int Umur,
    string NotaPemasok, DateTime? TglPemasok, DateTime? TglTiba, string MataUang, decimal Total, decimal Terutang);

public sealed record PayableCardRow(
    DateTime? Tanggal, string Tipe, string NoForm, string Keterangan, decimal? Debet, decimal? Kredit, decimal Saldo, string NoFakturPajak);

public sealed record ReportSupplier(string Kode, string Nama);

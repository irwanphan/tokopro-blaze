namespace TokoProBlaze.Blazor.Features.Penjualan.Models;

public sealed record ReceivableRow(
    string Tipe, string KodePelanggan, string NamaPelanggan, string KodeSalesman, string NamaSalesman, string Area, string TipePelanggan,
    string NoForm, string NoTampil, DateTime TglForm, DateTime? JatuhTempo, int Umur, string MataUang, decimal Total, decimal Terutang,
    decimal PpnDipungut, decimal PiutangGiro, string NoGiro, string NoTeretur, string Catatan);

public sealed record ReceivableCardRow(
    DateTime? Tanggal, string Tipe, string NoForm, string Keterangan, decimal? Debet, decimal? Kredit, decimal Saldo, string NoFakturPajak);

public sealed record ReportCustomer(string Kode, string Nama);

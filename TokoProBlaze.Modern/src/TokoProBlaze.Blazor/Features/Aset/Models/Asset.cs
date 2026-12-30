namespace TokoProBlaze.Blazor.Features.Aset.Models;

public sealed record AssetRow(
    string Kode, string Nama, string Jenis, string Merk, string Tipe, string SN, string Operator, string Kelompok,
    decimal NilaiBuku, string AkunAset, string AkunAkumulasi, string AkunBiaya, string Catatan, bool AsetAwal,
    string NoRef, DateTime? TglPerolehan, string KodePemasok, string NamaPemasok, decimal HargaBeli, decimal NilaiPengakuan,
    string Metode, int? MasaPakai, decimal? Persentase, decimal? NilaiSisa, string Posting, string SusutPer,
    string Status, DateTime? TglPelepasan, string Pelanggan, decimal HargaJual);
public sealed record DepreciationRow(
    string Kode, string Nama, int BulanKe, DateTime? TglPosting, DateTime? TglBeli, decimal HargaBeli, decimal NilaiPengakuan,
    decimal Jumlah, decimal Total, decimal NilaiBuku, string Jenis, string Merk, string Tipe, string SN, string Operator, string Kelompok);
public sealed record DepreciationLine(DateTime? Tgl, string Keterangan, decimal? Jumlah, decimal NilaiBuku, bool Awal);
public sealed record AssetDepreciation(string Kode, string Nama, string Uraian, List<DepreciationLine> Baris);

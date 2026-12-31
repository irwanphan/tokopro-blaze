using TokoProBlaze.Blazor.Features.Keuangan.Models;

namespace TokoProBlaze.Blazor.Features.Aset.Models;

public sealed record AcquisitionDraft(
    string Kode, string Nama, string Jenis, string Merk, string Tipe, string SN, string Operator, string Catatan,
    string NoRef, DateTime TglPerolehan, string KodePemasok, decimal HargaBeli, decimal NilaiPengakuan,
    string KodeAkunAset, string KodeAkunAkumulasi, string KodeAkunBiaya, string KodeAkunSelisih,
    string Metode, int MasaPakai, string Posting, int Tanggal, int Bulan, bool MulaiBerikutnya,
    bool AdaNilaiSisa, decimal NilaiSisa, string Via1, decimal Jumlah1, string Via2, decimal Jumlah2);
public sealed record AcquisitionOptions(List<CashAccount> Akun, List<CashAccount> Kas, List<CashAccount> Pemasok);
public sealed record StoredAcquisition(AcquisitionDraft Draft, string Terkunci);
public sealed record DisposalDraft(
    string Kode, string Status, DateTime TglPelepasan, string NoRef, string KodePelanggan, decimal HargaJual,
    string KodeAkunSelisih, string KodeAkunBiaya, string Via1, decimal Jumlah1, string Via2, decimal Jumlah2);
/// <param name="Draft">Pelepasan yang tersimpan; null kalau aset belum dilepas.</param>
/// <param name="Terkunci">Alasan pelepasan tidak bisa dihapus dari web.</param>
public sealed record DisposalView(string Kode, string Nama, decimal NilaiPengakuan, decimal NilaiBuku, DisposalDraft? Draft, string Terkunci);
public sealed record DisposalOptions(List<CashAccount> Aset, List<CashAccount> Akun, List<CashAccount> Kas, List<CashAccount> Pelanggan);
public sealed record OpeningAssetDraft(
    string Kode, string Nama, string Metode, int MasaPakai, string Posting, int Tanggal, int Bulan, bool MulaiBerikutnya,
    bool AdaNilaiSisa, decimal NilaiSisa, string KodeAkunAset, string KodeAkunAkumulasi, string KodeAkunBiaya,
    string NoRef, DateTime TglPerolehan, string KodePemasok, decimal HargaBeli, decimal NilaiPengakuan, string Catatan,
    string Jenis = "", string Merk = "", string Tipe = "", string SN = "", string Operator = "");
/// <param name="Terkunci">Alasan baris tidak bisa diubah atau dihapus.</param>
public sealed record OpeningAsset(OpeningAssetDraft Draft, decimal Penyusutan, string Terkunci);
public sealed record OpeningAssetList(DateTime AwalPeriode, List<OpeningAsset> Rows, List<CashAccount> Akun, List<CashAccount> Pemasok);
public sealed record AssetCardRow(
    DateTime TglForm, string NoForm, string TipeForm, string Keterangan, string KodeBarang, string NamaBarang, decimal? Qty, string Satuan,
    decimal? HargaSatuan, string Diskon, string DiskonRp, bool Pajak, decimal? JumlahHarga, string KodeProyek);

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

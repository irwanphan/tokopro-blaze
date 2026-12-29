using TokoProBlaze.Blazor.Features.Keuangan.Models;

namespace TokoProBlaze.Blazor.Features.Inventori.Models;

public sealed record PriceLine(string Kode, string Nama, string IsiSatuan, string QtyTotal, string QtyReady, decimal Qty2, decimal Qty3, decimal Qty4,
    bool SatuanOtomatis, decimal? HargaBeli, DateTime? TglHarga, string KodeHarga, List<decimal> Harga, List<string> Diskon, List<decimal?> Margin);
public sealed record PriceListData(List<CashAccount> KodeHarga, List<CashAccount> Gudang, bool BolehUbah, bool BolehLihatBeli, List<PriceLine> Baris);
public sealed record PrintHeader(string Perusahaan, string User, string Waktu);
public sealed record PriceChange(string Kode, string KodeHarga, List<decimal> Harga, List<string> Diskon, List<decimal> HargaLama, List<string> DiskonLama);

public sealed record ExcelFile(string Nama, byte[] Isi);
public sealed record PriceExportRequest(bool Aktif, List<string> TanpaKodeHarga, string Cari);
public sealed record PriceImportRequest(byte[] Isi, string? Sheet, bool Simpan);
public sealed record PriceImportRow(int Baris, string Kode, string Nama, string KodeHarga, List<string> Perubahan, string? Masalah);
public sealed record PriceImportResult(List<string> Sheets, string Sheet, List<string> Kolom, List<PriceImportRow> Baris, bool Tersimpan);

public sealed record PriceScheduleEntry(DateOnly Tanggal, string Oleh, DateTime Diunggah, DateTime? Diterapkan, string Hasil);
public sealed record PriceScheduleList(DateOnly HariIni, bool BolehUbah, List<PriceScheduleEntry> Jadwal);
public sealed record PriceScheduleRequest(DateOnly Tanggal, byte[] Isi, bool Simpan);

/// <param name="Kode">Kode barang yang sedang tampil di Price List.</param>
/// <param name="Untuk">1-4 harga satuan, 5-8 diskon satuan, D satuan default, K satuan terkecil.</param>
/// <param name="Bulat">"" tanpa pembulatan, "UP" ke atas, "DOWN" ke bawah.</param>
public sealed record SetPriceRequest(List<string> Kode, List<string> KodeHarga, string Untuk, string Dasar, string Tipe, decimal Nilai,
    bool Otomatis, string Bulat, decimal BulatNilai, string Diskon, bool Simpan);
public sealed record SetPriceRow(string Kode, string Nama, string KodeHarga, List<string> Perubahan);
public sealed record SetPriceResult(List<SetPriceRow> Baris, int Dilewati, bool Tersimpan);
public sealed record SetPriceOptions(List<CashAccount> Dasar, List<CashAccount> Untuk);

/// <summary>Baris grid yang bisa diedit; nilai aslinya tetap ada di <see cref="Line"/>.</summary>
public sealed class PriceRow(PriceLine line)
{
    public PriceLine Line { get; } = line;
    public string Kode => Line.Kode;
    public string Nama => Line.Nama;
    public string IsiSatuan => Line.IsiSatuan;
    public string QtyTotal => Line.QtyTotal;
    public string QtyReady => Line.QtyReady;
    public string KodeHarga => Line.KodeHarga;
    public decimal? HargaBeli => Line.HargaBeli;
    public DateTime? TglHarga => Line.TglHarga;

    public decimal Harga1 { get; set; } = line.Harga[0];
    public decimal Harga2 { get; set; } = line.Harga[1];
    public decimal Harga3 { get; set; } = line.Harga[2];
    public decimal Harga4 { get; set; } = line.Harga[3];
    public string Diskon1 { get; set; } = line.Diskon[0];
    public string Diskon2 { get; set; } = line.Diskon[1];
    public string Diskon3 { get; set; } = line.Diskon[2];
    public string Diskon4 { get; set; } = line.Diskon[3];
    public decimal? Margin1 => Line.Margin[0];
    public decimal? Margin2 => Line.Margin[1];
    public decimal? Margin3 => Line.Margin[2];
    public decimal? Margin4 => Line.Margin[3];

    private List<decimal> Harga => [Harga1, Harga2, Harga3, Harga4];
    private List<string> Diskon => [Diskon1, Diskon2, Diskon3, Diskon4];
    public bool Changed => !Harga.SequenceEqual(Line.Harga) || !Diskon.SequenceEqual(Line.Diskon);
    public PriceChange Change() => new(Kode, KodeHarga, Harga, Diskon, Line.Harga, Line.Diskon);

    public bool Uses(int unit) => unit == 1 || Quantity(unit) != 0;
    private decimal Quantity(int unit) => unit switch { 2 => Line.Qty2, 3 => Line.Qty3, 4 => Line.Qty4, _ => 1 };

    /// <summary>Seperti desktop: barang dengan kalkulasi otomatis menyesuaikan harga satuan lainnya.</summary>
    public void SetHarga(int unit, decimal value)
    {
        if (!Uses(unit)) return;
        Put(unit, value);
        if (!Line.SatuanOtomatis) return;

        var largest = value;
        for (var u = 2; u <= unit; u++)
        {
            if (Quantity(u) != 0) largest *= Quantity(u);
        }

        var divisor = 1m;
        for (var u = 1; u <= 4; u++)
        {
            if (Quantity(u) != 0) divisor *= Quantity(u);
            if (u != unit) Put(u, Quantity(u) == 0 ? 0 : Math.Round(largest / divisor, 8));
        }
    }

    private void Put(int unit, decimal value)
    {
        if (unit == 1) Harga1 = value;
        else if (unit == 2) Harga2 = value;
        else if (unit == 3) Harga3 = value;
        else Harga4 = value;
    }
}

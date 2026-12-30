using TokoProBlaze.Blazor.Features.Keuangan.Models;

namespace TokoProBlaze.Blazor.Features.SaldoAwal.Models;

public sealed record OpeningStockLine(string Kode, decimal Qty1, decimal Qty2, decimal Qty3, decimal Qty4, decimal HargaSatuan, string KodePajak);
public sealed record OpeningStockRow(
    string Kode, string Nama, string Satuan1, string Satuan2, string Satuan3, string Satuan4,
    decimal Qty1, decimal Qty2, decimal Qty3, decimal Qty4, decimal HargaSatuan, string KodePajak, decimal JumlahHarga,
    string IsiSatuan, string Rak, decimal HargaPpn, bool HargaKosong, string AkunInventori, bool NonAktif);
public sealed record OpeningStockList(
    List<CashAccount> Gudang, List<string> Pajak, List<OpeningStockRow> Rows, decimal TotalGudang, string Terkunci);

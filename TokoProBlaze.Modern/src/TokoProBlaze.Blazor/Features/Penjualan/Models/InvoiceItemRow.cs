namespace TokoProBlaze.Blazor.Features.Penjualan.Models;

public sealed record InvoiceItemRow(
    string NoForm, DateTime TglForm, string KodeBarang, string NamaBarang, string Grup, string Merk, string Divisi, string Gudang,
    string KodeSalesman, string NamaSalesman, string KodePelanggan, string NamaPelanggan, string Kota, string Area, string TipePelanggan,
    decimal Qty, string Satuan, decimal QtyKecil, string SatuanKecil, decimal HargaSatuan, string Diskon, decimal DiskonRp, bool Pajak,
    decimal JumlahHarga, decimal DiskonItem, decimal DiskonFaktur, decimal JumlahNet, decimal Dpp, decimal Ppn, decimal BiayaKirim, decimal Total,
    string MataUang, string NoFakturPajak, string Catatan);

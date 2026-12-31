namespace TokoProBlaze.Blazor.Features.Cetak.Models;

public sealed record PrintItem(string Name, string Type, double X, double Y, double Width, double Height,
    string Font, double FontSize, bool Bold, bool Italic, string Align, bool Border, bool Visible, string Text, string Tag, string Symbology, bool Ellipse, double PaddingLeft, double PaddingRight);

/// <summary>Ukuran dalam milimeter.</summary>
public sealed record PrintLayout(double PageWidth, double PageHeight, List<PrintItem> Items);

public sealed record PrintProduct(string Kode, string Nama, string MataUang);
public sealed record PrintUnit(int Tingkat, string Satuan, string Barcode, decimal Harga);
public sealed record PrintProductDetail(PrintProduct Barang, List<PrintUnit> Satuan, List<string> Rak, Dictionary<string, string> Kolom);
public sealed record PrintSettings(string TipeBarcode, string KodeHarga, List<string> DaftarHarga);
public sealed record PrintPartner(string Kode, string Nama, string Alamat, string Kota, string Telp, Dictionary<string, string> Kolom);
public sealed record PrintReceipt(string NoForm, Dictionary<string, string> Kolom);

namespace TokoProBlaze.Blazor.Features.Inventori.Models;

public sealed class WarehouseStockRow
{
    public string Kode { get; init; } = "";
    public string Nama { get; init; } = "";
    public string IsiSatuan { get; init; } = "";
    public string Tipe { get; init; } = "";
    public string Ukuran { get; init; } = "";
    public string Divisi { get; init; } = "";
    public string Grup { get; init; } = "";
    public string Merk { get; init; } = "";
    public string Catatan { get; init; } = "";
    public string Barcode1 { get; init; } = "";
    public string Barcode2 { get; init; } = "";
    public string Barcode3 { get; init; } = "";
    public string Barcode4 { get; init; } = "";
    public string QtyMin { get; init; } = "";
    public string QtyReorder { get; init; } = "";
    public string SatuanDef { get; init; } = "";
    public string NonAktif { get; init; } = "";
    public DateTime? TglBuat { get; init; }
    public string Pemasok { get; init; } = "";
    public string MuBeli { get; init; } = "";
    public decimal HargaBeli1 { get; init; }
    public decimal HargaBeli2 { get; init; }
    public decimal HargaBeli3 { get; init; }
    public decimal HargaBeli4 { get; init; }
    public decimal HargaBeliK { get; init; }
    public string DiskonBeli { get; init; } = "";
    public decimal Hpp1 { get; init; }
    public decimal Hpp2 { get; init; }
    public decimal Hpp3 { get; init; }
    public decimal Hpp4 { get; init; }
    public decimal HppK { get; init; }
    public decimal MarginMinimal { get; init; }
    public string MuJual { get; init; } = "";
    public decimal HargaJual1 { get; init; }
    public decimal HargaJual2 { get; init; }
    public decimal HargaJual3 { get; init; }
    public decimal HargaJual4 { get; init; }
    public string Diskon1 { get; init; } = "";
    public string Diskon2 { get; init; } = "";
    public string Diskon3 { get; init; } = "";
    public string Diskon4 { get; init; } = "";
    public string Pajak { get; init; } = "";
    public string Custom1 { get; init; } = "";
    public string Custom2 { get; init; } = "";
    public string Custom3 { get; init; } = "";
    public string Custom4 { get; init; } = "";
    public string Custom5 { get; init; } = "";
    public string TotalGudang { get; init; } = "";
    public string QtyPesanan { get; init; } = "";
    public string QtyNet { get; init; } = "";
    public bool Aktif { get; init; }
    /// <summary>Stok dan rak per gudang, urut seperti daftar gudang.</summary>
    public List<string> Qty { get; init; } = [];
    public List<string> Rak { get; init; } = [];

    // Kolom grid harus berupa properti supaya susunannya bisa disimpan.
    public string Gudang1 => At(Qty, 0);
    public string Gudang2 => At(Qty, 1);
    public string Gudang3 => At(Qty, 2);
    public string Gudang4 => At(Qty, 3);
    public string Gudang5 => At(Qty, 4);
    public string Gudang6 => At(Qty, 5);
    public string Gudang7 => At(Qty, 6);
    public string Gudang8 => At(Qty, 7);
    public string Gudang9 => At(Qty, 8);
    public string Gudang10 => At(Qty, 9);
    public string Gudang11 => At(Qty, 10);
    public string Gudang12 => At(Qty, 11);
    public string Gudang13 => At(Qty, 12);
    public string Gudang14 => At(Qty, 13);
    public string Gudang15 => At(Qty, 14);
    public string Gudang16 => At(Qty, 15);
    public string Gudang17 => At(Qty, 16);
    public string Gudang18 => At(Qty, 17);
    public string Gudang19 => At(Qty, 18);
    public string Gudang20 => At(Qty, 19);
    public string NamaRak1 => At(Rak, 0);
    public string NamaRak2 => At(Rak, 1);
    public string NamaRak3 => At(Rak, 2);
    public string NamaRak4 => At(Rak, 3);
    public string NamaRak5 => At(Rak, 4);
    public string NamaRak6 => At(Rak, 5);
    public string NamaRak7 => At(Rak, 6);
    public string NamaRak8 => At(Rak, 7);
    public string NamaRak9 => At(Rak, 8);
    public string NamaRak10 => At(Rak, 9);
    public string NamaRak11 => At(Rak, 10);
    public string NamaRak12 => At(Rak, 11);
    public string NamaRak13 => At(Rak, 12);
    public string NamaRak14 => At(Rak, 13);
    public string NamaRak15 => At(Rak, 14);
    public string NamaRak16 => At(Rak, 15);
    public string NamaRak17 => At(Rak, 16);
    public string NamaRak18 => At(Rak, 17);
    public string NamaRak19 => At(Rak, 18);
    public string NamaRak20 => At(Rak, 19);

    private static string At(List<string> values, int index) => index < values.Count ? values[index] : "";
}

public sealed record WarehouseStock(List<string> Warehouses, List<WarehouseStockRow> Rows);
public sealed record WarehouseRack(string Gudang, string Rak);

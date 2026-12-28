using System.Globalization;

namespace TokoProBlaze.Infrastructure;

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

/// <summary>Daftar "Barang per Gudang" TokoPro: stok tiap gudang berdampingan, beserta rak dan harga.</summary>
public sealed class LegacyMySqlWarehouseStock(string connectionString)
{
    public async Task<WarehouseStock> ListAsync(bool total, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var warehouses = (await work.Rows("SELECT Kode FROM tbgudang WHERE bNonAktif='0' ORDER BY Kode")).Select(r => Text(r["Kode"])).ToList();
        var priceCode = await work.Row("SELECT Kode FROM tbkodehargajual WHERE NoUrut='0' LIMIT 1");

        Dictionary<string, object?> values = new()
        {
            ["tipe"] = total ? "T" : "R",
            ["harga"] = priceCode is null ? "" : Text(priceCode["Kode"]),
        };
        var columns = new System.Text.StringBuilder();
        for (var i = 0; i < warehouses.Count; i++)
        {
            values[$"g{i}"] = warehouses[i];
            columns.Append($", GET_QTY(b.Kode, @g{i}, @tipe, ' ', ',') Gudang_{i}")
                .Append($", IFNULL((SELECT Rak FROM tbqty WHERE KodeBarang=b.Kode AND KodeGudang=@g{i} LIMIT 1),'') Rak_{i}");
        }

        // Harga per satuan lebih kecil = harga satuan #1 dibagi isinya, sama dengan desktop.
        var sql = $"""
            SELECT b.*, h.HargaSatuan1, h.HargaSatuan2, h.HargaSatuan3, h.HargaSatuan4, h.DiskonSatuan1, h.DiskonSatuan2, h.DiskonSatuan3, h.DiskonSatuan4,
              NOTE_FORMAT(b.Catatan) sCatatan,
              QTY_FORMAT(b.Kode, b.QtyMin_Qty, b.QtyMin_Satuan, ' ', ',') QtyMin,
              QTY_FORMAT(b.Kode, b.QtyReorder_Qty, b.QtyReorder_Satuan, ' ', ',') QtyReorder,
              QTY_FORMAT(b.Kode, {(total ? "q.QtyTotal" : "q.QtyReady")}-IFNULL(pj.QtyPesanan,0), NULL, ' ', ',') QtyNet,
              QTY_FORMAT(b.Kode, IFNULL({(total ? "q.QtyTotal" : "q.QtyReady")},0), NULL, ' ', ',') TotalGudang,
              IF(pj.QtyPesanan IS NULL,'',QTY_FORMAT(b.Kode, pj.QtyPesanan, NULL, ' ', ',')) QtyPesanan,
              IF(b.KodePemasok IS NULL,'',CONCAT(s.Nama,' [',b.KodePemasok,']')) Pemasok,
              IF(Qty2>0,b.HargaBeli_I/Qty2,0) HargaBeli_2,
              IF(Qty3>0,b.HargaBeli_I/Qty2/Qty3,0) HargaBeli_3,
              IF(Qty4>0,b.HargaBeli_I/Qty2/Qty3/Qty4,0) HargaBeli_4,
              IF(Qty4>0,b.HargaBeli_I/Qty2/Qty3/Qty4,IF(Qty3>0,b.HargaBeli_I/Qty2/Qty3,IF(Qty2>0,b.HargaBeli_I/Qty2,b.HargaBeli_I))) HargaBeli_K,
              IF(Qty2>0,b.HargaBeli_VI/Qty2,0) HPPFBK_2,
              IF(Qty3>0,b.HargaBeli_VI/Qty2/Qty3,0) HPPFBK_3,
              IF(Qty4>0,b.HargaBeli_VI/Qty2/Qty3/Qty4,0) HPPFBK_4,
              IF(Qty4>0,b.HargaBeli_VI/Qty2/Qty3/Qty4,IF(Qty3>0,b.HargaBeli_VI/Qty2/Qty3,IF(Qty2>0,b.HargaBeli_VI/Qty2,b.HargaBeli_VI))) HPPFBK_K,
              pajak.KeteranganPajak{columns}
            FROM tbbarang b
            LEFT JOIN tbpemasok s ON b.KodePemasok=s.Kode
            LEFT JOIN tbhargajual h ON b.Kode=h.KodeBarang AND h.KodeHargaJual=@harga
            LEFT JOIN (SELECT KodeBarang, SUM(QtyReady) QtyReady, SUM(Qty) QtyTotal FROM tbqty GROUP BY KodeBarang) q ON b.Kode=q.KodeBarang
            LEFT JOIN (SELECT KodeBarang, SUM(QtyK-IF(QtyTerprosesK>QtyK,QtyK,QtyTerprosesK)) QtyPesanan FROM tbpesanjual, tbpesanjual_item
                       WHERE tbpesanjual.NoForm=tbpesanjual_item.NoForm AND tbpesanjual.bClosed='0' GROUP BY KodeBarang) pj
              ON b.Kode=pj.KodeBarang AND pj.QtyPesanan>0
            LEFT JOIN (SELECT k.Kode KodeHargaJual,
                         IF(k.KodePajak IS NULL,'Tidak kena pajak',
                            IF(k.bInclusive,CONCAT('Harga ini SUDAH termasuk ',k.KodePajak,' ',p.PersenPajak,'%'),
                                            CONCAT('Harga ini BELUM termasuk ',k.KodePajak,' ',p.PersenPajak,'%'))) KeteranganPajak
                       FROM tbkodehargajual k, tbpajak p WHERE k.KodePajak=p.Kode AND k.Kode=@harga) pajak
              ON pajak.KodeHargaJual=h.KodeHargaJual
            WHERE b.KodeTipeBarang='BRG' OR b.KodeTipeBarang='PKT'
            ORDER BY b.Kode
            """;

        var rows = await work.Rows(sql, values);
        return new WarehouseStock(warehouses, rows.Select(r =>
        {
            static string Qty(string value) => value.StartsWith("0 ", StringComparison.Ordinal) ? "" : value;
            return new WarehouseStockRow
            {
                Kode = Text(r["Kode"]),
                Nama = Text(r["Nama"]),
                IsiSatuan = Text(r["RumusanSatuan"]),
                Tipe = Text(r["KodeTipeBarang"]),
                Ukuran = Text(r["Ukuran"]),
                Divisi = Text(r["KodeDivisi"]),
                Grup = Text(r["KodeGrup"]),
                Merk = Text(r["KodeMerk"]),
                Catatan = Text(r["sCatatan"]),
                Barcode1 = Text(r["Barcode1"]),
                Barcode2 = Text(r["Barcode2"]),
                Barcode3 = Text(r["Barcode3"]),
                Barcode4 = Text(r["Barcode4"]),
                QtyMin = Text(r["QtyMin"]),
                QtyReorder = Text(r["QtyReorder"]),
                SatuanDef = Text(r["SatuanDef"]),
                NonAktif = Text(r["bNonAktif"]),
                TglBuat = Day(r["TglBuat"]),
                Pemasok = Text(r["Pemasok"]),
                MuBeli = Text(r["KodeMUHargaBeli"]),
                HargaBeli1 = Number(r["HargaBeli_I"]),
                HargaBeli2 = Number(r["HargaBeli_2"]),
                HargaBeli3 = Number(r["HargaBeli_3"]),
                HargaBeli4 = Number(r["HargaBeli_4"]),
                HargaBeliK = Number(r["HargaBeli_K"]),
                DiskonBeli = Text(r["Diskon_Beli"]),
                Hpp1 = Number(r["HargaBeli_VI"]),
                Hpp2 = Number(r["HPPFBK_2"]),
                Hpp3 = Number(r["HPPFBK_3"]),
                Hpp4 = Number(r["HPPFBK_4"]),
                HppK = Number(r["HPPFBK_K"]),
                MarginMinimal = Number(r["MarginMinimal"]),
                MuJual = Text(r["KodeMUHargaJual"]),
                HargaJual1 = Number(r["HargaSatuan1"]),
                HargaJual2 = Number(r["HargaSatuan2"]),
                HargaJual3 = Number(r["HargaSatuan3"]),
                HargaJual4 = Number(r["HargaSatuan4"]),
                Diskon1 = Text(r["DiskonSatuan1"]),
                Diskon2 = Text(r["DiskonSatuan2"]),
                Diskon3 = Text(r["DiskonSatuan3"]),
                Diskon4 = Text(r["DiskonSatuan4"]),
                Pajak = Text(r["KeteranganPajak"]),
                Custom1 = Text(r["Add1"]),
                Custom2 = Text(r["Add2"]),
                Custom3 = Text(r["Add3"]),
                Custom4 = Text(r["Add4"]),
                Custom5 = Text(r["Add5"]),
                TotalGudang = Qty(Text(r["TotalGudang"])),
                QtyPesanan = Text(r["QtyPesanan"]),
                QtyNet = Qty(Text(r["QtyNet"])),
                Aktif = r["bNonAktif"] is DBNull || !Convert.ToBoolean(Convert.ToInt32(r["bNonAktif"], CultureInfo.InvariantCulture)),
                Qty = Enumerable.Range(0, warehouses.Count).Select(i => Text(r[$"Gudang_{i}"])).ToList(),
                Rak = Enumerable.Range(0, warehouses.Count).Select(i => Text(r[$"Rak_{i}"])).ToList(),
            };
        }).ToList());
    }

    /// <summary>"Edit Rak": hanya mengubah keterangan rak barang di tiap gudang.</summary>
    public async Task SaveRacksAsync(string code, IReadOnlyList<WarehouseRack> racks, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        foreach (var rack in racks)
        {
            await work.Run("UPDATE tbqty SET Rak=@rak WHERE KodeBarang=@barang AND KodeGudang=@gudang",
                new() { ["rak"] = rack.Rak, ["barang"] = code, ["gudang"] = rack.Gudang });
        }

        await work.CommitAsync();
    }

    private static string Text(object value) => value is DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    private static decimal Number(object value) => value is DBNull || Text(value) == "" ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
    private static DateTime? Day(object value) => value is DateTime date && date.Year > 1 ? date : null;
}

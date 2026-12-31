using System.Globalization;

namespace TokoProBlaze.Infrastructure;

/// <summary>Data untuk menu Cetak: barcode, label harga, alamat kirim, dan kwitansi.</summary>
public sealed class LegacyMySqlPrinting(string connectionString, string layoutFolder)
{
    private static readonly CultureInfo Id = CultureInfo.GetCultureInfo("id-ID");
    private static readonly string[] Layouts =
        ["CetakBarcode", "CetakLabelHarga", "CetakAlamatKirim", "CetakKwitansi", "CetakKwitansiK", "CetakKwitansiB"];

    /// <summary>Layout klien didahulukan; bila tidak ada dipakai bawaan di folder Default.</summary>
    public async Task<PrintLayout> LayoutAsync(string name, CancellationToken cancellationToken = default)
    {
        if (!Layouts.Contains(name)) throw new PurchaseRejectedException("Layout tidak dikenal.");
        var file = new[] { Path.Combine(layoutFolder, name + ".repx"), Path.Combine(layoutFolder, "Default", name + ".repx") }
            .FirstOrDefault(File.Exists)
            ?? throw new PurchaseRejectedException($"File layout {name}.repx tidak ditemukan di folder Rancangan/Lainnya.");
        return LegacyPrintLayout.Parse(await File.ReadAllTextAsync(file, cancellationToken));
    }

    public async Task<PrintSettings> SettingsAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var saved = await work.Row("SELECT CTKBARCD_TipeBarcode Tipe, CTKBARCD_KodeHarga Harga FROM tbumum LIMIT 1");
        var codes = (await work.Rows("SELECT Kode FROM tbkodehargajual ORDER BY NoUrut")).Select(r => Text(r["Kode"])).ToList();
        return new PrintSettings(Text(saved!["Tipe"]), Text(saved["Harga"]), codes);
    }

    public async Task SaveSettingsAsync(string? tipe, string kodeHarga, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        await work.Run("UPDATE tbumum SET CTKBARCD_KodeHarga=@harga, CTKBARCD_TipeBarcode=IFNULL(@tipe, CTKBARCD_TipeBarcode)",
            new() { ["harga"] = kodeHarga, ["tipe"] = tipe });
        await work.CommitAsync();
    }

    public async Task<List<PrintProduct>> ProductsAsync(string keyword, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        return (await work.Rows("""
            SELECT Kode, Nama, IFNULL(KodeMUHargaJual,'') MU FROM tbbarang
            WHERE Kode=@q OR Barcode1=@q OR Barcode2=@q OR Barcode3=@q OR Barcode4=@q OR Kode LIKE @like OR Nama LIKE @like
            ORDER BY (Kode=@q OR Barcode1=@q OR Barcode2=@q OR Barcode3=@q OR Barcode4=@q) DESC, Kode LIMIT 50
            """, new() { ["q"] = keyword, ["like"] = $"%{keyword}%" }))
            .Select(r => new PrintProduct(Text(r["Kode"]), Text(r["Nama"]), Text(r["MU"]))).ToList();
    }

    public async Task<PrintProductDetail> ProductAsync(string kode, string kodeHarga, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var values = new Dictionary<string, object?> { ["kode"] = kode, ["harga"] = kodeHarga };
        var row = await work.Row("SELECT * FROM tbbarang WHERE Kode=@kode", values) ?? throw new PurchaseRejectedException("Barang tidak ditemukan.");
        var price = await work.Row("SELECT * FROM tbhargajual WHERE KodeBarang=@kode AND KodeHargaJual=@harga", values);
        var units = Enumerable.Range(1, 4)
            .Select(i => new PrintUnit(i, Text(row[$"Satuan{i}"]), Text(row[$"Barcode{i}"]),
                price is null || price[$"HargaSatuan{i}"] is DBNull ? 0 : Convert.ToDecimal(price[$"HargaSatuan{i}"], CultureInfo.InvariantCulture)))
            .Where(u => u.Satuan != "").ToList();
        var racks = (await work.Rows("SELECT Rak FROM tbqty WHERE KodeBarang=@kode", values))
            .Select(r => Text(r["Rak"])).Where(r => r != "").Distinct().ToList();
        return new PrintProductDetail(new PrintProduct(kode, Text(row["Nama"]), Text(row["KodeMUHargaJual"])), units, racks, Columns(row));
    }

    public async Task<List<PrintPartner>> PartnersAsync(bool supplier, string keyword, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var table = supplier ? "tbpemasok" : "tbpelanggan";
        return (await work.Rows($"SELECT * FROM {table} WHERE Kode LIKE @like OR Nama LIKE @like ORDER BY Nama LIMIT 50",
                new() { ["like"] = $"%{keyword}%" }))
            .Select(r => new PrintPartner(Text(r["Kode"]), Text(r["Nama"]), Text(r["Alamat"]), Text(r["Kota"]), Text(r["Telp"]), Columns(r))).ToList();
    }

    public async Task<List<string>> AddressesAsync(string kode, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        return (await work.Rows("SELECT Alamat FROM tbpelanggan_alamatlain WHERE Kode=@kode ORDER BY NoUrut", new() { ["kode"] = kode }))
            .Select(r => Text(r["Alamat"])).ToList();
    }

    /// <summary>Seperti Enter di desktop: potongan nomor mengambil faktur jual terakhir yang cocok.</summary>
    public async Task<PrintReceipt> ReceiptAsync(string keyword, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var found = await work.Row("SELECT NoForm FROM tbfakturjual WHERE NoForm=@q", new() { ["q"] = keyword })
            ?? await work.Row("SELECT NoForm FROM tbfakturjual WHERE NoForm LIKE @q ORDER BY NoForm DESC LIMIT 1", new() { ["q"] = $"%{keyword}%" })
            ?? throw new PurchaseRejectedException("Faktur jual tidak ditemukan.");
        var rows = await work.RowsFirstColumn("""
            SELECT DATE_FORMAT(t.TglForm,'%d/%m/%Y') TglForm, DATE_FORMAT(t.JatuhTempo,'%d/%m/%Y') JatuhTempo,
                   DATE_FORMAT(t.TglDiskonSB,'%d/%m/%Y') TglDiskonSB, DATE_FORMAT(t.TglKembali,'%d/%m/%Y') TglKembali,
                   t.*, p.*, p.Nama NamaPelanggan
            FROM tbfakturjual t JOIN tbpelanggan p ON t.KodePelanggan=p.Kode WHERE t.NoForm=@no
            """, new() { ["no"] = found["NoForm"] });
        if (rows.Count == 0) throw new PurchaseRejectedException("Tidak ada data.");
        return new PrintReceipt(Text(found["NoForm"]), Columns(rows[0]));
    }

    private static Dictionary<string, string> Columns(Dictionary<string, object> row) =>
        row.ToDictionary(c => c.Key, c => c.Value is decimal or double ? Convert.ToString(c.Value, CultureInfo.InvariantCulture)! : Text(c.Value), StringComparer.OrdinalIgnoreCase);

    private static string Text(object value) => value is DBNull ? "" : Convert.ToString(value, Id) ?? "";
}

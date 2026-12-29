using System.Globalization;

namespace TokoProBlaze.Infrastructure;

/// <summary>Harga satu barang pada satu kode harga. Margin null kalau user tidak boleh melihat harga beli.</summary>
public sealed record PriceLine(string Kode, string Nama, string IsiSatuan, string QtyTotal, string QtyReady, decimal Qty2, decimal Qty3, decimal Qty4,
    bool SatuanOtomatis, decimal? HargaBeli, DateTime? TglHarga, string KodeHarga, List<decimal> Harga, List<string> Diskon, List<decimal?> Margin);
public sealed record PriceListData(List<CashAccount> KodeHarga, List<CashAccount> Gudang, bool BolehUbah, bool BolehLihatBeli, List<PriceLine> Baris);
/// <param name="HargaLama">Nilai saat dibuka, untuk menolak perubahan yang menimpa user lain.</param>
public sealed record PrintHeader(string Perusahaan, string User, string Waktu);
public sealed record PriceChange(string Kode, string KodeHarga, List<decimal> Harga, List<string> Diskon, List<decimal> HargaLama, List<string> DiskonLama);

/// <summary>Price List dan [Edit Harga], meniru frmDaftarHarga.vb, lihat docs/price-list.md.</summary>
public sealed partial class LegacyMySqlPriceList(string connectionString)
{
    private static readonly int[] Units = [1, 2, 3, 4];

    public async Task<PriceListData> ListAsync(bool aktifSaja, string gudang, string userId, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rights = await RightsAsync(work, userId);
        var seeCost = rights.Contains("|LL_HARGABELI|");

        // Faktor pajak untuk margin: harga belum termasuk pajak ditambah pajaknya dulu.
        var codes = (await work.Rows("""
            SELECT k.Kode, k.Nama, IF(p.Kode IS NOT NULL AND k.bInclusive='0', (100+CAST(p.PersenPajak AS DECIMAL)*p.FaktorNilaiLain)/100, 1) Faktor
            FROM tbkodehargajual k LEFT JOIN tbpajak p ON p.Kode=k.KodePajak ORDER BY k.NoUrut, k.Kode
            """)).Where(r => Allowed(rights, Text(r["Kode"]))).ToList();
        var factors = codes.ToDictionary(r => Text(r["Kode"]), r => Number(r["Faktor"]), StringComparer.OrdinalIgnoreCase);
        var warehouses = await work.Rows("SELECT Kode, Kode Nama FROM tbgudang ORDER BY Kode");

        var rows = await work.Rows($"""
            SELECT b.Kode, b.Nama, b.Satuan1, b.Satuan2, b.Satuan3, b.Satuan4, b.Qty2, b.Qty3, b.Qty4, b.bOtomatisKalkulasiSatuanLain,
              b.HargaBeli_I, b.Diskon_Beli, b.DiskonRp_Beli, b.TglHarga, h.KodeHargaJual,
              QTY_FORMAT(b.Kode, IFNULL(q.Total,0), NULL, ' ', ',') QtyTotal, QTY_FORMAT(b.Kode, IFNULL(q.Ready,0), NULL, ' ', ',') QtyReady,
              h.HargaSatuan1, h.HargaSatuan2, h.HargaSatuan3, h.HargaSatuan4, h.DiskonSatuan1, h.DiskonSatuan2, h.DiskonSatuan3, h.DiskonSatuan4,
              h.DiskonNET1, h.DiskonNET2, h.DiskonNET3, h.DiskonNET4
            FROM tbbarang b
              JOIN tbhargajual h ON h.KodeBarang=b.Kode
              JOIN tbkodehargajual k ON k.Kode=h.KodeHargaJual
              LEFT JOIN (SELECT s.KodeBarang, SUM(s.Qty) Total,
                           SUM(IF(g.bTidakReady='1' AND @gudang='', 0, s.QtyReady)) Ready
                         FROM tbqty s JOIN tbgudang g ON g.Kode=s.KodeGudang
                         WHERE @gudang='' OR s.KodeGudang=@gudang GROUP BY s.KodeBarang) q ON q.KodeBarang=b.Kode
            {(aktifSaja ? "WHERE b.bNonAktif='0'" : "")}
            ORDER BY b.Kode, k.NoUrut
            """, new() { ["gudang"] = gudang });

        var lines = rows.Where(r => factors.ContainsKey(Text(r["KodeHargaJual"]))).Select(r => ToLine(r, factors[Text(r["KodeHargaJual"])], seeCost)).ToList();
        static List<CashAccount> Pairs(IEnumerable<Dictionary<string, object>> list) => list.Select(r => new CashAccount(Text(r["Kode"]), Text(r["Nama"]))).ToList();
        return new PriceListData(Pairs(codes), Pairs(warehouses), rights.Contains("|LL_SETHARGAJUAL|"), seeCost, lines);
    }

    /// <summary>Cek hak cetak, catat di log seperti desktop, lalu kembalikan isi kepala cetakan.</summary>
    public async Task<PrintHeader> PrintAsync(string userId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var user = new Dictionary<string, object?> { ["user"] = userId, ["komputer"] = workstation };
        var rights = await work.Row("SELECT IFNULL(HakCetak,'') Hak FROM tbuser WHERE IDUser=@user", user);
        Require(rights is not null && Text(rights["Hak"]).Contains("|BRG|"), "User ini tidak berhak mencetak Barang dan Jasa.");
        await work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, 'Price List', '', 'CETAK', CURDATE(), CURTIME(), '', '')
            """, user);
        var header = await work.Row("SELECT IFNULL(NamaPerusahaan,'') Nama, DATE_FORMAT(NOW(), '%d/%m/%Y %H:%i:%s') Waktu FROM tbumum LIMIT 1", new())
            ?? throw new PurchaseRejectedException("Data perusahaan tidak ditemukan.");
        await work.CommitAsync();
        return new PrintHeader(Text(header["Nama"]), userId, Text(header["Waktu"]));
    }

    public async Task SaveAsync(List<PriceChange> changes, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        Require(changes.Count > 0, "Tidak ada harga yang diubah.");
        Require(changes.All(c => c.Harga?.Count == 4 && c.Diskon?.Count == 4 && c.HargaLama?.Count == 4 && c.DiskonLama?.Count == 4), "Data harga tidak lengkap.");

        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rights = await RightsAsync(work, userId);
        await RequireEditAsync(work, rights);

        foreach (var change in changes.OrderBy(c => c.Kode, StringComparer.Ordinal).ThenBy(c => c.KodeHarga, StringComparer.Ordinal))
        {
            var label = $"{change.Kode} ({change.KodeHarga})";
            Require(Allowed(rights, change.KodeHarga), $"User ini tidak berhak atas kode harga {change.KodeHarga}.");
            var row = await work.Row("""
                SELECT b.Qty2, b.Qty3, b.Qty4, h.* FROM tbhargajual h JOIN tbbarang b ON b.Kode=h.KodeBarang
                WHERE h.KodeBarang=@kode AND h.KodeHargaJual=@harga FOR UPDATE
                """, new() { ["kode"] = change.Kode, ["harga"] = change.KodeHarga })
                ?? throw new PurchaseRejectedException($"{label} tidak ditemukan.");
            Require(Units.All(u => Number(row[$"HargaSatuan{u}"]) == change.HargaLama[u - 1] && Text(row[$"DiskonSatuan{u}"]) == change.DiskonLama[u - 1]),
                $"Harga {label} sudah diubah user lain. Muat ulang.");

            var values = new Dictionary<string, object?> { ["kode"] = change.Kode, ["harga"] = change.KodeHarga };
            foreach (var unit in Units)
            {
                // Satuan yang tidak dipakai barang selalu kosong.
                var used = unit == 1 || Number(row[$"Qty{unit}"]) != 0;
                var price = used ? change.Harga[unit - 1] : 0;
                var discount = used ? change.Diskon[unit - 1]?.Trim() ?? "" : "";
                Require(price >= 0 && price == Math.Round(price, 8), $"Harga {label} tidak boleh minus.");
                Require(discount.Length <= 100, $"Diskon {label} terlalu panjang.");
                values[$"h{unit}"] = price;
                values[$"d{unit}"] = discount;
                values[$"n{unit}"] = LegacyMySqlSalesWriter.DiscountAmount(price, discount);
            }

            await work.Run("""
                UPDATE tbhargajual SET HargaSatuan1=@h1, HargaSatuan2=@h2, HargaSatuan3=@h3, HargaSatuan4=@h4,
                  DiskonSatuan1=@d1, DiskonSatuan2=@d2, DiskonSatuan3=@d3, DiskonSatuan4=@d4,
                  DiskonNET1=@n1, DiskonNET2=@n2, DiskonNET3=@n3, DiskonNET4=@n4
                WHERE KodeBarang=@kode AND KodeHargaJual=@harga
                """, values);
            await work.Run("UPDATE tbbarang SET TglHarga=CURDATE() WHERE Kode=@kode", values);
            await work.Run("""
                INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
                VALUES (@user, @komputer, 'Price List', @kode, 'UBAH', CURDATE(), CURTIME(), '', '')
                """, new() { ["user"] = userId, ["komputer"] = workstation, ["kode"] = change.Kode });
        }

        await work.CommitAsync();
    }

    private static async Task RequireEditAsync(Work work, string rights)
    {
        Require(rights.Contains("|LL_SETHARGAJUAL|"), "User ini tidak berhak mengubah harga jual.");
        await RequireSupportedAsync(work);
    }

    private static async Task RequireSupportedAsync(Work work)
    {
        var settings = Text((await LegacyMySqlSalesWriter.ReadCompanyAsync(work))["SettingLain"]);
        var duplicates = settings.Split('|').Any(x => x.StartsWith("DatabaseTargetDuplikasi=", StringComparison.Ordinal) && x.Split('=', 2)[1].Trim() != "");
        Require(!settings.Contains("|bPakaiCabang|") && !duplicates,
            "Pemisahan cabang / duplikasi data ke database lain belum didukung; ubah harga lewat TokoPro lama.");
    }

    private static PriceLine ToLine(Dictionary<string, object> r, decimal factor, bool seeCost)
    {
        decimal[] quantity = [1, Number(r["Qty2"]), Number(r["Qty3"]), Number(r["Qty4"])];
        var cost = Number(r["HargaBeli_I"]) - PurchaseDiscount(r);
        var prices = Units.Select(u => Number(r[$"HargaSatuan{u}"])).ToList();
        var margins = new List<decimal?>();
        var divisor = 1m;
        foreach (var unit in Units)
        {
            divisor *= quantity[unit - 1];
            if (!seeCost || divisor == 0)
            {
                margins.Add(null);
                continue;
            }

            var net = (prices[unit - 1] - Number(r[$"DiskonNET{unit}"])) * factor;
            var each = cost / divisor;
            margins.Add(Number(r["HargaBeli_I"]) == 0 ? (net - each != 0 ? 100 : 0) : net == 0 ? null : Math.Round((net - each) * 100 / net, 2));
        }

        var units = Text(r["Satuan1"]) + string.Concat(Units.Skip(1).Where(u => quantity[u - 1] != 0)
            .Select(u => $" / {quantity[u - 1].ToString("0.######", CultureInfo.GetCultureInfo("id-ID"))} {Text(r[$"Satuan{u}"])}"));
        return new PriceLine(Text(r["Kode"]), Text(r["Nama"]), units, Text(r["QtyTotal"]), Text(r["QtyReady"]), quantity[1], quantity[2], quantity[3],
            Text(r["bOtomatisKalkulasiSatuanLain"]) == "1", seeCost ? Number(r["HargaBeli_I"]) : null,
            r["TglHarga"] is DBNull ? null : Convert.ToDateTime(r["TglHarga"], CultureInfo.InvariantCulture),
            Text(r["KodeHargaJual"]), prices, Units.Select(u => Text(r[$"DiskonSatuan{u}"])).ToList(), margins);
    }

    private static decimal PurchaseDiscount(Dictionary<string, object> r)
    {
        if (Number(r["DiskonRp_Beli"]) != 0) return Number(r["DiskonRp_Beli"]);
        try
        {
            return LegacyMySqlSalesWriter.DiscountAmount(Number(r["HargaBeli_I"]), Text(r["Diskon_Beli"]));
        }
        catch (PurchaseRejectedException)
        {
            return 0;
        }
    }

    private static async Task<string> RightsAsync(Work work, string userId) =>
        Text((await work.Row("SELECT IFNULL(HakAkses,'') Hak FROM tbuser WHERE IDUser=@user", new() { ["user"] = userId })
            ?? throw new PurchaseRejectedException("User tidak ditemukan."))["Hak"]);

    /// <summary>Kalau user dibatasi (|KDHRG_x|), hanya kode harga yang disebut yang boleh.</summary>
    private static bool Allowed(string rights, string code) =>
        !rights.Contains("|KDHRG_") || rights.Contains($"|KDHRG_{code}|", StringComparison.OrdinalIgnoreCase);

    private static string Text(object value) => value is null or DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    private static decimal Number(object value) => value is null or DBNull ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new PurchaseRejectedException(message);
    }
}

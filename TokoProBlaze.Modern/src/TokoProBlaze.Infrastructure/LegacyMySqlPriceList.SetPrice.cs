using System.Globalization;

namespace TokoProBlaze.Infrastructure;

/// <param name="Kode">Kode barang yang sedang tampil di Price List.</param>
/// <param name="Untuk">1-4 harga satuan, 5-8 diskon satuan, D satuan default, K satuan terkecil.</param>
/// <param name="Bulat">"" tanpa pembulatan, "UP" ke atas, "DOWN" ke bawah.</param>
public sealed record SetPriceRequest(List<string> Kode, List<string> KodeHarga, string Untuk, string Dasar, string Tipe, decimal Nilai,
    bool Otomatis, string Bulat, decimal BulatNilai, string Diskon, bool Simpan);
public sealed record SetPriceRow(string Kode, string Nama, string KodeHarga, List<string> Perubahan);
public sealed record SetPriceResult(List<SetPriceRow> Baris, int Dilewati, bool Tersimpan);
public sealed record SetPriceOptions(List<CashAccount> Dasar, List<CashAccount> Untuk);

/// <summary>Set Harga Jual, meniru fSetHargaJual.vb.</summary>
public sealed partial class LegacyMySqlPriceList
{
    public async Task<SetPriceOptions> SetPriceOptionsAsync(string userId, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        await RequireEditAsync(work, await RightsAsync(work, userId));
        return await OptionsAsync(work);
    }

    public async Task<SetPriceResult> SetPriceAsync(SetPriceRequest request, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rights = await RightsAsync(work, userId);
        await RequireEditAsync(work, rights);
        var options = await OptionsAsync(work);

        Require(request.Kode is { Count: > 0 }, "Tidak ada barang yang tampil.");
        Require(request.KodeHarga is { Count: > 0 }, "Kode harga belum dipilih.");
        Require(request.KodeHarga.All(k => Allowed(rights, k)), "User ini tidak berhak atas kode harga itu.");
        Require(options.Untuk.Any(u => u.Kode == request.Untuk), "Pilihan 'Set harga untuk' tidak dikenal.");
        var discountLevel = request.Untuk is "5" or "6" or "7" or "8" ? request.Untuk[0] - '4' : 0;
        var discount = request.Diskon?.Trim() ?? "";
        CashAccount? basis = null;
        if (discountLevel > 0)
        {
            Require(discount.Length <= 100, "Diskon terlalu panjang.");
            // Hanya persen, sama dengan Edit Harga.
            if (discount != "") LegacyMySqlSalesWriter.DiscountAmount(1000, discount);
        }
        else
        {
            basis = options.Dasar.FirstOrDefault(d => d.Kode == request.Dasar);
            Require(basis is not null, "Berdasarkan belum diisi.");
            Require(request.Tipe is "N" or "P", "Pilih Nilai atau Persentase.");
            Require(Math.Abs(request.Nilai) < 1_000_000_000m, "Nilai tambahan terlalu besar.");
            Require(request.Bulat is "" or "UP" or "DOWN", "Pilihan pembulatan tidak dikenal.");
            Require(request.Bulat == "" || request.BulatNilai is >= 0 and < 1_000_000_000m, "Nilai pembulatan tidak boleh minus.");
        }

        var company = await LegacyMySqlSalesWriter.ReadCompanyAsync(work);
        var marginBased = Text(company["SettingLain"]).Split('|').FirstOrDefault(x => x.StartsWith("MarginBased=", StringComparison.Ordinal))?.Split('=')[1];
        // Dasar "Harga Jual Minimal" mengikuti pengaturan dasar margin.
        var minimumBase = marginBased switch
        {
            "1" => "b.HargaBeli_I",
            "2" => "(b.HargaBeli_I-IF(b.DiskonRp_Beli<>0,b.DiskonRp_Beli,IF(IFNULL(b.Diskon_Beli,'')<>'',b.HargaBeli_I-fDiskon(b.HargaBeli_I,b.Diskon_Beli),0)))",
            "4" => "b.HargaBeli_NET",
            "5" => "b.HargaBeli_FBK",
            "6" => "IFNULL((SELECT fDiskon(x.HargaSatuan1,x.DiskonSatuan1) FROM tbhargajual x JOIN tbkodehargajual y ON y.Kode=x.KodeHargaJual WHERE x.KodeBarang=b.Kode AND y.NoUrut='0' LIMIT 1),0)",
            _ => "b.HargaBeli_VI"
        };
        var zero = string.Concat(Units.Select(u => $"IFNULL((SELECT x.HargaSatuan{u} FROM tbhargajual x JOIN tbkodehargajual y ON y.Kode=x.KodeHargaJual WHERE x.KodeBarang=b.Kode AND y.NoUrut='0' LIMIT 1),0) Harga0_{u}, "));
        var minimum = request.Dasar == "7" ? $"{minimumBase}+({minimumBase}*IFNULL(b.MarginMinimal,0)/100)" : "0";
        var rows = await work.Rows($"""
            SELECT b.Nama, b.Satuan1, b.Satuan2, b.Satuan3, b.Satuan4, b.SatuanDef, b.Qty2, b.Qty3, b.Qty4,
              b.HargaBeli_I, b.HargaBeli_VI, b.HargaBeli_NET, b.HargaBeli_FBK, {(request.Dasar == "0" ? zero : "")}{minimum} HargaJualMin, h.*
            FROM tbbarang b JOIN tbhargajual h ON h.KodeBarang=b.Kode
            {(request.Simpan ? "FOR UPDATE" : "")}
            """, new());

        var items = new HashSet<string>(request.Kode, StringComparer.OrdinalIgnoreCase);
        var codes = new HashSet<string>(request.KodeHarga, StringComparer.OrdinalIgnoreCase);
        var result = new List<SetPriceRow>();
        var skipped = 0;
        foreach (var row in rows.Where(r => items.Contains(Text(r["KodeBarang"])) && codes.Contains(Text(r["KodeHargaJual"])))
                     .OrderBy(r => Text(r["KodeBarang"]), StringComparer.Ordinal).ThenBy(r => Text(r["KodeHargaJual"]), StringComparer.Ordinal))
        {
            var key = new Dictionary<string, object?> { ["kode"] = Text(row["KodeBarang"]), ["harga"] = Text(row["KodeHargaJual"]) };
            var changes = new List<string>();
            const string where = "WHERE KodeBarang=@kode AND KodeHargaJual=@harga";
            if (discountLevel > 0)
            {
                Note(changes, $"Diskon #{discountLevel}", Text(row[$"DiskonSatuan{discountLevel}"]), discount == "" ? "(kosong)" : discount);
                if (request.Simpan)
                {
                    await work.Run($"""
                        UPDATE tbhargajual SET DiskonLama{discountLevel}=DiskonSatuan{discountLevel}, DiskonSatuan{discountLevel}=@diskon,
                          DiskonRp_Jual{discountLevel}=0, DiskonNET{discountLevel}=HargaSatuan{discountLevel}-fDiskon(HargaSatuan{discountLevel},DiskonSatuan{discountLevel})
                        {where}
                        """, new(key) { ["diskon"] = discount });
                }
            }
            else
            {
                if (NewPrices(request, row) is not { } prices)
                {
                    skipped++;
                    continue;
                }

                var values = new Dictionary<string, object?>(key);
                var assignments = new List<string>();
                foreach (var (unit, price) in prices.OrderBy(p => p.Key))
                {
                    var value = Math.Round(price, 8, MidpointRounding.AwayFromZero);
                    Require(Math.Abs(value) < 1_000_000_000_000_000m, "Harga hasil hitungan terlalu besar.");
                    // HargaLama harus ditulis lebih dulu: MySQL mengisi dari kiri ke kanan.
                    assignments.Add($"HargaLama{unit}=HargaSatuan{unit}, HargaSatuan{unit}=@h{unit}");
                    values[$"h{unit}"] = value;
                    Note(changes, $"Harga #{unit}", Number(row[$"HargaSatuan{unit}"]), value);
                }

                if (request.Simpan)
                {
                    var amount = request.Nilai.ToString("###,###,##0.##", Indonesia);
                    values["rumusan"] = $"{basis!.Nama} + {amount}{(request.Tipe == "P" ? "%" : "")}";
                    values["patokan"] = request.Dasar;
                    values["tipe"] = Left(request.Tipe + request.Untuk + (request.Otomatis ? "1" : "0") + (request.Bulat == "" ? "0" : request.Bulat[..1])
                        + request.BulatNilai.ToString("0.########", Indonesia), 11);
                    values["nilai"] = request.Nilai;
                    await work.Run($"""
                        UPDATE tbhargajual SET {string.Join(", ", assignments)}, SetHarga_Rumusan=@rumusan, SetHarga_Patokan=@patokan,
                          SetHarga_TipeMarkUp=@tipe, SetHarga_NilaiMarkUp=@nilai {where}
                        """, values);
                    await work.Run($"UPDATE tbhargajual SET {string.Join(", ", Units.Select(u => $"DiskonNET{u}=HargaSatuan{u}-fDiskon(HargaSatuan{u},DiskonSatuan{u})"))} {where}", key);
                }
            }

            if (request.Simpan)
            {
                await work.Run("UPDATE tbbarang SET TglHarga=CURDATE() WHERE Kode=@kode", key);
                await work.Run("""
                    INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
                    VALUES (@user, @komputer, 'Price List', @kode, 'UBAH', CURDATE(), CURTIME(), '', '')
                    """, new(key) { ["user"] = userId, ["komputer"] = workstation });
            }

            result.Add(new SetPriceRow(Text(row["KodeBarang"]), Text(row["Nama"]), Text(row["KodeHargaJual"]), changes));
        }

        Require(result.Count > 0, "Tidak ada data.");
        if (request.Simpan) await work.CommitAsync();
        return new SetPriceResult(result, skipped, request.Simpan);
    }

    /// <summary>Harga baru per satuan yang akan ditulis, atau null kalau barang ini dilewati.</summary>
    private static Dictionary<int, decimal>? NewPrices(SetPriceRequest request, Dictionary<string, object> row)
    {
        decimal[] q = [0, 0, Number(row["Qty2"]), Number(row["Qty3"]), Number(row["Qty4"])];
        static decimal One(decimal value) => value == 0 ? 1 : value;

        var level = request.Untuk switch
        {
            "1" => 1,
            "2" or "3" or "4" => q[request.Untuk[0] - '0'] == 0 ? 0 : request.Untuk[0] - '0',
            "K" => q[4] != 0 ? 4 : q[3] != 0 ? 3 : q[2] != 0 ? 2 : 1,
            _ => Units.FirstOrDefault(u => string.Equals(Text(row["SatuanDef"]).Trim(), Text(row[$"Satuan{u}"]), StringComparison.OrdinalIgnoreCase))
        };
        if (level == 0) return null;

        var perUnit = request.Dasar is "1" or "6" or "7" or "9" or "10";
        var value = request.Dasar switch
        {
            "0" => Number(row[$"Harga0_{level}"]),
            "8" => Number(row[$"HargaSatuan{level}"]),
            "11" => Number(row[$"HargaLama{level}"]) is var old && old != 0 ? old : Number(row[$"HargaSatuan{level}"]),
            "1" => Number(row["HargaBeli_I"]),
            "6" => Number(row["HargaBeli_VI"]),
            "7" => Number(row["HargaJualMin"]),
            "9" => Number(row["HargaBeli_NET"]),
            _ => Number(row["HargaBeli_FBK"])
        };
        value = request.Tipe == "N" ? value + request.Nilai : value * (100 + request.Nilai) / 100;
        // Harga beli dicatat per satuan terbesar, jadi dibagi isi untuk satuan yang lebih kecil.
        for (var u = 2; perUnit && u <= level; u++) value /= One(q[u]);

        var prices = new decimal[5];
        prices[level] = value;
        if (request.Otomatis) Spread(prices, level, q);

        if (request.Bulat != "" && request.BulatNilai != 0)
        {
            var steps = new decimal[5];
            steps[level] = request.BulatNilai;
            Spread(steps, level, q);
            foreach (var u in Units)
            {
                if (steps[u] == 0 || prices[u] % steps[u] == 0) continue;
                prices[u] += request.Bulat == "UP" ? steps[u] - prices[u] % steps[u] : -(prices[u] % steps[u]);
            }
        }

        IEnumerable<int> written = request.Otomatis ? Units : [level];
        return written.ToDictionary(u => u, u => prices[u]);
    }

    /// <summary>Menurunkan nilai satu tingkat ke tingkat lain, persis urutan hitungan desktop.</summary>
    private static void Spread(decimal[] v, int level, decimal[] q)
    {
        static decimal One(decimal value) => value == 0 ? 1 : value;
        if (level == 1)
        {
            v[2] = q[2] != 0 ? v[1] / q[2] : 0;
            v[3] = q[3] != 0 ? v[1] / One(q[2]) / q[3] : 0;
            v[4] = q[4] != 0 ? v[1] / One(q[2]) / One(q[3]) / q[4] : 0;
        }
        else if (level == 2)
        {
            v[1] = v[2] * q[2];
            v[3] = q[3] != 0 ? v[2] / q[3] : 0;
            v[4] = q[4] != 0 ? v[2] / One(q[3]) / q[4] : 0;
        }
        else if (level == 3)
        {
            v[1] = v[3] * q[2] * q[3];
            v[2] = v[3] * q[3];
            v[4] = q[4] != 0 ? v[3] / q[4] : 0;
        }
        else
        {
            v[1] = v[4] * q[2] * q[3] * q[4];
            v[2] = v[4] * q[3] * q[4];
            v[3] = v[4] * q[4];
        }
    }

    private static async Task<SetPriceOptions> OptionsAsync(Work work)
    {
        var company = await work.Row("SELECT HargaBeli_I, HargaBeli_VI, bJual_PakaiDiskon, bJual_PakaiDiskonRp, TingkatanSatuan FROM tbumum LIMIT 1", new())
            ?? throw new PurchaseRejectedException("Data perusahaan tidak ditemukan.");
        var zero = await work.Row("SELECT Kode FROM tbkodehargajual WHERE NoUrut='0' LIMIT 1", new());
        var bases = new List<CashAccount>();
        if (zero is not null) bases.Add(new("0", Text(zero["Kode"])));
        bases.AddRange([
            new("8", "Harga Sekarang"), new("11", "Harga Lama"), new("1", Text(company["HargaBeli_I"])), new("6", Text(company["HargaBeli_VI"])),
            new("7", "Harga Jual Minimal"), new("9", "Terakhir Beli Net"), new("10", "Terakhir Beli (FBK)")]);

        var targets = Units.Select(u => new CashAccount(u.ToString(CultureInfo.InvariantCulture), $"Hrg Satuan {u}")).ToList();
        if (Text(company["bJual_PakaiDiskon"]) == "1" || Text(company["bJual_PakaiDiskonRp"]) == "1")
        {
            var levels = (int)Number(company["TingkatanSatuan"]);
            targets.AddRange(Units.Where(u => u == 1 || u <= levels).Select(u => new CashAccount((u + 4).ToString(CultureInfo.InvariantCulture), $"Disc Satuan {u}")));
        }
        targets.Add(new("D", "Satuan Default"));
        targets.Add(new("K", "Satuan Terkecil"));
        return new SetPriceOptions(bases, targets);
    }

    private static string Left(string value, int length) => value.Length <= length ? value : value[..length];
}

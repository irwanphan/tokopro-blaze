using System.Globalization;

namespace TokoProBlaze.Infrastructure;

/// <summary>Satu baris yang dikenai promo; Diskon diubah di tempat.</summary>
internal sealed class PromoLine
{
    public required string Barang { get; init; }
    public required IReadOnlyDictionary<string, object> Item { get; init; }
    public required decimal Qty { get; init; }
    public required decimal Gross { get; init; }
    public decimal Harga { get; init; }
    public decimal DiskonRp { get; init; }
    public bool Kena { get; init; }
    public string Diskon { get; set; } = "";
    public string KodePromo { get; set; } = "";
    public string DiscPromo { get; set; } = "";
    /// <summary>"1" = baris pemicu bonus, "2" = baris bonus.</summary>
    public string TingkatPromo { get; set; } = "";
    /// <summary>Di baris bonus: nomor baris pemicunya, mis. "#1#2".</summary>
    public string KetPromo { get; set; } = "";
}

internal sealed record PromoBonus(string Barang, decimal Qty, string Satuan, string KodePromo, string KetPromo);

/// <param name="DiskonFaktur">Persen diskon faktur dari promo; "" kalau tidak ada.</param>
internal sealed record PromoResult(List<PromoBonus> Bonus, string DiskonFaktur);

/// <summary>
/// Promo diskon baris, diskon faktur persen, dan bonus barang dari tbbatasanpromosi, meniru tombol Promosi (klikPromosi/HitungPromosi) TokoPro lama.
/// Promo jenis lain (mis. bonus jasa atau poin) ditolak bila bisa terpicu, supaya hasilnya tidak diam-diam beda.
/// </summary>
internal static class LegacySalesPromo
{
    public static async Task<PromoResult> ApplyAsync(Work work, IReadOnlyDictionary<string, object> customer, SalesDraft draft, List<PromoLine> lines, Func<PromoLine, string, decimal> net)
    {
        var to = new Dictionary<string, string>
        {
            ["KODE PELANGGAN"] = draft.KodePelanggan,
            ["TIPE PELANGGAN"] = Text(customer["KodeTipePelanggan"]),
            ["AREA PELANGGAN"] = Text(customer["KodeAreaPelanggan"]),
            ["RUTE PELANGGAN"] = Text(customer["KodeRutePelanggan"]),
            ["KODE SALESMAN"] = draft.KodeSalesman,
            ["SYARAT BAYAR"] = draft.KodeSyaratBayar ?? "",
        };
        for (var n = 1; n <= 5; n++) to[$"CUSTOM #{n}"] = Text(customer[$"Add{n}"]);

        var rules = await work.Rows(
            "SELECT * FROM tbbatasanpromosi WHERE TglDari<=@tgl AND TglSampai>=@tgl AND INSTR(Kode,'[2]')=0 ORDER BY Kode",
            new() { ["tgl"] = draft.TglForm.Date });
        var bonuses = new List<PromoBonus>();
        var invoiceDiscount = "";
        foreach (var rule in rules)
        {
            var target = to.GetValueOrDefault(Text(rule["JenisKepada"]), "");
            if (target == "" || !Values(rule["ValueKepada"]).Contains(target, StringComparer.OrdinalIgnoreCase)) continue;

            var code = Text(rule["Kode"]);
            var kind = Text(rule["JenisTerjual"]);
            var column = kind switch
            {
                "KODE ITEM" => "Kode", "NAMA ITEM" => "Nama", "TIPE ITEM" => "KodeTipeBarang", "DIVISI" => "KodeDivisi",
                "MERK" => "KodeMerk", "GRUP" => "KodeGrup", "PEMASOK UTAMA" => "KodePemasok",
                "CUSTOM #1" => "Add1", "CUSTOM #2" => "Add2", "CUSTOM #3" => "Add3", "CUSTOM #4" => "Add4", "CUSTOM #5" => "Add5",
                _ => throw Unsupported(code),
            };
            var values = Values(rule["ValueTerjual"]);
            var matched = lines.Where(l => values.Contains(Text(l.Item[column]), StringComparer.OrdinalIgnoreCase)).ToList();
            if (matched.Count == 0) continue;

            var gabung = Text(rule["bGabung"]);
            var combined = gabung is not ("" or "0");
            // Tanpa gabung TokoPro menghitung tiap baris sendiri; gabung 1 menjumlahkan semua baris yang cocok.
            var units = combined
                ? [matched]
                : values.SelectMany(v => matched.Where(l => Text(l.Item[column]).Equals(v, StringComparison.OrdinalIgnoreCase))).Select(l => new List<PromoLine> { l }).ToList();
            var second = await work.Row("SELECT Kode FROM tbbatasanpromosi WHERE Kode IN (@a, @b) LIMIT 1",
                new() { ["a"] = code + "[2]", ["b"] = code + " [2]" });

            for (var level = 1; level <= 5; level++)
            {
                var bonus = Text(rule[$"Bonus{level}_Jenis"]);
                if (bonus == "") continue;

                var condition = Text(rule[$"Syarat{level}_Jenis"]);
                var from = Number(rule[$"Syarat{level}_Dari"]);
                var until = Number(rule[$"Syarat{level}_Sampai"]);
                var multiple = Flag(rule[$"Syarat{level}_bKelipatan"]);
                var per = Number(rule[$"Syarat{level}_PerKelipatan"]);

                var byQty = condition == "KUANTITAS" && Text(rule[$"Syarat{level}_Satuan"]) == "Satuan 1"
                    && matched.All(l => Text(l.Item["Satuan2"]) == "");
                var supported = bonus switch
                {
                    "<DISC %>" or "<DISC +>" => byQty && !combined,
                    "BRG" or "<DISC FAKTUR>" => gabung is "" or "0" or "1" && (byQty || condition == "TOTAL NET"),
                    _ => false,
                };
                supported = supported && !code.Contains(':') && second is null;
                if (!supported)
                {
                    var least = multiple ? Math.Max(from, per) : from;
                    var reachable = condition == "TOTAL NET"
                        ? matched.Sum(l => net(l, "")) >= least
                        : matched.Sum(l => l.Qty) >= least;
                    if (reachable) throw Unsupported(code);
                    continue;
                }

                var amount = Text(rule[$"Bonus{level}_Jumlah"]).Trim();
                if (amount.Contains(';')) throw Unsupported(code);

                foreach (var unit in units)
                {
                    // Total belanja = jumlah baris sesudah diskon dan pajak, seperti JumlahHargaNET di grid TokoPro.
                    var measure = condition == "TOTAL NET" ? unit.Sum(l => net(l, "")) : Math.Floor(unit.Sum(l => l.Qty));
                    bool Reached(decimal value) => value >= from && value <= until;
                    decimal Times(decimal value) => multiple && per != 0 ? Math.Truncate(value / per) : 1;
                    // Sesudah diskon faktur, TokoPro tidak selalu menghitung ulang nilai baris; hasil di dekat batas ditolak.
                    if (condition == "TOTAL NET" && invoiceDiscount != "")
                    {
                        var after = unit.Sum(l => net(l, invoiceDiscount));
                        if (Reached(after) != Reached(measure) || Times(after) != Times(measure)) throw Unsupported(code);
                    }

                    if (!Reached(measure)) continue;

                    if (bonus == "<DISC FAKTUR>")
                    {
                        if (!decimal.TryParse(amount.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var percent) || percent > 100)
                        {
                            throw Unsupported(code);
                        }

                        // Berlaku untuk seluruh faktur; TokoPro menandainya di baris pertama.
                        invoiceDiscount = amount;
                        if (!lines[0].DiscPromo.Contains("#DISC_FAK")) lines[0].DiscPromo += "#DISC_FAK";
                        if (!lines[0].KodePromo.Contains("#" + code)) lines[0].KodePromo += "#" + code;
                        continue;
                    }

                    if (bonus == "BRG")
                    {
                        var free = Times(measure) * decimal.Parse(amount.Replace(',', '.'), CultureInfo.InvariantCulture);
                        if (free <= 0) continue;

                        bonuses.Add(new PromoBonus(Text(rule[$"Bonus{level}_Value"]), free, Text(rule[$"Bonus{level}_Satuan"]),
                            "#" + code, string.Concat(unit.Select(l => "#" + (lines.IndexOf(l) + 1)))));
                        // Seperti TokoPro: saat gabung, hanya baris bernilai pertama di daftar promo yang ditandai.
                        var marked = combined ? values[0] : Text(unit[0].Item[column]);
                        foreach (var line in unit.Where(l => Text(l.Item[column]).Equals(marked, StringComparison.OrdinalIgnoreCase)))
                        {
                            line.TingkatPromo = "1";
                        }

                        continue;
                    }

                    foreach (var line in unit)
                    {
                        if (bonus == "<DISC %>")
                        {
                            line.Diskon = amount;
                            line.DiscPromo += "#DISC%";
                        }
                        else
                        {
                            line.Diskon = line.Diskon == "" ? amount : line.Diskon + "+" + amount;
                            line.DiscPromo += "#DISC+" + amount;
                        }

                        if (!line.KodePromo.Contains("#" + code)) line.KodePromo += "#" + code;
                    }
                }
            }
        }

        return new PromoResult(bonuses, invoiceDiscount);
    }

    /// <summary>Membuang tambahan "+x" dari promo sebelumnya, supaya tidak dobel saat dihitung ulang.</summary>
    public static string Strip(string discount, string discPromo)
    {
        var parts = discount.Split('+').ToList();
        foreach (var mark in discPromo.Split('#', StringSplitOptions.RemoveEmptyEntries).Where(m => m.StartsWith("DISC+")))
        {
            var at = parts.LastIndexOf(mark[5..]);
            if (at >= 0) parts.RemoveAt(at);
        }

        return string.Join("+", parts);
    }

    private static PurchaseRejectedException Unsupported(string code) =>
        new($"Promo '{code}' belum didukung (mis. bonus jasa atau poin). Matikan Promo, atau simpan lewat TokoPro lama.");

    private static string[] Values(object value) => Text(value).Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    private static string Text(object value) => value is DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    private static bool Flag(object value) => Text(value) is "1" or "True";
    private static decimal Number(object value) => value is DBNull || Text(value) == "" ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
}

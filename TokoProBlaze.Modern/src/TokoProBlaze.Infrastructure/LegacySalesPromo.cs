using System.Globalization;

namespace TokoProBlaze.Infrastructure;

/// <summary>Satu baris yang dikenai promo; Diskon diubah di tempat.</summary>
internal sealed class PromoLine
{
    public required string Barang { get; init; }
    public required IReadOnlyDictionary<string, object> Item { get; init; }
    public required decimal Qty { get; init; }
    public required decimal Gross { get; init; }
    public string Diskon { get; set; } = "";
    public string KodePromo { get; set; } = "";
    public string DiscPromo { get; set; } = "";
}

/// <summary>
/// Promo diskon persen dari tbbatasanpromosi, meniru tombol Promosi (klikPromosi/HitungPromosi) TokoPro lama.
/// Promo jenis lain (bonus barang, diskon faktur) ditolak bila bisa terpicu, supaya hasilnya tidak diam-diam beda.
/// </summary>
internal static class LegacySalesPromo
{
    public static async Task ApplyAsync(Work work, IReadOnlyDictionary<string, object> customer, SalesDraft draft, List<PromoLine> lines)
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
            var values = Values(rule["ValueTerjual"]).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var matched = lines.Where(l => values.Contains(Text(l.Item[column]))).ToList();
            if (matched.Count == 0) continue;

            for (var level = 1; level <= 5; level++)
            {
                var bonus = Text(rule[$"Bonus{level}_Jenis"]);
                if (bonus == "") continue;

                var condition = Text(rule[$"Syarat{level}_Jenis"]);
                var from = Number(rule[$"Syarat{level}_Dari"]);
                var until = Number(rule[$"Syarat{level}_Sampai"]);
                var combined = Text(rule["bGabung"]) is not ("" or "0");

                if (bonus is not ("<DISC %>" or "<DISC +>"))
                {
                    var least = Flag(rule[$"Syarat{level}_bKelipatan"]) ? Math.Max(from, Number(rule[$"Syarat{level}_PerKelipatan"])) : from;
                    var reachable = condition == "TOTAL NET"
                        ? matched.Sum(l => l.Gross) >= least
                        : matched.Sum(l => l.Qty) >= least;
                    if (reachable) throw Unsupported(code);
                    continue;
                }

                if (condition != "KUANTITAS" || Text(rule[$"Syarat{level}_Satuan"]) != "Satuan 1" || combined || code.Contains(':'))
                {
                    throw Unsupported(code);
                }

                // Tanpa gabung, syarat qty dihitung per nilai (per merek, per kode, dst).
                foreach (var group in matched.GroupBy(l => Text(l.Item[column]), StringComparer.OrdinalIgnoreCase))
                {
                    if (group.Any(l => Text(l.Item["Satuan2"]) != "")) throw Unsupported(code);
                    var qty = group.Sum(l => l.Qty);
                    if (qty < from || qty > until) continue;

                    var amount = Text(rule[$"Bonus{level}_Jumlah"]).Trim();
                    if (amount.Contains(';')) throw Unsupported(code);
                    foreach (var line in group)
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
        new($"Promo '{code}' belum didukung (mis. bonus barang atau diskon faktur). Matikan Promo, atau simpan lewat TokoPro lama.");

    private static string[] Values(object value) => Text(value).Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    private static string Text(object value) => value is DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    private static bool Flag(object value) => Text(value) is "1" or "True";
    private static decimal Number(object value) => value is DBNull || Text(value) == "" ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
}

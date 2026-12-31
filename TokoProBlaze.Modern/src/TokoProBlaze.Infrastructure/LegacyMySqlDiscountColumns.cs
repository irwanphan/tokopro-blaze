using System.Globalization;

namespace TokoProBlaze.Infrastructure;

/// <summary>Kolom diskon yang dipakai menurut Preferensi (tbumum).</summary>
public sealed record DiscountColumns(bool Persen, bool Harga, bool Jumlah, bool Faktur)
{
    internal static string Sql(string prefix) =>
        $"SELECT {prefix}_PakaiDiskon, {prefix}_PakaiDiskonRp, {prefix}_PakaiDiskonRp2, {prefix}_PakaiDiskonFaktur FROM tbumum LIMIT 1";

    internal static DiscountColumns From(System.Data.Common.DbDataReader reader)
    {
        bool On(int i) => !reader.IsDBNull(i) && Convert.ToString(reader.GetValue(i), CultureInfo.InvariantCulture) is "1" or "True";
        return new DiscountColumns(On(0), On(1), On(2), On(3));
    }
}

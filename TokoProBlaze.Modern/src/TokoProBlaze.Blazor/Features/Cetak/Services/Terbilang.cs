using System.Globalization;

namespace TokoProBlaze.Blazor.Features.Cetak.Services;

/// <summary>Sama dengan fTerbilang di script layout kwitansi, termasuk ejaan "SeRibu".</summary>
public static class Terbilang
{
    private static readonly string[] Numbers = ["", "Satu ", "Dua ", "Tiga ", "Empat ", "Lima ", "Enam ", "Tujuh ", "Delapan ", "Sembilan "];
    private static readonly string[] Grades = ["Triliun ", "Milyar ", "Juta ", "Ribu ", ""];

    public static string Of(decimal value)
    {
        var fraction = "";
        var full = value.ToString(CultureInfo.InvariantCulture);
        var dot = full.IndexOf('.');
        if (dot >= 0 && full[(dot + 1)..].TrimEnd('0') is { Length: > 0 } digits)
        {
            fraction = "Koma " + string.Concat(digits.Select(c => c == '0' ? "Nol " : Numbers[c - '0']));
        }

        var whole = Math.Truncate(value);
        if (whole == 0) return "Nol " + fraction;
        if (whole < 0 || whole > 999999999999999m) return "-";

        var text = whole.ToString("000000000000000", CultureInfo.InvariantCulture);
        var result = "";
        for (var grade = 0; grade < 5; grade++)
        {
            var part = text.Substring(grade * 3, 3);
            if (part == "000") continue;
            result += Hundreds(part, grade == 3) + Grades[grade];
        }

        result = result.Trim();
        return fraction == "" ? result : result + " " + fraction;
    }

    private static string Hundreds(string part, bool thousands)
    {
        int hundred = part[0] - '0', ten = part[1] - '0', one = part[2] - '0';
        var result = hundred == 1 ? "Seratus " : hundred > 1 ? Numbers[hundred] + "Ratus " : "";
        if (ten == 1)
        {
            return result + (one == 0 ? "Sepuluh " : one == 1 ? "Sebelas " : Numbers[one] + "Belas ");
        }

        if (ten > 1) result += Numbers[ten] + "Puluh ";
        if (one == 0) return result;
        return result + (one == 1 && thousands && hundred == 0 && ten == 0 ? "Se" : Numbers[one]);
    }
}

using System.Globalization;

namespace Szufladka.Core;

public static class Num
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /// <summary>Format zapisu w pliku/bazie: kropka dziesiętna, bez zbędnych zer ("5", "0.25").</summary>
    public static string Format(decimal v) => v.ToString("0.############################", Inv);

    /// <summary>Czyta liczbę z kropką lub przecinkiem. Pusty tekst = 0.</summary>
    public static decimal Parse(string? s) => TryParse(s, out var v) ? v : 0m;

    public static bool TryParse(string? s, out decimal v)
    {
        v = 0;
        if (string.IsNullOrWhiteSpace(s)) return true;
        s = s.Trim().Replace(" ", "").Replace(" ", "").Replace(',', '.');
        return decimal.TryParse(s, NumberStyles.Number, Inv, out v);
    }
}

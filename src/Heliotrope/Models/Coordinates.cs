using System.Globalization;
using System.Text.RegularExpressions;

namespace Heliotrope.Models;

/// <summary>Reads coordinates the way people paste them from map and GPS apps.</summary>
public static partial class Coordinates
{
    [GeneratedRegex(@"@(-?\d+(?:\.\d+)?),(-?\d+(?:\.\d+)?)")]
    private static partial Regex MapLink();

    [GeneratedRegex(@"^\s*(-?\d+(?:\.\d+)?)\s*[,;\s]\s*(-?\d+(?:\.\d+)?)\s*$")]
    private static partial Regex Plain();

    // 55°40'34.2"N, 55 40.57 N, N 55.676 – degrees with optional minutes, seconds and hemisphere.
    [GeneratedRegex("""^\s*(?<h1>[NSEW])?\s*(?<d>\d+(?:\.\d+)?)\s*[°º]?\s*(?:(?<m>\d+(?:\.\d+)?)\s*['′’]?\s*(?:(?<s>\d+(?:\.\d+)?)\s*(?:["″”]|'')?\s*)?)?(?<h2>[NSEW])?\s*$""", RegexOptions.IgnoreCase)]
    private static partial Regex Part();

    public static bool TryParse(string? text, out double lat, out double lon)
    {
        lat = lon = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var link = MapLink().Match(text);
        var plain = link.Success ? link : Plain().Match(text);
        if (plain.Success)
        {
            lat = Number(plain.Groups[1].Value);
            lon = Number(plain.Groups[2].Value);
            return InRange(lat, lon);
        }

        // Split at a comma, or after the first hemisphere letter ("55.6 N 12.5 E").
        var parts = text.Split([',', ';'], 2);
        if (parts.Length != 2)
        {
            var first = text.IndexOfAny(['N', 'S', 'n', 's']);
            if (first <= text.Length - text.TrimStart().Length)
            {
                var second = text.IndexOfAny(['E', 'W', 'e', 'w']);
                if (second <= 0) return false;
                parts = [text[..second], text[second..]];
            }
            else parts = [text[..(first + 1)], text[(first + 1)..]];
        }
        return Angle(parts[0], "NS", 90, out lat) && Angle(parts[1], "EW", 180, out lon);
    }

    private static bool Angle(string text, string hemispheres, double max, out double value)
    {
        value = 0;
        var m = Part().Match(text);
        if (!m.Success) return false;
        var h = (m.Groups["h1"].Value + m.Groups["h2"].Value).ToUpperInvariant();
        if (h.Length != 1 || !hemispheres.Contains(h)) return false;
        double min = Optional(m.Groups["m"]), sec = Optional(m.Groups["s"]);
        if (min >= 60 || sec >= 60) return false;
        value = Number(m.Groups["d"].Value) + min / 60 + sec / 3600;
        if (value > max) return false;
        if (h is "S" or "W") value = -value;
        return true;
    }

    private static double Optional(Group g) => g.Success ? Number(g.Value) : 0;
    private static double Number(string s) => double.Parse(s, CultureInfo.InvariantCulture);
    private static bool InRange(double lat, double lon) => Math.Abs(lat) <= 90 && Math.Abs(lon) <= 180;

    public static string Format(double lat, double lon) => string.Create(CultureInfo.InvariantCulture,
        $"{Math.Abs(lat):0.0000}° {(lat < 0 ? "S" : "N")}, {Math.Abs(lon):0.0000}° {(lon < 0 ? "W" : "E")}");
}

namespace Heliotrope.Models;

/// <summary>Altitude above the horizon and azimuth from true north (clockwise), both in degrees.</summary>
public readonly record struct SkyPosition(double Altitude, double Azimuth);

/// <summary>Apparent geocentric position. Angles in degrees, distance in km.</summary>
public readonly record struct Equatorial(double Ra, double Dec, double DistanceKm, double EclipticLongitude);

/// <summary>
/// Sun and moon positions after Jean Meeus, "Astronomical Algorithms" (2nd ed.): chapter 25 for the sun and the
/// largest terms of chapter 47 for the moon. Good to about 0.01° for the sun and a few hundredths for the moon.
/// </summary>
public static class Astronomy
{
    private const double Rad = Math.PI / 180;
    private const double EarthRadiusKm = 6378.14;
    private const double AuKm = 149597870.7;
    /// <summary>Terrestrial time minus universal time, in days. About 69 s in the 2020s.</summary>
    private const double DeltaT = 69.0 / 86400;
    private static readonly DateTime J2000 = new(2000, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private static double Days(DateTimeOffset t) => (t.UtcDateTime - J2000).TotalDays;

    public static double Norm360(double deg) => (deg % 360 + 360) % 360;

    /// <summary>Wraps an angle to -180..180.</summary>
    public static double Norm180(double deg) => Norm360(deg + 180) - 180;

    private static (double Longitude, double Obliquity) Nutation(double T)
    {
        var node = Rad * (125.04452 - 1934.136261 * T);
        var sun = Rad * (280.4665 + 36000.7698 * T);
        var moon = Rad * (218.3165 + 481267.8813 * T);
        var psi = (-17.20 * Math.Sin(node) - 1.32 * Math.Sin(2 * sun) - 0.23 * Math.Sin(2 * moon) + 0.21 * Math.Sin(2 * node)) / 3600;
        var eps = 23.43929111 - 0.013004167 * T + 0.00256 * Math.Cos(node);
        return (psi, eps);
    }

    private static Equatorial ToEquatorial(double lon, double lat, double eps, double distance)
    {
        double l = lon * Rad, b = lat * Rad, e = eps * Rad;
        var ra = Math.Atan2(Math.Sin(l) * Math.Cos(e) - Math.Tan(b) * Math.Sin(e), Math.Cos(l));
        var dec = Math.Asin(Math.Sin(b) * Math.Cos(e) + Math.Cos(b) * Math.Sin(e) * Math.Sin(l));
        return new(Norm360(ra / Rad), dec / Rad, distance, Norm360(lon));
    }

    public static Equatorial Sun(DateTimeOffset t) => SunAt((Days(t) + DeltaT) / 36525);

    /// <summary>The sun for T Julian centuries (terrestrial time) after J2000.</summary>
    public static Equatorial SunAt(double T)
    {
        var l0 = 280.46646 + 36000.76983 * T + 0.0003032 * T * T;
        var mDeg = 357.52911 + 35999.05029 * T - 0.0001537 * T * T;
        var m = mDeg * Rad;
        var e = 0.016708634 - 0.000042037 * T;
        var c = (1.914602 - 0.004817 * T) * Math.Sin(m) + (0.019993 - 0.000101 * T) * Math.Sin(2 * m) + 0.000289 * Math.Sin(3 * m);
        var r = 1.000001018 * (1 - e * e) / (1 + e * Math.Cos(m + c * Rad));
        var (psi, eps) = Nutation(T);
        return ToEquatorial(l0 + c - 0.00569 + psi, 0, eps, r * AuKm);
    }

    // D, M, M', F, longitude term (1e-6 deg), distance term (1e-3 km). Meeus table 47.A.
    private static readonly int[] LonTerms =
    [
        0, 0, 1, 0, 6288774, -20905355,   2, 0, -1, 0, 1274027, -3699111,   2, 0, 0, 0, 658314, -2955968,
        0, 0, 2, 0, 213618, -569925,      0, 1, 0, 0, -185116, 48888,       0, 0, 0, 2, -114332, -3149,
        2, 0, -2, 0, 58793, 246158,       2, -1, -1, 0, 57066, -152138,     2, 0, 1, 0, 53322, -170733,
        2, -1, 0, 0, 45758, -204586,      0, 1, -1, 0, -40923, -129620,     1, 0, 0, 0, -34720, 108743,
        0, 1, 1, 0, -30383, 104755,       2, 0, 0, -2, 15327, 10321,        0, 0, 1, 2, -12528, 0,
        0, 0, 1, -2, 10980, 79661,        4, 0, -1, 0, 10675, -34782,       0, 0, 3, 0, 10034, -23210,
        4, 0, -2, 0, 8548, -21636,        2, 1, -1, 0, -7888, 24208,        2, 1, 0, 0, -6766, 30824,
        1, 0, -1, 0, -5163, -8379,        1, 1, 0, 0, 4987, -16675,         2, -1, 1, 0, 4036, -12831,
        2, 0, 2, 0, 3994, -10445,         4, 0, 0, 0, 3861, -11650,         2, 0, -3, 0, 3665, 14403,
        0, 1, -2, 0, -2689, -7003,        2, 0, -1, 2, -2602, 0,            2, -1, -2, 0, 2390, 10056,
        1, 0, 1, 0, -2348, 6322,          2, -2, 0, 0, 2236, -9884,
    ];

    // D, M, M', F, latitude term (1e-6 deg). Meeus table 47.B.
    private static readonly int[] LatTerms =
    [
        0, 0, 0, 1, 5128122,   0, 0, 1, 1, 280602,    0, 0, 1, -1, 277693,   2, 0, 0, -1, 173237,
        2, 0, -1, 1, 55413,    2, 0, -1, -1, 46271,   2, 0, 0, 1, 32573,     0, 0, 2, 1, 17198,
        2, 0, 1, -1, 9266,     0, 0, 2, -1, 8822,     2, -1, 0, -1, 8216,    2, 0, -2, -1, 4324,
        2, 0, 1, 1, 4200,      2, 1, 0, -1, -3359,    2, -1, -1, 1, 2463,    2, -1, 0, 1, 2211,
        2, -1, -1, -1, 2065,   0, 1, -1, -1, -1870,   4, 0, -1, -1, 1828,    0, 1, 0, 1, -1794,
        0, 0, 0, 3, -1749,     0, 1, -1, 1, -1565,    1, 0, 0, 1, -1491,     0, 1, 1, 1, -1475,
        0, 1, 1, -1, -1410,    0, 1, 0, -1, -1344,    1, 0, 0, -1, -1335,
    ];

    public static Equatorial Moon(DateTimeOffset t) => MoonAt((Days(t) + DeltaT) / 36525);

    /// <summary>The moon for T Julian centuries (terrestrial time) after J2000.</summary>
    public static Equatorial MoonAt(double T)
    {
        var (lon, lat, dist) = MoonEcliptic(T);
        var (psi, eps) = Nutation(T);
        return ToEquatorial(lon + psi, lat, eps, dist);
    }

    /// <summary>Geocentric ecliptic longitude and latitude (mean equinox of date) and distance in km.</summary>
    public static (double Lon, double Lat, double DistanceKm) MoonEcliptic(double T)
    {
        var lp = 218.3164477 + 481267.88123421 * T - 0.0015786 * T * T;
        var d = Rad * Norm360(297.8501921 + 445267.1114034 * T - 0.0018819 * T * T);
        var m = Rad * Norm360(357.5291092 + 35999.0502909 * T - 0.0001536 * T * T);
        var mp = Rad * Norm360(134.9633964 + 477198.8675055 * T + 0.0087414 * T * T);
        var f = Rad * Norm360(93.2720950 + 483202.0175233 * T - 0.0036539 * T * T);
        var e = 1 - 0.002516 * T;
        var a1 = Rad * (119.75 + 131.849 * T);
        var a2 = Rad * (53.09 + 479264.290 * T);
        var a3 = Rad * (313.45 + 481266.484 * T);
        var l = lp * Rad;

        double sl = 0, sr = 0, sb = 0;
        for (var i = 0; i < LonTerms.Length; i += 6)
        {
            var arg = LonTerms[i] * d + LonTerms[i + 1] * m + LonTerms[i + 2] * mp + LonTerms[i + 3] * f;
            var w = Eccentricity(LonTerms[i + 1], e);
            sl += w * LonTerms[i + 4] * Math.Sin(arg);
            sr += w * LonTerms[i + 5] * Math.Cos(arg);
        }
        for (var i = 0; i < LatTerms.Length; i += 5)
        {
            var arg = LatTerms[i] * d + LatTerms[i + 1] * m + LatTerms[i + 2] * mp + LatTerms[i + 3] * f;
            sb += Eccentricity(LatTerms[i + 1], e) * LatTerms[i + 4] * Math.Sin(arg);
        }
        sl += 3958 * Math.Sin(a1) + 1962 * Math.Sin(l - f) + 318 * Math.Sin(a2);
        sb += -2235 * Math.Sin(l) + 382 * Math.Sin(a3) + 175 * Math.Sin(a1 - f) + 175 * Math.Sin(a1 + f)
              + 127 * Math.Sin(l - mp) - 115 * Math.Sin(l + mp);
        return (Norm360(lp + sl / 1e6), sb / 1e6, 385000.56 + sr / 1000);
    }

    private static double Eccentricity(int m, double e) => m switch { 0 => 1, 1 or -1 => e, _ => e * e };

    /// <summary>Local apparent sidereal time in degrees.</summary>
    private static double SiderealTime(DateTimeOffset t, double longitude)
    {
        var d = Days(t);
        var T = d / 36525;
        var (psi, eps) = Nutation(T);
        return Norm360(280.46061837 + 360.98564736629 * d + 0.000387933 * T * T + psi * Math.Cos(eps * Rad) + longitude);
    }

    private static double HourAngle(DateTimeOffset t, double longitude, Equatorial body) =>
        Norm180(SiderealTime(t, longitude) - body.Ra);

    public static double SunHourAngle(DateTimeOffset t, double longitude) => HourAngle(t, longitude, Sun(t));

    public static double MoonHourAngle(DateTimeOffset t, double longitude) => HourAngle(t, longitude, Moon(t));

    private static SkyPosition Horizontal(double hourAngle, double latitude, Equatorial body)
    {
        double h = hourAngle * Rad, phi = latitude * Rad, dec = body.Dec * Rad;
        var alt = Math.Asin(Math.Clamp(Math.Sin(phi) * Math.Sin(dec) + Math.Cos(phi) * Math.Cos(dec) * Math.Cos(h), -1, 1));
        var az = Math.Atan2(Math.Sin(h), Math.Cos(h) * Math.Sin(phi) - Math.Tan(dec) * Math.Cos(phi));
        // Parallax: the observer stands on the surface, not at the centre of the earth. Matters for the moon (up to 1°).
        var parallax = Math.Asin(EarthRadiusKm / body.DistanceKm * Math.Cos(alt));
        return new((alt - parallax) / Rad, Norm360(az / Rad + 180));
    }

    /// <summary>Centre of the sun without refraction.</summary>
    public static SkyPosition SunPosition(DateTimeOffset t, double lat, double lon)
    {
        var s = Sun(t);
        return Horizontal(HourAngle(t, lon, s), lat, s);
    }

    /// <summary>Centre of the moon as seen from the surface, without refraction.</summary>
    public static SkyPosition MoonPosition(DateTimeOffset t, double lat, double lon)
    {
        var m = Moon(t);
        return Horizontal(HourAngle(t, lon, m), lat, m);
    }

    /// <summary>Adds standard atmospheric refraction (Saemundsson), so the result is where the body is seen.</summary>
    public static SkyPosition Refract(SkyPosition p)
    {
        // The formula is only meant for bodies above or at the horizon; fade it out below so paths stay smooth.
        var alt = Math.Max(p.Altitude, -1);
        var r = 1.02 / Math.Tan((alt + 10.3 / (alt + 5.11)) * Rad) / 60;
        if (p.Altitude < -1) r *= Math.Max(0, 1 - (-1 - p.Altitude) / 15);
        return p with { Altitude = p.Altitude + Math.Max(0, r) };
    }

    /// <summary>Apparent radius of the moon in degrees.</summary>
    public static double MoonRadius(double distanceKm) => Math.Asin(1737.4 / distanceKm) / Rad;

    /// <summary>Moon minus sun in ecliptic longitude: 0 new, 90 first quarter, 180 full, 270 last quarter.</summary>
    public static double Elongation(DateTimeOffset t) => Norm360(Moon(t).EclipticLongitude - Sun(t).EclipticLongitude);

    /// <summary>Lit part of the moon's disc, 0 to 1.</summary>
    public static double Illumination(DateTimeOffset t)
    {
        Equatorial s = Sun(t), m = Moon(t);
        var cos = Math.Sin(s.Dec * Rad) * Math.Sin(m.Dec * Rad)
                  + Math.Cos(s.Dec * Rad) * Math.Cos(m.Dec * Rad) * Math.Cos((s.Ra - m.Ra) * Rad);
        var psi = Math.Acos(Math.Clamp(cos, -1, 1));
        var i = Math.Atan2(s.DistanceKm * Math.Sin(psi), m.DistanceKm - s.DistanceKm * Math.Cos(psi));
        return (1 + Math.Cos(i)) / 2;
    }

    public static string PhaseName(double elongation) => Norm360(elongation) switch
    {
        < 6 or > 354 => "New moon",
        < 84 => "Waxing crescent",
        <= 96 => "First quarter",
        < 174 => "Waxing gibbous",
        <= 186 => "Full moon",
        < 264 => "Waning gibbous",
        <= 276 => "Last quarter",
        _ => "Waning crescent",
    };
}

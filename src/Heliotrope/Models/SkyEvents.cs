namespace Heliotrope.Models;

public enum SkyEventKind
{
    AstronomicalDawn, NauticalDawn, CivilDawn, MorningGoldenHour, Sunrise, MorningGoldenHourEnd, SolarNoon,
    EveningGoldenHour, Sunset, EveningBlueHour, CivilDusk, NauticalDusk, AstronomicalDusk,
    Moonrise, LunarTransit, Moonset,
    NewMoon, FirstQuarter, FullMoon, LastQuarter, Perigee, Apogee,
}

public sealed record SkyEvent(SkyEventKind Kind, DateTimeOffset Time)
{
    public string Name => NameOf(Kind);

    public static string NameOf(SkyEventKind kind) => kind switch
    {
        SkyEventKind.AstronomicalDawn => "Astronomical dawn",
        SkyEventKind.NauticalDawn => "Nautical dawn",
        SkyEventKind.CivilDawn => "Civil dawn, blue hour starts",
        SkyEventKind.MorningGoldenHour => "Golden hour starts (morning)",
        SkyEventKind.Sunrise => "Sunrise",
        SkyEventKind.MorningGoldenHourEnd => "Golden hour ends (morning)",
        SkyEventKind.SolarNoon => "Solar noon",
        SkyEventKind.EveningGoldenHour => "Golden hour starts (evening)",
        SkyEventKind.Sunset => "Sunset",
        SkyEventKind.EveningBlueHour => "Blue hour starts (evening)",
        SkyEventKind.CivilDusk => "Civil dusk, blue hour ends",
        SkyEventKind.NauticalDusk => "Nautical dusk",
        SkyEventKind.AstronomicalDusk => "Astronomical dusk",
        SkyEventKind.Moonrise => "Moonrise",
        SkyEventKind.LunarTransit => "Moon highest (transit)",
        SkyEventKind.Moonset => "Moonset",
        SkyEventKind.NewMoon => "New moon",
        SkyEventKind.FirstQuarter => "First quarter",
        SkyEventKind.FullMoon => "Full moon",
        SkyEventKind.LastQuarter => "Last quarter",
        SkyEventKind.Perigee => "Lunar perigee (closest)",
        SkyEventKind.Apogee => "Lunar apogee (farthest)",
        _ => kind.ToString(),
    };

    public bool IsMoon => Kind >= SkyEventKind.Moonrise;
}

public readonly record struct Sample(DateTimeOffset Time, SkyPosition Sun, SkyPosition Moon);

/// <summary>Everything about one local day at one place. Samples run from midnight to midnight, positions without refraction.</summary>
public sealed class SkyDay
{
    public required DateOnly Date { get; init; }
    public required DateTimeOffset Start { get; init; }
    public required DateTimeOffset End { get; init; }
    public required IReadOnlyList<Sample> Samples { get; init; }
    public required IReadOnlyList<SkyEvent> Events { get; init; }

    public DateTimeOffset? Time(SkyEventKind kind) => Events.FirstOrDefault(e => e.Kind == kind)?.Time;

    /// <summary>Time with the sun's upper limb above the horizon.</summary>
    public required TimeSpan DayLength { get; init; }

    /// <summary>What to say when the sun does not rise and set: "Up all day", "Down all day" or null.</summary>
    public string? SunNote => Note(SkyEventKind.Sunrise, SkyEventKind.Sunset, Samples[0].Sun.Altitude);
    public string? MoonNote => Note(SkyEventKind.Moonrise, SkyEventKind.Moonset, Samples[0].Moon.Altitude);

    private string? Note(SkyEventKind rise, SkyEventKind set, double altitude) =>
        Time(rise) is null && Time(set) is null ? altitude > SkyCalculator.SunHorizon ? "Up all day" : "Down all day" : null;
}

public static class SkyCalculator
{
    /// <summary>Centre of the sun when its upper limb touches the horizon: 34' refraction and 16' radius.</summary>
    public const double SunHorizon = -0.833;
    private const double Refraction = 34.0 / 60;

    private static readonly (double Altitude, SkyEventKind Rising, SkyEventKind Setting)[] SunLevels =
    [
        (-18, SkyEventKind.AstronomicalDawn, SkyEventKind.AstronomicalDusk),
        (-12, SkyEventKind.NauticalDawn, SkyEventKind.NauticalDusk),
        (-6, SkyEventKind.CivilDawn, SkyEventKind.CivilDusk),
        (-4, SkyEventKind.MorningGoldenHour, SkyEventKind.EveningBlueHour),
        (SunHorizon, SkyEventKind.Sunrise, SkyEventKind.Sunset),
        (6, SkyEventKind.MorningGoldenHourEnd, SkyEventKind.EveningGoldenHour),
    ];

    /// <summary>The first instant of a local day. Skips a midnight that daylight saving time jumps over.</summary>
    public static DateTimeOffset StartOfDay(DateOnly date, TimeZoneInfo zone)
    {
        var local = date.ToDateTime(TimeOnly.MinValue);
        while (zone.IsInvalidTime(local)) local = local.AddMinutes(15);
        var offset = zone.IsAmbiguousTime(local) ? zone.GetAmbiguousTimeOffsets(local).Max() : zone.GetUtcOffset(local);
        return new DateTimeOffset(local, offset);
    }

    public static SkyDay Day(DateOnly date, TimeZoneInfo zone, double lat, double lon, int stepMinutes = 10)
    {
        var start = StartOfDay(date, zone);
        var end = StartOfDay(date.AddDays(1), zone);
        var samples = new List<Sample>();
        for (var t = start; ; t = t.AddMinutes(stepMinutes))
        {
            if (t > end) t = end;
            samples.Add(new(t, Astronomy.SunPosition(t, lat, lon), Astronomy.MoonPosition(t, lat, lon)));
            if (t >= end) break;
        }

        var events = new List<SkyEvent>();
        void Add(SkyEventKind kind, DateTimeOffset t)
        {
            // An event exactly at the closing midnight belongs to the next day.
            if (t < end) events.Add(new(kind, TimeZoneInfo.ConvertTime(t, zone)));
        }

        double MoonLevel(DateTimeOffset t) => Astronomy.MoonPosition(t, lat, lon).Altitude + MoonHorizonOffset(t);
        var moonOffset = MoonHorizonOffset(start.AddHours(12));
        var noonSun = Astronomy.SunHourAngle(start, lon);
        var noonMoon = Astronomy.MoonHourAngle(start, lon);

        for (var i = 1; i < samples.Count; i++)
        {
            Sample a = samples[i - 1], b = samples[i];
            foreach (var (level, rising, setting) in SunLevels)
            {
                if (a.Sun.Altitude > level == b.Sun.Altitude > level) continue;
                Add(b.Sun.Altitude > level ? rising : setting,
                    Bisect(t => Astronomy.SunPosition(t, lat, lon).Altitude - level, a.Time, b.Time));
            }
            if (a.Moon.Altitude + moonOffset > 0 != b.Moon.Altitude + moonOffset > 0)
                Add(b.Moon.Altitude > a.Moon.Altitude ? SkyEventKind.Moonrise : SkyEventKind.Moonset, Bisect(MoonLevel, a.Time, b.Time));

            var nextSun = Astronomy.SunHourAngle(b.Time, lon);
            if (noonSun <= 0 && nextSun > 0 && nextSun - noonSun < 90)
                Add(SkyEventKind.SolarNoon, Bisect(t => Astronomy.SunHourAngle(t, lon), a.Time, b.Time));
            noonSun = nextSun;
            var nextMoon = Astronomy.MoonHourAngle(b.Time, lon);
            if (noonMoon <= 0 && nextMoon > 0 && nextMoon - noonMoon < 90)
                Add(SkyEventKind.LunarTransit, Bisect(t => Astronomy.MoonHourAngle(t, lon), a.Time, b.Time));
            noonMoon = nextMoon;
        }
        events.Sort((x, y) => x.Time.CompareTo(y.Time));

        // Add up the sunlit stretches, so days with two sunsets or none come out right as well.
        var light = TimeSpan.Zero;
        var from = samples[0].Sun.Altitude > SunHorizon ? start : (DateTimeOffset?)null;
        foreach (var e in events)
        {
            if (e.Kind == SkyEventKind.Sunrise) from = e.Time;
            else if (e.Kind == SkyEventKind.Sunset && from is { } f) { light += e.Time - f; from = null; }
        }
        if (from is { } open) light += end - open;

        return new SkyDay { Date = date, Start = start, End = end, Samples = samples, Events = events, DayLength = light };
    }

    private static double MoonHorizonOffset(DateTimeOffset t) => Refraction + Astronomy.MoonRadius(Astronomy.Moon(t).DistanceKm);

    /// <summary>Principal phases, perigees and apogees between two instants, in time order.</summary>
    public static List<SkyEvent> LunarEvents(DateTimeOffset from, DateTimeOffset to, TimeZoneInfo zone)
    {
        (double Angle, SkyEventKind Kind)[] phases =
            [(0, SkyEventKind.NewMoon), (90, SkyEventKind.FirstQuarter), (180, SkyEventKind.FullMoon), (270, SkyEventKind.LastQuarter)];
        var events = new List<SkyEvent>();
        void Add(SkyEventKind kind, DateTimeOffset t)
        {
            if (t >= from && t < to) events.Add(new(kind, TimeZoneInfo.ConvertTime(t, zone)));
        }

        var step = TimeSpan.FromHours(12);
        var t0 = from - step;
        double e0 = Astronomy.Elongation(t0), d00 = Astronomy.Moon(t0 - step).DistanceKm, d0 = Astronomy.Moon(t0).DistanceKm;
        while (t0 < to)
        {
            var t1 = t0 + step;
            var e1 = Astronomy.Elongation(t1);
            foreach (var (angle, kind) in phases)
            {
                double a = Astronomy.Norm180(e0 - angle), b = Astronomy.Norm180(e1 - angle);
                if (a <= 0 && b > 0 && b - a < 90)
                    Add(kind, Bisect(t => Astronomy.Norm180(Astronomy.Elongation(t) - angle), t0, t1));
            }
            var d1 = Astronomy.Moon(t1).DistanceKm;
            if (d0 < d00 && d0 <= d1) Add(SkyEventKind.Perigee, Extreme(t0 - step, t1, 1));
            if (d0 > d00 && d0 >= d1) Add(SkyEventKind.Apogee, Extreme(t0 - step, t1, -1));
            (t0, e0, d00, d0) = (t1, e1, d0, d1);
        }
        events.Sort((x, y) => x.Time.CompareTo(y.Time));
        return events;
    }

    private static DateTimeOffset Extreme(DateTimeOffset a, DateTimeOffset b, int sign)
    {
        while (b - a > TimeSpan.FromMinutes(1))
        {
            DateTimeOffset p = a + (b - a) / 3, q = b - (b - a) / 3;
            if (sign * Astronomy.Moon(p).DistanceKm < sign * Astronomy.Moon(q).DistanceKm) b = q; else a = p;
        }
        return a + (b - a) / 2;
    }

    private static DateTimeOffset Bisect(Func<DateTimeOffset, double> f, DateTimeOffset a, DateTimeOffset b)
    {
        var above = f(a) > 0;
        while (b - a > TimeSpan.FromSeconds(1))
        {
            var mid = a + (b - a) / 2;
            if (f(mid) > 0 == above) a = mid; else b = mid;
        }
        return a + (b - a) / 2;
    }

    /// <summary>Name of the light for a sun altitude, using the same limits as the events.</summary>
    public static string Light(double sunAltitude) => sunAltitude switch
    {
        > 6 => "Daylight",
        > -4 => "Golden hour",
        > -6 => "Blue hour",
        > -12 => "Nautical twilight",
        > -18 => "Astronomical twilight",
        _ => "Night",
    };
}

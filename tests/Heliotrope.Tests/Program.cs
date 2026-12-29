using Heliotrope.Models;

var failed = 0;
var count = 0;
void Check(string name, bool ok, string detail = "")
{
    count++;
    if (ok) return;
    failed++;
    Console.WriteLine($"FAIL {name} {detail}");
}
void Near(string name, double actual, double expected, double tolerance) =>
    Check(name, Math.Abs(actual - expected) <= tolerance, $"got {actual:0.#####}, expected {expected} ± {tolerance}");

// Worked examples in Meeus, "Astronomical Algorithms": 25.a (sun) and 47.a (moon).
var sun = Astronomy.SunAt(-0.072183436);
Near("Meeus 25.a RA", sun.Ra, 198.38083, 0.003);
Near("Meeus 25.a declination", sun.Dec, -7.78507, 0.003);
var (lon, lat, dist) = Astronomy.MoonEcliptic(-0.077221081451);
Near("Meeus 47.a longitude", lon, 133.162655, 0.01);
Near("Meeus 47.a latitude", lat, -3.229126, 0.01);
Near("Meeus 47.a distance", dist, 368409.7, 40);

// Times from the US Naval Observatory's "rstt/oneday" service, rounded to the minute there.
void Day(string place, string zone, double la, double lo, DateOnly date, params (SkyEventKind Kind, string Time)[] expected)
{
    var day = SkyCalculator.Day(date, TimeZoneInfo.FindSystemTimeZoneById(zone), la, lo);
    foreach (var (kind, time) in expected)
    {
        var got = day.Time(kind);
        var want = date.ToDateTime(TimeOnly.Parse(time));
        Check($"{place} {kind}", got is { } g && Math.Abs((g.DateTime - want).TotalMinutes) <= 1.5, $"got {got:HH:mm:ss}, expected {time}");
    }
}
Day("Copenhagen", "Europe/Copenhagen", 55.68, 12.57, new(2026, 6, 21),
    (SkyEventKind.CivilDawn, "03:24"), (SkyEventKind.Sunrise, "04:25"), (SkyEventKind.SolarNoon, "13:12"),
    (SkyEventKind.Sunset, "21:58"), (SkyEventKind.CivilDusk, "22:59"),
    (SkyEventKind.Moonset, "00:46"), (SkyEventKind.Moonrise, "12:47"), (SkyEventKind.LunarTransit, "18:59"));
Day("Sydney", "Australia/Sydney", -33.87, 151.21, new(2026, 12, 29),
    (SkyEventKind.CivilDawn, "05:16"), (SkyEventKind.Sunrise, "05:45"), (SkyEventKind.SolarNoon, "12:57"),
    (SkyEventKind.Sunset, "20:09"), (SkyEventKind.CivilDusk, "20:38"),
    (SkyEventKind.LunarTransit, "05:16"), (SkyEventKind.Moonset, "11:16"), (SkyEventKind.Moonrise, "23:53"));
Day("New York", "America/New_York", 40.71, -74.01, new(2026, 3, 10),
    (SkyEventKind.CivilDawn, "06:48"), (SkyEventKind.Sunrise, "07:16"), (SkyEventKind.SolarNoon, "13:06"),
    (SkyEventKind.Sunset, "18:57"), (SkyEventKind.CivilDusk, "19:25"),
    (SkyEventKind.Moonrise, "01:44"), (SkyEventKind.LunarTransit, "06:10"), (SkyEventKind.Moonset, "10:33"));

// Phases (same source, UTC) and the shape of a year.
DateTimeOffset Utc(int y, int m, int d, int h = 0, int min = 0) => new(y, m, d, h, min, 0, TimeSpan.Zero);
var year = SkyCalculator.LunarEvents(Utc(2026, 1, 1), Utc(2027, 1, 1), TimeZoneInfo.Utc);
void Phase(SkyEventKind kind, DateTimeOffset expected) =>
    Check($"{kind} {expected:d MMM}", year.Any(e => e.Kind == kind && Math.Abs((e.Time - expected).TotalMinutes) <= 3),
        string.Join(" ", year.Where(e => e.Kind == kind).Take(2).Select(e => e.Time.ToString("s"))));
Phase(SkyEventKind.FullMoon, Utc(2026, 1, 3, 10, 3));
Phase(SkyEventKind.LastQuarter, Utc(2026, 1, 10, 15, 48));
Phase(SkyEventKind.NewMoon, Utc(2026, 1, 18, 19, 52));
Phase(SkyEventKind.FirstQuarter, Utc(2026, 1, 26, 4, 47));
Phase(SkyEventKind.FullMoon, Utc(2026, 2, 1, 22, 9));
Check("50 phases in 2026", year.Count(e => e.Kind is >= SkyEventKind.NewMoon and <= SkyEventKind.LastQuarter) == 50);
var apsides = year.Where(e => e.Kind >= SkyEventKind.Perigee).ToList();
Check("perigee and apogee alternate", apsides.Count is >= 25 and <= 28 && apsides.Zip(apsides.Skip(1)).All(p => p.First.Kind != p.Second.Kind));
Check("events in a split range match the whole", SkyCalculator.LunarEvents(Utc(2026, 1, 1), Utc(2026, 7, 1), TimeZoneInfo.Utc).Count
    + SkyCalculator.LunarEvents(Utc(2026, 7, 1), Utc(2027, 1, 1), TimeZoneInfo.Utc).Count == year.Count);
Near("full moon is lit", Astronomy.Illumination(Utc(2026, 1, 3, 10, 3)), 1, 0.01);
Near("new moon is dark", Astronomy.Illumination(Utc(2026, 1, 18, 19, 52)), 0, 0.01);

// Polar day and night, and days that daylight saving time makes 23 or 25 hours long.
var oslo = TimeZoneInfo.FindSystemTimeZoneById("Europe/Oslo");
var summer = SkyCalculator.Day(new(2026, 6, 21), oslo, 69.65, 18.96);
Check("midnight sun", summer.SunNote == "Up all day" && summer.DayLength == TimeSpan.FromDays(1));
var winter = SkyCalculator.Day(new(2026, 12, 21), oslo, 69.65, 18.96);
Check("polar night", winter.SunNote == "Down all day" && winter.DayLength == TimeSpan.Zero);
Check("23-hour day", (SkyCalculator.Day(new(2026, 3, 29), oslo, 60, 10) is var d23) && d23.End - d23.Start == TimeSpan.FromHours(23));
Check("25-hour day", (SkyCalculator.Day(new(2026, 10, 25), oslo, 60, 10) is var d25) && d25.End - d25.Start == TimeSpan.FromHours(25));
Check("southern noon sun is in the north", Astronomy.SunPosition(Utc(2026, 12, 29, 1, 57), -33.87, 151.21).Azimuth is < 20 or > 340);

// Shadows
Near("45° shadow", Shadow.Length(2, 45)!.Value, 2, 1e-9);
Near("height is the inverse of length", Shadow.Height(Shadow.Length(3.2, 17)!.Value, 17)!.Value, 3.2, 1e-9);
Check("no shadow below the horizon", Shadow.Length(2, -3) is null);

// Pasted coordinates
void Coord(string text, double la, double lo) =>
    Check($"coordinates '{text}'", Coordinates.TryParse(text, out var a, out var b) && Math.Abs(a - la) < 1e-3 && Math.Abs(b - lo) < 1e-3, $"got {a}, {b}");
Coord("55.6761, 12.5683", 55.6761, 12.5683);
Coord("-33.87 151.21", -33.87, 151.21);
Coord("55°40'34\"N 12°34'6\"E", 55.6761, 12.5683);
Coord("55°40'34\"N, 12°34'6\"W", 55.6761, -12.5683);
Coord("55 40.566 N 12 34.098 E", 55.6761, 12.5683);
Coord("N 55.6761 E 12.5683", 55.6761, 12.5683);
Coord("33.87° S, 151.21° E", -33.87, 151.21);
Coord("https://www.google.com/maps/@48.8584,2.2945,17z", 48.8584, 2.2945);
foreach (var bad in new[] { "", "Paris", "95, 10", "10, 190", "55.6", "55°70'N 12°E" })
    Check($"refuses '{bad}'", !Coordinates.TryParse(bad, out _, out _));

// Calendar file
var ics = CalendarFile.Create([new(SkyEventKind.CivilDawn, Utc(2026, 1, 2, 7, 5))],
    new("Møns Klint, a very long place name; with characters that must be escaped æøå", 54.96, 12.55, "Europe/Copenhagen"), 15, Utc(2026, 1, 1));
Check("ics start and alarm", ics.Contains("DTSTART:20260102T070500Z\r\n") && ics.Contains("TRIGGER:-PT15M\r\n"));
Check("ics escapes", ics.Contains(@"Civil dawn\, blue hour starts"));
Check("ics lines fit in 75 bytes", ics.Split("\r\n").All(l => System.Text.Encoding.UTF8.GetByteCount(l) <= 75));

Console.WriteLine($"{count - failed} of {count} checks passed");
return failed;

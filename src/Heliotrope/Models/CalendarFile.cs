using System.Globalization;
using System.Text;

namespace Heliotrope.Models;

/// <summary>Writes sky events as an iCalendar file, so a phone's own calendar gives the reminders.</summary>
public static class CalendarFile
{
    public static string Create(IEnumerable<SkyEvent> events, Place place, int leadMinutes, DateTimeOffset now)
    {
        var sb = new StringBuilder();
        void Line(string text)
        {
            // Lines are folded at 75 bytes; a continuation line starts with a space.
            var bytes = 0;
            foreach (var rune in text.EnumerateRunes())
            {
                if (bytes + rune.Utf8SequenceLength > 74) { sb.Append("\r\n "); bytes = 1; }
                sb.Append(rune.ToString());
                bytes += rune.Utf8SequenceLength;
            }
            sb.Append("\r\n");
        }
        Line("BEGIN:VCALENDAR");
        Line("VERSION:2.0");
        Line("PRODID:-//Kreaton//Heliotrope//EN");
        foreach (var e in events)
        {
            Line("BEGIN:VEVENT");
            Line(string.Create(CultureInfo.InvariantCulture, $"UID:{e.Kind}-{Utc(e.Time)}-{place.Lat:0.0000}-{place.Lon:0.0000}@heliotrope"));
            Line("DTSTAMP:" + Utc(now));
            Line("DTSTART:" + Utc(e.Time));
            Line("SUMMARY:" + Escape(e.Name));
            Line("LOCATION:" + Escape(place.Name));
            Line("TRANSP:TRANSPARENT");
            Line("BEGIN:VALARM");
            Line("ACTION:DISPLAY");
            Line("DESCRIPTION:" + Escape(e.Name));
            Line($"TRIGGER:-PT{leadMinutes}M");
            Line("END:VALARM");
            Line("END:VEVENT");
        }
        Line("END:VCALENDAR");
        return sb.ToString();
    }

    private static string Utc(DateTimeOffset t) => t.UtcDateTime.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);

    private static string Escape(string s) =>
        s.Replace("\\", "\\\\").Replace(";", "\\;").Replace(",", "\\,").Replace("\r", "").Replace("\n", "\\n");
}

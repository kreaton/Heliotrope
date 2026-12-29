namespace Heliotrope.Models;

public sealed record Place(string Name, double Lat, double Lon, string TimeZone, string Notes = "")
{
    public string Coordinates => Models.Coordinates.Format(Lat, Lon);

    public bool SameSpot(Place other) => Math.Abs(Lat - other.Lat) < 1e-5 && Math.Abs(Lon - other.Lon) < 1e-5;

    public TimeZoneInfo Zone()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById(TimeZone); }
        catch (Exception e) when (e is TimeZoneNotFoundException or InvalidTimeZoneException) { return TimeZoneInfo.Utc; }
    }
}

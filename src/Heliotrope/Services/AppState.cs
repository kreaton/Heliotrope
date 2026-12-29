using Heliotrope.Models;

namespace Heliotrope.Services;

/// <summary>The place and the moment all views look at, and the saved places.</summary>
public sealed class AppState(Browser browser)
{
    private const string PlaceKey = "heliotrope.place", SavedKey = "heliotrope.saved", LayersKey = "heliotrope.layers";
    private static readonly DateOnly MinDate = new(1900, 1, 1), MaxDate = new(2100, 12, 31);
    private Task? _load;
    private SkyDay? _day;
    private (int Year, Place Place, SkyDay[] Days)? _seasons;

    public event Action? Changed;

    public Place Place { get; private set; } = new("Copenhagen, Denmark", 55.6761, 12.5683, "Europe/Copenhagen");
    public List<Place> Saved { get; private set; } = [];
    /// <summary>Shown on the map. The seasons start switched off to keep the first view simple.</summary>
    public HashSet<MapLayer> Layers { get; private set; } = [MapLayer.Sun, MapLayer.Moon, MapLayer.RiseSet];
    public TimeZoneInfo Zone { get; private set; } = new Place("", 0, 0, "Europe/Copenhagen").Zone();
    public DateTimeOffset Time { get; private set; } = DateTimeOffset.UtcNow;
    /// <summary>Following the clock, until the user picks another time.</summary>
    public bool Live { get; private set; } = true;

    public DateTimeOffset Local => TimeZoneInfo.ConvertTime(Time, Zone);
    public DateOnly Date => DateOnly.FromDateTime(Local.DateTime);

    public SkyDay Day => _day is { } d && d.Date == Date ? d : _day = SkyCalculator.Day(Date, Zone, Place.Lat, Place.Lon);

    /// <summary>June solstice, equinox and December solstice in the chosen year.</summary>
    public SkyDay[] Seasons
    {
        get
        {
            var year = Date.Year;
            if (_seasons is { } s && s.Year == year && s.Place == Place) return s.Days;
            SkyDay At(int month, int day) => SkyCalculator.Day(new(year, month, day), Zone, Place.Lat, Place.Lon, 15);
            SkyDay[] days = [At(6, 21), At(3, 20), At(12, 21)];
            _seasons = (year, Place, days);
            return days;
        }
    }

    /// <summary>Where the sun and moon are seen now (refraction included).</summary>
    public SkyPosition Sun => Astronomy.Refract(Astronomy.SunPosition(Time, Place.Lat, Place.Lon));
    public SkyPosition Moon => Astronomy.Refract(Astronomy.MoonPosition(Time, Place.Lat, Place.Lon));

    public Task LoadAsync() => _load ??= LoadCoreAsync();

    private async Task LoadCoreAsync()
    {
        Saved = await browser.LoadAsync<List<Place>>(SavedKey) ?? [];
        if (await browser.LoadAsync<HashSet<MapLayer>>(LayersKey) is { } layers) Layers = layers;
        if (await browser.LoadAsync<Place>(PlaceKey) is { Name: not null, TimeZone: not null } place)
        {
            Place = place;
            Zone = place.Zone();
        }
        Changed?.Invoke();
        _ = FollowClockAsync();
    }

    private async Task FollowClockAsync()
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(20));
        while (await timer.WaitForNextTickAsync())
            if (Live) SetNow();
    }

    public void SetNow()
    {
        Live = true;
        Time = DateTimeOffset.UtcNow;
        Changed?.Invoke();
    }

    public void SetTime(DateTimeOffset time)
    {
        var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(time, Zone).DateTime);
        if (date < MinDate || date > MaxDate) return;
        Live = false;
        Time = time;
        Changed?.Invoke();
    }

    /// <summary>Goes to another date and keeps the time of day.</summary>
    public void SetDate(DateOnly date)
    {
        if (date < MinDate || date > MaxDate) return;
        var local = date.ToDateTime(TimeOnly.FromDateTime(Local.DateTime));
        while (Zone.IsInvalidTime(local)) local = local.AddMinutes(15);
        SetTime(new DateTimeOffset(local, Zone.GetUtcOffset(local)));
    }

    public async Task SetPlaceAsync(Place place)
    {
        // A saved place comes with its notes, however the user got there.
        Place = Saved.FirstOrDefault(p => p.SameSpot(place)) ?? place;
        Zone = Place.Zone();
        _day = null;
        Changed?.Invoke();
        await browser.SaveAsync(PlaceKey, Place);
    }

    public async Task ToggleLayerAsync(MapLayer layer)
    {
        if (!Layers.Remove(layer)) Layers.Add(layer);
        Changed?.Invoke();
        await browser.SaveAsync(LayersKey, Layers);
    }

    public bool IsSaved => Saved.Any(p => p.SameSpot(Place));

    /// <summary>Saves the current place, or updates its name and notes. False if the browser would not store it.</summary>
    public async Task<bool> SavePlaceAsync(string name, string notes)
    {
        var updated = Place with { Name = string.IsNullOrWhiteSpace(name) ? Place.Coordinates : name.Trim(), Notes = notes };
        var i = Saved.FindIndex(p => p.SameSpot(updated));
        if (i >= 0) Saved[i] = updated; else Saved.Add(updated);
        await SetPlaceAsync(updated);
        return await browser.SaveAsync(SavedKey, Saved);
    }

    public async Task RemoveAsync(Place place)
    {
        Saved.Remove(place);
        Changed?.Invoke();
        await browser.SaveAsync(SavedKey, Saved);
    }
}

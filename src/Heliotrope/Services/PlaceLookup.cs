using System.Globalization;
using System.Net.Http.Json;
using Heliotrope.Models;

namespace Heliotrope.Services;

/// <summary>Place search and time zones from Open-Meteo (no key, no account).</summary>
public sealed class PlaceLookup(HttpClient http, AppState state, Browser browser)
{
    private sealed record SearchResult(List<Hit>? Results);
    private sealed record Hit(string Name, double Latitude, double Longitude, string? Timezone, string? Country, string? Admin1);
    private sealed record ZoneResult(string? Timezone);
    private int _request;

    /// <summary>Matches for a name, or null when the service cannot be reached.</summary>
    public async Task<List<Place>?> SearchAsync(string name)
    {
        try
        {
            var result = await http.GetFromJsonAsync<SearchResult>(
                $"https://geocoding-api.open-meteo.com/v1/search?name={Uri.EscapeDataString(name.Trim())}&count=8&language=en");
            return result?.Results?.Select(h => new Place(
                string.Join(", ", new[] { h.Name, h.Admin1, h.Country }.Where(s => !string.IsNullOrEmpty(s)).Distinct()),
                h.Latitude, h.Longitude, h.Timezone ?? TimeZoneInfo.Local.Id)).ToList() ?? [];
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException) { return null; }
    }

    /// <summary>Goes to a point on the map. Returns a warning if its time zone could not be found.</summary>
    public async Task<string?> GoToAsync(double lat, double lon)
    {
        lat = Math.Clamp(lat, -89.99, 89.99);
        lon = Astronomy.Norm180(lon);
        var request = ++_request;
        string? zone = null;
        try
        {
            // Two decimals (about a kilometre) are enough for a time zone, so that is all we send.
            var url = string.Create(CultureInfo.InvariantCulture, $"https://api.open-meteo.com/v1/forecast?latitude={lat:0.00}&longitude={lon:0.00}&timezone=auto");
            zone = (await http.GetFromJsonAsync<ZoneResult>(url))?.Timezone;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException) { }
        if (request != _request) return null; // the user has already picked another point
        await state.SetPlaceAsync(new(Coordinates.Format(lat, lon), lat, lon, zone ?? TimeZoneInfo.Local.Id));
        return zone is null ? "Could not look up the time zone, so times are shown in your own." : null;
    }

    /// <summary>Goes to the device's position. Returns what went wrong, if anything.</summary>
    public async Task<string?> UseMyLocationAsync()
    {
        var fix = await browser.LocateAsync();
        if (fix.Error is not null) return fix.Error;
        ++_request;
        await state.SetPlaceAsync(new("My location", fix.Lat, fix.Lon, TimeZoneInfo.Local.Id));
        return null;
    }
}

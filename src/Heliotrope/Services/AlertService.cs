using Heliotrope.Models;

namespace Heliotrope.Services;

public sealed class AlertSettings
{
    public bool Enabled { get; set; }
    public int LeadMinutes { get; set; } = 15;
    public List<SkyEventKind> Kinds { get; set; } = [SkyEventKind.Sunrise, SkyEventKind.EveningGoldenHour, SkyEventKind.Sunset, SkyEventKind.FullMoon];
}

/// <summary>Watches the clock while the app is open and tells the user when a chosen event is near.</summary>
public sealed class AlertService(AppState state, Browser browser)
{
    private const string Key = "heliotrope.alerts";
    private Task? _load;
    private DateTimeOffset _checked = DateTimeOffset.UtcNow;
    private (DateOnly Date, Place Place, List<SkyEvent> Events)? _upcoming;

    public AlertSettings Settings { get; private set; } = new();
    public string? Message { get; private set; }
    public event Action? Changed;

    public Task LoadAsync() => _load ??= LoadCoreAsync();

    private async Task LoadCoreAsync()
    {
        Settings = await browser.LoadAsync<AlertSettings>(Key) ?? new();
        Changed?.Invoke();
        _ = WatchAsync();
    }

    public async Task SaveAsync()
    {
        await browser.SaveAsync(Key, Settings);
        Changed?.Invoke();
    }

    public void Dismiss()
    {
        Message = null;
        Changed?.Invoke();
    }

    /// <summary>Chosen events in the coming days at the current place, in time order.</summary>
    public List<SkyEvent> Between(DateTimeOffset from, int days)
    {
        var first = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(from, state.Zone).DateTime);
        var until = from.AddDays(days);
        var list = new List<SkyEvent>();
        if (Settings.Kinds.Any(k => k < SkyEventKind.NewMoon))
            for (var i = 0; i <= days; i++)
                list.AddRange(SkyCalculator.Day(first.AddDays(i), state.Zone, state.Place.Lat, state.Place.Lon, 15).Events);
        list.AddRange(SkyCalculator.LunarEvents(from, until, state.Zone));
        return list.Where(e => e.Time >= from && e.Time < until && Settings.Kinds.Contains(e.Kind)).OrderBy(e => e.Time).ToList();
    }

    private async Task WatchAsync()
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(15));
        while (await timer.WaitForNextTickAsync())
        {
            var now = DateTimeOffset.UtcNow;
            var since = _checked;
            _checked = now;
            if (!Settings.Enabled) continue;

            var today = DateOnly.FromDateTime(now.UtcDateTime);
            if (_upcoming is not { } u || u.Date != today || u.Place != state.Place)
            {
                var place = state.Place;
                var all = SkyCalculator.LunarEvents(now.AddDays(-1), now.AddDays(3), state.Zone);
                var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, state.Zone).DateTime);
                for (var i = 0; i < 3; i++) all.AddRange(SkyCalculator.Day(date.AddDays(i), state.Zone, place.Lat, place.Lon).Events);
                u = (today, place, all);
                _upcoming = u;
            }
            var lead = TimeSpan.FromMinutes(Settings.LeadMinutes);
            // After the device has slept, skip events that are already over.
            var due = u.Events.Where(e => Settings.Kinds.Contains(e.Kind) && e.Time - lead > since && e.Time - lead <= now && e.Time > now.AddMinutes(-2)).ToList();
            if (due.Count == 0) continue;

            var text = string.Join(", ", due.OrderBy(e => e.Time).Select(e => $"{e.Name} at {e.Time:HH:mm}"));
            Message = $"{text} · {state.Place.Name}";
            Changed?.Invoke();
            await browser.NotifyAsync(text, state.Place.Name);
        }
    }
}

using Microsoft.AspNetCore.Components;
using Heliotrope.Services;

namespace Heliotrope.Components;

/// <summary>A component that redraws when the place or time changes.</summary>
public abstract class StateComponent : ComponentBase, IDisposable
{
    [Inject] protected AppState State { get; set; } = default!;

    protected override void OnInitialized() => State.Changed += Refresh;

    private void Refresh() => InvokeAsync(StateHasChanged);

    public virtual void Dispose() => State.Changed -= Refresh;

    protected static string N(double v) => v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
    protected static string Deg(double v) => v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "°";
    protected static string Clock(DateTimeOffset? t) => t is { } v ? v.ToString("HH:mm") : "–";
    protected static string Span(TimeSpan t) => $"{(int)t.TotalHours} h {t.Minutes:00} min";

    protected static string Compass(double azimuth)
    {
        string[] names = ["N", "NNE", "NE", "ENE", "E", "ESE", "SE", "SSE", "S", "SSW", "SW", "WSW", "W", "WNW", "NW", "NNW"];
        return names[(int)Math.Round(azimuth / 22.5) % 16];
    }
}

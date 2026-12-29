using System.Text.Json;
using Microsoft.JSInterop;

namespace Heliotrope.Services;

/// <summary>Thin wrapper around js/tracker.js: storage, location, notifications and downloads.</summary>
public sealed class Browser(IJSRuntime js)
{
    public sealed record Fix(double Lat, double Lon, string? Error);

    public async Task<T?> LoadAsync<T>(string key)
    {
        try
        {
            var json = await js.InvokeAsync<string?>("tracker.load", key);
            return json is null ? default : JsonSerializer.Deserialize<T>(json);
        }
        catch (JsonException) { return default; }
    }

    public ValueTask<bool> SaveAsync<T>(string key, T value) => js.InvokeAsync<bool>("tracker.save", key, JsonSerializer.Serialize(value));
    public ValueTask<Fix> LocateAsync() => js.InvokeAsync<Fix>("tracker.locate");
    /// <summary>"granted", "denied", "default" or "unsupported".</summary>
    public ValueTask<string> AskNotifyAsync() => js.InvokeAsync<string>("tracker.askNotify");
    public ValueTask NotifyAsync(string title, string body) => js.InvokeVoidAsync("tracker.notify", title, body);
    public ValueTask DownloadAsync(string name, string type, string text) => js.InvokeVoidAsync("tracker.download", name, type, text);
}

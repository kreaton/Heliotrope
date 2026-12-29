namespace Heliotrope.Models;

/// <summary>Shadows on level ground. Altitudes in degrees, lengths in any one unit.</summary>
public static class Shadow
{
    /// <summary>Length of the shadow, or null when the light is not above the horizon.</summary>
    public static double? Length(double height, double altitude) =>
        altitude <= 0.05 ? null : height / Math.Tan(altitude * Math.PI / 180);

    /// <summary>Height of an object from the length of its shadow, or null when there is no shadow.</summary>
    public static double? Height(double length, double altitude) =>
        altitude <= 0.05 ? null : length * Math.Tan(altitude * Math.PI / 180);

    public static double Direction(double azimuth) => (azimuth + 180) % 360;
}

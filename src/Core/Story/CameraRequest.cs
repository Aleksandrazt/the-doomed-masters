using System.Globalization;

namespace DoomedMasters.Core.Story;

/// <summary>Движение камеры, которого требует сцена: «camera x y приближение секунды».</summary>
public sealed record CameraRequest(float X, float Y, float Zoom, float Seconds)
{
    /// <summary>Разбирает указание сцены.</summary>
    public static CameraRequest Parse(string argument)
    {
        var parts = argument.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(p => float.Parse(p, CultureInfo.InvariantCulture)).ToArray();
        return parts is [var x, var y, >= 1 and <= 3 and var zoom, > 0 and var seconds]
            ? new CameraRequest(x, y, zoom, seconds)
            : throw new FormatException($"Камера не понимает указания: {argument}");
    }
}

namespace DoomedMasters.Core.Story;

/// <summary>Мамины часы в углу экрана: команда «clock прошлое сейчас».</summary>
/// <param name="Past">Сколько вставлено осколков про прошлое.</param>
/// <param name="Now">Сколько вставлено осколков про то, что идёт сейчас.</param>
public sealed record ClockRequest(int Past, int Now)
{
    /// <summary>Сколько осколков нужно, чтобы собрать циферблат.</summary>
    public const int Pieces = 3;

    /// <summary>Собраны ли часы и идут ли они: один осколок прошлого им не мешает.</summary>
    public bool Runs => Past + Now == Pieces && Past <= 1;

    public static ClockRequest Parse(string argument)
    {
        var parts = argument.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 2
            && int.TryParse(parts[0], out var past) && past >= 0
            && int.TryParse(parts[1], out var now) && now >= 0
            && past + now <= Pieces
            ? new ClockRequest(past, now)
            : throw new InvalidDataException($"Нужны два числа, вместе не больше трёх: clock {argument}");
    }
}

namespace DoomedMasters.Core.Story;

/// <summary>Насколько сцена стала плоской, как раскрашенный картон: команда «gloss сколько раз сгладили».</summary>
/// <param name="Level">От 0, когда у картинки есть глубина, до <see cref="Flat" />.</param>
public sealed record GlossRequest(int Level)
{
    /// <summary>Сильнее сгладить уже нельзя.</summary>
    public const int Flat = 3;

    public static GlossRequest Parse(string argument) =>
        int.TryParse(argument, out var times) && times >= 0
            ? new GlossRequest(Math.Min(times, Flat))
            : throw new InvalidDataException($"Нужно число, не меньше нуля: gloss {argument}");
}

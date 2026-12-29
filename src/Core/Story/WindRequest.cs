namespace DoomedMasters.Core.Story;

/// <summary>Погода над сценой: команда «wind ступень».</summary>
/// <param name="Level">От 0, когда полный штиль, до <see cref="Storm" />.</param>
public sealed record WindRequest(int Level)
{
    /// <summary>Сильнее ветер не бывает: это уже буря.</summary>
    public const int Storm = 4;

    public static WindRequest Parse(string argument) =>
        int.TryParse(argument, out var level) && level is >= 0 and <= Storm
            ? new WindRequest(level)
            : throw new InvalidDataException($"Нужна ступень от 0 до {Storm}: wind {argument}");
}

namespace DoomedMasters.Core.Story;

/// <summary>Чем застилает экран.</summary>
public enum VeilKind
{
    None,

    /// <summary>По краям проступает красное.</summary>
    Laugh,

    /// <summary>Края гаснут, а с ними и звуки.</summary>
    Hush,

    /// <summary>Поверх комнаты встают прутья.</summary>
    Bars,

    /// <summary>По краям намерзает иней.</summary>
    Frost,

    /// <summary>Края заливает лиловым закатом: чем красивее речь, тем гуще.</summary>
    Dusk,
}

/// <summary>Завеса поверх сцены: команда «veil вид сила».</summary>
/// <param name="Kind">Чем застилает.</param>
/// <param name="Power">Насколько сильно, от 0 до 6; 0 — ничего не видно.</param>
public sealed record VeilRequest(VeilKind Kind, int Power)
{
    public const int Strongest = 6;

    public static VeilRequest Parse(string argument)
    {
        var parts = argument.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 2
            && Enum.TryParse<VeilKind>(parts[0], ignoreCase: true, out var kind)
            && int.TryParse(parts[1], out var power)
            ? new VeilRequest(power > 0 ? kind : VeilKind.None, Math.Clamp(power, 0, Strongest))
            : throw new InvalidDataException($"Нужны вид и сила: veil {argument}");
    }
}

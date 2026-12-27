namespace DoomedMasters.Core.Story;

/// <summary>Портрет того, кого вспоминают: команда сцены «recall имя проценты».</summary>
/// <param name="Picture">Картинка лица; вуаль лежит рядом под именем «имя_veil».</param>
/// <param name="Percent">Насколько лицо уже проступило: 0 — один силуэт, 100 — видно всё.</param>
public sealed record RecallRequest(string Picture, int Percent)
{
    public static RecallRequest Parse(string argument)
    {
        var parts = argument.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 2 && int.TryParse(parts[1], out var percent)
            ? new RecallRequest(parts[0], Math.Clamp(percent, 0, 100))
            : throw new InvalidDataException($"Нужны имя и проценты: recall {argument}");
    }
}

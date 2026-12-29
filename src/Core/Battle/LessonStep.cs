namespace DoomedMasters.Core.Battle;

/// <summary>Шаг урока: учитель говорит и ждёт, пока игрок сделает названное.</summary>
/// <param name="Text">Что говорит учитель.</param>
/// <param name="Action">Действие, без которого урок не пойдёт дальше; null, если надо только прочесть.</param>
/// <param name="Look">На что при этом смотреть: will, resource, conviction или intent.</param>
public sealed record LessonStep(string Text, ActionKind? Action = null, string? Look = null);

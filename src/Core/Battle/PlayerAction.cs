namespace DoomedMasters.Core.Battle;

/// <summary>Вид действия игрока.</summary>
public enum ActionKind
{
    Strike,
    Skill,
    Guard,
    Read,

    /// <summary>Взглянуть на того, на кого смотреть нельзя.</summary>
    Look,

    /// <summary>Заговорить с тем, кого не взять силой.</summary>
    Talk,

    Argue,
    Speak,
    Spare,
    Finish,
}

/// <summary>Действие игрока; приём указывается только для <see cref="ActionKind.Skill"/>.</summary>
/// <param name="Kind">Что делает игрок.</param>
/// <param name="SkillId">Какой приём применяет.</param>
/// <param name="Book">Какую книгу отдаёт за приём, который этого требует.</param>
public sealed record PlayerAction(ActionKind Kind, string? SkillId = null, string? Book = null);

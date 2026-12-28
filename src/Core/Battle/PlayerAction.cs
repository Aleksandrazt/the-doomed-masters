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
public sealed record PlayerAction(ActionKind Kind, string? SkillId = null);

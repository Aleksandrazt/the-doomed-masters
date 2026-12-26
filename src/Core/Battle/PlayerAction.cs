namespace DoomedMasters.Core.Battle;

/// <summary>Вид действия игрока.</summary>
public enum ActionKind
{
    Strike,
    Skill,
    Guard,
    Read,
    Argue,
    Speak,
    Spare,
    Finish,
}

/// <summary>Действие игрока; приём указывается только для <see cref="ActionKind.Skill"/>.</summary>
public sealed record PlayerAction(ActionKind Kind, string? SkillId = null);

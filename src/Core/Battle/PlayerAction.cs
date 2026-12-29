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

    /// <summary>Схватить летуна, пока он на земле.</summary>
    Grab,

    /// <summary>Отпустить схваченного.</summary>
    Release,

    /// <summary>Признаться в скрытых ранах.</summary>
    Confess,

    /// <summary>Поймать жулика за лапу.</summary>
    Catch,

    /// <summary>Повторить ослабленный приём.</summary>
    Again,

    /// <summary>Приберечь повтор на потом.</summary>
    Keep,

    Argue,
    Speak,
    Spare,
    Finish,
}

/// <summary>Действие игрока; приём указывается только для <see cref="ActionKind.Skill"/>.</summary>
/// <param name="Kind">Что делает игрок.</param>
/// <param name="SkillId">Какой приём применяет.</param>
/// <param name="Book">Какую книгу отдаёт за приём, который этого требует.</param>
/// <param name="Pick">Какой приём выбран внутри этого, если он того требует.</param>
public sealed record PlayerAction(ActionKind Kind, string? SkillId = null, string? Book = null, string? Pick = null);

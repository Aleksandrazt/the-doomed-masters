namespace DoomedMasters.Core.Battle;

/// <summary>Приём из книги. Новый приём собирается из этих свойств без правки кода боя.</summary>
public sealed record Skill
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Book { get; init; }

    /// <summary>Два-три слова для кнопки.</summary>
    public required string Short { get; init; }

    public required string Description { get; init; }
    public required Theme Theme { get; init; }
    public required int Cost { get; init; }

    /// <summary>Урон одного удара; 0 — приём не бьёт.</summary>
    public int Damage { get; init; }

    /// <summary>Сколько ударов наносит приём.</summary>
    public int Hits { get; init; } = 1;

    /// <summary>Реплика при применении.</summary>
    public string Quote { get; init; } = "";

    /// <summary>Сколько процентов следующего удара противника получит он сам.</summary>
    public int ReflectPercent { get; init; }

    /// <summary>Восстанавливает волю на величину нанесённого урона.</summary>
    public bool HealsByDamage { get; init; }

    /// <summary>Сколько воли приём отнимает у своего хозяина до конца боя.</summary>
    public int WillToll { get; init; }

    /// <summary>Ульта: не больше одного раза за бой.</summary>
    public bool OncePerBattle { get; init; }

    /// <summary>Что станет с противником в его ближайший ход.</summary>
    public Daze Daze { get; init; }

    /// <summary>Передаёт противнику все эффекты хозяина, и хорошие, и плохие.</summary>
    public bool PassesEffects { get; init; }

    /// <summary>Хозяин теряет свой следующий ход.</summary>
    public bool LosesNextTurn { get; init; }

    public int SwarmTurns { get; init; }
    public int SwarmDamage { get; init; }
    public int Heal { get; init; }

    /// <summary>Сколько воли приём возвращает противнику.</summary>
    public int HealFoe { get; init; }

    /// <summary>Восстанавливает всю волю.</summary>
    public bool HealsFully { get; init; }

    public int RegenTurns { get; init; }
    public int RegenAmount { get; init; }
    public int ReviveWill { get; init; }
    public bool HealingWounds { get; init; }
    public int GuardOnlyTurns { get; init; }

    /// <summary>Нападает ли приём: такой нельзя применить, когда нападать запрещено.</summary>
    public bool IsAttack => Damage > 0;

    /// <summary>Лечит ли приём хозяина.</summary>
    public bool IsHealing => Heal > 0 || HealsFully || RegenTurns > 0;
}

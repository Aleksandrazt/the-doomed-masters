namespace DoomedMasters.Core.Battle;

/// <summary>Насколько боец не владеет собой в ближайший ход.</summary>
public enum Daze
{
    None,

    /// <summary>Не может нападать, но может защищаться и лечиться.</summary>
    NoAttack,

    /// <summary>Пропускает ход целиком.</summary>
    WholeTurn,
}

/// <summary>Всё, что висит на бойце. «Грехи отца» передают эту запись противнику целиком.</summary>
public sealed record Effects
{
    public static readonly Effects Empty = new();

    /// <summary>Сколько процентов следующего удара вернётся нападавшему; 0 — возврата нет.</summary>
    public int ReflectPercent { get; init; }

    public int RegenTurns { get; init; }
    public int RegenAmount { get; init; }

    /// <summary>Сколько ходов бойца терзают бесы и сколько воли они отнимают за ход.</summary>
    public int SwarmTurns { get; init; }

    public int SwarmDamage { get; init; }

    /// <summary>С какой волей боец встанет, когда она кончится; 0 — не встанет.</summary>
    public int ReviveWill { get; init; }

    /// <summary>Лечение ранит вместо того, чтобы лечить.</summary>
    public bool HealingWounds { get; init; }

    /// <summary>Сколько ходов боец может только защищаться.</summary>
    public int GuardOnlyTurns { get; init; }

    /// <summary>Сколько следующих ударов противника пройдёт мимо.</summary>
    public int DodgeHits { get; init; }

    /// <summary>Сколько ходов боец стоит в круге: урон вдвое меньше, чужие эффекты не берут.</summary>
    public int CircleTurns { get; init; }

    /// <summary>Сколько ходов удары бойца вдвое слабее.</summary>
    public int WeakTurns { get; init; }

    /// <summary>Удар с таким уроном обрывает лечение; 0 — не обрывает.</summary>
    public int RegenBreaksAt { get; init; }

    /// <summary>До конца боя боец не может лечиться.</summary>
    public bool NoHealing { get; init; }

    /// <summary>Сколько воли до конца боя стоит каждый приём.</summary>
    public int SkillToll { get; init; }

    /// <summary>Сколько ходов за бойца дерутся вещи и с каким уроном.</summary>
    public int PuppetTurns { get; init; }

    public int PuppetDamage { get; init; }

    /// <summary>Тот же набор без всего дурного.</summary>
    internal Effects Cleansed() => this with
    {
        SwarmTurns = 0,
        SwarmDamage = 0,
        HealingWounds = false,
        GuardOnlyTurns = 0,
        WeakTurns = 0,
        NoHealing = false,
        SkillToll = 0,
        PuppetTurns = 0,
        PuppetDamage = 0,
    };

    /// <summary>Соединяет два набора, оставляя сильнейшее.</summary>
    public Effects Merge(Effects other) => new()
    {
        ReflectPercent = Math.Max(ReflectPercent, other.ReflectPercent),
        RegenTurns = Math.Max(RegenTurns, other.RegenTurns),
        RegenAmount = Math.Max(RegenAmount, other.RegenAmount),
        SwarmTurns = Math.Max(SwarmTurns, other.SwarmTurns),
        SwarmDamage = Math.Max(SwarmDamage, other.SwarmDamage),
        ReviveWill = Math.Max(ReviveWill, other.ReviveWill),
        HealingWounds = HealingWounds || other.HealingWounds,
        GuardOnlyTurns = Math.Max(GuardOnlyTurns, other.GuardOnlyTurns),
        DodgeHits = Math.Max(DodgeHits, other.DodgeHits),
        CircleTurns = Math.Max(CircleTurns, other.CircleTurns),
        WeakTurns = Math.Max(WeakTurns, other.WeakTurns),
        RegenBreaksAt = Math.Max(RegenBreaksAt, other.RegenBreaksAt),
        NoHealing = NoHealing || other.NoHealing,
        SkillToll = Math.Max(SkillToll, other.SkillToll),
        PuppetTurns = Math.Max(PuppetTurns, other.PuppetTurns),
        PuppetDamage = Math.Max(PuppetDamage, other.PuppetDamage),
    };

    /// <summary>Отсчитывает прошедший ход; закончившееся исчезает.</summary>
    internal Effects Tick() => this with
    {
        RegenTurns = Math.Max(0, RegenTurns - 1),
        RegenAmount = RegenTurns > 1 ? RegenAmount : 0,
        SwarmTurns = Math.Max(0, SwarmTurns - 1),
        SwarmDamage = SwarmTurns > 1 ? SwarmDamage : 0,
        GuardOnlyTurns = Math.Max(0, GuardOnlyTurns - 1),
        CircleTurns = Math.Max(0, CircleTurns - 1),
        WeakTurns = Math.Max(0, WeakTurns - 1),
        RegenBreaksAt = RegenTurns > 1 ? RegenBreaksAt : 0,
        PuppetTurns = Math.Max(0, PuppetTurns - 1),
        PuppetDamage = PuppetTurns > 1 ? PuppetDamage : 0,
    };
}

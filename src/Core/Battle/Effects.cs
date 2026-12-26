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
    };

    /// <summary>Отсчитывает прошедший ход; закончившееся исчезает.</summary>
    internal Effects Tick() => this with
    {
        RegenTurns = Math.Max(0, RegenTurns - 1),
        RegenAmount = RegenTurns > 1 ? RegenAmount : 0,
        SwarmTurns = Math.Max(0, SwarmTurns - 1),
        SwarmDamage = SwarmTurns > 1 ? SwarmDamage : 0,
        GuardOnlyTurns = Math.Max(0, GuardOnlyTurns - 1),
    };
}

namespace DoomedMasters.Core.Battle;

/// <summary>Защита на несколько ходов вперёд: у каждого хода своя сила.</summary>
/// <param name="Percent">На сколько процентов слабее удары в ближайший ход.</param>
/// <param name="Next">Что останется после этого хода.</param>
public sealed record Armor(int Percent, Armor? Next = null)
{
    /// <summary>Одинаковая защита на столько ходов.</summary>
    internal static Armor? For(int percent, int turns) =>
        turns > 0 ? new Armor(percent, For(percent, turns - 1)) : null;

    /// <summary>В каждый ход действует сильнейшая из двух, и короткая не продлевается длинной.</summary>
    internal static Armor? Strongest(Armor? one, Armor? other) =>
        one is null ? other
        : other is null ? one
        : new Armor(Math.Max(one.Percent, other.Percent), Strongest(one.Next, other.Next));
}

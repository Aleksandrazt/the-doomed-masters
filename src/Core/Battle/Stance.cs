namespace DoomedMasters.Core.Battle;

/// <summary>Способ держаться: он меняет и удары бойца, и удары по нему. Одновременно действует один.</summary>
/// <param name="Power">На сколько процентов сильнее боец бьёт; отрицательное — слабее.</param>
/// <param name="Taken">На сколько процентов сильнее удары по нему; отрицательное — слабее.</param>
/// <param name="Turns">Сколько ходов держится стойка; 0 — до конца боя, и другая её уже не сменит.</param>
/// <param name="Gives">Сколько запаса даёт переход в неё из другой, пока та ещё держится.</param>
/// <param name="Name">Название приёма, который её дал.</param>
public sealed record Stance(int Power, int Taken, int Turns = 0, int Gives = 0, string Name = "")
{
    /// <summary>Держится ли стойка до конца боя.</summary>
    public bool IsLasting => Turns == 0;

    /// <summary>Что останется от неё через ход.</summary>
    internal Stance? Next => IsLasting ? this : Turns > 1 ? this with { Turns = Turns - 1 } : null;
}

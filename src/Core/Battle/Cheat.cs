namespace DoomedMasters.Core.Battle;

/// <summary>Как противник собирается сжульничать в свой ход.</summary>
public enum Cheat
{
    None,

    /// <summary>Стащит запас.</summary>
    Steal,

    /// <summary>Походит лишний раз.</summary>
    ExtraMove,
}

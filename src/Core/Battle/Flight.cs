namespace DoomedMasters.Core.Battle;

/// <summary>Где находится противник, который умеет летать.</summary>
public enum Flight
{
    /// <summary>Летать не умеет.</summary>
    None,

    /// <summary>В воздухе: удары его не достают.</summary>
    Air,

    /// <summary>Промахнулся и сидит в снегу: можно схватить.</summary>
    Grounded,

    /// <summary>Схвачен за бороду и тащит игрока за собой.</summary>
    Held,
}

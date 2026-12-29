namespace DoomedMasters.Core.State;

/// <summary>Чем кончилась история с другим писателем.</summary>
public enum Fate
{
    /// <summary>Ещё ничего не решено.</summary>
    Open,

    Ally,

    /// <summary>Был союзником и ушёл: договориться второй раз нельзя, остаётся бой.</summary>
    Broken,

    Destroyed,
}

/// <summary>Финал рута.</summary>
public enum Ending
{
    /// <summary>В союзе все.</summary>
    Compromise,

    /// <summary>Часть в союзе, часть уничтожена.</summary>
    Tragedy,

    /// <summary>Уничтожены все.</summary>
    Triumph,
}

namespace DoomedMasters.Core.Battle;

/// <summary>Правило, которое противник навязывает всему бою, пока оно в силе.</summary>
public sealed record Mood
{
    /// <summary>Название на экране.</summary>
    public required string Name { get; init; }

    /// <summary>Что это правило значит для игрока.</summary>
    public required string About { get; init; }

    /// <summary>Сколько ходов игрока оно держится; 0 — весь бой.</summary>
    public int Turns { get; init; }

    /// <summary>Сколько воли отнимает у игрока каждая его атака.</summary>
    public int Recoil { get; init; }

    /// <summary>На сколько ходов замолкает применённый приём.</summary>
    public int MutesFor { get; init; }

    /// <summary>Приёмы не срабатывают совсем.</summary>
    public bool MutesAll { get; init; }
}

namespace DoomedMasters.Core.Battle;

/// <summary>Неизменяемое описание бойца из файла данных.</summary>
public sealed record FighterProfile
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string ResourceName { get; init; }
    public required int Will { get; init; }
    public required int StrikeDamage { get; init; }
    public int Conviction { get; init; } = 3;
    public Theme Weakness { get; init; }
    public Theme Resistance { get; init; }

    /// <summary>Черта «Подполье»: после полученного урона следующий приём дешевле на 1.</summary>
    public bool Underground { get; init; }

    /// <summary>С кем приёмы этого бойца ведут личный спор.</summary>
    public IReadOnlyList<string> DisputesWith { get; init; } = [];

    public IReadOnlyList<string> Skills { get; init; } = [];

    /// <summary>Как часто противник выбирает «strike», «guard» или приём.</summary>
    public IReadOnlyDictionary<string, int> Habits { get; init; } = new Dictionary<string, int>();

    /// <summary>Сколько помощников отняли у бойца: на столько меньше ударов в его приёмах.</summary>
    public int LostHands { get; init; }

    /// <summary>Насколько крепче боец за каждый приём игрока сверх <see cref="ExpectedSkills"/>.</summary>
    public int WillPerExtraSkill { get; init; }

    /// <summary>На сколько приёмов у игрока рассчитан бой.</summary>
    public int ExpectedSkills { get; init; }

    /// <summary>При какой доле воли, в процентах, разговор останавливает бой.</summary>
    public int TalkEndsAt { get; init; }

    /// <summary>При какой доле воли, в процентах, боец просит закончить.</summary>
    public int PleadsAt { get; init; }

    /// <summary>Подсказка, как с ним драться.</summary>
    public string Hint { get; init; } = "";

    /// <summary>Подсказка, когда он готовит приём. Есть только у противника учебного боя.</summary>
    public string GuardHint { get; init; } = "";

    /// <summary>Что видит игрок, когда боец просит закончить.</summary>
    public string Plead { get; init; } = "";

    /// <summary>Реплики по событиям боя.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>> Lines { get; init; } =
        new Dictionary<string, IReadOnlyList<string>>();

    /// <summary>Готовит противника к игроку, который знает столько приёмов.</summary>
    public FighterProfile Facing(int playerSkills) => this with
    {
        Will = Will + (Math.Max(0, playerSkills - ExpectedSkills) * WillPerExtraSkill),
    };
}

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

    /// <summary>Что даёт бойцу число из сцены, см. <see cref="WithEdge"/>.</summary>
    public EdgeKind Edge { get; init; }

    /// <summary>
    /// Насколько крепче боец за каждую единицу этого числа: один запас можно отобрать, волю нет.
    /// </summary>
    public int WillPerEdge { get; init; }

    /// <summary>На сколько больше ударов в каждом приёме; отрицательное — на столько меньше.</summary>
    public int ExtraHits { get; init; }

    /// <summary>С каким запасом ресурса боец входит в бой.</summary>
    public int StartResource { get; init; }

    /// <summary>Как часто боец бьёт мимо, в процентах: так дерутся вслепую.</summary>
    public int MissPercent { get; init; }

    /// <summary>Сколько первых ударов слепой боец нанесёт точно.</summary>
    public int SureHits { get; init; }

    /// <summary>Какую долю урона от удара боец забирает себе, в процентах.</summary>
    public int DrainPercent { get; init; }

    /// <summary>
    /// Сколько ходов нужно выстоять. Такого бойца ничто не берёт, зато на него можно взглянуть.
    /// </summary>
    public int EnduresFor { get; init; }

    /// <summary>Неуязвим: победить нельзя, можно только выстоять.</summary>
    public bool Untouchable => EnduresFor > 0;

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

    /// <summary>Учитывает то, что игрок успел сделать в сценах до боя.</summary>
    public FighterProfile WithEdge(int edge) => Edge switch
    {
        EdgeKind.FewerHits => this with { ExtraHits = -edge },
        EdgeKind.MoreHits => this with { ExtraHits = edge },
        EdgeKind.SureHits => this with { SureHits = edge },
        EdgeKind.Resource => this with
        {
            StartResource = edge,
            Will = Will + (WillPerEdge * edge),
        },
        EdgeKind.Turns => this with { EnduresFor = EnduresFor + edge },
        _ => this,
    };

    /// <summary>Готовит противника к игроку, который знает столько приёмов.</summary>
    public FighterProfile Facing(int playerSkills) => this with
    {
        Will = Will + (Math.Max(0, playerSkills - ExpectedSkills) * WillPerExtraSkill),
    };
}

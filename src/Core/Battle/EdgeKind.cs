namespace DoomedMasters.Core.Battle;

/// <summary>Как ошибки или удачи игрока в сценах меняют противника.</summary>
public enum EdgeKind
{
    None,

    /// <summary>У противника отняли помощников: в приёмах меньше ударов.</summary>
    FewerHits,

    /// <summary>В приёмах противника больше ударов.</summary>
    MoreHits,

    /// <summary>Слепой противник столько раз попадёт точно.</summary>
    SureHits,

    /// <summary>Противник начинает бой с запасом ресурса.</summary>
    Resource,

    /// <summary>Выстоять нужно дольше.</summary>
    Turns,

    /// <summary>Противник знает то, что игрок утаил, и скажет это вслух.</summary>
    Secrets,

    /// <summary>Противник сильнее повторяет действия игрока.</summary>
    Echo,

    /// <summary>Противник лишний раз поднимается.</summary>
    Rises,

    /// <summary>Столько раз игрок увидит настоящее намерение лжеца.</summary>
    Truths,

    /// <summary>Разговор короче: за противника уже поговорили другие.</summary>
    FewerTalks,

    /// <summary>Противник с самого начала целится точнее.</summary>
    Aim,

    /// <summary>Противник чаще просит уступить, а уступленное реже возвращается.</summary>
    Asks,

    /// <summary>Часть сундуков открыта ещё до боя.</summary>
    Coffers,

    /// <summary>Подарков у противника меньше.</summary>
    Gifts,

    /// <summary>Не видно, чего боятся первые из тех, кто выйдет.</summary>
    Masks,

    /// <summary>Летун дольше держится в воздухе.</summary>
    Air,

    /// <summary>Игрок устал в дороге и входит в бой, уже потеряв часть воли.</summary>
    Toll,

    /// <summary>Противника успели смутить: у него меньше и воли, и убеждённости.</summary>
    Doubt,

    /// <summary>Игрок угощался: сам он крепче, но и окутали его раньше.</summary>
    Treats,

    /// <summary>Игрок начинает бой со скрытыми ранами.</summary>
    HiddenWounds,

    /// <summary>В начале боя кнопки подменены чаще.</summary>
    Misprints,

    /// <summary>О первых уловках жулика игроку подскажут.</summary>
    Hints,

    /// <summary>У противника больше воли, и только.</summary>
    Will,
}

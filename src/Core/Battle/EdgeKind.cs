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
}

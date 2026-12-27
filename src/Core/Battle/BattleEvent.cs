namespace DoomedMasters.Core.Battle;

/// <summary>Сторона боя.</summary>
public enum Side
{
    Player,
    Enemy,
}

/// <summary>Что произошло в бою.</summary>
public enum BattleEventKind
{
    TurnStarted,
    Struck,
    SkillUsed,
    Damaged,
    Weakness,
    Resisted,
    Dispute,
    GuardRaised,
    GuardHeld,
    ConvictionLost,
    ReflectRaised,
    Reflected,
    Healed,
    HealingHurt,
    TollPaid,
    WeaknessRevealed,
    ResistanceRevealed,
    ExtraAction,
    LastWord,
    Argued,
    Spoke,
    TurnLost,
    Dazed,
    Unshaken,
    EffectsPassed,
    SwarmCalled,
    Swarmed,
    Revived,
    Pleaded,
    Missed,
    Untouched,
    Weakened,
    Stolen,
    Cleansed,
    LaterCame,
    Backfired,
    HealingBlocked,
    RegenTorn,
    PuppetsFought,
    TruceCalled,
    Waited,
    Postponed,
    DeferredCame,
    EffectsErased,
    Rewound,
    Risen,
    Finished,
}

/// <summary>Показатели бойца сразу после события.</summary>
public sealed record FighterSnapshot(
    int Will,
    int MaxWill,
    int Resource,
    int Conviction,
    bool Guarding,
    Daze Daze,
    Effects Effects,
    int SureHits,
    IReadOnlyList<Later> Pending,
    int Secrets,
    int RisesLeft);

/// <summary>Событие боя: экран проигрывает их по порядку.</summary>
/// <param name="Kind">Что случилось.</param>
/// <param name="Subject">С кем это случилось.</param>
/// <param name="Amount">Величина урона или лечения.</param>
/// <param name="SkillId">Приём, если событие о нём.</param>
/// <param name="Player">Состояние игрока после события.</param>
/// <param name="Enemy">Состояние противника после события.</param>
public sealed record BattleEvent(
    BattleEventKind Kind,
    Side Subject,
    int Amount,
    string? SkillId,
    FighterSnapshot Player,
    FighterSnapshot Enemy);

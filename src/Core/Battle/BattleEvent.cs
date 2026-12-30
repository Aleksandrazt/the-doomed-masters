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

    /// <summary>Игрок заговорил, а противник услышал; величина — сколько ещё говорить.</summary>
    TalkTried,
    TalkHeard,

    /// <summary>Противник кричит своё и слов не слышит; величина — сколько ещё говорить.</summary>
    TalkDrowned,

    /// <summary>После удара разговор начинается заново.</summary>
    TalkBroken,
    Silenced,
    GuardBroken,
    AllyStruck,
    Drowsed,
    FellAsleep,

    /// <summary>Собственная атака ранила того, кто бил.</summary>
    Recoiled,

    /// <summary>Не напал и поплатился за это.</summary>
    Idled,

    /// <summary>Часть урона досталась тому, кто бил.</summary>
    Shared,

    /// <summary>Вместо задуманного сделает другое.</summary>
    Scattered,

    /// <summary>Предел воли упал; величина — насколько.</summary>
    MaxWillCut,

    /// <summary>Отвёл глаза, и предел воли не упал.</summary>
    LookedAway,

    /// <summary>Воля упала до доли от полной; величина — сколько потеряно.</summary>
    WillDropped,

    /// <summary>Правило боя сменилось.</summary>
    MoodChanged,

    /// <summary>Игрок сделал то, что было написано, или поступил иначе.</summary>
    Foreseen,
    Surprised,

    /// <summary>Свеча догорела, и величина — сколько воли она уносит.</summary>
    CandleBurned,

    /// <summary>Бой затянулся, и величина — сколько воли уходит на усталость.</summary>
    Tired,

    /// <summary>Отложенное лечение пропало: его не дождались.</summary>
    LaterLost,

    /// <summary>Рана взяла своё; величина — сколько.</summary>
    WoundBled,

    /// <summary>Закрылся, и рана затянулась.</summary>
    WoundClosed,

    /// <summary>Противник закончил ход с полным запасом и часть упустил; величина — сколько.</summary>
    Wasted,

    /// <summary>Время прыгнуло вперёд.</summary>
    TimeJumped,

    /// <summary>Дорогое заперто на ключ.</summary>
    Locked,

    /// <summary>Приёмы пропали до конца боя; величина — сколько.</summary>
    SkillsGone,

    /// <summary>Потраченную ульту можно применить снова.</summary>
    UltimateReturned,

    /// <summary>Отныне противник делает одно и то же.</summary>
    HabitSet,

    /// <summary>Игрок не уступил, и противник отступил.</summary>
    AskRefused,

    /// <summary>Игрок уступил, и действие у него забрали.</summary>
    ActionTaken,

    /// <summary>Отнятое действие вернулось.</summary>
    ActionReturned,

    /// <summary>Запас спрятан в сундук или забран оттуда; величина — сколько забрали.</summary>
    ChestHidden,
    ChestOpened,

    /// <summary>В запас подмешан яд; выпит, величина — сколько воли он отнял.</summary>
    PoisonMixed,
    Poisoned,

    /// <summary>Следующая атака не ранит; эта атака не ранила.</summary>
    Blunted,
    HandStayed,

    /// <summary>Приём отправлен и сработает сам.</summary>
    LetterSent,

    /// <summary>Защита разбилась, и удар вышел сильнее.</summary>
    GlassBroken,

    /// <summary>Урон принял сундук; сундук открылся, величина — сколько осталось закрытых.</summary>
    CofferStruck,
    CofferOpened,

    /// <summary>Подарок принят, величина — долг; от подарка отказались ударом.</summary>
    GiftTaken,
    GiftRefused,

    /// <summary>Летун промахнулся и упал; его схватили; он тащит за собой; он снова в воздухе.</summary>
    DiveMissed,
    Grabbed,
    Dragged,
    FlewUp,

    /// <summary>Схваченного отпустили за подарок.</summary>
    DealTaken,

    /// <summary>Вместо выстрела щелчок; величина — сколько запаса вернулось.</summary>
    Misfired,

    /// <summary>Следующие ходы противника видно заранее.</summary>
    Foresaw,

    /// <summary>Догорел: осталась одна воля. Величина — сколько потеряно.</summary>
    BurntOut,

    /// <summary>Ударила молния; величина — сколько воли она отняла.</summary>
    LightningStruck,

    /// <summary>Бойцы сошлись на шаг; величина — сколько шагов осталось.</summary>
    StepTaken,

    /// <summary>Одно и то же в третий раз: противник этого ждал.</summary>
    RepeatPunished,

    /// <summary>Урон принял на себя халат; величина — сколько.</summary>
    Absorbed,

    /// <summary>Задуманное отложено на завтра.</summary>
    PutOff,

    /// <summary>Удар повторяет второй такой же.</summary>
    DoubleStruck,

    /// <summary>Вернулась часть вылеченного в долг.</summary>
    DebtCame,

    /// <summary>Стойка сменилась раньше срока; величина — сколько запаса это дало.</summary>
    StanceChanged,

    /// <summary>Качает обоих: каждый будет просыпать свой черёд.</summary>
    Cradled,

    /// <summary>Халат запахнулся ещё раз; величина — сколько слоёв стало.</summary>
    Wrapped,

    /// <summary>Слои спали; величина — сколько.</summary>
    Unwrapped,

    /// <summary>Совета послушались; величина — сколько раз советчик теперь прав.</summary>
    AdviceTaken,

    /// <summary>Поступили по-своему; величина — сколько правоты у него осталось.</summary>
    AdviceRefused,

    /// <summary>Действие противника названо болезнью.</summary>
    Diagnosed,

    /// <summary>Противник сделал то, что названо болезнью; величина — сколько воли это стоило.</summary>
    DiagnosisProved,

    /// <summary>Печь погасла: кормить её нечем.</summary>
    StoveOut,

    /// <summary>Ящик открыли; величина — с какой силой бьёт то, что внутри.</summary>
    CrateOpened,

    /// <summary>Луч зажгли, и он набирает силу.</summary>
    RayLit,

    /// <summary>Противника отпустили, и бой окончен.</summary>
    Freed,

    /// <summary>Ослабленный приём можно повторить даром.</summary>
    EncoreOffered,

    /// <summary>Рану скрыли; величина — сколько их теперь.</summary>
    WoundHidden,

    /// <summary>В ранах признались; величина — сколько их было.</summary>
    Confessed,

    /// <summary>Нажата подменённая кнопка.</summary>
    Misprinted,

    /// <summary>Жулика поймали; величина — сколько украденного вернулось.</summary>
    Caught,

    /// <summary>Поймать хотели честного; величина — насколько сильнее он теперь бьёт.</summary>
    CatchFailed,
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
    int RisesLeft)
{
    /// <summary>На сколько процентов сильнее следующая атака.</summary>
    public int Bonus { get; init; }

    /// <summary>«Подполье»: после раны приём дешевле.</summary>
    public bool Underground { get; init; }

    /// <summary>Насколько бойца клонит в сон.</summary>
    public int Drowsiness { get; init; }

    /// <summary>Сколько воли боец вылечил противнику и ещё не забрал.</summary>
    public int Lent { get; init; }

    /// <summary>Увернётся ли боец от следующего удара.</summary>
    public bool Slips { get; init; }

    /// <summary>Насколько точно целится тот, кто учится на промахах, в процентах; null — обычный боец.</summary>
    public int? Aim { get; init; }

    /// <summary>Сколько ходов осталось гореть свече; null, если свечи нет.</summary>
    public int? Candle { get; init; }

    /// <summary>Ранен так, что бьёт дважды.</summary>
    public bool Frenzied { get; init; }

    /// <summary>Сколько раз подряд повторено последнее действие.</summary>
    public int Repeats { get; init; }

    /// <summary>Сколько запаса лежит в сундуке; null, если сундука нет.</summary>
    public int? Chest { get; init; }

    /// <summary>Сколько чужих сундуков ещё закрыто; null, если их не бывает.</summary>
    public int? Coffers { get; init; }

    /// <summary>Подремал ли боец: следующий удар по нему слабее.</summary>
    public bool Napping { get; init; }

    /// <summary>Сколько слоёв халата на бойце.</summary>
    public int Layers { get; init; }

    /// <summary>Сколько ходов луч набирает силу; null, если он не горит.</summary>
    public int? Charge { get; init; }

    /// <summary>На сколько сильнее боец бьёт от злости; растёт она не сама, а от того, что сделал игрок.</summary>
    public int Anger { get; init; }
}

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

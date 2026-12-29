namespace DoomedMasters.Core.Battle;

/// <summary>Насколько боец не владеет собой в ближайший ход.</summary>
public enum Daze
{
    None,

    /// <summary>Не может нападать, но может защищаться и лечиться.</summary>
    NoAttack,

    /// <summary>Пропускает ход целиком.</summary>
    WholeTurn,
}

/// <summary>Всё, что висит на бойце. «Грехи отца» передают эту запись противнику целиком.</summary>
public sealed record Effects
{
    public static readonly Effects Empty = new();

    /// <summary>Сколько процентов следующего удара вернётся нападавшему; 0 — возврата нет.</summary>
    public int ReflectPercent { get; init; }

    public int RegenTurns { get; init; }
    public int RegenAmount { get; init; }

    /// <summary>Сколько ходов бойца терзают бесы и сколько воли они отнимают за ход.</summary>
    public int SwarmTurns { get; init; }

    public int SwarmDamage { get; init; }

    /// <summary>С какой волей боец встанет, когда она кончится; 0 — не встанет.</summary>
    public int ReviveWill { get; init; }

    /// <summary>Лечение ранит вместо того, чтобы лечить.</summary>
    public bool HealingWounds { get; init; }

    /// <summary>Сколько ходов боец может только защищаться.</summary>
    public int GuardOnlyTurns { get; init; }

    /// <summary>Сколько следующих ударов противника пройдёт мимо.</summary>
    public int DodgeHits { get; init; }

    /// <summary>Сколько ходов боец стоит в круге: урон вдвое меньше, чужие эффекты не берут.</summary>
    public int CircleTurns { get; init; }

    /// <summary>Сколько ходов удары бойца вдвое слабее.</summary>
    public int WeakTurns { get; init; }

    /// <summary>Удар с таким уроном обрывает лечение; 0 — не обрывает.</summary>
    public int RegenBreaksAt { get; init; }

    /// <summary>До конца боя боец не может лечиться.</summary>
    public bool NoHealing { get; init; }

    /// <summary>Сколько воли до конца боя стоит каждый приём.</summary>
    public int SkillToll { get; init; }

    /// <summary>Сколько ходов за бойца дерутся вещи и с каким уроном.</summary>
    public int PuppetTurns { get; init; }

    public int PuppetDamage { get; init; }

    /// <summary>Насколько слабее удары по бойцу в ближайшие ходы.</summary>
    public Armor? Armor { get; init; }

    /// <summary>Сколько ходов удары возвращаются нападавшему и с какой силой, в процентах.</summary>
    public int MirrorTurns { get; init; }

    public int MirrorPercent { get; init; }

    /// <summary>Сколько ещё ходов урон копится и сколько его уже накопилось.</summary>
    public int DeferTurns { get; init; }

    public int DeferredDamage { get; init; }

    /// <summary>Сколько ходов никто никого не бьёт.</summary>
    public int TruceTurns { get; init; }

    /// <summary>Сколько ресурса будет у бойца, когда он встанет снова.</summary>
    public int ReviveResource { get; init; }

    /// <summary>Сколько ходов бойца ничто не ранит.</summary>
    public int UntouchedTurns { get; init; }

    /// <summary>Сколько ходов боец не может лечиться.</summary>
    public int NoHealingTurns { get; init; }

    /// <summary>Нельзя ли бойцу лечиться сейчас.</summary>
    public bool CannotHeal => NoHealing || NoHealingTurns > 0;

    /// <summary>Сколько ещё атак усилено, на сколько процентов и сколько ходов усталости после них.</summary>
    public int BoostHits { get; init; }

    public int BoostPercent { get; init; }
    public int BoostTires { get; init; }

    /// <summary>На сколько процентов сильнее бьёт тот, кто остался при одной книге, и какая она.</summary>
    public int SoloPercent { get; init; }

    public string? SoloBook { get; init; }

    /// <summary>Сколько ходов боец молчит и ничего не делает.</summary>
    public int SilentTurns { get; init; }

    /// <summary>Сколько ходов рядом бьётся второй и с каким уроном.</summary>
    public int AllyTurns { get; init; }

    public int AllyDamage { get; init; }

    /// <summary>Сколько ходов каждая атака бойца ранит его самого и насколько.</summary>
    public int RecoilTurns { get; init; }

    public int RecoilDamage { get; init; }

    /// <summary>Сколько ходов боец теряет волю, если не нападает, и сколько.</summary>
    public int IdleTurns { get; init; }

    public int IdleDamage { get; init; }

    /// <summary>Сколько ходов часть урона по бойцу достаётся противнику и какая, в процентах.</summary>
    public int ShareTurns { get; init; }

    public int SharePercent { get; init; }

    /// <summary>Сколько ещё защит подряд лечат бойца и насколько.</summary>
    public int VigilTurns { get; init; }

    public int VigilHeal { get; init; }

    /// <summary>Сколько ходов воля бойца не падает ниже единицы.</summary>
    public int UndyingTurns { get; init; }

    /// <summary>Сколько ходов боец не может применять приёмы.</summary>
    public int NoSkillTurns { get; init; }

    /// <summary>Сколько ходов приёмы бойца ничего не стоят.</summary>
    public int FreeSkillTurns { get; init; }

    /// <summary>Сколько ходов боец может только бить.</summary>
    public int StrikeOnlyTurns { get; init; }

    /// <summary>До конца боя боец обходится без приёмов.</summary>
    public bool NoSkills { get; init; }

    /// <summary>Сколько воли за ход забирает тот, кто бьётся рядом.</summary>
    public int AllyToll { get; init; }

    /// <summary>На сколько процентов слабее бьёт боец, на сколько это растёт за ход и до какого предела.</summary>
    public int FadePercent { get; init; }

    public int FadeStep { get; init; }
    public int FadeLimit { get; init; }

    /// <summary>До конца боя дурные эффекты противника на бойца не ложатся.</summary>
    public bool Steadfast { get; init; }

    /// <summary>Сколько воли за ход отнимает открытая рана и сколько она уже отняла за бой.</summary>
    public int WoundDamage { get; init; }

    public int WoundTaken { get; init; }

    /// <summary>Как часто следующий удар бойца уйдёт мимо, в процентах.</summary>
    public int UnsteadyPercent { get; init; }

    /// <summary>Сколько воли боец теряет каждый ход до конца боя; последнюю единицу он сохранит.</summary>
    public int DrainDamage { get; init; }

    /// <summary>Сколько ходов боец не может применить ничего дороже 1.</summary>
    public int LockTurns { get; init; }

    /// <summary>Что боец повторяет изо дня в день; null — привычки нет.</summary>
    public string? Habit { get; init; }

    /// <summary>Бойца не замечают, пока он сам не ударит.</summary>
    public bool Unnoticed { get; init; }

    /// <summary>Сколько ходов каждая потраченная единица запаса отнимает волю и сколько.</summary>
    public int PoisonTurns { get; init; }

    public int PoisonDamage { get; init; }

    /// <summary>Ближайшая атака бойца никого не ранит.</summary>
    public bool Blunted { get; init; }

    /// <summary>На сколько процентов сильнее бьёт боец без воли; с полной волей прибавки нет.</summary>
    public int DespairPercent { get; init; }

    /// <summary>На сколько процентов сильнее будет первый удар, который достанет бойца.</summary>
    public int BrittlePercent { get; init; }

    /// <summary>На сколько процентов сильнее каждый повтор одного действия подряд и до какого предела.</summary>
    public int RepeatPercent { get; init; }

    public int RepeatLimit { get; init; }

    /// <summary>Сколько ходов приёмы бойца, кроме ульт, ничего не стоят.</summary>
    public int FreePhaseTurns { get; init; }

    /// <summary>На сколько до конца боя дешевле приёмы.</summary>
    public int Discount { get; init; }

    /// <summary>Сколько воли боец лечит каждый ход до конца боя и на сколько процентов слабее бьёт.</summary>
    public int SpringHeal { get; init; }

    public int SoftPercent { get; init; }

    /// <summary>Сколько ходов боец горит, то есть бьёт сильнее, и на сколько процентов.</summary>
    public int BurnTurns { get; init; }

    public int BurnPercent { get; init; }

    /// <summary>Сколько ходов противника видно заранее.</summary>
    public int ForesightTurns { get; init; }

    /// <summary>Сколько лишних действий у бойца каждый ход до конца боя.</summary>
    public int ActionsEachTurn { get; init; }

    /// <summary>Насколько сильно каждый ход бьёт молния и как часто она выбирает самого бойца.</summary>
    public int LightningDamage { get; init; }

    public int LightningSelfPercent { get; init; }

    /// <summary>Сколько ещё урона боец не почувствует.</summary>
    public int Absorb { get; init; }

    /// <summary>Как боец сейчас держится; null — обыкновенно.</summary>
    public Stance? Stance { get; init; }

    /// <summary>Сколько ходов второй такой же повторяет удары бойца и с какой силой, в процентах.</summary>
    public int DoubleTurns { get; init; }

    public int DoublePercent { get; init; }

    /// <summary>Через сколько ходов вернётся вылеченное в долг и сколько его. Это плата, снять её нельзя.</summary>
    public int DebtTurns { get; init; }

    public int DebtDamage { get; init; }

    /// <summary>Какое действие бойца названо болезнью; null — никакое.</summary>
    public Diagnosis? Diagnosis { get; init; }

    /// <summary>Сколько ходов ещё может гореть печь и сколько она лечит, пока есть чем топить.</summary>
    public int StoveTurns { get; init; }

    public int StoveHeal { get; init; }

    /// <summary>Сколько ходов бойца нельзя ни ранить, ни вылечить, зато запас растёт сам.</summary>
    public int StillTurns { get; init; }

    /// <summary>Сколько ходов любой удар по бойцу отнимает ровно столько, сколько записано.</summary>
    public int PaperTurns { get; init; }

    public int PaperDamage { get; init; }

    /// <summary>Только дурное, готовое перейти к противнику: он отсчитывает сроки с начала своего хода.</summary>
    internal Effects Harm => new()
    {
        SwarmTurns = SwarmTurns,
        SwarmDamage = SwarmDamage,
        HealingWounds = HealingWounds,
        GuardOnlyTurns = Longer(GuardOnlyTurns),
        WeakTurns = Longer(WeakTurns),
        NoHealing = NoHealing && !PaysWithHealing,
        SkillToll = SkillToll,
        NoHealingTurns = PaysWithHealing ? 0 : Longer(NoHealingTurns),
        NoSkillTurns = NoSkillTurns,
        FadePercent = FadePercent,
        FadeStep = FadeStep,
        FadeLimit = FadeLimit,
        RecoilTurns = Longer(RecoilTurns),
        RecoilDamage = RecoilDamage,
        IdleTurns = Longer(IdleTurns),
        IdleDamage = IdleDamage,
        WoundDamage = WoundDamage,
        UnsteadyPercent = UnsteadyPercent,
        DrainDamage = DrainDamage,
        LockTurns = Longer(LockTurns),
        PoisonTurns = Longer(PoisonTurns),
        PoisonDamage = PoisonDamage,
        Blunted = Blunted,
    };

    /// <summary>Сколько разных бед висит на бойце.</summary>
    internal int HarmCount => new[]
    {
        SwarmTurns > 0, HealingWounds, GuardOnlyTurns > 0, WeakTurns > 0,
        (NoHealing || NoHealingTurns > 0) && !PaysWithHealing, SkillToll > 0, NoSkillTurns > 0,
        FadeStep > 0, RecoilTurns > 0, IdleTurns > 0, WoundDamage > 0, UnsteadyPercent > 0,
        DrainDamage > 0, LockTurns > 0, PoisonTurns > 0, Blunted,
    }.Count(harm => harm);

    private static int Longer(int turns) => turns > 0 ? turns + 1 : 0;

    /// <summary>Тот же набор после атаки: усиление тратится, а за ним приходит усталость.</summary>
    internal Effects AfterAttack() => (this with { Blunted = false }).SpendBoost();

    private Effects SpendBoost() => BoostHits switch
    {
        0 => this,
        // Отсчёт идёт с начала следующего хода, поэтому текущий прибавляем
        1 => this with
        {
            BoostHits = 0,
            BoostPercent = 0,
            BoostTires = 0,
            WeakTurns = BoostTires > 0 ? Math.Max(WeakTurns, BoostTires + 1) : WeakTurns,
        },
        _ => this with { BoostHits = BoostHits - 1 },
    };

    /// <summary>Запрет лечиться — плата за силу или за стекло. Пока они действуют, его не снять.</summary>
    private bool PaysWithHealing => DespairPercent > 0 || BrittlePercent > 0;

    /// <summary>Тот же набор без одного вредного эффекта, начиная с самого тяжёлого.</summary>
    internal Effects WithoutWorst() => this switch
    {
        { HealingWounds: true } => this with { HealingWounds = false },
        { NoHealing: true, PaysWithHealing: false } => this with { NoHealing = false },
        { NoHealingTurns: > 0, PaysWithHealing: false } => this with { NoHealingTurns = 0 },
        { SkillToll: > 0 } => this with { SkillToll = 0 },
        { PoisonTurns: > 0 } => this with { PoisonTurns = 0, PoisonDamage = 0 },
        { DrainDamage: > 0 } => this with { DrainDamage = 0 },
        { WoundDamage: > 0 } => this with { WoundDamage = 0, WoundTaken = 0 },
        { SwarmTurns: > 0 } => this with { SwarmTurns = 0, SwarmDamage = 0 },
        { GuardOnlyTurns: > 0 } => this with { GuardOnlyTurns = 0 },
        { NoSkillTurns: > 0 } => this with { NoSkillTurns = 0 },
        { WeakTurns: > 0 } => this with { WeakTurns = 0 },
        { FadeStep: > 0 } => this with { FadePercent = 0, FadeStep = 0, FadeLimit = 0 },
        { RecoilTurns: > 0 } => this with { RecoilTurns = 0, RecoilDamage = 0 },
        { IdleTurns: > 0 } => this with { IdleTurns = 0, IdleDamage = 0 },
        { LockTurns: > 0 } => this with { LockTurns = 0 },
        { UnsteadyPercent: > 0 } => this with { UnsteadyPercent = 0 },
        _ => this,
    };

    /// <summary>Тот же набор без всего дурного.</summary>
    internal Effects Cleansed() => this with
    {
        SwarmTurns = 0,
        SwarmDamage = 0,
        HealingWounds = false,
        GuardOnlyTurns = 0,
        WeakTurns = 0,
        NoHealing = NoHealing && PaysWithHealing,
        SkillToll = 0,
        PuppetTurns = 0,
        PuppetDamage = 0,
        NoHealingTurns = PaysWithHealing ? NoHealingTurns : 0,
        SilentTurns = 0,
        NoSkillTurns = 0,
        NoSkills = false,
        FadePercent = 0,
        FadeStep = 0,
        FadeLimit = 0,
        RecoilTurns = 0,
        RecoilDamage = 0,
        IdleTurns = 0,
        IdleDamage = 0,
        WoundDamage = 0,
        WoundTaken = 0,
        UnsteadyPercent = 0,
        DrainDamage = 0,
        LockTurns = 0,
        PoisonTurns = 0,
        PoisonDamage = 0,
        Blunted = false,
        Habit = null,
        Diagnosis = null,
    };

    /// <summary>Соединяет два набора, оставляя сильнейшее.</summary>
    public Effects Merge(Effects other) => new()
    {
        ReflectPercent = Math.Max(ReflectPercent, other.ReflectPercent),
        RegenTurns = Math.Max(RegenTurns, other.RegenTurns),
        RegenAmount = Math.Max(RegenAmount, other.RegenAmount),
        SwarmTurns = Math.Max(SwarmTurns, other.SwarmTurns),
        SwarmDamage = Math.Max(SwarmDamage, other.SwarmDamage),
        ReviveWill = Math.Max(ReviveWill, other.ReviveWill),
        HealingWounds = HealingWounds || other.HealingWounds,
        GuardOnlyTurns = Math.Max(GuardOnlyTurns, other.GuardOnlyTurns),
        DodgeHits = Math.Max(DodgeHits, other.DodgeHits),
        CircleTurns = Math.Max(CircleTurns, other.CircleTurns),
        WeakTurns = Math.Max(WeakTurns, other.WeakTurns),
        RegenBreaksAt = Math.Max(RegenBreaksAt, other.RegenBreaksAt),
        NoHealing = NoHealing || other.NoHealing,
        SkillToll = Math.Max(SkillToll, other.SkillToll),
        PuppetTurns = Math.Max(PuppetTurns, other.PuppetTurns),
        PuppetDamage = Math.Max(PuppetDamage, other.PuppetDamage),
        Armor = Armor.Strongest(Armor, other.Armor),
        MirrorTurns = Math.Max(MirrorTurns, other.MirrorTurns),
        MirrorPercent = Math.Max(MirrorPercent, other.MirrorPercent),
        DeferTurns = Math.Max(DeferTurns, other.DeferTurns),
        DeferredDamage = DeferredDamage + other.DeferredDamage,
        TruceTurns = Math.Max(TruceTurns, other.TruceTurns),
        ReviveResource = Math.Max(ReviveResource, other.ReviveResource),
        UntouchedTurns = Math.Max(UntouchedTurns, other.UntouchedTurns),
        NoHealingTurns = Math.Max(NoHealingTurns, other.NoHealingTurns),
        BoostHits = Math.Max(BoostHits, other.BoostHits),
        BoostPercent = Math.Max(BoostPercent, other.BoostPercent),
        BoostTires = Math.Max(BoostTires, other.BoostTires),
        SoloPercent = Math.Max(SoloPercent, other.SoloPercent),
        SoloBook = other.SoloBook ?? SoloBook,
        SilentTurns = Math.Max(SilentTurns, other.SilentTurns),
        AllyTurns = Math.Max(AllyTurns, other.AllyTurns),
        AllyDamage = Math.Max(AllyDamage, other.AllyDamage),
        RecoilTurns = Math.Max(RecoilTurns, other.RecoilTurns),
        RecoilDamage = Math.Max(RecoilDamage, other.RecoilDamage),
        IdleTurns = Math.Max(IdleTurns, other.IdleTurns),
        IdleDamage = Math.Max(IdleDamage, other.IdleDamage),
        ShareTurns = Math.Max(ShareTurns, other.ShareTurns),
        SharePercent = Math.Max(SharePercent, other.SharePercent),
        VigilTurns = Math.Max(VigilTurns, other.VigilTurns),
        VigilHeal = Math.Max(VigilHeal, other.VigilHeal),
        UndyingTurns = Math.Max(UndyingTurns, other.UndyingTurns),
        NoSkillTurns = Math.Max(NoSkillTurns, other.NoSkillTurns),
        FreeSkillTurns = Math.Max(FreeSkillTurns, other.FreeSkillTurns),
        StrikeOnlyTurns = Math.Max(StrikeOnlyTurns, other.StrikeOnlyTurns),
        NoSkills = NoSkills || other.NoSkills,
        AllyToll = Math.Max(AllyToll, other.AllyToll),
        FadePercent = Math.Max(FadePercent, other.FadePercent),
        FadeStep = Math.Max(FadeStep, other.FadeStep),
        FadeLimit = Math.Max(FadeLimit, other.FadeLimit),
        Steadfast = Steadfast || other.Steadfast,
        WoundDamage = Math.Max(WoundDamage, other.WoundDamage),
        WoundTaken = WoundTaken + other.WoundTaken,
        UnsteadyPercent = Math.Max(UnsteadyPercent, other.UnsteadyPercent),
        DrainDamage = Math.Max(DrainDamage, other.DrainDamage),
        LockTurns = Math.Max(LockTurns, other.LockTurns),
        Habit = other.Habit ?? Habit,
        Unnoticed = Unnoticed || other.Unnoticed,
        PoisonTurns = Math.Max(PoisonTurns, other.PoisonTurns),
        PoisonDamage = Math.Max(PoisonDamage, other.PoisonDamage),
        Blunted = Blunted || other.Blunted,
        DespairPercent = Math.Max(DespairPercent, other.DespairPercent),
        BrittlePercent = Math.Max(BrittlePercent, other.BrittlePercent),
        RepeatPercent = Math.Max(RepeatPercent, other.RepeatPercent),
        RepeatLimit = Math.Max(RepeatLimit, other.RepeatLimit),
        FreePhaseTurns = Math.Max(FreePhaseTurns, other.FreePhaseTurns),
        Discount = Math.Max(Discount, other.Discount),
        SpringHeal = Math.Max(SpringHeal, other.SpringHeal),
        SoftPercent = Math.Max(SoftPercent, other.SoftPercent),
        BurnTurns = Math.Max(BurnTurns, other.BurnTurns),
        BurnPercent = Math.Max(BurnPercent, other.BurnPercent),
        ForesightTurns = Math.Max(ForesightTurns, other.ForesightTurns),
        ActionsEachTurn = Math.Max(ActionsEachTurn, other.ActionsEachTurn),
        LightningDamage = Math.Max(LightningDamage, other.LightningDamage),
        LightningSelfPercent = Math.Max(LightningSelfPercent, other.LightningSelfPercent),
        Absorb = Math.Max(Absorb, other.Absorb),
        Stance = other.Stance ?? Stance,
        DoubleTurns = Math.Max(DoubleTurns, other.DoubleTurns),
        DoublePercent = Math.Max(DoublePercent, other.DoublePercent),
        DebtTurns = Math.Max(DebtTurns, other.DebtTurns),
        DebtDamage = DebtDamage + other.DebtDamage,
        Diagnosis = other.Diagnosis ?? Diagnosis,
        StoveTurns = Math.Max(StoveTurns, other.StoveTurns),
        StoveHeal = Math.Max(StoveHeal, other.StoveHeal),
        StillTurns = Math.Max(StillTurns, other.StillTurns),
        PaperTurns = Math.Max(PaperTurns, other.PaperTurns),
        PaperDamage = Math.Max(PaperDamage, other.PaperDamage),
    };

    /// <summary>Отсчитывает прошедший ход; закончившееся исчезает.</summary>
    internal Effects Tick() => this with
    {
        RegenTurns = Math.Max(0, RegenTurns - 1),
        RegenAmount = RegenTurns > 1 ? RegenAmount : 0,
        SwarmTurns = Math.Max(0, SwarmTurns - 1),
        SwarmDamage = SwarmTurns > 1 ? SwarmDamage : 0,
        GuardOnlyTurns = Math.Max(0, GuardOnlyTurns - 1),
        CircleTurns = Math.Max(0, CircleTurns - 1),
        WeakTurns = Math.Max(0, WeakTurns - 1),
        RegenBreaksAt = RegenTurns > 1 ? RegenBreaksAt : 0,
        PuppetTurns = Math.Max(0, PuppetTurns - 1),
        PuppetDamage = PuppetTurns > 1 ? PuppetDamage : 0,
        Armor = Armor?.Next,
        MirrorTurns = Math.Max(0, MirrorTurns - 1),
        MirrorPercent = MirrorTurns > 1 ? MirrorPercent : 0,
        DeferTurns = Math.Max(0, DeferTurns - 1),
        DeferredDamage = DeferTurns > 1 ? DeferredDamage : 0,
        TruceTurns = Math.Max(0, TruceTurns - 1),
        UntouchedTurns = Math.Max(0, UntouchedTurns - 1),
        NoHealingTurns = Math.Max(0, NoHealingTurns - 1),
        SilentTurns = Math.Max(0, SilentTurns - 1),
        AllyTurns = Math.Max(0, AllyTurns - 1),
        AllyDamage = AllyTurns > 1 ? AllyDamage : 0,
        RecoilTurns = Math.Max(0, RecoilTurns - 1),
        RecoilDamage = RecoilTurns > 1 ? RecoilDamage : 0,
        IdleTurns = Math.Max(0, IdleTurns - 1),
        IdleDamage = IdleTurns > 1 ? IdleDamage : 0,
        ShareTurns = Math.Max(0, ShareTurns - 1),
        SharePercent = ShareTurns > 1 ? SharePercent : 0,
        VigilTurns = Math.Max(0, VigilTurns - 1),
        VigilHeal = VigilTurns > 1 ? VigilHeal : 0,
        UndyingTurns = Math.Max(0, UndyingTurns - 1),
        NoSkillTurns = Math.Max(0, NoSkillTurns - 1),
        FreeSkillTurns = Math.Max(0, FreeSkillTurns - 1),
        StrikeOnlyTurns = Math.Max(0, StrikeOnlyTurns - 1),
        AllyToll = AllyTurns > 1 ? AllyToll : 0,
        FadePercent = Math.Min(FadeLimit, FadePercent + FadeStep),
        LockTurns = Math.Max(0, LockTurns - 1),
        Unnoticed = Unnoticed && UntouchedTurns > 1,
        PoisonTurns = Math.Max(0, PoisonTurns - 1),
        PoisonDamage = PoisonTurns > 1 ? PoisonDamage : 0,
        FreePhaseTurns = Math.Max(0, FreePhaseTurns - 1),
        BurnTurns = Math.Max(0, BurnTurns - 1),
        BurnPercent = BurnTurns > 1 ? BurnPercent : 0,
        ForesightTurns = Math.Max(0, ForesightTurns - 1),
        Stance = Stance?.Next,
        DoubleTurns = Math.Max(0, DoubleTurns - 1),
        DoublePercent = DoubleTurns > 1 ? DoublePercent : 0,
        DebtTurns = Math.Max(0, DebtTurns - 1),
        StoveTurns = Math.Max(0, StoveTurns - 1),
        StoveHeal = StoveTurns > 1 ? StoveHeal : 0,
        StillTurns = Math.Max(0, StillTurns - 1),
        PaperTurns = Math.Max(0, PaperTurns - 1),
    };
}

namespace DoomedMasters.Core.Battle;

/// <summary>Чего бой сейчас ждёт от игрока.</summary>
public enum BattlePhase
{
    PlayerTurn,
    LastWord,
    FinalChoice,

    /// <summary>Ослабленный приём можно повторить даром или приберечь повтор.</summary>
    Encore,

    Over,
}

/// <summary>Чем кончился бой.</summary>
public enum BattleOutcome
{
    None,
    Won,
    Lost,
    Talked,
    Spared,
    Killed,

    /// <summary>Выстоял против того, кого нельзя победить.</summary>
    Endured,

    /// <summary>Взглянул, хотя смотреть было нельзя.</summary>
    Looked,

    /// <summary>Ударил столько раз, что стал похож на противника.</summary>
    Alike,
}

/// <summary>Дуэль один на один. Возвращает события, а рисует их экран.</summary>
public sealed partial class Duel
{
    public const string StrikeHabit = "strike";
    public const string GuardHabit = "guard";
    public const string LostHabit = "lost";
    public const string WaitHabit = "wait";
    private const int ArgueDamage = 25;

    // Обычный бой кончается гораздо раньше
    private const int TirelessTurns = 30;
    private const int TollPerTurn = 2;

    // Противник не лечится, пока почти цел
    private const int HealsBelowPercent = 70;

    private readonly IReadOnlyDictionary<string, Skill> _skills;
    private readonly Random _random;
    private readonly List<BattleEvent> _events = [];
    private bool _extraActionUsed;

    // Спорит ли с противником приём, который сейчас бьёт
    private bool _skillDisputes;

    // «Последнее слово» может прервать ход игрока в самом начале, тогда эффекты уже отсчитаны
    private bool _turnBegun;

    // Противник уже сходил, когда засомневался: теряет он следующий ход, а не тот, что прошёл
    private bool _foeOwesTurn;

    /// <param name="player">Боец игрока.</param>
    /// <param name="enemy">Противник.</param>
    /// <param name="skills">Все приёмы игры по идентификатору.</param>
    /// <param name="random">Случайность, чтобы тест мог её повторить.</param>
    /// <param name="startResource">С каким запасом ресурса игрок входит в бой.</param>
    public Duel(
        FighterProfile player,
        FighterProfile enemy,
        IReadOnlyDictionary<string, Skill> skills,
        Random random,
        int startResource = 0)
    {
        _skills = skills;
        _random = random;
        _dream = player.Skills.Any(id => skills[id].Dreams) ? ShuffleDream(random) : [];
        Player = new Fighter(player with { Will = player.Will + enemy.OpeningGift }, startResource)
        {
            Layers = enemy.Layers,
            LayerSoftens = enemy.LayerSoftens,
        };
        Enemy = new Fighter(enemy, enemy.StartResource);
        TurnsLeft = enemy.EnduresFor;
        _truthsLeft = enemy.Truths;
        TalksLeft = enemy.Talks;
        BlowsLeft = enemy.BlowsBeforeBreak;
        _moodTurns = Mood?.Turns ?? 0;
        (_extraAsks, ReturnsLeft) = (enemy.ExtraAsks, enemy.Returns);
        GiftsLeft = enemy.Gifts;
        Player.Hurt(enemy.OpeningToll);
        Flight = enemy.HoldTurns > 0 ? Flight.Air : Flight.None;
        (HiddenWounds, _hintsLeft) = (enemy.StartWounds, enemy.HintedCheats);
        Remember();
        PlanFirst();
        Foresee();
        Advise();
        SwapButtons();
        PlotCheat();
    }

    public Fighter Player { get; }
    public Fighter Enemy { get; }
    public BattlePhase Phase { get; private set; } = BattlePhase.PlayerTurn;
    public BattleOutcome Outcome { get; private set; }

    /// <summary>Что противник сделает в свой ход: «strike», «guard», «lost», «wait» или приём.</summary>
    public string EnemyIntent { get; private set; } = StrikeHabit;

    /// <summary>Сколько ходов осталось выстоять; 0 — это обычный бой.</summary>
    public int TurnsLeft { get; private set; }

    public bool WeaknessKnown { get; private set; }
    public bool ResistanceKnown { get; private set; }

    /// <summary>
    /// Может ли разговор закончить этот бой. Доля воли округляется вниз, поэтому без этой проверки
    /// несогласный договорился бы, когда у него осталась 1 воля.
    /// </summary>
    public bool CanTalkOut => Enemy.Profile.TalkEndsAt > 0;

    /// <summary>При какой воле противника разговор закончит бой.</summary>
    public int TalkLimit => (((Enemy.Profile.TalkEndsAt + 1) * Enemy.Profile.Will) - 1) / 100;

    /// <summary>Можно ли сейчас выполнить действие.</summary>
    public bool CanAct(PlayerAction action) => !IsTaken(action) && IsAllowed(action);

    private bool IsAllowed(PlayerAction action) => (Phase, action.Kind) switch
    {
        (BattlePhase.PlayerTurn, ActionKind.Guard) =>
            // Кому можно только бить, но бить нечем, тому остаётся закрыться
            Player.Effects.StrikeOnlyTurns == 0 || !CanAct(StrikeNow),
        (BattlePhase.PlayerTurn, ActionKind.Strike) =>
            Player.CanStrike && Player.Effects.TruceTurns == 0,
        (BattlePhase.PlayerTurn, ActionKind.Read) =>
            Player.Effects is { GuardOnlyTurns: 0, StrikeOnlyTurns: 0 } && !Enemy.Profile.Untouchable
            && (!WeaknessKnown || !ResistanceKnown || Enemy.Profile.LiePercent > 0
                || Enemy.Profile.MisprintsEvery > 0),
        (BattlePhase.PlayerTurn, ActionKind.Look) => Enemy.Profile.EnduresFor > 0,
        (BattlePhase.PlayerTurn, ActionKind.Talk) => Enemy.Profile.Talks > 0,
        (BattlePhase.PlayerTurn, ActionKind.Skill) =>
            action.SkillId is { } id
            && (Player.Profile.Skills.Contains(id) || IsHelper(id))
            && Mood is not { MutesAll: true }
            && CanUse(Side.Player, _skills[id])
            && CanGive(action, _skills[id])
            && CanPick(action, _skills[id]),
        (BattlePhase.PlayerTurn, ActionKind.Grab) => Flight == Flight.Grounded,
        (BattlePhase.PlayerTurn, ActionKind.Release) => Flight == Flight.Held,
        (BattlePhase.PlayerTurn, ActionKind.Confess) => CanConfess,
        (BattlePhase.PlayerTurn, ActionKind.Catch) => Enemy.Profile.CheatPercent > 0,
        (BattlePhase.Encore, ActionKind.Again or ActionKind.Keep) => true,
        (BattlePhase.LastWord, ActionKind.Argue or ActionKind.Speak) => true,
        (BattlePhase.FinalChoice, ActionKind.Spare or ActionKind.Finish) => true,
        _ => false,
    };

    /// <summary>Выполняет действие игрока и, если ход окончен, ответ противника.</summary>
    public IReadOnlyList<BattleEvent> Act(PlayerAction action)
    {
        if (!CanAct(action))
        {
            throw new InvalidOperationException($"Действие {action} сейчас недоступно");
        }

        _events.Clear();
        switch (Phase)
        {
            case BattlePhase.LastWord:
                TakeLastWord(action.Kind);
                break;
            case BattlePhase.Encore:
                TakeEncore(action.Kind);
                break;
            case BattlePhase.FinalChoice:
                Finish(action.Kind == ActionKind.Spare
                    ? BattleOutcome.Spared
                    : BattleOutcome.Killed);
                break;
            default:
                TakeTurn(action);
                break;
        }

        return _events.ToArray();
    }

    private void TakeTurn(PlayerAction action)
    {
        var hitWeakness = false;
        _lastAction = action;
        (_encore, Swap) = (null, null);
        _isForeseen = _foreseen == action;
        _hasAttacked |= IsAttack(action);
        Heed(action);
        Player.Repeat(action.SkillId ?? action.Kind.ToString());
        if (action.Kind != ActionKind.Guard)
        {
            Player.Effects = Player.Effects with { VigilTurns = 0, VigilHeal = 0 };
        }

        switch (action.Kind)
        {
            case ActionKind.Strike:
                Strike(Side.Player);
                break;
            case ActionKind.Skill:
                hitWeakness = UseSkill(Side.Player, _skills[action.SkillId!]);
                break;
            case ActionKind.Guard:
                RaiseGuard(Side.Player);
                break;
            case ActionKind.Read:
                Read();
                break;
            case ActionKind.Look:
                Finish(BattleOutcome.Looked);
                return;
            case ActionKind.Talk:
                Talk();
                break;
            case ActionKind.Confess:
                Confess();
                break;
            case ActionKind.Catch:
                Catch();
                break;
            case ActionKind.Grab:
                Grab();
                break;
            case ActionKind.Release:
                Release();
                return;
        }

        _isAdvised = false;
        AnswerForeseen();
        if (BreakTalk(action))
        {
            return;
        }

        if (Phase == BattlePhase.Over || CheckEnd() || OfferLastWord() || OfferEncore(hitWeakness))
        {
            return;
        }

        EndAction(hitWeakness);
    }

    /// <summary>Действие сделано: либо у игрока есть ещё одно, либо ходит противник.</summary>
    private void EndAction(bool hitWeakness)
    {
        if (hitWeakness && !_extraActionUsed)
        {
            _extraActionUsed = true;
            Add(BattleEventKind.ExtraAction, Side.Player);
            return;
        }

        if (_moreActions > 0)
        {
            _moreActions--;
            Add(BattleEventKind.ExtraAction, Side.Player);
            return;
        }

        SufferIdleness(Side.Player, _hasAttacked);
        if (CheckEnd())
        {
            return;
        }

        AnswerAsk();
        Player.Nap(_hasAttacked);
        Waste(Side.Player);
        Player.Recover();
        TakeEnemyTurn();
    }

    private void TakeLastWord(ActionKind kind)
    {
        if (kind == ActionKind.Argue)
        {
            Enemy.Hurt(ArgueDamage);
            Add(BattleEventKind.Argued, Side.Enemy, ArgueDamage);
        }
        else
        {
            Enemy.DropResource();
            Add(BattleEventKind.Spoke, Side.Enemy);
            if (CanTalkOut && Enemy.WillPercent <= Enemy.Profile.TalkEndsAt)
            {
                Finish(BattleOutcome.Talked);
                return;
            }
        }

        Enemy.Effects = Enemy.Effects with { Habit = null };
        Phase = BattlePhase.PlayerTurn;
        if (CheckEnd())
        {
            return;
        }

        Enemy.RestoreConviction();
        Enemy.Guarding = false;
        Enemy.Recover();
        if (_foeOwesTurn)
        {
            (EnemyIntent, _claim) = (LostHabit, null);
        }
        else
        {
            Plan();
            Add(BattleEventKind.TurnLost, Side.Enemy);
        }

        // Ход противника пропущен, но долг приходит в срок. Если ход игрока уже начался, срок ещё впереди
        if (_turnBegun || PayDebt(Side.Player))
        {
            StartPlayerTurn();
        }
    }

    private void TakeEnemyTurn()
    {
        if (!FightAlongside() || !PayDebt(Side.Player))
        {
            return;
        }

        Enemy.Guarding = false;
        Player.ForgetLosses();
        BeginCounting(Enemy);
        if (!Endure(Side.Enemy) || !MeetPending(Side.Enemy))
        {
            return;
        }

        // Печь могла съесть запас, на который приём уже рассчитан
        if (Enemy.Profile.EchoPercent == 0 && _skills.TryGetValue(EnemyIntent, out var planned)
            && Enemy.Resource < Enemy.CostOf(planned))
        {
            EnemyIntent = LastResort;
        }

        if (!MeetDiagnosis())
        {
            return;
        }

        var guardedLastTurn = false;
        switch (EnemyIntent)
        {
            case LostHabit:
                Add(BattleEventKind.TurnLost, Side.Enemy);
                break;
            case WaitHabit when Flight is Flight.Grounded or Flight.Held:
                Struggle();
                break;
            case WaitHabit:
                Add(BattleEventKind.Waited, Side.Enemy);
                break;
            case StrikeHabit:
                Strike(Side.Enemy);
                break;
            case GuardHabit:
                RaiseGuard(Side.Enemy);
                guardedLastTurn = true;
                break;
            case var echoed when Enemy.Profile.EchoPercent > 0:
                Echo(_skills[echoed]);
                break;
            default:
                UseSkill(Side.Enemy, _skills[EnemyIntent]);
                break;
        }

        _isDiagnosed = false;
        PlayCheat();
        SufferIdleness(Side.Enemy, IsAttack(EnemyIntent));
        if (CheckEnd() || !PayDebt(Side.Enemy))
        {
            return;
        }

        Wrap();

        Enemy.ForgetLosses();
        Waste(Side.Enemy);
        Enemy.Recover();
        Enemy.Grow();
        Plan(guardedLastTurn);
        if (!OfferLastWord(foeHasMoved: true))
        {
            StartPlayerTurn();
        }
    }

    private void StartPlayerTurn()
    {
        Player.Guarding = false;
        _guardsByAdvice = false;
        _extraActionUsed = false;
        _moreActions = 0;
        _hasAttacked = false;
        if (!_turnBegun && !BeginPlayerTurn())
        {
            return;
        }

        _turnBegun = false;
        _moreActions = Player.Effects.ActionsEachTurn;

        if (Enemy.Profile.EnduresFor > 0 && --TurnsLeft <= 0)
        {
            Finish(BattleOutcome.Endured);
            return;
        }

        Player.RestNonResistance();
        TurnMood();
        StepCloser();
        Warm();
        Foresee();
        Remember();
        Ask();
        Advise();
        SwapButtons();
        PlotCheat();
        Add(BattleEventKind.TurnStarted, Side.Player);
        if (Player.Effects.PuppetTurns > 0)
        {
            FightWithPuppets();
            return;
        }

        if (Player.Daze != Daze.WholeTurn && !Player.LosesNextTurn && !PlayerSleepsNow)
        {
            return;
        }

        Player.LosesNextTurn = false;
        Advice = null;
        _lastAction = null;
        Player.Daze = Daze.WholeTurn;
        Add(BattleEventKind.TurnLost, Side.Player);
        Player.Recover();
        TakeEnemyTurn();
    }

    /// <summary>То, что боец копит от хода к ходу, растёт одинаково у героя и у противника.</summary>
    private static void BeginCounting(Fighter fighter)
    {
        fighter.BeginTurn();
        fighter.CountLossesAnew();
        fighter.TickMuted();
        fighter.GrowChest();
        fighter.GrowCharge();
    }

    /// <summary>Срабатывает всё отложенное. Возвращает false, если ход прервался.</summary>
    private bool BeginPlayerTurn()
    {
        BeginCounting(Player);
        if (!Endure(Side.Player) || !MeetPending(Side.Player) || !BurnCandle() || !Tire() || !StrikeLightning())
        {
            return false;
        }

        _turnBegun = OfferLastWord(foeHasMoved: true);
        return !_turnBegun;
    }

    /// <summary>Начало хода: действуют бесы и лечение. Возвращает false, если бой прервался.</summary>
    private bool Endure(Side side)
    {
        var fighter = Of(side);
        var effects = fighter.Effects;
        fighter.Effects = effects.Tick();
        if (effects.SwarmTurns > 0)
        {
            fighter.Hurt(effects.SwarmDamage);
            Add(BattleEventKind.Swarmed, side, effects.SwarmDamage);
        }

        Bleed(side);
        BurnOut(side, effects);
        if (effects is { DeferTurns: 1, DeferredDamage: > 0 })
        {
            fighter.Hurt(effects.DeferredDamage);
            Add(BattleEventKind.DeferredCame, side, effects.DeferredDamage);
        }

        if (effects.RegenTurns > 0 && fighter.Will > 0)
        {
            Restore(side, effects.RegenAmount);
        }

        FeedStove(side, effects);
        if (effects.SpringHeal > 0 && fighter.Will > 0)
        {
            Restore(side, effects.SpringHeal);
        }

        return !CheckEnd();
    }

    private void Read()
    {
        // Кто врёт о намерении, того чтение раскрывает на следующий ход
        _readsNextIntent = Enemy.Profile.LiePercent > 0;
        SeeClearly();
        if (WeaknessKnown && ResistanceKnown)
        {
            return;
        }

        if (!WeaknessKnown)
        {
            WeaknessKnown = true;
            Add(BattleEventKind.WeaknessRevealed, Side.Enemy);
            return;
        }

        ResistanceKnown = true;
        Add(BattleEventKind.ResistanceRevealed, Side.Enemy);
    }

    private bool OfferLastWord(bool foeHasMoved = false)
    {
        // Кого переубедить нельзя, у того и убеждённости в данных нет
        if (Enemy.Conviction > 0 || Enemy.Profile.Conviction == 0)
        {
            return false;
        }

        (Phase, _foeOwesTurn) = (BattlePhase.LastWord, foeHasMoved);
        Add(BattleEventKind.LastWord, Side.Enemy);
        return true;
    }

    private void Rise(Side side)
    {
        var fighter = Of(side);
        if (fighter.Will <= 0 && fighter.Effects.ReviveWill > 0)
        {
            fighter.Revive();
            Add(BattleEventKind.Revived, side, fighter.Will);
        }
        else if (fighter is { Will: <= 0, RisesLeft: > 0 })
        {
            fighter.Rise();
            Add(BattleEventKind.Risen, side, fighter.Will);
        }
    }

    private bool CheckEnd()
    {
        Rise(Side.Player);
        Rise(Side.Enemy);
        if (Player.Will <= 0)
        {
            Finish(BattleOutcome.Lost);
            return true;
        }

        if (Enemy.Profile.PleadsAt > 0 && Enemy.WillPercent <= Enemy.Profile.PleadsAt)
        {
            Phase = BattlePhase.FinalChoice;
            Add(BattleEventKind.Pleaded, Side.Enemy);
            return true;
        }

        if (Enemy.Will <= 0)
        {
            Finish(BattleOutcome.Won);
            return true;
        }

        return false;
    }

    private void Finish(BattleOutcome outcome)
    {
        Phase = BattlePhase.Over;
        Outcome = outcome;
        Add(BattleEventKind.Finished, Side.Player);
    }

    private string PickIntent(bool guardedLastTurn = false) =>
        PickIntent(habit => IsPossible(habit, guardedLastTurn));

    private string PickIntent(Func<string, bool> isPossible)
    {
        var options = Enemy.Profile.Habits
            .Where(h => isPossible(h.Key))
            .ToArray();
        if (options.Length == 0)
        {
            return LastResort;
        }

        var roll = _random.Next(options.Sum(o => o.Value));
        foreach (var (habit, weight) in options)
        {
            roll -= weight;
            if (roll < 0)
            {
                return habit;
            }
        }

        return StrikeHabit;
    }

    /// <summary>Что остаётся делать, когда выбирать не из чего. Кто никогда не бьёт, тот не начнёт и теперь.</summary>
    private string LastResort =>
        Enemy.CanStrike && Enemy.Profile.StrikeDamage > 0 ? StrikeHabit : GuardHabit;

    private bool IsPossible(string habit, bool guardedLastTurn) => habit switch
    {
        StrikeHabit => Enemy.CanStrike,
        WaitHabit => true,
        GuardHabit => !guardedLastTurn && Enemy.Resource < Fighter.MaxResource,
        _ => CanUse(Side.Enemy, _skills[habit])
            && !(Enemy.Reflecting && _skills[habit].ReflectPercent > 0)
            // Кто лечит обоих, тот лечит не себя
            && !(_skills[habit] is { IsHealing: true, HealFoe: 0 } && Enemy.WillPercent > HealsBelowPercent),
    };

    private Fighter Of(Side side) => side == Side.Player ? Player : Enemy;

    private static Side Other(Side side) => side == Side.Player ? Side.Enemy : Side.Player;

    private void Add(BattleEventKind kind, Side subject, int amount = 0, string? skillId = null) =>
        _events.Add(new BattleEvent(
            kind, subject, amount, skillId, Player.Snapshot(), Enemy.Snapshot()));
}

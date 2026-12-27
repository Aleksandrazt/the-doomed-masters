namespace DoomedMasters.Core.Battle;

/// <summary>Чего бой сейчас ждёт от игрока.</summary>
public enum BattlePhase
{
    PlayerTurn,
    LastWord,
    FinalChoice,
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
}

/// <summary>Дуэль один на один. Возвращает события, а рисует их экран.</summary>
public sealed partial class Duel
{
    public const string StrikeHabit = "strike";
    public const string GuardHabit = "guard";
    public const string LostHabit = "lost";
    private const int ArgueDamage = 25;

    // Противник не лечится, пока почти цел
    private const int HealsBelowPercent = 70;

    private readonly IReadOnlyDictionary<string, Skill> _skills;
    private readonly Random _random;
    private readonly List<BattleEvent> _events = [];
    private bool _extraActionUsed;

    // «Последнее слово» может прервать ход игрока в самом начале, тогда эффекты уже отсчитаны
    private bool _turnBegun;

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
        Player = new Fighter(player, startResource);
        Enemy = new Fighter(enemy, enemy.StartResource);
        TurnsLeft = enemy.EnduresFor;
        EnemyIntent = PickIntent();
    }

    public Fighter Player { get; }
    public Fighter Enemy { get; }
    public BattlePhase Phase { get; private set; } = BattlePhase.PlayerTurn;
    public BattleOutcome Outcome { get; private set; }

    /// <summary>Что противник сделает в свой ход: «strike», «guard», «lost» или приём.</summary>
    public string EnemyIntent { get; private set; }

    /// <summary>Сколько ходов осталось выстоять; 0 — это обычный бой.</summary>
    public int TurnsLeft { get; private set; }

    public bool WeaknessKnown { get; private set; }
    public bool ResistanceKnown { get; private set; }

    /// <summary>Можно ли сейчас выполнить действие.</summary>
    public bool CanAct(PlayerAction action) => (Phase, action.Kind) switch
    {
        (BattlePhase.PlayerTurn, ActionKind.Guard) => true,
        (BattlePhase.PlayerTurn, ActionKind.Strike) => Player.CanStrike,
        (BattlePhase.PlayerTurn, ActionKind.Read) =>
            Player.Effects.GuardOnlyTurns == 0 && !Enemy.Profile.Untouchable
            && (!WeaknessKnown || !ResistanceKnown),
        (BattlePhase.PlayerTurn, ActionKind.Look) => Enemy.Profile.Untouchable,
        (BattlePhase.PlayerTurn, ActionKind.Skill) =>
            action.SkillId is { } id
            && Player.Profile.Skills.Contains(id)
            && CanUse(Side.Player, _skills[id]),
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
        }

        if (CheckEnd() || OfferLastWord())
        {
            return;
        }

        if (hitWeakness && !_extraActionUsed)
        {
            _extraActionUsed = true;
            Add(BattleEventKind.ExtraAction, Side.Player);
            return;
        }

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
            if (Enemy.WillPercent <= Enemy.Profile.TalkEndsAt)
            {
                Finish(BattleOutcome.Talked);
                return;
            }
        }

        Phase = BattlePhase.PlayerTurn;
        if (CheckEnd())
        {
            return;
        }

        Enemy.RestoreConviction();
        Enemy.Guarding = false;
        Enemy.Recover();
        EnemyIntent = PickIntent();
        Add(BattleEventKind.TurnLost, Side.Enemy);
        StartPlayerTurn();
    }

    private void TakeEnemyTurn()
    {
        Enemy.Guarding = false;
        if (!Endure(Side.Enemy) || !MeetPending(Side.Enemy))
        {
            return;
        }

        var guardedLastTurn = false;
        switch (EnemyIntent)
        {
            case LostHabit:
                Add(BattleEventKind.TurnLost, Side.Enemy);
                break;
            case StrikeHabit:
                Strike(Side.Enemy);
                break;
            case GuardHabit:
                RaiseGuard(Side.Enemy);
                guardedLastTurn = true;
                break;
            default:
                UseSkill(Side.Enemy, _skills[EnemyIntent]);
                break;
        }

        if (CheckEnd())
        {
            return;
        }

        Enemy.Recover();
        EnemyIntent = PickIntent(guardedLastTurn);
        if (!OfferLastWord())
        {
            StartPlayerTurn();
        }
    }

    private void StartPlayerTurn()
    {
        Player.Guarding = false;
        _extraActionUsed = false;
        if (!_turnBegun && !BeginPlayerTurn())
        {
            return;
        }

        _turnBegun = false;

        if (Enemy.Profile.Untouchable && --TurnsLeft <= 0)
        {
            Finish(BattleOutcome.Endured);
            return;
        }

        Add(BattleEventKind.TurnStarted, Side.Player);
        if (Player.Effects.PuppetTurns > 0)
        {
            FightWithPuppets();
            return;
        }

        if (Player.Daze != Daze.WholeTurn && !Player.LosesNextTurn)
        {
            return;
        }

        Player.LosesNextTurn = false;
        Player.Daze = Daze.WholeTurn;
        Add(BattleEventKind.TurnLost, Side.Player);
        Player.Recover();
        TakeEnemyTurn();
    }

    /// <summary>Срабатывает всё отложенное. Возвращает false, если ход прервался.</summary>
    private bool BeginPlayerTurn()
    {
        if (!Endure(Side.Player) || !MeetPending(Side.Player))
        {
            return false;
        }

        _turnBegun = OfferLastWord();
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

        if (effects.RegenTurns > 0 && fighter.Will > 0)
        {
            Restore(side, effects.RegenAmount);
        }

        return !CheckEnd();
    }

    private void Read()
    {
        if (!WeaknessKnown)
        {
            WeaknessKnown = true;
            Add(BattleEventKind.WeaknessRevealed, Side.Enemy);
            return;
        }

        ResistanceKnown = true;
        Add(BattleEventKind.ResistanceRevealed, Side.Enemy);
    }

    private bool OfferLastWord()
    {
        // Кого переубедить нельзя, у того и убеждённости в данных нет
        if (Enemy.Conviction > 0 || Enemy.Profile.Conviction == 0)
        {
            return false;
        }

        Phase = BattlePhase.LastWord;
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

    private string PickIntent(bool guardedLastTurn = false)
    {
        var options = Enemy.Profile.Habits
            .Where(h => IsPossible(h.Key, guardedLastTurn))
            .ToArray();
        if (options.Length == 0)
        {
            return Enemy.CanStrike ? StrikeHabit : GuardHabit;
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

    private bool IsPossible(string habit, bool guardedLastTurn) => habit switch
    {
        StrikeHabit => Enemy.CanStrike,
        GuardHabit => !guardedLastTurn && Enemy.Resource < Fighter.MaxResource,
        _ => CanUse(Side.Enemy, _skills[habit])
            && !(Enemy.Reflecting && _skills[habit].ReflectPercent > 0)
            && !(_skills[habit].IsHealing && Enemy.WillPercent > HealsBelowPercent),
    };

    private Fighter Of(Side side) => side == Side.Player ? Player : Enemy;

    private static Side Other(Side side) => side == Side.Player ? Side.Enemy : Side.Player;

    private void Add(BattleEventKind kind, Side subject, int amount = 0, string? skillId = null) =>
        _events.Add(new BattleEvent(
            kind, subject, amount, skillId, Player.Snapshot(), Enemy.Snapshot()));
}

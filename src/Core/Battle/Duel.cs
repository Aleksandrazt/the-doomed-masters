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
}

/// <summary>Дуэль один на один. Возвращает события, а рисует их экран.</summary>
public sealed class Duel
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
        Enemy = new Fighter(enemy, 0);
        EnemyIntent = PickIntent();
    }

    public Fighter Player { get; }
    public Fighter Enemy { get; }
    public BattlePhase Phase { get; private set; } = BattlePhase.PlayerTurn;
    public BattleOutcome Outcome { get; private set; }

    /// <summary>Что противник сделает в свой ход: «strike», «guard», «lost» или приём.</summary>
    public string EnemyIntent { get; private set; }

    public bool WeaknessKnown { get; private set; }
    public bool ResistanceKnown { get; private set; }

    /// <summary>Можно ли сейчас выполнить действие.</summary>
    public bool CanAct(PlayerAction action) => (Phase, action.Kind) switch
    {
        (BattlePhase.PlayerTurn, ActionKind.Guard) => true,
        (BattlePhase.PlayerTurn, ActionKind.Strike) => Player.CanStrike,
        (BattlePhase.PlayerTurn, ActionKind.Read) =>
            Player.Effects.GuardOnlyTurns == 0 && (!WeaknessKnown || !ResistanceKnown),
        (BattlePhase.PlayerTurn, ActionKind.Skill) =>
            action.SkillId is { } id
            && Player.Profile.Skills.Contains(id)
            && Player.CanUse(_skills[id]),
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
        if (!Endure(Side.Enemy))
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
        if (!Endure(Side.Player))
        {
            return;
        }

        Add(BattleEventKind.TurnStarted, Side.Player);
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

    private void Strike(Side side)
    {
        var actor = Of(side);
        actor.Gain(1);
        Add(BattleEventKind.Struck, side);
        Hit(side, actor.Profile.StrikeDamage, Theme.None);
    }

    private void RaiseGuard(Side side)
    {
        Of(side).Gain(1);
        Of(side).Guarding = true;
        Add(BattleEventKind.GuardRaised, side);
    }

    private bool UseSkill(Side side, Skill skill)
    {
        var actor = Of(side);
        actor.Pay(skill);
        Add(BattleEventKind.SkillUsed, side, 0, skill.Id);
        var (landed, hitWeakness, damage) = (!skill.IsAttack, false, 0);
        var hits = skill.IsAttack ? Math.Max(1, skill.Hits - actor.Profile.LostHands) : 0;
        for (var i = 0; i < hits && Of(Other(side)).Will > 0; i++)
        {
            if (Hit(side, skill.Damage, skill.Theme, i == 0) is { } hit)
            {
                landed = true;
                hitWeakness |= hit.HitsWeakness;
                damage += hit.Damage;
            }
        }

        if (landed)
        {
            ReachFoe(side, skill);
        }

        if (actor.Will > 0)
        {
            KeepSelf(side, skill, damage);
        }

        return hitWeakness;
    }

    /// <summary>Действие приёма на противника. Отражённый приём сюда не доходит.</summary>
    private void ReachFoe(Side side, Skill skill)
    {
        var (actor, target) = (Of(side), Of(Other(side)));
        if (skill.PassesEffects && actor.Effects != Effects.Empty)
        {
            target.Effects = target.Effects.Merge(actor.Effects);
            actor.Effects = Effects.Empty;
            Add(BattleEventKind.EffectsPassed, Other(side));
        }

        if (skill.SwarmTurns > 0)
        {
            target.Effects = target.Effects.Merge(new Effects
            {
                SwarmTurns = skill.SwarmTurns,
                SwarmDamage = skill.SwarmDamage,
            });
            Add(BattleEventKind.SwarmCalled, Other(side));
        }

        if (skill.HealFoe > 0)
        {
            Restore(Other(side), skill.HealFoe);
        }

        if (skill.Daze != Daze.None)
        {
            Confuse(Other(side), skill.Daze);
        }

        if (side == Side.Player && target.Effects.GuardOnlyTurns > 0 && EnemyIntent != LostHabit)
        {
            EnemyIntent = GuardHabit;
        }
    }

    private void KeepSelf(Side side, Skill skill, int damage)
    {
        var actor = Of(side);
        var heal = skill.HealsFully ? actor.MaxWill : skill.Heal;
        heal += skill.HealsByDamage ? damage : 0;
        if (heal > 0)
        {
            Restore(side, heal);
        }

        if (skill.WillToll > 0 && actor.Will > 0)
        {
            Add(BattleEventKind.TollPaid, side, actor.PayToll(skill.WillToll));
        }

        actor.Effects = actor.Effects.Merge(new Effects
        {
            ReflectPercent = skill.ReflectPercent,
            RegenTurns = skill.RegenTurns,
            RegenAmount = skill.RegenAmount,
            ReviveWill = skill.ReviveWill,
            HealingWounds = skill.HealingWounds,
            // Отсчёт идёт с начала следующего хода, поэтому текущий прибавляем
            GuardOnlyTurns = skill.GuardOnlyTurns > 0 ? skill.GuardOnlyTurns + 1 : 0,
        });
        actor.LosesNextTurn |= skill.LosesNextTurn;
        if (skill.ReflectPercent > 0)
        {
            Add(BattleEventKind.ReflectRaised, side);
        }
    }

    private void Confuse(Side side, Daze daze)
    {
        var target = Of(side);
        if (target.Steady || target.Daze != Daze.None)
        {
            Add(BattleEventKind.Unshaken, side);
            return;
        }

        target.Daze = daze;
        Add(BattleEventKind.Dazed, side);
        if (side == Side.Player)
        {
            return;
        }

        EnemyIntent = daze == Daze.WholeTurn ? LostHabit
            : IsAttack(EnemyIntent) ? GuardHabit
            : EnemyIntent;
    }

    private void Restore(Side side, int amount)
    {
        var fighter = Of(side);
        if (fighter.Effects.HealingWounds)
        {
            fighter.Hurt(amount);
            Add(BattleEventKind.HealingHurt, side, amount);
        }
        else if (fighter.Heal(amount) is > 0 and var healed)
        {
            Add(BattleEventKind.Healed, side, healed);
        }
    }

    private bool IsAttack(string habit) =>
        habit == StrikeHabit || (_skills.TryGetValue(habit, out var skill) && skill.IsAttack);

    /// <summary>Один удар. Возвращает null, если он вернулся к нападавшему.</summary>
    private Hit? Hit(Side side, int damage, Theme theme, bool first = true)
    {
        var (actor, target) = (Of(side), Of(Other(side)));
        if (target.Reflecting)
        {
            var returned = damage * target.Effects.ReflectPercent / 100;
            target.Effects = target.Effects with { ReflectPercent = 0 };
            actor.Hurt(returned);
            Add(BattleEventKind.Reflected, side, returned);
            return null;
        }

        var hit = DamageRule.Resolve(
            damage, theme, actor.Profile, target.Profile, target.Guarding);
        target.Hurt(hit.Damage);
        if (first)
        {
            AddHitDetails(hit, side);
        }

        Add(BattleEventKind.Damaged, Other(side), hit.Damage);
        if (first)
        {
            ShakeConviction(hit, side, theme);
        }

        return hit;
    }

    private void ShakeConviction(Hit hit, Side side, Theme theme)
    {
        var (actor, target) = (Of(side), Of(Other(side)));
        if (hit.HitsWeakness)
        {
            WeaknessKnown |= side == Side.Player;
            target.LoseConviction();
            Add(BattleEventKind.ConvictionLost, Other(side));
        }
        else if (target.Guarding && theme != Theme.None && side == Side.Enemy)
        {
            // Выдержанный приём подтачивает уверенность нападавшего: защита ведёт к победе
            actor.LoseConviction();
            Add(BattleEventKind.GuardHeld, Other(side));
            Add(BattleEventKind.ConvictionLost, side);
        }
    }

    private void AddHitDetails(Hit hit, Side side)
    {
        if (hit.IsDispute)
        {
            Add(BattleEventKind.Dispute, side);
        }

        if (hit.HitsWeakness)
        {
            Add(BattleEventKind.Weakness, Other(side));
        }

        if (hit.Resisted)
        {
            ResistanceKnown |= side == Side.Player;
            Add(BattleEventKind.Resisted, Other(side));
        }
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
        if (Enemy.Conviction > 0)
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
        _ => Enemy.CanUse(_skills[habit])
            && !(Enemy.Reflecting && _skills[habit].ReflectPercent > 0)
            && !(_skills[habit].IsHealing && Enemy.WillPercent > HealsBelowPercent),
    };

    private Fighter Of(Side side) => side == Side.Player ? Player : Enemy;

    private static Side Other(Side side) => side == Side.Player ? Side.Enemy : Side.Player;

    private void Add(BattleEventKind kind, Side subject, int amount = 0, string? skillId = null) =>
        _events.Add(new BattleEvent(
            kind, subject, amount, skillId, Player.Snapshot(), Enemy.Snapshot()));
}

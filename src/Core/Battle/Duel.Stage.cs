namespace DoomedMasters.Core.Battle;

/// <summary>Всё, что держится на времени и памяти: рана, часы, забытое, запертое и чужие просьбы.</summary>
public sealed partial class Duel
{
    // Сколько действий, кроме чтения, у игрока нельзя забрать
    private const int LeastActions = 2;

    // Уступленное вернётся не сразу: хотя бы ход без него придётся обойтись
    private const int ReturnsAfter = 2;

    private static readonly PlayerAction StrikeNow = new(ActionKind.Strike);

    private readonly List<(PlayerAction Action, int Turn)> _taken = [];
    private int _turn = 1;
    private int _extraAsks;

    /// <summary>Какое действие противник просит уступить; null — ничего не просит.</summary>
    public PlayerAction? Asked { get; private set; }

    /// <summary>Сколько уступленных действий ещё вернётся само.</summary>
    public int ReturnsLeft { get; private set; }

    /// <summary>Что уже уступлено противнику.</summary>
    public IReadOnlyList<PlayerAction> Taken => [.. _taken.Select(t => t.Action)];

    /// <summary>Уступлено ли это действие противнику.</summary>
    public bool IsTaken(PlayerAction action) => Phase == BattlePhase.PlayerTurn
        // Кому нельзя бить, тому защиту оставляют, иначе ему нечего делать
        && !(action.Kind == ActionKind.Guard && !IsAllowed(StrikeNow))
        && HasGiven(action);

    /// <summary>Отдано ли действие, даже если пользоваться им пока оставили.</summary>
    private bool HasGiven(PlayerAction action) => _taken.Any(t => t.Action.Kind == action.Kind
        && (action.SkillId is not { } id || _skills[id].Book == t.Action.Book));

    /// <summary>Сколько урона добавит приёму память о бое: рана, сыгранное, потерянное и вылеченное.</summary>
    public int MemoryDamage(Side side, Skill skill)
    {
        var wound = Of(Other(side)).Effects.WoundTaken * skill.WoundAsDamage / 100;
        var played = Of(side).PlayedWith(skill) * skill.PlayedDamage;
        var lost = Of(side).LostInBattle * skill.LostAsDamage / 100;
        var healed = Math.Min(skill.HealedLimit, Of(Other(side)).HealedInBattle);
        return Math.Min(skill.WoundLimit, wound) + Math.Min(skill.PlayedLimit, played)
            + Math.Min(skill.LostLimit, lost)
            + Math.Min(skill.TurnLimit, (_turn - 1) * skill.TurnDamage)
            + (skill.ReturnsTurns > 0 ? Math.Min(skill.ReturnsLimit, Of(side).LostOver(skill.ReturnsTurns)) : 0)
            + (skill.BestLimit > 0 ? Math.Clamp(Of(side).BestBlow, skill.Damage, skill.BestLimit) - skill.Damage : 0)
            // Вылеченное не прибавляется к удару, а становится им, если его набралось больше
            + Math.Max(0, healed - skill.Damage);
    }

    /// <summary>То, что рана отняла, бьёт один раз: дальше считаем заново.</summary>
    private void SpendMemory(Side side, Skill skill)
    {
        if (skill.WoundAsDamage > 0)
        {
            var target = Of(Other(side));
            target.Effects = target.Effects with { WoundTaken = 0 };
        }
    }

    /// <summary>Каждый ход рана и собственная вина берут своё.</summary>
    private void Bleed(Side side)
    {
        var fighter = Of(side);
        if (fighter.Effects.WoundDamage is > 0 and var wound)
        {
            fighter.Hurt(wound);
            fighter.Effects = fighter.Effects with { WoundTaken = fighter.Effects.WoundTaken + wound };
            Add(BattleEventKind.WoundBled, side, wound);
        }

        if (fighter.Effects.DrainDamage > 0 && fighter.Will > 0)
        {
            ReportToll(side, fighter.SpendWill(fighter.Effects.DrainDamage));
        }
    }

    private void CloseWound(Side side)
    {
        var fighter = Of(side);
        if (fighter.Effects.WoundDamage == 0)
        {
            return;
        }

        fighter.Effects = fighter.Effects with { WoundDamage = 0 };
        Add(BattleEventKind.WoundClosed, side);
    }

    /// <summary>Нетвёрдая рука: удар может уйти мимо, а потом рука снова тверда.</summary>
    private bool Falters(Fighter actor)
    {
        var percent = actor.Effects.UnsteadyPercent;
        actor.Effects = actor.Effects with { UnsteadyPercent = 0 };
        return percent > 0 && _random.Next(100) < percent;
    }

    /// <summary>Кого не замечали, того выдаёт собственный удар.</summary>
    private void Reveal(Side side)
    {
        var actor = Of(side);
        if (actor.Effects.Unnoticed)
        {
            actor.Effects = actor.Effects with { Unnoticed = false, UntouchedTurns = 0 };
        }
    }

    /// <summary>Приёмы Чехова, которые остаются с противником: рана, замок и пропавшие приёмы.</summary>
    private void Haunt(Side side, Skill skill)
    {
        var target = Of(Other(side));
        target.Effects = target.Effects.Merge(new Effects
        {
            WoundDamage = skill.WoundDamage,
            LockTurns = skill.LockTurns,
        });
        if (skill.LockTurns > 0)
        {
            Add(BattleEventKind.Locked, Other(side));
        }

        if (skill.TakesSkills > 0)
        {
            var dearest = target.Profile.Skills
                .Select(id => _skills[id])
                .Where(s => !target.IsGone(s) && !target.HasSpent(s))
                .OrderByDescending(s => s.Cost)
                .Take(skill.TakesSkills)
                .Select(s => s.Id);
            ReportGone(Other(side), target.Forget([.. dearest]));
        }
    }

    /// <summary>Приёмы Чехова, которые меняют его самого: что пропало, что вернулось и кто придёт помочь.</summary>
    private void KeepStage(Side side, Skill skill)
    {
        var actor = Of(side);
        if (skill.HitsNow)
        {
            Reveal(side);
        }

        if (skill.ForgetsPlayed)
        {
            ReportGone(side, actor.ForgetPlayed(skill));
        }

        if (skill.LosesBook)
        {
            var book = (side == Side.Player ? _lastAction?.Book : null) ?? skill.Book;
            ReportGone(side, actor.Forget(actor.Profile.Skills.Where(id => _skills[id].Book == book)));
        }

        if (skill.ReturnsUltimate && actor.ReturnUltimate(skill.Book, _skills) is { } returned)
        {
            Add(BattleEventKind.UltimateReturned, side, 0, returned);
        }

        foreach (var (index, id) in skill.Brings.Index())
        {
            var help = _skills[id];
            actor.Await(new Later(id, index + 1, help.Damage, help.Heal, false, help.Theme));
        }
    }

    private void ReportGone(Side side, int amount)
    {
        if (amount > 0)
        {
            Add(BattleEventKind.SkillsGone, side, amount);
        }
    }

    /// <summary>Отдать можно только ту книгу, из которой что-то знаешь.</summary>
    private bool CanGive(PlayerAction action, Skill skill) => action.Book is null
        || (skill.LosesBook && Player.Profile.Skills.Any(id => _skills[id].Book == action.Book));

    /// <summary>Время идёт вперёд для обоих, но ходить за это время никто не успевает.</summary>
    private void JumpAhead(int turns)
    {
        Add(BattleEventKind.TimeJumped, Side.Player);
        for (var i = 0; i < turns; i++)
        {
            Player.TickMuted();
            foreach (var side in new[] { Side.Enemy, Side.Player })
            {
                if (!Endure(side) || !MeetPending(side))
                {
                    return;
                }
            }
        }
    }

    /// <summary>Черта «Упущенное»: беречь силы на потом рядом с Чеховым не получается.</summary>
    private void Waste(Side side)
    {
        var (fighter, takes) = (Of(side), Of(Other(side)).Profile.WasteTakes);
        if (takes == 0 || fighter.Resource < Fighter.MaxResource)
        {
            return;
        }

        fighter.Gain(-takes);
        Add(BattleEventKind.Wasted, side, takes);
    }

    /// <summary>В начале хода возвращает уступленное и, если пора, просит о новом.</summary>
    private void Ask()
    {
        Asked = null;
        _turn++;
        if (Enemy.Profile.AsksEvery == 0)
        {
            return;
        }

        if (ReturnsLeft > 0 && _taken.Count > 0 && _turn - _taken[0].Turn >= ReturnsAfter)
        {
            ReturnsLeft--;
            _taken.RemoveAt(0);
            Add(BattleEventKind.ActionReturned, Side.Player);
        }

        if (_turn % Enemy.Profile.AsksEvery != 0 && _extraAsks-- <= 0)
        {
            return;
        }

        var wanted = Wanted();
        Asked = wanted.Count > 0 ? wanted[_random.Next(wanted.Count)] : null;
    }

    /// <summary>О чём ещё можно попросить, чтобы игроку осталось чем драться.</summary>
    private IReadOnlyList<PlayerAction> Wanted()
    {
        var (strike, guard) = (new PlayerAction(ActionKind.Strike), new PlayerAction(ActionKind.Guard));
        PlayerAction[] free =
        [
            .. new[] { strike, guard }.Where(a => !HasGiven(a)),
            .. Player.Profile.Skills.Select(id => _skills[id])
                .Where(s => !Player.IsGone(s))
                .Select(s => s.Book).Distinct()
                .Select(book => new PlayerAction(ActionKind.Skill, null, book))
                .Where(a => _taken.All(t => t.Action != a)),
        ];
        var read = new PlayerAction(ActionKind.Read);
        PlayerAction[] reading = !IsTaken(read) && IsAllowed(read) ? [read] : [];
        // Удар и защита не уходят вместе: на приёмы может не хватить запаса
        return free.Length <= LeastActions
            ? reading
            : [.. reading, .. free.Where(a => a.Kind == ActionKind.Skill
                || (!HasGiven(strike) && !HasGiven(guard)))];
    }

    /// <summary>Кто ударил, тот не уступил и пошатнул её уверенность. Остальные отдают то, о чём просили.</summary>
    private void AnswerAsk()
    {
        if (Asked is not { } asked)
        {
            return;
        }

        Asked = null;
        if (_hasAttacked)
        {
            Add(BattleEventKind.AskRefused, Side.Enemy);
            // Кому трижды не уступили, тот начинает сомневаться и сам. Просьбы сверх счёта не в счёт:
            // иначе ошибки в сценах помогали бы в бою
            if (Enemy.Conviction > 0 && _turn % Enemy.Profile.AsksEvery == 0)
            {
                Enemy.LoseConviction();
                Add(BattleEventKind.ConvictionLost, Side.Enemy);
            }

            return;
        }

        _taken.Add((asked, _turn));
        Add(BattleEventKind.ActionTaken, Side.Player);
    }
}

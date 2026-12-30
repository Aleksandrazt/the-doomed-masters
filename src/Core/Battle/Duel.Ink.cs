namespace DoomedMasters.Core.Battle;

/// <summary>Приёмы Булгакова и его противники: диагноз, скрытые раны, опечатки в кнопках и жулик.</summary>
public sealed partial class Duel
{
    // Вчитавшись, столько следующих ходов видишь слова как есть
    private const int CalmTurns = 2;

    private bool _isSoftened;
    private bool _encoreSpent;
    private bool _encoreHitsWeakness;
    private Skill? _encore;
    private bool _isDiagnosed;
    private int _confessedAt = -1;
    private int _calmUntil;
    private int _hintsLeft;
    private int _stolen;
    private int _cheatedAt = -1;

    /// <summary>Приём, который можно тут же применить ещё раз; null — такого нет.</summary>
    public Skill? Encore => Phase == BattlePhase.Encore ? _encore : null;

    /// <summary>Сколько ран игрок скрывает: за каждую противник бьёт сильнее.</summary>
    public int HiddenWounds { get; private set; }

    /// <summary>На сколько процентов сильнее из-за этого бьёт противник.</summary>
    public int WoundBonus => HiddenWounds * Enemy.Profile.HiddenWoundPercent;

    /// <summary>Какие две кнопки в этот ход подменены; null — все на своих местах.</summary>
    public (PlayerAction One, PlayerAction Other)? Swap { get; private set; }

    /// <summary>Что противник затеял на свой ход.</summary>
    public Cheat Cheat { get; private set; }

    /// <summary>Мелочь, которую видно со стороны; null — следить не за чем.</summary>
    public string? Sign { get; private set; }

    /// <summary>Подсказали ли игроку, что его сейчас обманут.</summary>
    public bool IsCheatHinted { get; private set; }

    /// <summary>Что случится, если нажать эту кнопку.</summary>
    public PlayerAction Behind(PlayerAction shown) => Swap is not { } swap ? shown
        : shown == swap.One ? swap.Other
        : shown == swap.Other ? swap.One
        : shown;

    /// <summary>Нажимает кнопку: если она подменена, случится то, что написано на другой.</summary>
    public IReadOnlyList<BattleEvent> Press(PlayerAction shown)
    {
        var real = Behind(shown);
        var events = Act(real);
        return real == shown ? events
            : [new BattleEvent(BattleEventKind.Misprinted, Side.Player, 0, null, events[0].Player, events[0].Enemy), .. events];
    }

    private bool CanConfess => HiddenWounds > 0 && _turn - _confessedAt > 1;

    /// <summary>Признаться — значит открыть все раны. Двойник не знает, что с этим делать.</summary>
    private void Confess()
    {
        var opened = HiddenWounds;
        (HiddenWounds, _confessedAt) = (0, _turn);
        Add(BattleEventKind.Confessed, Side.Player, opened);
        if (opened >= Enemy.Profile.StunnedByWounds)
        {
            (EnemyIntent, _claim) = (LostHabit, null);
        }
    }

    private void HideWound(Side side, int damage)
    {
        if (side == Side.Player && damage > 0 && Enemy.Profile.HiddenWoundPercent > 0)
        {
            HiddenWounds++;
            Add(BattleEventKind.WoundHidden, Side.Player, HiddenWounds);
        }
    }

    /// <summary>«Рукописи не горят»: ослабленный приём один раз за бой можно повторить даром.</summary>
    private bool OfferEncore(bool hitWeakness)
    {
        if (_encore is null || !_isSoftened || _encoreSpent || !Player.Profile.Encores)
        {
            return false;
        }

        (Phase, _encoreHitsWeakness) = (BattlePhase.Encore, hitWeakness);
        Add(BattleEventKind.EncoreOffered, Side.Player);
        return true;
    }

    private void TakeEncore(ActionKind kind)
    {
        Phase = BattlePhase.PlayerTurn;
        var hitWeakness = _encoreHitsWeakness;
        if (kind == ActionKind.Again && _encore is { } skill)
        {
            _encoreSpent = true;
            Add(BattleEventKind.SkillUsed, Side.Player, 0, skill.Id);
            hitWeakness |= Perform(Side.Player, skill);
            Player.AfterAttack();
            if (CheckEnd() || OfferLastWord())
            {
                return;
            }
        }

        EndAction(hitWeakness);
    }

    /// <summary>Приёмы Булгакова, которые остаются с противником.</summary>
    private void Diagnose(Side side, Skill skill)
    {
        if (skill.DiagnosisPercent > 0 && side == Side.Player && EnemyIntent is not (LostHabit or WaitHabit))
        {
            Enemy.Effects = Enemy.Effects with
            {
                Diagnosis = new Diagnosis(EnemyIntent, skill.DiagnosisPercent, skill.DiagnosisToll),
            };
            Add(BattleEventKind.Diagnosed, Side.Enemy);
        }

        if (skill.StillTurns > 0)
        {
            Of(Other(side)).Effects = Of(Other(side)).Effects.Merge(new Effects { StillTurns = skill.StillTurns });
        }
    }

    /// <summary>Противник делает то, что уже названо болезнью. Возвращает false, если бой кончился.</summary>
    private bool MeetDiagnosis()
    {
        _isDiagnosed = Enemy.Effects.Diagnosis is { } diagnosis && diagnosis.Habit == EnemyIntent;
        if (!_isDiagnosed || Enemy.Effects.StillTurns > 0)
        {
            return true;
        }

        Enemy.Hurt(Enemy.Effects.Diagnosis!.Toll);
        Add(BattleEventKind.DiagnosisProved, Side.Enemy, Enemy.Effects.Diagnosis.Toll);
        return !CheckEnd();
    }

    /// <summary>Приёмы Булгакова, которые меняют его самого.</summary>
    private void KeepInk(Side side, Skill skill)
    {
        var actor = Of(side);
        actor.Effects = actor.Effects.Merge(new Effects
        {
            StoveTurns = skill.StoveTurns,
            StoveHeal = skill.StoveHeal,
            StillTurns = skill.StillTurns,
            PaperTurns = skill.PaperTurns,
            PaperDamage = skill.PaperDamage,
        });
    }

    /// <summary>Печь ест запас и греет, а под стеклом запас копится сам.</summary>
    private void FeedStove(Side side, Effects effects)
    {
        var fighter = Of(side);
        if (effects.StillTurns > 0)
        {
            fighter.Gain(1);
        }

        if (effects.StoveTurns == 0 || fighter.Will <= 0)
        {
            return;
        }

        if (fighter.Resource == 0)
        {
            fighter.Effects = fighter.Effects with { StoveTurns = 0, StoveHeal = 0 };
            Add(BattleEventKind.StoveOut, side);
            return;
        }

        fighter.Gain(-1);
        Restore(side, effects.StoveHeal);
    }

    /// <summary>С какой силой бьёт приём, который решает это сам: случаем или ожиданием.</summary>
    private Skill Unpack(Side side, Skill skill)
    {
        if (skill.Surprises.Count > 0)
        {
            var found = skill.Surprises[_random.Next(skill.Surprises.Count)];
            Add(BattleEventKind.CrateOpened, side, found.Damage, skill.Id);
            return skill with { Damage = found.Damage };
        }

        if (skill.ChargeLimit == 0)
        {
            return skill;
        }

        var actor = Of(side);
        if (actor.Charge is null)
        {
            actor.StartCharge(skill.ChargeLimit);
            Add(BattleEventKind.RayLit, side);
            return skill;
        }

        return skill with { Damage = skill.ChargeBase + (skill.ChargeStep * actor.SpendCharge()) };
    }

    /// <summary>Кого почти победили, того можно просто отпустить.</summary>
    private bool SetFree(Side side, Skill skill)
    {
        var target = Of(Other(side));
        if (skill.FreesBelow == 0 || side == Side.Enemy || target.Profile.Untouchable
            || target.WillPercent > skill.FreesBelow)
        {
            return false;
        }

        Add(BattleEventKind.Freed, Side.Enemy);
        Finish(BattleOutcome.Won);
        return true;
    }

    /// <summary>Меняет местами две кнопки. Одна из них всегда на виду: это удар или защита.</summary>
    private void SwapButtons()
    {
        Swap = null;
        var every = Enemy.Profile.MisprintsEvery;
        // Пропущенные ошибки занимают и те ходы, где подмены не было бы
        var isExtra = every > 0 && ((_turn - 1) / every) < Enemy.Profile.ExtraMisprints;
        if (every == 0 || _turn <= _calmUntil || (_turn % every != 0 && !isExtra))
        {
            return;
        }

        PlayerAction[] simple = [new(ActionKind.Strike), new(ActionKind.Guard)];
        var first = simple.Where(CanAct).ToArray();
        if (first.Length == 0)
        {
            return;
        }

        var one = first[_random.Next(first.Length)];
        // Приём, который сначала спрашивает, что отдать или выбрать, за чужой кнопкой спросить не сможет
        var others = simple.Concat(Player.Profile.Skills
                .Where(id => !_skills[id].NeedsPick && !_skills[id].LosesBook)
                .Select(id => new PlayerAction(ActionKind.Skill, id)))
            .Where(a => a != one && CanAct(a))
            .ToArray();
        if (others.Length > 0)
        {
            Swap = (one, others[_random.Next(others.Length)]);
        }
    }

    private void SeeClearly() => _calmUntil = _turn + CalmTurns;

    /// <summary>Противник решает, жульничать ли, и чем-нибудь себя выдаёт. Два раза подряд он не рискует.</summary>
    private void PlotCheat()
    {
        if (Enemy.Profile.CheatPercent == 0)
        {
            return;
        }

        var isBold = _turn - _cheatedAt > 1 && _turn > 1 && EnemyIntent is not (LostHabit or WaitHabit)
            && _random.Next(100) < Enemy.Profile.CheatPercent;
        _cheatedAt = isBold ? _turn : _cheatedAt;
        // Красть нечего — остаётся лишний ход
        Cheat = !isBold ? Cheat.None
            : Player.Resource > 0 && _random.Next(2) == 0 ? Cheat.Steal
            : Cheat.ExtraMove;
        var signs = isBold ? Enemy.Profile.CheatSigns : Enemy.Profile.IdleSigns;
        Sign = signs[_random.Next(signs.Count)];
        IsCheatHinted = isBold && _hintsLeft > 0;
        _hintsLeft -= IsCheatHinted ? 1 : 0;
    }

    /// <summary>Поймали вовремя — украденное вернулось, и он пропускает ход. Ошиблись — он обижен.</summary>
    private void Catch()
    {
        if (Cheat == Cheat.None)
        {
            Enemy.Anger(Enemy.Profile.WrongedAnger);
            Add(BattleEventKind.CatchFailed, Side.Enemy, Enemy.Profile.WrongedAnger);
            return;
        }

        Add(BattleEventKind.Caught, Side.Enemy, _stolen);
        Enemy.Gain(-_stolen);
        Player.Gain(_stolen);
        _stolen = 0;
        Cheat = Cheat.None;
        (EnemyIntent, _claim) = (LostHabit, null);
    }

    /// <summary>То, что задумано, случается после обычного хода противника.</summary>
    private void PlayCheat()
    {
        if (Cheat == Cheat.None || Player.Will <= 0 || Enemy.Will <= 0 || EnemyIntent is LostHabit or WaitHabit)
        {
            return;
        }

        if (Cheat == Cheat.ExtraMove)
        {
            Add(BattleEventKind.ExtraAction, Side.Enemy);
            Strike(Side.Enemy);
            return;
        }

        var taken = Math.Min(Enemy.Profile.CheatSteals, Player.Resource);
        if (taken == 0)
        {
            return;
        }

        Player.Gain(-taken);
        Enemy.Gain(taken);
        _stolen += taken;
        Add(BattleEventKind.Stolen, Side.Player, taken);
    }
}

namespace DoomedMasters.Core.Battle;

/// <summary>Правила, которые навязывает противник, и всё, что ломает сам порядок боя.</summary>
public sealed partial class Duel
{
    private int _mood;
    private int _moodTurns;
    private PlayerAction? _foreseen;
    private PlayerAction? _lastForeseen;
    private bool _isForeseen;
    private bool _hasAttacked;

    /// <summary>Правило, которое действует сейчас; null — бой обычный.</summary>
    public Mood? Mood => Enemy.Profile.Moods.Count > 0 ? Enemy.Profile.Moods[_mood] : null;

    /// <summary>Каким правило станет потом; null, если оно не сменится.</summary>
    public Mood? NextMood => Mood is { Turns: > 0 }
        ? Enemy.Profile.Moods[(_mood + 1) % Enemy.Profile.Moods.Count]
        : null;

    /// <summary>Сколько ходов игрока правило ещё продержится, считая этот; 0 — весь бой.</summary>
    public int MoodTurnsLeft => _moodTurns;

    /// <summary>Что игрок сделает в этот ход, по мнению противника; null — он ничего не пишет.</summary>
    public PlayerAction? Foreseen => _foreseen;

    private void TurnMood()
    {
        if (Mood is not { Turns: > 0 } || --_moodTurns > 0)
        {
            return;
        }

        _mood = (_mood + 1) % Enemy.Profile.Moods.Count;
        _moodTurns = Mood.Turns;
        Add(BattleEventKind.MoodChanged, Side.Enemy);
    }

    /// <summary>Противник ждёт самого выгодного хода, но одного и того же дважды подряд не пишет.</summary>
    private void Foresee()
    {
        if (Enemy.Profile.ForeseenDamage == 0)
        {
            return;
        }

        var skills = Player.Profile.Skills
            .Select(id => _skills[id])
            .OrderByDescending(s => s.IsAttack)
            .ThenByDescending(s => s.Cost)
            .Select(s => new PlayerAction(ActionKind.Skill, s.Id));
        var guard = new PlayerAction(ActionKind.Guard);
        PlayerAction[] expected =
        [
            .. _skills.ContainsKey(EnemyIntent) ? [guard] : Array.Empty<PlayerAction>(),
            .. skills, new(ActionKind.Strike), guard,
        ];
        _foreseen = expected.FirstOrDefault(a => a != _lastForeseen && CanAct(a));
        _lastForeseen = _foreseen;
    }

    /// <summary>Сделал как написано — получи сдачи. Поступил иначе — противник теряет уверенность.</summary>
    private void AnswerForeseen()
    {
        if (_foreseen is null || Phase == BattlePhase.Over || Enemy.Will <= 0)
        {
            return;
        }

        // Написан только первый шаг хода: что игрок сделает следом, противник не знает
        _foreseen = null;
        if (_isForeseen)
        {
            _isForeseen = false;
            Player.Hurt(Enemy.Profile.ForeseenDamage);
            Add(BattleEventKind.Foreseen, Side.Player, Enemy.Profile.ForeseenDamage);
            return;
        }

        Enemy.LoseConviction();
        Add(BattleEventKind.Surprised, Side.Enemy);
    }

    /// <summary>Собственная атака ранит того, кого заразили смехом.</summary>
    private void Recoil(Side side)
    {
        var actor = Of(side);
        var amount = actor.Effects.RecoilTurns > 0 ? actor.Effects.RecoilDamage : 0;
        amount += side == Side.Player ? Mood?.Recoil ?? 0 : 0;
        // Победный удар не должен стоить победы
        if (amount == 0 || actor.Will <= 0 || Of(Other(side)).Will <= 0)
        {
            return;
        }

        actor.Hurt(amount);
        Add(BattleEventKind.Recoiled, side, amount);
    }

    private void SufferIdleness(Side side, bool attacked)
    {
        var effects = Of(side).Effects;
        if (attacked || effects.IdleTurns == 0)
        {
            return;
        }

        Of(side).Hurt(effects.IdleDamage);
        Add(BattleEventKind.Idled, side, effects.IdleDamage);
    }

    /// <summary>Двойник забирает часть удара и отдаёт её тому, кто бил.</summary>
    private int Share(Side side, int damage)
    {
        var effects = Of(side).Effects;
        var shared = effects.ShareTurns > 0 ? damage * effects.SharePercent / 100 : 0;
        if (shared > 0)
        {
            Of(Other(side)).Hurt(shared);
            Add(BattleEventKind.Shared, Other(side), shared);
        }

        return shared;
    }

    /// <summary>Закрыться и лечиться, пока ничего другого не делаешь.</summary>
    private void ShutIn(Side side, Skill skill)
    {
        var actor = Of(side);
        actor.Guarding |= skill.Guards;
        if (skill.VigilTurns > 0)
        {
            // Отсчёт идёт с начала следующего хода, поэтому текущий прибавляем
            actor.Effects = actor.Effects with
            {
                VigilTurns = skill.VigilTurns + 1,
                VigilHeal = skill.VigilHeal,
            };
        }
    }

    private void KeepVigil(Side side)
    {
        if (Of(side).Effects.VigilTurns > 0)
        {
            Restore(side, Of(side).Effects.VigilHeal);
        }
    }

    /// <summary>Приёмы Андреева, которые ломают противника: его смех, молчание, волю и намерения.</summary>
    private void Unsettle(Side side, Skill skill)
    {
        var target = Of(Other(side));
        // Отсчёт идёт с начала хода противника, поэтому к одним срокам ход прибавлен, а запрет
        // приёмов проверяют раньше, когда противник выбирает следующий ход
        target.Effects = target.Effects.Merge(new Effects
        {
            RecoilTurns = skill.RecoilTurns > 0 ? skill.RecoilTurns + 1 : 0,
            RecoilDamage = skill.RecoilDamage,
            IdleTurns = skill.IdleTurns > 0 ? skill.IdleTurns + 1 : 0,
            IdleDamage = skill.IdleDamage,
            NoSkillTurns = skill.FoeNoSkillTurns,
            FadeStep = skill.FadeStep,
            FadeLimit = skill.FadeLimit,
        });
        DropWill(side, skill.DropsWillTo);
        CutMaxWill(Other(side), skill.CutsMaxWill);
        if (skill.Scatters && side == Side.Player)
        {
            Scatter();
        }
    }

    private void DropWill(Side side, int percent)
    {
        if (percent == 0)
        {
            return;
        }

        foreach (var each in new[] { Other(side), side })
        {
            var fighter = Of(each);
            var lost = fighter.Will - fighter.WillAfterDrop(percent);
            if (lost == 0)
            {
                continue;
            }

            fighter.Hurt(lost);
            Add(BattleEventKind.WillDropped, each, lost);
        }
    }

    private void CutMaxWill(Side side, int amount)
    {
        if (amount == 0)
        {
            return;
        }

        var target = Of(side);
        if (target.Guarding)
        {
            // Взгляд тяжелеет, пока смотришь, и теряет силу, когда отводишь глаза
            Of(Other(side)).CalmDown();
            Add(BattleEventKind.LookedAway, side);
        }
        else if (target.Effects.UntouchedTurns > 0)
        {
            Add(BattleEventKind.Untouched, side);
        }
        else
        {
            Add(BattleEventKind.MaxWillCut, side, target.CutMaxWill(amount + Of(Other(side)).Grown));
        }
    }

    /// <summary>Противник делает не то, что готовил. Кто умеет только одно, тот растерянно закрывается.</summary>
    private void Scatter()
    {
        if (EnemyIntent is LostHabit or WaitHabit)
        {
            return;
        }

        var others = Enemy.Profile.Habits.Keys
            .Where(h => h != EnemyIntent && IsPossible(h, false))
            .ToArray();
        EnemyIntent = others.Length > 0 ? others[_random.Next(others.Length)] : GuardHabit;
        _claim = null;
        Add(BattleEventKind.Scattered, Side.Enemy);
    }

    /// <summary>
    /// Затянувшийся бой выматывает обоих, с каждым ходом сильнее: переждать противника за лечением
    /// и защитой нельзя. Возвращает false, если бой кончился.
    /// </summary>
    private bool Tire()
    {
        var toll = (_turn - TirelessTurns) * TollPerTurn;
        if (toll <= 0 || Enemy.Profile.Untouchable || Enemy.Profile.EnduresFor > 0)
        {
            return true;
        }

        foreach (var side in new[] { Side.Enemy, Side.Player })
        {
            Of(side).Hurt(toll);
            Add(BattleEventKind.Tired, side, toll);
        }

        return !CheckEnd();
    }

    /// <summary>Рядом горит свеча. Когда она догорит, волю теряют оба. Возвращает false, если бой кончился.</summary>
    private bool BurnCandle()
    {
        if (!Player.BurnCandle() || Enemy.Profile.Untouchable)
        {
            return true;
        }

        foreach (var side in new[] { Side.Enemy, Side.Player })
        {
            Of(side).Hurt(Player.Profile.CandleDamage);
            Add(BattleEventKind.CandleBurned, side, Player.Profile.CandleDamage);
        }

        return !CheckEnd();
    }
}

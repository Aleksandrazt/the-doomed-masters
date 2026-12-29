namespace DoomedMasters.Core.Battle;

/// <summary>Удары и приёмы: что они делают с обоими бойцами.</summary>
public sealed partial class Duel
{
    private void Strike(Side side)
    {
        var actor = Of(side);
        actor.Gain(1);
        Reveal(side);
        Add(BattleEventKind.Struck, side);
        var damage = Strengthen(actor, actor.Profile.StrikeDamage, AdviceBonus(side));
        var blows = actor.Frenzied ? 2 : 1;
        for (var i = 0; i < blows && actor.Will > 0 && Of(Other(side)).Will > 0; i++)
        {
            if (Hit(side, damage, Theme.None) is { Damage: > 0 } hit
                && actor.Profile.DrainPercent > 0 && actor.Will > 0)
            {
                Restore(side, hit.Damage * actor.Profile.DrainPercent / 100);
            }
        }

        StrikeAsDouble(side, damage, Theme.None);
        actor.AfterAttack();
        Recoil(side);
    }

    private void RaiseGuard(Side side)
    {
        Of(side).Gain(1);
        Of(side).Guarding = true;
        Of(side).BreakStreak();
        Add(BattleEventKind.GuardRaised, side);
        CloseWound(side);
        KeepVigil(side);
    }

    /// <summary>Хватает ли бойцу сил на приём и есть ли, что повторять.</summary>
    private bool CanUse(Side side, Skill skill) =>
        Of(side).CanUse(skill)
        && (skill.CopyPercent == 0 || Of(Other(side)).LastSkill is not null)
        && !(skill.IsAttack && Of(side).Effects.TruceTurns > 0)
        // Кто не действует, тому и диагноз ставить не по чему, разве что приём нужен для другого
        && !(skill is { DiagnosisPercent: > 0, Cleanses: false }
            && (side == Side.Enemy || EnemyIntent is LostHabit or WaitHabit))
        // Кто и так ничего не делает, тому и откладывать нечего
        && !(skill.Postpones && (side == Side.Enemy || EnemyIntent is LostHabit or WaitHabit))
        // Привычкой становится только атака, иначе противник застрял бы в защите навсегда
        && (!skill.RepeatsIntent || (IsAttack(EnemyIntent) && Enemy.Effects.Habit is null));

    private bool UseSkill(Side side, Skill skill)
    {
        var actor = Of(side);
        var paid = actor.Pay(skill);
        // У некоторых приёмов два лица: платят за один, а случается выбранный
        skill = skill.Choices.Count > 0 ? _skills[Picked(skill)] : skill;
        Add(BattleEventKind.SkillUsed, side, 0, skill.Id);
        DrinkPoison(side, paid);
        if (actor.Will <= 0 || MissesDive(side, skill) || Misfires(side, skill) || SetFree(side, skill))
        {
            return false;
        }

        if (side == Side.Player && Mood is { MutesFor: > 0 and var mute })
        {
            actor.Mute(skill, mute);
        }

        if (actor.Effects.SkillToll > 0)
        {
            ReportToll(side, actor.PayToll(actor.Effects.SkillToll));
        }

        skill = Unpack(side, skill);
        _isSoftened = false;
        var damage = skill.Damage + (skill.DamagePerResource * paid) + SpendWill(side, skill)
            + MemoryDamage(side, skill);
        SpendMemory(side, skill);
        var strength = Strengthen(actor, damage, actor.Voice(skill.Theme) + AdviceBonus(side));
        var hitWeakness = Perform(side, skill with { Damage = strength });
        _encore = side == Side.Player && skill.IsAttack ? skill with { Damage = strength } : _encore;
        // Ружьё на стене ещё не выстрел: усиление подождёт настоящего удара
        if (skill.IsAttack && (skill.HitsNow || actor.Effects.BoostHits == 0))
        {
            actor.AfterAttack();
            Recoil(side);
        }

        if (skill.CopyPercent == 0 || actor.Will <= 0 || Of(Other(side)).Will <= 0)
        {
            return hitWeakness;
        }

        var copy = _skills[Of(Other(side)).LastSkill!];
        Add(BattleEventKind.SkillUsed, side, 0, copy.Id);
        return Perform(side, copy with { Damage = copy.Damage * skill.CopyPercent / 100 })
            || hitWeakness;
    }

    private bool Perform(Side side, Skill skill)
    {
        _skillDisputes = skill.DisputesWith.Contains(Of(Other(side)).Profile.Id);
        var hitWeakness = Carry(side, skill);
        _skillDisputes = false;
        return hitWeakness;
    }

    private bool Carry(Side side, Skill skill)
    {
        var actor = Of(side);
        var (landed, hitWeakness, damage) = (skill.Damage == 0, false, 0);
        if (skill.BreaksGuard)
        {
            BreakGuard(Other(side));
        }

        var hits = skill.Damage > 0 ? Math.Max(1, skill.Hits + actor.Profile.ExtraHits) : 0;
        for (var i = 0; i < hits && Of(Other(side)).Will > 0 && actor.Will > 0; i++)
        {
            // У каждого чудовища из сна своя тема, поэтому каждое бьёт как первое
            var theme = skill.Dreams ? DreamThemes[i % DreamSize]
                : skill.HitThemes.Count > 0 ? skill.HitThemes[i % skill.HitThemes.Count] : skill.Theme;
            // Порыв распахивает того, кто закрылся
            var gust = i == hits - 1 && Of(Other(side)).Guarding ? skill.GuardedLastHit : 0;
            if (Hit(side, skill.Damage * (100 + gust) / 100, theme, i == 0 || skill.Dreams || skill.HitThemes.Count > 0, sure: skill.NeverMisses) is { } hit)
            {
                landed = true;
                hitWeakness |= hit.HitsWeakness;
                damage += hit.Damage;
                TakeShare(side, skill.GainsPerHit);
            }
        }

        if (landed)
        {
            StrikeAsDouble(side, skill.Damage * hits, skill.Theme);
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
        if (target.Profile.Untouchable || target.Effects.CircleTurns > 0 || target.Effects.Steadfast)
        {
            Shrug(Other(side), skill);
            return;
        }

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
            var before = target.Will;
            Restore(Other(side), skill.HealFoe);
            actor.Lend(Math.Max(0, target.Will - before));
        }

        if (skill.Lulls)
        {
            Lull(Other(side));
        }

        if (skill.FoeNoHealingTurns > 0 || skill.SilentTurns > 0)
        {
            Hush(Other(side), skill);
        }

        if (skill.Daze != Daze.None)
        {
            Confuse(Other(side), skill.Daze);
        }

        if (skill.WeakTurns > 0)
        {
            // Отсчёт идёт с начала хода противника, поэтому один ход прибавляем
            target.Effects = target.Effects.Merge(new Effects { WeakTurns = skill.WeakTurns + 1 });
            Add(BattleEventKind.Weakened, Other(side));
        }

        if (skill.ErasesEffects)
        {
            (actor.Effects, target.Effects) = (Effects.Empty, Effects.Empty);
            Add(BattleEventKind.EffectsErased, side);
        }

        Diagnose(side, skill);
        PassHarm(side, skill);
        Unsettle(side, skill);
        Haunt(side, skill);
        Enchant(side, skill);
        TakeResource(side, skill);
        RethinkIntent(side);
        if (skill.SharesWill > 0)
        {
            ShareWill(skill.SharesWill);
        }

        if (skill.Postpones && side == Side.Player)
        {
            PutOff(skill);
        }

        if (skill.Cradles && side == Side.Player)
        {
            _cradledAt = _turn;
            Add(BattleEventKind.Cradled, Side.Player);
        }
    }

    /// <summary>Приём, который цепляет противника, на этого не подействовал.</summary>
    private void Shrug(Side side, Skill skill)
    {
        if (skill.PassesEffects || skill.SwarmTurns > 0 || skill.Daze != Daze.None
            || skill.WeakTurns > 0 || skill.Steals > 0 || skill.EmptiesFoe
            || skill.FoeNoHealingTurns > 0 || skill.SilentTurns > 0 || skill.RecoilTurns > 0
            || skill.IdleTurns > 0 || skill.FoeNoSkillTurns > 0 || skill.FadeStep > 0
            || skill.CutsMaxWill > 0 || skill.DropsWillTo > 0 || skill.Scatters
            || skill.WoundDamage > 0 || skill.LockTurns > 0 || skill.TakesSkills > 0
            || skill.PoisonTurns > 0 || skill.Blunts || skill.PassesHarm
            || skill.SharesWill > 0 || skill.Postpones || skill.Cradles || skill.DiagnosisPercent > 0)
        {
            Add(BattleEventKind.Unshaken, side);
        }
    }

    private void TakeResource(Side side, Skill skill)
    {
        var (actor, target) = (Of(side), Of(Other(side)));
        var taken = skill.EmptiesFoe ? target.Resource : Math.Min(skill.Steals, target.Resource);
        if (taken <= 0)
        {
            return;
        }

        target.Gain(-taken);
        if (!skill.EmptiesFoe)
        {
            actor.Gain(taken);
        }

        Add(BattleEventKind.Stolen, Other(side), taken);
    }

    /// <summary>Противник не сможет сделать задуманное, если на это больше нет сил или права.</summary>
    private void RethinkIntent(Side side)
    {
        if (side == Side.Enemy || EnemyIntent == LostHabit || Enemy.Profile.EchoPercent > 0)
        {
            return;
        }

        if (Enemy.Effects.GuardOnlyTurns > 0)
        {
            EnemyIntent = GuardHabit;
        }
        else if (_skills.TryGetValue(EnemyIntent, out var planned) && !CanUse(Side.Enemy, planned))
        {
            EnemyIntent = LastResort;
        }
    }

    private void KeepSelf(Side side, Skill skill, int damage)
    {
        var actor = Of(side);
        // Сначала снимаем дурное, иначе запрет лечения съест и само лечение
        if (skill.Cleanses)
        {
            actor.Effects = actor.Effects.Cleansed();
            Add(BattleEventKind.Cleansed, side);
        }

        var before = actor.Will;
        var heal = skill.HealsFully ? actor.MaxWill
            : actor.WillPercent < skill.NeedyBelow ? skill.NeedyHeal
            : skill.Heal;
        heal += skill.HealsByDamage ? damage : 0;
        heal += actor.LostLately * skill.RecallPercent / 100;
        heal += (actor.MaxWill - actor.Will) * skill.MissingHealPercent / 100;
        heal += skill.RecallTurns > 0 ? actor.LostOver(skill.RecallTurns) : 0;
        heal = heal * (100 + AdviceBonus(side)) / 100;
        if (heal > 0)
        {
            Restore(side, heal);
        }

        var healed = Math.Max(0, actor.Will - before);
        if (skill.WillToll > 0 && actor.Will > 0)
        {
            ReportToll(side, actor.PayToll(actor.TollOf(skill)));
        }

        if (skill.CleansesOne && actor.Effects.WithoutWorst() is var lighter && lighter != actor.Effects)
        {
            actor.Effects = lighter;
            Add(BattleEventKind.Cleansed, side);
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
            PuppetTurns = skill.PuppetTurns > 0 ? skill.PuppetTurns + 1 : 0,
            PuppetDamage = skill.PuppetDamage,
            WeakTurns = skill.OwnWeakTurns,
            DodgeHits = skill.DodgeHits,
            CircleTurns = skill.CircleTurns,
            RegenBreaksAt = skill.RegenBreaksAt,
            NoHealing = skill.NoHealing,
            SkillToll = skill.SkillToll,
            ReviveResource = skill.ReviveResource,
            Armor = Armor.For(skill.ArmorPercent, skill.ArmorTurns),
            MirrorTurns = skill.MirrorTurns,
            MirrorPercent = skill.MirrorPercent,
            DeferTurns = skill.DeferTurns,
            TruceTurns = skill.TruceTurns,
            UntouchedTurns = Math.Max(skill.UntouchedTurns, skill.UnnoticedTurns),
            Unnoticed = skill.UnnoticedTurns > 0,
            UnsteadyPercent = skill.UnsteadyPercent,
            DrainDamage = skill.DrainDamage,
            NoHealingTurns = skill.NoHealingTurns > 0 ? skill.NoHealingTurns + 1 : 0,
            BoostHits = skill.BoostHits,
            BoostPercent = skill.BoostPercent,
            BoostTires = skill.BoostTires,
            SoloPercent = skill.SoloPercent,
            SoloBook = skill.SoloPercent > 0 ? skill.Book : null,
            AllyTurns = skill.AllyTurns,
            AllyDamage = skill.AllyDamage,
            AllyToll = skill.AllyToll,
            UndyingTurns = skill.UndyingTurns,
            NoSkills = skill.NoSkills,
            ShareTurns = skill.ShareTurns,
            SharePercent = skill.SharePercent,
            FreeSkillTurns = skill.FreeSkillTurns,
            StrikeOnlyTurns = skill.StrikeOnlyTurns,
            Steadfast = skill.Steadfast,
        });
        ShutIn(side, skill);
        KeepStage(side, skill);
        KeepVoice(side, skill);
        KeepExile(side, skill);
        KeepSleep(side, skill, healed);
        KeepInk(side, skill);
        actor.LosesNextTurn |= skill.LosesNextTurn;
        actor.Gain(skill.Gives);
        if (skill.LaterTurns > 0)
        {
            var taken = skill.LaterTakesBack ? actor.TakeLent() : 0;
            actor.Await(new Later(skill.Id, skill.LaterTurns, skill.LaterDamage + taken, skill.LaterHeal,
                skill.LaterBackfires, skill.Theme, skill.LaterBreaksOnHeal,
                SpoiledByAttack: skill.LaterSpoils));
        }

        if (skill.ReflectPercent > 0 || skill.MirrorTurns > 0)
        {
            Add(BattleEventKind.ReflectRaised, side);
        }

        if (side == Side.Player)
        {
            BendTime(skill);
        }
    }

    /// <summary>То, что было в пути, приходит. Возвращает false, если бой прервался.</summary>
    private bool MeetPending(Side side)
    {
        // Пока никто никого не бьёт, удары в пути тоже ждут
        if (Of(side).Effects.TruceTurns > 0)
        {
            return true;
        }

        foreach (var later in Of(side).TakeDue())
        {
            Add(BattleEventKind.LaterCame, side, 0, later.SkillId);
            if (later.Casts)
            {
                Deliver(side, _skills[later.SkillId]);
            }

            if (later.Heal > 0)
            {
                Restore(side, later.Heal);
            }

            if (later.Damage > 0)
            {
                Land(side, later);
            }

            if (CheckEnd())
            {
                return false;
            }
        }

        return true;
    }

    private void Land(Side side, Later later)
    {
        var skill = _skills[later.SkillId];
        var endured = Math.Min(skill.LaterReturnsLimit, Of(side).LostOver(skill.LaterTurns));
        later = later with { Damage = later.Damage + endured };
        if (!later.Backfires || !Of(Other(side)).Guarding)
        {
            _skillDisputes = skill.DisputesWith.Contains(Of(Other(side)).Profile.Id);
            Hit(side, later.Damage, later.Theme, steady: true);
            _skillDisputes = false;
            return;
        }

        // Закрытому противнику досталась бы половина, её и получает хозяин
        var returned = later.Damage / 2;
        Of(side).Hurt(returned);
        Add(BattleEventKind.Backfired, side, returned);
    }

    /// <summary>За игрока дерутся вещи, сам он в этот ход ничего не решает.</summary>
    private void FightWithPuppets()
    {
        Add(BattleEventKind.PuppetsFought, Side.Player);
        Hit(Side.Player, Player.Effects.PuppetDamage, Theme.None);
        Recoil(Side.Player);
        if (CheckEnd())
        {
            return;
        }

        Player.Recover();
        TakeEnemyTurn();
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
        if (fighter.Effects.CannotHeal || fighter.Effects.StillTurns > 0)
        {
            Add(BattleEventKind.HealingBlocked, side);
        }
        else if (fighter.Effects.HealingWounds)
        {
            fighter.Hurt(amount);
            Add(BattleEventKind.HealingHurt, side, amount);
        }
        else if (fighter.Heal(amount) is > 0 and var healed)
        {
            Add(BattleEventKind.Healed, side, healed);
            foreach (var lost in fighter.LoseFragile())
            {
                Add(BattleEventKind.LaterLost, side, 0, lost.SkillId);
            }
        }
    }

    private bool IsAttack(PlayerAction action) => action.Kind == ActionKind.Strike
        || (action.SkillId is { } id && Attacks(_skills[id], action.Pick));

    private bool IsAttack(string habit) =>
        habit == StrikeHabit || (_skills.TryGetValue(habit, out var skill) && skill.IsAttack);

    /// <summary>Один удар. Возвращает null, если он прошёл мимо или вернулся к нападавшему.</summary>
    /// <param name="side">Кто бьёт.</param>
    /// <param name="damage">С какой силой.</param>
    /// <param name="theme">Тема удара.</param>
    /// <param name="first">Первый ли это удар приёма: только он задевает убеждённость.</param>
    /// <param name="sure">Промахнуться нельзя.</param>
    /// <param name="steady">Удар нанесён раньше, и нетвёрдая рука ему уже не помешает.</param>
    private Hit? Hit(
        Side side, int damage, Theme theme, bool first = true, bool sure = false, bool steady = false)
    {
        var (actor, target) = (Of(side), Of(Other(side)));
        if (actor.Effects.Blunted && !steady)
        {
            Add(BattleEventKind.HandStayed, side);
            return null;
        }

        if ((!steady && Falters(actor) && !sure) || (!sure && Misses(actor, target)))
        {
            Add(BattleEventKind.Missed, side);
            return null;
        }

        if (target.Profile.Untouchable || target.Effects.UntouchedTurns > 0 || target.Effects.StillTurns > 0
            || (side == Side.Player && Flight == Flight.Air))
        {
            Add(BattleEventKind.Untouched, Other(side));
            return default(Hit);
        }

        damage = actor.PowerOf(actor.Effects.WeakTurns > 0 ? damage / 2 : damage)
            * (100 - actor.Effects.FadePercent) / 100;
        damage = damage * (100 + PaceBonus) / 100 * AnswerToRepeat(side, first);
        if (side == Side.Enemy)
        {
            damage = damage * (100 + WoundBonus) / 100;
            damage = _isDiagnosed ? damage * (100 - Enemy.Effects.Diagnosis!.Percent) / 100 : damage;
        }

        damage = _isForeseen && side == Side.Player ? damage / 2 : damage;
        if (target.Effects.MirrorTurns > 0)
        {
            var mirrored = damage * target.Effects.MirrorPercent / 100;
            actor.Hurt(mirrored);
            Add(BattleEventKind.Reflected, side, mirrored);
            return null;
        }

        if (target.Reflecting)
        {
            var reflected = damage * target.Effects.ReflectPercent / 100;
            target.Effects = target.Effects with { ReflectPercent = 0 };
            actor.Hurt(reflected);
            Add(BattleEventKind.Reflected, side, reflected);
            return null;
        }

        var hit = DamageRule.Resolve(
            damage, theme, actor.Profile, target.Profile,
            target.Guarding || target.Effects.CircleTurns > 0, _skillDisputes);
        hit = hit with { Damage = hit.Damage * (100 - (target.Effects.Armor?.Percent ?? 0)) / 100 };
        hit = hit with { Damage = Soften(Other(side), hit.Damage) };
        // По бумагам удар всегда один и тот же, и стекло о нём не знает
        hit = hit with
        {
            Damage = target.Effects.PaperTurns > 0 && hit.Damage > 0
                ? target.Effects.PaperDamage
                : BreakGlass(Other(side), hit.Damage),
        };
        _isSoftened |= side == Side.Player && (hit.Resisted || target.Guarding || target.Effects.CircleTurns > 0);
        if (first)
        {
            AddHitDetails(hit, side);
        }

        hit = hit with { Damage = FillCoffers(Other(side), hit.Damage) };
        var returned = Returned(target, hit.Damage);
        hit = hit with { Damage = hit.Damage - returned };
        // Удар, который целиком ушёл в сундук, хозяина не касается
        if (hit.Damage > 0 || Of(Other(side)).Profile.Coffers == 0)
        {
            Suffer(Other(side), hit.Damage);
            HideWound(Other(side), hit.Damage);
        }

        actor.BestBlow = Math.Max(actor.BestBlow, hit.Damage);

        if (hit.HitsWeakness && side == Side.Player)
        {
            Unwrap(1);
        }

        GiveBack(side, returned);
        if (first)
        {
            ShakeConviction(hit, side, theme);
        }

        TearRegen(Other(side), hit.Damage);
        return hit;
    }

    /// <summary>Урон доходит сразу или копится, если боец отложил его на потом.</summary>
    private void Suffer(Side side, int damage)
    {
        var target = Of(side);
        var arrived = Absorb(side, damage);
        if (arrived == 0 && damage > 0)
        {
            return;
        }

        damage = arrived - Share(side, arrived);
        if (target.Effects.DeferTurns > 0)
        {
            target.Effects = target.Effects with
            {
                DeferredDamage = target.Effects.DeferredDamage + damage,
            };
            Add(BattleEventKind.Postponed, side, damage);
            return;
        }

        target.Hurt(damage);
        Add(BattleEventKind.Damaged, side, damage);
    }

    /// <summary>Мимо бьют те, кому отвели глаза, и те, кто дерётся вслепую.</summary>
    private bool Misses(Fighter actor, Fighter target)
    {
        if (target.Effects.DodgeHits > 0)
        {
            target.Effects = target.Effects with { DodgeHits = target.Effects.DodgeHits - 1 };
            return true;
        }

        if (target.SlipAway())
        {
            return true;
        }

        if (actor.SureHits > 0)
        {
            actor.SureHits--;
            return false;
        }

        if (actor.MissPercent == 0 || _random.Next(100) >= actor.MissPercent)
        {
            return false;
        }

        actor.AimBetter();
        return true;
    }

    /// <summary>Сильный удар срывает шинель, и лечение обрывается.</summary>
    private void TearRegen(Side side, int damage)
    {
        var target = Of(side);
        if (target.Effects is { RegenTurns: > 0, RegenBreaksAt: > 0 and var limit } && damage >= limit)
        {
            target.Effects = target.Effects with
            {
                RegenTurns = 0,
                RegenAmount = 0,
                RegenBreaksAt = 0,
            };
            Add(BattleEventKind.RegenTorn, side);
        }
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
        else if (target.Guarding && side == Side.Enemy
            && (theme != Theme.None || target.UseNonResistance()))
        {
            // Выдержанный приём подтачивает уверенность нападавшего: защита ведёт к победе
            Add(BattleEventKind.GuardHeld, Other(side));
            if (actor.Profile.Conviction > 0)
            {
                actor.LoseConviction();
                Add(BattleEventKind.ConvictionLost, side);
            }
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
}

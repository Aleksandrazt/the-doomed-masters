namespace DoomedMasters.Core.Battle;

/// <summary>Удары и приёмы: что они делают с обоими бойцами.</summary>
public sealed partial class Duel
{
    private void Strike(Side side)
    {
        var actor = Of(side);
        actor.Gain(1);
        Add(BattleEventKind.Struck, side);
        if (Hit(side, actor.Profile.StrikeDamage, Theme.None) is { Damage: > 0 } hit
            && actor.Profile.DrainPercent > 0 && actor.Will > 0)
        {
            Restore(side, hit.Damage * actor.Profile.DrainPercent / 100);
        }
    }

    private void RaiseGuard(Side side)
    {
        Of(side).Gain(1);
        Of(side).Guarding = true;
        Add(BattleEventKind.GuardRaised, side);
    }

    /// <summary>Хватает ли бойцу сил на приём и есть ли, что повторять.</summary>
    private bool CanUse(Side side, Skill skill) =>
        Of(side).CanUse(skill) && (skill.CopyPercent == 0 || Of(Other(side)).LastSkill is not null);

    private bool UseSkill(Side side, Skill skill)
    {
        var actor = Of(side);
        var paid = actor.Pay(skill);
        Add(BattleEventKind.SkillUsed, side, 0, skill.Id);
        if (actor.Effects.SkillToll > 0)
        {
            Add(BattleEventKind.TollPaid, side, actor.PayToll(actor.Effects.SkillToll));
        }

        var hitWeakness = Perform(side, skill with
        {
            Damage = skill.Damage + (skill.DamagePerResource * paid),
        });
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
        var actor = Of(side);
        var (landed, hitWeakness, damage) = (skill.Damage == 0, false, 0);
        var hits = skill.Damage > 0 ? Math.Max(1, skill.Hits + actor.Profile.ExtraHits) : 0;
        for (var i = 0; i < hits && Of(Other(side)).Will > 0 && actor.Will > 0; i++)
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
        if (target.Profile.Untouchable || target.Effects.CircleTurns > 0)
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
            Restore(Other(side), skill.HealFoe);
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

        TakeResource(side, skill);
        RethinkIntent(side);
    }

    /// <summary>Приём, который цепляет противника, на этого не подействовал.</summary>
    private void Shrug(Side side, Skill skill)
    {
        if (skill.PassesEffects || skill.SwarmTurns > 0 || skill.Daze != Daze.None
            || skill.WeakTurns > 0 || skill.Steals > 0 || skill.EmptiesFoe)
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
        if (side == Side.Enemy || EnemyIntent == LostHabit)
        {
            return;
        }

        if (Enemy.Effects.GuardOnlyTurns > 0)
        {
            EnemyIntent = GuardHabit;
        }
        else if (_skills.TryGetValue(EnemyIntent, out var planned) && !CanUse(Side.Enemy, planned))
        {
            EnemyIntent = Enemy.CanStrike ? StrikeHabit : GuardHabit;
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

        if (skill.Cleanses)
        {
            actor.Effects = actor.Effects.Cleansed();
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
            DodgeHits = skill.DodgeHits,
            CircleTurns = skill.CircleTurns,
            RegenBreaksAt = skill.RegenBreaksAt,
            NoHealing = skill.NoHealing,
            SkillToll = skill.SkillToll,
        });
        actor.LosesNextTurn |= skill.LosesNextTurn;
        if (skill.LaterTurns > 0)
        {
            actor.Await(new Later(skill.Id, skill.LaterTurns, skill.LaterDamage, skill.LaterHeal,
                skill.LaterBackfires, skill.Theme));
        }

        if (skill.ReflectPercent > 0)
        {
            Add(BattleEventKind.ReflectRaised, side);
        }
    }

    /// <summary>То, что было в пути, приходит. Возвращает false, если бой прервался.</summary>
    private bool MeetPending(Side side)
    {
        foreach (var later in Of(side).TakeDue())
        {
            Add(BattleEventKind.LaterCame, side, 0, later.SkillId);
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
        if (!later.Backfires || !Of(Other(side)).Guarding)
        {
            Hit(side, later.Damage, later.Theme);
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
        if (fighter.Effects.NoHealing)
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
        }
    }

    private bool IsAttack(string habit) =>
        habit == StrikeHabit || (_skills.TryGetValue(habit, out var skill) && skill.IsAttack);

    /// <summary>Один удар. Возвращает null, если он прошёл мимо или вернулся к нападавшему.</summary>
    private Hit? Hit(Side side, int damage, Theme theme, bool first = true)
    {
        var (actor, target) = (Of(side), Of(Other(side)));
        if (Misses(actor, target))
        {
            Add(BattleEventKind.Missed, side);
            return null;
        }

        if (target.Profile.Untouchable)
        {
            Add(BattleEventKind.Untouched, Other(side));
            return default(Hit);
        }

        damage = actor.Effects.WeakTurns > 0 ? damage / 2 : damage;
        if (target.Reflecting)
        {
            var returned = damage * target.Effects.ReflectPercent / 100;
            target.Effects = target.Effects with { ReflectPercent = 0 };
            actor.Hurt(returned);
            Add(BattleEventKind.Reflected, side, returned);
            return null;
        }

        var hit = DamageRule.Resolve(
            damage, theme, actor.Profile, target.Profile,
            target.Guarding || target.Effects.CircleTurns > 0);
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

        TearRegen(Other(side), hit.Damage);
        return hit;
    }

    /// <summary>Мимо бьют те, кому отвели глаза, и те, кто дерётся вслепую.</summary>
    private bool Misses(Fighter actor, Fighter target)
    {
        if (target.Effects.DodgeHits > 0)
        {
            target.Effects = target.Effects with { DodgeHits = target.Effects.DodgeHits - 1 };
            return true;
        }

        if (actor.SureHits > 0)
        {
            actor.SureHits--;
            return false;
        }

        return actor.Profile.MissPercent > 0 && _random.Next(100) < actor.Profile.MissPercent;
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
        else if (target.Guarding && theme != Theme.None && side == Side.Enemy)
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

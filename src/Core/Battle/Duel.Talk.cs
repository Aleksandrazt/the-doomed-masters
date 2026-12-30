namespace DoomedMasters.Core.Battle;

/// <summary>Бой, который не решить силой, и всё, что меняет саму силу: натиск, сон, второй рядом.</summary>
public sealed partial class Duel
{
    /// <summary>Сколько ещё раз нужно заговорить; 0 — разговора в этом бою нет.</summary>
    public int TalksLeft { get; private set; }

    /// <summary>Сколько ударов осталось до того, как говорить станет поздно.</summary>
    public int BlowsLeft { get; private set; }

    private void Talk()
    {
        Add(BattleEventKind.TalkTried, Side.Player);
        if (_skills.TryGetValue(EnemyIntent, out var shout) && shout.DrownsTalk)
        {
            Add(BattleEventKind.TalkDrowned, Side.Enemy, TalksLeft);
            return;
        }

        TalksLeft--;
        Add(BattleEventKind.TalkHeard, Side.Enemy, TalksLeft);
        if (TalksLeft == 0)
        {
            Finish(BattleOutcome.Talked);
        }
    }

    /// <summary>Удар начинает разговор заново. Возвращает true, если говорить больше не с кем.</summary>
    private bool BreakTalk(PlayerAction action)
    {
        if (Enemy.Profile.Talks == 0 || !IsAttack(action))
        {
            return false;
        }

        TalksLeft = Enemy.Profile.Talks;
        BlowsLeft--;
        Add(BattleEventKind.TalkBroken, Side.Enemy, BlowsLeft);
        if (BlowsLeft > 0)
        {
            return false;
        }

        Finish(BattleOutcome.Alike);
        return true;
    }

    private static int Strengthen(Fighter actor, int damage, int voice = 0) =>
        (int)Math.Round(damage * (100 + actor.Bonus + voice) / 100.0, MidpointRounding.AwayFromZero);

    /// <summary>Платит волей за удар и отвечает, сколько урона это прибавило.</summary>
    private int SpendWill(Side side, Skill skill)
    {
        if (skill.SpendsWill == 0)
        {
            return 0;
        }

        var spent = Of(side).SpendWill(skill.SpendsWill);
        ReportToll(side, spent);
        return spent * skill.SpentAsDamage / 100;
    }

    /// <summary>Последнюю волю не отнимают, поэтому плата бывает нулевой: о ней молчим.</summary>
    private void ReportToll(Side side, int paid)
    {
        if (paid > 0)
        {
            Add(BattleEventKind.TollPaid, side, paid);
        }
    }

    private void BreakGuard(Side side)
    {
        var target = Of(side);
        if (target.Profile.Untouchable
            || (!target.Guarding && target.Effects is { Armor: null, CircleTurns: 0, Absorb: 0 }))
        {
            return;
        }

        target.Guarding = false;
        target.Effects = target.Effects with { Armor = null, CircleTurns = 0, Absorb = 0 };
        Add(BattleEventKind.GuardBroken, side);
    }

    /// <summary>Доля за попавший удар: у кого есть запас, у того она и берётся.</summary>
    private void TakeShare(Side side, int amount)
    {
        if (amount == 0)
        {
            return;
        }

        var target = Of(Other(side));
        var taken = target.Profile.Untouchable ? 0 : Math.Min(amount, target.Resource);
        target.Gain(-taken);
        Of(side).Gain(amount);
        if (taken > 0)
        {
            Add(BattleEventKind.Stolen, Other(side), taken);
        }
    }

    private void Lull(Side side)
    {
        var target = Of(side);
        if (!target.Drowse())
        {
            Add(BattleEventKind.Drowsed, side, target.Drowsiness);
            return;
        }

        Add(BattleEventKind.FellAsleep, side);
        if (side == Side.Enemy)
        {
            (EnemyIntent, _claim) = (LostHabit, null);
            return;
        }

        target.LosesNextTurn = true;
    }

    /// <summary>Не даёт противнику лечиться или действовать.</summary>
    private void Hush(Side side, Skill skill)
    {
        // Отсчёт идёт с начала хода противника, поэтому один ход прибавляем
        var target = Of(side);
        target.Effects = target.Effects.Merge(new Effects
        {
            NoHealingTurns = skill.FoeNoHealingTurns > 0 ? skill.FoeNoHealingTurns + 1 : 0,
            SilentTurns = skill.SilentTurns > 0 ? skill.SilentTurns + 1 : 0,
            RegenTurns = skill.SleepHeal > 0 ? skill.SilentTurns : 0,
            RegenAmount = skill.SleepHeal,
        });
        if (skill.SilentTurns == 0)
        {
            return;
        }

        Add(BattleEventKind.Silenced, side);
        if (side == Side.Enemy)
        {
            (EnemyIntent, _claim) = (LostHabit, null);
        }
    }

    /// <summary>Второй бьёт сразу после игрока. Возвращает false, если бой прервался.</summary>
    private bool FightAlongside()
    {
        if (Player.Effects.AllyTurns == 0)
        {
            return true;
        }

        Add(BattleEventKind.AllyStruck, Side.Player);
        Hit(Side.Player, Player.Effects.AllyDamage, Theme.None);
        ReportToll(Side.Player, Player.SpendWill(Player.Effects.AllyToll));
        return !CheckEnd() && !OfferLastWord();
    }
}

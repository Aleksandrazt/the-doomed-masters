namespace DoomedMasters.Core.Battle;

/// <summary>Приёмы Лермонтова и его противники: случай, расстояние, молния и удары, которые возвращаются.</summary>
public sealed partial class Duel
{
    // Что противник сделает дальше, если игрок это увидел
    private readonly Queue<string> _ahead = [];
    private int _steps;

    /// <summary>Сколько шагов осталось между бойцами; 0 — расстояние в этом бою не важно.</summary>
    public int PacesLeft => Enemy.Profile.Paces > 0 ? Enemy.Profile.Paces - _steps : 0;

    /// <summary>На сколько процентов сильнее все удары оттого, что бойцы сошлись.</summary>
    public int PaceBonus => _steps * Enemy.Profile.PacePercent;

    /// <summary>Повторит ли игрок одно и то же лишний раз, если сделает это снова.</summary>
    public bool RepeatIsWatched =>
        Enemy.Profile.PunishesRepeat > 0 && Player.Repeats + 2 >= Enemy.Profile.PunishesRepeat;

    /// <summary>Ходы противника после ближайшего, которые игрок видит заранее.</summary>
    public IReadOnlyList<string> Foretold => Player.Effects.ForesightTurns == 0 ? []
        : FollowsScript ? [.. Enumerable.Range(1, Player.Effects.ForesightTurns - 1).Select(PeekScript)]
        : [.. _ahead.Take(Player.Effects.ForesightTurns - 1)];

    private bool AnswersGuard =>
        Player.Guarding && Enemy.Profile.GuardAnswer is { } answer && IsPossible(answer, false);

    private string PeekScript(int step)
    {
        if (Enemy.Profile.Faces.Count == 0)
        {
            return Enemy.Profile.Pattern[(_step + step) % Enemy.Profile.Pattern.Count];
        }

        var index = Math.Min(_step + step, Enemy.Profile.Faces.Count - 1);
        var does = Enemy.Profile.Faces[index].Does;
        return does[(_step + step - index) % does.Count];
    }

    /// <summary>Берёт то, что игроку уже показали, а нового обещает ровно столько, сколько он видит.</summary>
    private string NextIntent(bool guardedLastTurn)
    {
        var intent = _ahead.TryDequeue(out var foretold) && IsPossible(foretold, guardedLastTurn)
            ? foretold
            : PickIntent(guardedLastTurn);
        // Отсчёт хода игрока ещё впереди, а ближайший ход показан отдельно
        while (_ahead.Count < Player.Effects.ForesightTurns - 2)
        {
            _ahead.Enqueue(ImagineNext(intent));
        }

        return intent;
    }

    /// <summary>Что противник выберет потом, если запас у него будет меняться только от его ходов.</summary>
    private string ImagineNext(string intent)
    {
        var (resource, last) = (Enemy.Resource, intent);
        foreach (var habit in _ahead.Prepend(intent))
        {
            resource = Math.Min(
                Fighter.MaxResource, resource - (_skills.TryGetValue(habit, out var spent) ? Enemy.CostOf(spent) : -1));
            last = habit;
        }

        return PickIntent(habit => habit switch
        {
            StrikeHabit or WaitHabit => true,
            GuardHabit => last != GuardHabit && resource < Fighter.MaxResource,
            _ => Enemy.CostOf(_skills[habit]) <= resource
                && !Enemy.IsGone(_skills[habit]) && !Enemy.HasSpent(_skills[habit]),
        });
    }

    /// <summary>Щелчок вместо выстрела. Кто видит судьбу наперёд, у того осечек не бывает.</summary>
    private bool Misfires(Side side, Skill skill)
    {
        var actor = Of(side);
        if (skill.MisfirePercent == 0 || actor.Effects.ForesightTurns > 0
            || _random.Next(100) >= skill.MisfirePercent)
        {
            return false;
        }

        actor.Gain(skill.MisfireGives);
        Add(BattleEventKind.Misfired, side, skill.MisfireGives);
        return true;
    }

    /// <summary>Каждый ход на шаг ближе, пока не останется последний.</summary>
    private void StepCloser()
    {
        if (PacesLeft > 1)
        {
            _steps++;
            Add(BattleEventKind.StepTaken, Side.Enemy, PacesLeft);
        }
    }

    /// <summary>Во сколько раз сильнее ответ тому, кто слишком часто повторяется.</summary>
    private int AnswerToRepeat(Side side, bool first)
    {
        if (side == Side.Player || Enemy.Profile.PunishesRepeat == 0
            || Player.Repeats + 1 < Enemy.Profile.PunishesRepeat)
        {
            return 1;
        }

        if (first)
        {
            Add(BattleEventKind.RepeatPunished, Side.Player);
        }

        return 2;
    }

    private static int Returned(Fighter target, int damage) =>
        target.Profile.ReturnsOver > 0 && damage > target.Profile.ReturnsOver
            ? damage * target.Profile.ReturnPercent / 100
            : 0;

    /// <summary>Сильный удар возвращается к тому, кто бил. Победный удар победы не стоит.</summary>
    private void GiveBack(Side side, int amount)
    {
        if (amount > 0 && Of(Other(side)).Will > 0)
        {
            Of(side).Hurt(amount);
            Add(BattleEventKind.Reflected, side, amount);
        }
    }

    /// <summary>Дни кончились, и сил осталось на донышке.</summary>
    private void BurnOut(Side side, Effects effects)
    {
        var fighter = Of(side);
        if (effects.BurnTurns == 1 && fighter.Will > 1)
        {
            Add(BattleEventKind.BurntOut, side, fighter.SpendWill(fighter.Will));
        }
    }

    /// <summary>Молния бьёт наудачу, и закрыться от неё нельзя. Возвращает false, если бой кончился.</summary>
    private bool StrikeLightning()
    {
        var (damage, percent) = (Player.Effects.LightningDamage, Player.Effects.LightningSelfPercent);
        if (damage == 0)
        {
            return true;
        }

        var side = _random.Next(100) < percent || Enemy.Profile.Untouchable ? Side.Player : Side.Enemy;
        Of(side).Hurt(damage);
        Add(BattleEventKind.LightningStruck, side, damage);
        return !CheckEnd();
    }

    private void PassHarm(Side side, Skill skill)
    {
        var (actor, target) = (Of(side), Of(Other(side)));
        var count = skill.PassesHarm ? actor.Effects.HarmCount : 0;
        if (count == 0)
        {
            return;
        }

        target.Effects = target.Effects.Merge(actor.Effects.Harm);
        actor.Effects = actor.Effects.Cleansed();
        Add(BattleEventKind.EffectsPassed, Other(side));
        Restore(side, count * skill.HealPerHarm);
    }

    /// <summary>Приёмы Лермонтова, которые меняют его самого.</summary>
    private void KeepExile(Side side, Skill skill)
    {
        var actor = Of(side);
        // Отсчёт идёт с начала следующего хода, поэтому текущий прибавляем
        actor.Effects = actor.Effects.Merge(new Effects
        {
            BurnTurns = skill.BurnTurns > 0 ? skill.BurnTurns + 1 : 0,
            BurnPercent = skill.BurnPercent,
            ForesightTurns = skill.ForesightTurns > 0 ? skill.ForesightTurns + 1 : 0,
            ActionsEachTurn = skill.ActionsEachTurn,
            LightningDamage = skill.LightningDamage,
            LightningSelfPercent = skill.LightningSelfPercent,
        });
        if (skill.ForesightTurns > 0)
        {
            Add(BattleEventKind.Foresaw, side);
        }

        ReportGone(side, actor.Forget(skill.Forgets.Where(actor.Profile.Skills.Contains)));
        if (skill.DropsConviction && actor.Conviction > 0)
        {
            actor.DropConviction();
            Add(BattleEventKind.ConvictionLost, side);
        }
    }
}

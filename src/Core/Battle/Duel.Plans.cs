namespace DoomedMasters.Core.Battle;

/// <summary>Намерения противника и память о прошлых ходах.</summary>
public sealed partial class Duel
{
    private readonly List<(FighterMemory Player, FighterMemory Enemy)> _past = [];
    private PlayerAction? _lastAction;
    private int _moreActions;
    private int _truthsLeft;
    private bool _readsNextIntent;

    // Что противник говорит о своём намерении; null, если игрок знает правду
    private string? _claim;

    /// <summary>Что противник обещает сделать: обычно правда, но не у всех.</summary>
    public string ShownIntent => _claim ?? EnemyIntent;

    /// <summary>Знает ли игрок наверняка, что обещанное правда.</summary>
    public bool IntentIsSure => _claim is null;

    /// <summary>Лжец сначала пугает, а бьёт слабо: так правило видно до первого сильного удара.</summary>
    private void PlanFirst()
    {
        if (Enemy.Profile.LiePercent == 0)
        {
            Plan();
            return;
        }

        EnemyIntent = StrikeHabit;
        Claim(Enemy.Profile.Skills[0]);
    }

    private void Plan(bool guardedLastTurn = false)
    {
        var isSpent = Enemy.LosesNextTurn;
        Enemy.LosesNextTurn = false;
        EnemyIntent = isSpent || Enemy.Effects.SilentTurns > 1 ? LostHabit
            : Player.Effects.TruceTurns > 1 ? WaitHabit
            : EnemySleepsNext ? LostHabit
            : Enemy.Effects.Habit is { } habit ? IsPossible(habit, false) ? habit : LastResort
            : Enemy.Profile.EchoPercent > 0 ? Repeat(guardedLastTurn)
            : LoomingAnswer is { } looming && IsPossible(looming, false) ? looming
            : AnswersGuard ? Enemy.Profile.GuardAnswer!
            : FollowsScript ? FollowScript()
            : NextIntent(guardedLastTurn);
        if (Enemy.Profile.LiePercent > 0 && EnemyIntent is not (WaitHabit or LostHabit))
        {
            Claim(_random.Next(100) < Enemy.Profile.LiePercent ? Disguise() : EnemyIntent);
        }
        else
        {
            _claim = null;
        }
    }

    /// <summary>Повторяет прошлое действие игрока, но две защиты подряд бою не дают кончиться.</summary>
    private string Repeat(bool guardedLastTurn) => _lastAction switch
    {
        { Kind: ActionKind.Guard } when !guardedLastTurn => GuardHabit,
        { Kind: ActionKind.Skill, SkillId: { } id } when Enemy.Effects.NoSkillTurns == 0 => id,
        _ => StrikeHabit,
    };

    /// <summary>Опасное лжец выдаёт за пустяк, а пустяком пугает.</summary>
    private string Disguise() =>
        _skills.ContainsKey(EnemyIntent) ? GuardHabit : Enemy.Profile.Skills[0];

    private void Claim(string claimed)
    {
        // Точный перевод срывает маску тогда, когда готовится настоящий удар
        var known = _readsNextIntent;
        if (!known && _skills.ContainsKey(EnemyIntent) && _truthsLeft > 0)
        {
            _truthsLeft--;
            known = true;
        }

        _claim = known ? null : claimed;
        _readsNextIntent = false;
    }

    /// <summary>Повтор чужого приёма проще самого приёма: удар, лечение или защита.</summary>
    private void Echo(Skill skill)
    {
        Add(BattleEventKind.SkillUsed, Side.Enemy, 0, skill.Id);
        var share = Enemy.Profile.EchoPercent;
        if (skill.IsAttack)
        {
            Hit(Side.Enemy, ((skill.Damage * skill.Hits) + skill.LaterDamage) * share / 100, skill.Theme);
        }
        else if (skill.IsHealing)
        {
            Restore(Side.Enemy, (skill.Heal + (skill.RegenTurns * skill.RegenAmount)) * share / 100);
        }
        else
        {
            RaiseGuard(Side.Enemy);
        }
    }

    /// <summary>Приёмы, которые меняют порядок ходов: ещё одно действие, перемирие, отмотка.</summary>
    private void BendTime(Skill skill)
    {
        _moreActions += skill.MoreActions;
        if (skill.TruceTurns > 0)
        {
            Add(BattleEventKind.TruceCalled, Side.Player);
            (EnemyIntent, _claim) = (WaitHabit, null);
        }

        if (skill.RepeatsIntent)
        {
            Enemy.Effects = Enemy.Effects with { Habit = EnemyIntent };
            Add(BattleEventKind.HabitSet, Side.Enemy);
        }

        if (skill.SkipTurns > 0)
        {
            JumpAhead(skill.SkipTurns);
        }

        if (skill.RewindTurns > 0)
        {
            Rewind(skill.RewindTurns);
        }
    }

    private void Remember() => _past.Add((Player.Remember(), Enemy.Remember()));

    private void Rewind(int turns)
    {
        // Последняя запись — начало текущего хода
        var index = Math.Max(0, _past.Count - 1 - turns);
        var (player, enemy) = _past[index];
        _past.RemoveRange(index + 1, _past.Count - index - 1);
        Player.Return(player);
        Enemy.Return(enemy);
        Plan();
        Add(BattleEventKind.Rewound, Side.Player);
    }
}

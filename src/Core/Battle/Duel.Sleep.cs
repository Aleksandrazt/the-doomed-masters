namespace DoomedMasters.Core.Battle;

/// <summary>Приёмы Гончарова и его противники: отложенное, стойки, слои халата и дельные советы.</summary>
public sealed partial class Duel
{
    // В «Колыбели» каждый из двоих просыпает один ход из стольких
    private const int CradleRound = 3;

    // Когда воли меньше этой доли, честный советчик скажет лечиться
    private const int HealsAdvisedBelow = 40;

    // Удар, который отложили на завтра, приходит вполсилы
    private const int PostponedPercent = 50;

    // В какой ход игрока началась «Колыбель»; 0 — её нет
    private int _cradledAt;

    // Сколько ходов новых слоёв не прибавится
    private int _layersRest;

    // Послушался ли игрок совета в этом действии и закрылся ли он по совету
    private bool _isAdvised;
    private bool _guardsByAdvice;

    /// <summary>Что противник советует в этот ход; null — он не советует или совет уже решён.</summary>
    public Advice? Advice { get; private set; }

    /// <summary>Сколько раз советчик оказался прав; когда счёт полон, он бьёт очень сильно.</summary>
    public int Rightness { get; private set; }

    /// <summary>Действует ли «Колыбель».</summary>
    public bool IsCradled => _cradledAt > 0;

    /// <summary>Через сколько ходов противник проспит; 1 — в ближайший.</summary>
    public int EnemySleepsIn => CradleRound - ((_turn - _cradledAt + 1) % CradleRound);

    /// <summary>Через сколько ходов проспит сам игрок; 1 — в следующий.</summary>
    public int PlayerSleepsIn => CradleRound - ((_turn - _cradledAt) % CradleRound);

    // Противник просыпает первый ход круга, игрок последний, поэтому вместе они не спят
    private bool EnemySleepsNext => IsCradled && (_turn - _cradledAt) % CradleRound == 0;

    private bool PlayerSleepsNow => IsCradled && _turn > _cradledAt && (_turn - _cradledAt) % CradleRound == 0;

    /// <summary>Удар, который копился у игрока на глазах; null, если до него далеко.</summary>
    private string? LoomingAnswer =>
        Enemy.Profile.LayersLimit > 0 && Player.Layers >= Enemy.Profile.LayersLimit ? Enemy.Profile.LayersAnswer
        : Enemy.Profile.RightnessLimit > 0 && Rightness >= Enemy.Profile.RightnessLimit ? Enemy.Profile.RightnessAnswer
        : null;

    /// <summary>Можно ли позвать этого помощника: он приходит в один бой и книгам игрока не принадлежит.</summary>
    private bool IsHelper(string skill) => Enemy.Profile.Helpers.Contains(skill);

    /// <summary>Сколько процентов прибавляет к действию игрока совет, которого он послушался.</summary>
    private int AdviceBonus(Side side) => side == Side.Player && _isAdvised ? Enemy.Profile.AdvicePercent : 0;

    /// <summary>Противник откладывает задуманное на завтра: удар придёт через ход, вместе со следующим.</summary>
    private void PutOff(Skill skill)
    {
        var planned = _skills.GetValueOrDefault(EnemyIntent);
        var damage = 0;
        if (planned is not null)
        {
            var hits = Math.Max(1, planned.Hits + Enemy.Profile.ExtraHits);
            var share = Enemy.Profile.EchoPercent > 0 ? Enemy.Profile.EchoPercent : 100;
            damage = ((planned.Damage * hits) + planned.LaterDamage) * share / 100;
            if (Enemy.Profile.EchoPercent == 0)
            {
                Enemy.Pay(planned);
            }
        }
        else if (EnemyIntent == StrikeHabit)
        {
            damage = Enemy.Profile.StrikeDamage;
        }

        if (damage > 0)
        {
            // Ближайший ход противник пропустит, поэтому удар ждёт следующего
            Enemy.Await(new Later(
                skill.Id, 2, damage * PostponedPercent / 100, 0, false, planned?.Theme ?? Theme.None));
        }

        SpendLooming();
        (EnemyIntent, _claim) = (WaitHabit, null);
        Add(BattleEventKind.PutOff, Side.Enemy);
    }

    /// <summary>Воля обоих складывается и делится поровну. Выше своего предела никто не поднимется.</summary>
    private void ShareWill(int limit)
    {
        var half = (Player.Will + Enemy.Will) / 2;
        foreach (var side in new[] { Side.Enemy, Side.Player })
        {
            var fighter = Of(side);
            var change = Math.Clamp(half - fighter.Will, -limit, limit);
            if (change < 0)
            {
                fighter.Hurt(-change);
                Add(BattleEventKind.WillDropped, side, -change);
            }
            else
            {
                Add(BattleEventKind.Healed, side, fighter.Heal(change));
            }
        }
    }

    /// <summary>Второй такой же повторяет удар бойца.</summary>
    private void StrikeAsDouble(Side side, int damage, Theme theme)
    {
        var actor = Of(side);
        if (actor.Effects.DoubleTurns == 0 || damage == 0 || actor.Will <= 0 || Of(Other(side)).Will <= 0)
        {
            return;
        }

        Add(BattleEventKind.DoubleStruck, side);
        Hit(side, damage * actor.Effects.DoublePercent / 100, theme, first: false);
    }

    /// <summary>Насколько удар ослабит или усилит то, как боец держится: стойка, дремота, совет закрыться.</summary>
    private int Soften(Side side, int damage)
    {
        var target = Of(side);
        damage = damage * (100 + (target.Effects.Stance?.Taken ?? 0)) / 100;
        damage = side == Side.Player && target.Guarding && _guardsByAdvice
            ? damage * (100 - Enemy.Profile.AdvicePercent) / 100
            : damage;
        return damage > 0 ? damage * (100 - target.WakeFromNap()) / 100 : damage;
    }

    /// <summary>Первый урон забирает халат. Возвращает, сколько дошло до бойца.</summary>
    private int Absorb(Side side, int damage)
    {
        var target = Of(side);
        var absorbed = Math.Min(target.Effects.Absorb, damage);
        if (absorbed > 0)
        {
            target.Effects = target.Effects with { Absorb = target.Effects.Absorb - absorbed };
            Add(BattleEventKind.Absorbed, side, absorbed);
        }

        return damage - absorbed;
    }

    /// <summary>Вылеченное в долг возвращается ударом; защита ослабляет его вдвое. Возвращает false, если бой кончился.</summary>
    private bool PayDebt(Side side)
    {
        var fighter = Of(side);
        if (fighter.Effects.DebtTurns != 1)
        {
            return true;
        }

        var debt = fighter.Guarding ? fighter.Effects.DebtDamage / 2 : fighter.Effects.DebtDamage;
        fighter.Effects = fighter.Effects with { DebtTurns = 0, DebtDamage = 0 };
        fighter.Hurt(debt);
        Add(BattleEventKind.DebtCame, side, debt);
        return !CheckEnd();
    }

    /// <summary>Приёмы Гончарова, которые меняют его самого.</summary>
    private void KeepSleep(Side side, Skill skill, int healed)
    {
        var actor = Of(side);
        actor.Effects = actor.Effects.Merge(new Effects
        {
            Absorb = skill.Absorbs,
            // Отсчёт идёт с начала следующего хода, поэтому текущий прибавляем
            DoubleTurns = skill.DoubleTurns > 0 ? skill.DoubleTurns + 1 : 0,
            DoublePercent = skill.DoublePercent,
            DebtTurns = skill.DebtTurns > 0 ? skill.DebtTurns + 1 : 0,
            DebtDamage = healed * skill.DebtPercent / 100,
        });
        TakeStance(side, skill);
        if (skill.StripsLayers > 0)
        {
            Unwrap(skill.StripsLayers);
            _layersRest = Math.Max(_layersRest, skill.LayersRest);
        }
    }

    private void TakeStance(Side side, Skill skill)
    {
        var actor = Of(side);
        if (skill.Stance is not { } stance || actor.Effects.Stance is { IsLasting: true })
        {
            return;
        }

        if (actor.Effects.Stance is { } old && old.Name != skill.Name && stance.Gives > 0)
        {
            actor.Gain(stance.Gives);
            Add(BattleEventKind.StanceChanged, side, stance.Gives);
        }

        actor.Effects = actor.Effects with
        {
            Stance = stance with { Name = skill.Name, Turns = stance.IsLasting ? 0 : stance.Turns + 1 },
        };
    }

    /// <summary>Противник сделал задуманное: накопленное тратится, а халат запахивается ещё раз.</summary>
    private void Wrap()
    {
        SpendLooming();
        if (Enemy.Profile.LayersLimit == 0 || EnemyIntent == Enemy.Profile.LayersAnswer)
        {
            return;
        }

        if (_layersRest > 0)
        {
            _layersRest--;
        }
        // Кто спит или откладывает, тот и не запахивается
        else if (EnemyIntent is not (LostHabit or WaitHabit) && Player.Layers < Enemy.Profile.LayersLimit)
        {
            Player.Layers++;
            Add(BattleEventKind.Wrapped, Side.Player, Player.Layers);
        }
    }

    /// <summary>Слои спадают. Если халат уже собирался сжать, ему больше нечем.</summary>
    private void Unwrap(int amount)
    {
        var fallen = Math.Min(amount, Player.Layers);
        if (fallen == 0)
        {
            return;
        }

        Player.Layers -= fallen;
        Add(BattleEventKind.Unwrapped, Side.Player, fallen);
        if (EnemyIntent == Enemy.Profile.LayersAnswer)
        {
            EnemyIntent = PickIntent();
        }
    }

    /// <summary>Чем больше слоёв, тем теплее.</summary>
    private void Warm()
    {
        if (Player.Layers * Enemy.Profile.LayerHeal is > 0 and var heal)
        {
            Restore(Side.Player, heal);
        }
    }

    /// <summary>Совет всегда честный: закрыться от тяжёлого удара, вылечиться или ударить сильнее всего.</summary>
    private void Advise()
    {
        if (Enemy.Profile.RightnessLimit == 0)
        {
            return;
        }

        var usable = Player.Profile.Skills
            .Where(id => CanAct(new PlayerAction(ActionKind.Skill, id)))
            .Select(id => _skills[id])
            .ToArray();
        var heal = Player.WillPercent < HealsAdvisedBelow ? usable.FirstOrDefault(s => s.IsHealing) : null;
        var attack = usable
            .Where(s => s.HitsNow && s.Theme != Enemy.Profile.Resistance)
            .MaxBy(s => (s.Damage * s.Hits) + MemoryDamage(Side.Player, s));
        Advice = _skills.TryGetValue(EnemyIntent, out var planned) && planned.IsAttack ? new Advice(ActionKind.Guard)
            : (heal ?? attack) is { } best ? new Advice(ActionKind.Skill, best.Theme)
            : CanAct(new PlayerAction(ActionKind.Strike)) ? new Advice(ActionKind.Strike)
            : new Advice(ActionKind.Guard);
    }

    /// <summary>Послушался — действие сильнее, но прав оказался он. Поступил по-своему — правоты у него меньше.</summary>
    private void Heed(PlayerAction action)
    {
        _isAdvised = false;
        if (Advice is not { } advice)
        {
            return;
        }

        Advice = null;
        _isAdvised = action.Kind == advice.Kind
            && (action.SkillId is not { } id || _skills[id].Theme == advice.Theme);
        _guardsByAdvice = _isAdvised && action.Kind == ActionKind.Guard;
        Rightness = Math.Clamp(Rightness + (_isAdvised ? 1 : -1), 0, Enemy.Profile.RightnessLimit);
        Add(_isAdvised ? BattleEventKind.AdviceTaken : BattleEventKind.AdviceRefused, Side.Enemy, Rightness);
    }

    /// <summary>Накопленный удар потрачен, даже если его отложили: копить надо заново.</summary>
    private void SpendLooming()
    {
        if (Enemy.Profile.LayersLimit > 0 && EnemyIntent == Enemy.Profile.LayersAnswer)
        {
            Player.Layers = Math.Min(Player.Layers, Enemy.Profile.LayersAfter);
        }

        if (Enemy.Profile.RightnessLimit > 0 && EnemyIntent == Enemy.Profile.RightnessAnswer)
        {
            Rightness = 0;
        }
    }
}

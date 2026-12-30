namespace DoomedMasters.Core.Battle;

/// <summary>Состояние бойца в текущем бою.</summary>
public sealed class Fighter(FighterProfile profile, int startResource)
{
    public const int MaxResource = 5;

    // Столько раз подряд нужно убаюкать бойца, чтобы он уснул
    private const int SleepsAt = 3;

    // Дешевле этого открывается и без ключа
    private const int CheapCost = 1;

    private readonly List<string> _spentUltimates = [];
    private readonly HashSet<string> _gone = [];
    private readonly HashSet<string> _usedThisTurn = [];
    private readonly Dictionary<string, int> _uses = [];
    private List<Later> _pending = [];

    // Сколько воли потеряно за каждый ход: последнее число — за текущий
    private List<int> _losses = [0];
    private Dictionary<string, int> _muted = [];

    public FighterProfile Profile { get; private set; } = profile;
    public int Will { get; private set; } = profile.Will;
    public int MaxWill { get; private set; } = profile.Will;
    public int Resource { get; private set; } = Math.Clamp(startResource, 0, MaxResource);
    public int Conviction { get; private set; } = profile.Conviction;
    public bool Guarding { get; set; }
    public bool Wounded { get; private set; }
    public Effects Effects { get; internal set; } = Effects.Empty;

    /// <summary>Что ограничивает бойца в текущем или ближайшем ходу.</summary>
    public Daze Daze { get; internal set; }

    /// <summary>Только что пропустил ход, поэтому второй подряд у него не отнять.</summary>
    public bool Steady { get; internal set; }

    internal bool LosesNextTurn { get; set; }

    /// <summary>Сколько ещё ударов слепого бойца попадут точно.</summary>
    public int SureHits { get; internal set; } = profile.SureHits;

    /// <summary>Сколько воли боец потерял с начала прошлого ответа противника.</summary>
    public int LostLately { get; private set; }

    /// <summary>Сколько тайн он ещё не произнёс.</summary>
    public int Secrets { get; private set; } = profile.Secrets;

    /// <summary>Сколько раз он ещё поднимется.</summary>
    public int RisesLeft { get; private set; } = profile.Rises;

    /// <summary>На сколько вырос его удар.</summary>
    public int Grown { get; private set; }

    /// <summary>Сколько атак боец провёл, ни разу не закрывшись.</summary>
    public int Streak { get; private set; }

    /// <summary>Насколько бойца клонит в сон.</summary>
    public int Drowsiness { get; private set; }

    /// <summary>Сколько воли боец вылечил противнику и ещё не забрал.</summary>
    public int Lent { get; private set; }

    /// <summary>Сколько воли боец потерял за весь бой.</summary>
    public int LostInBattle { get; private set; }

    /// <summary>Сколько ходов осталось гореть свече; null, если свечи у бойца нет.</summary>
    public int? Candle { get; private set; } = profile.CandleTurns > 0 ? profile.CandleTurns : null;

    /// <summary>Сколько воли боец вылечил за весь бой.</summary>
    public int HealedInBattle { get; private set; }

    /// <summary>Сколько запаса лежит в сундуке; null, если сундука нет.</summary>
    public int? Chest { get; private set; }

    /// <summary>Сколько сундуков ещё закрыто.</summary>
    public int Coffers { get; private set; } = profile.Coffers;

    /// <summary>Сколько ходов луч набирает силу; null, если он не горит.</summary>
    public int? Charge { get; private set; }

    /// <summary>Самый сильный удар бойца за бой.</summary>
    public int BestBlow { get; internal set; }

    private int _chestLimit;
    private int _chargeLimit;

    // Сколько урона принял сундук, который сейчас открывают
    private int _cofferDamage;

    // Чем боец говорил в прошлый раз и сколько раз подряд повторил одно действие
    private Theme _voice;
    private string? _lastAct;
    private int _repeats;

    // Сколько ударов по бойцу уже нанесли: ловкий считает их
    private int _blowsMet;

    /// <summary>Увернётся ли боец от следующего удара.</summary>
    public bool Slips => Profile.SlipsEvery > 0 && (_blowsMet + 1) % Profile.SlipsEvery == 0;

    /// <summary>На сколько процентов сильнее следующая атака.</summary>
    public int Bonus => Math.Min(Streak * Profile.StreakPercent, Profile.StreakLimit)
        + (Effects.BoostHits > 0 ? Effects.BoostPercent : 0)
        + Effects.SoloPercent
        + (Effects.DespairPercent * (100 - WillPercent) / 100)
        + Math.Min(Effects.RepeatLimit, _repeats * Effects.RepeatPercent)
        + (Effects.BurnTurns > 0 ? Effects.BurnPercent : 0)
        + (Profile.ExilePercent * (Profile.Conviction - Conviction))
        + (Profile.WoundedPercent * (100 - WillPercent) / 100)
        + (Effects.Stance?.Power ?? 0)
        - Effects.SoftPercent
        - (Layers * LayerSoftens);

    /// <summary>Ранен так, что бьёт дважды.</summary>
    public bool Frenzied => WillPercent < Profile.FrenzyBelow;

    /// <summary>Сколько раз подряд боец уже повторил последнее действие; в первый раз — ноль.</summary>
    public int Repeats => _repeats;

    /// <summary>Что боец сделал в прошлый раз.</summary>
    internal string? LastAct => _lastAct;

    /// <summary>Сколько слоёв халата на бойце.</summary>
    public int Layers { get; internal set; }

    /// <summary>На сколько процентов каждый слой ослабляет его удары.</summary>
    internal int LayerSoftens { get; init; }

    /// <summary>Подремал ли боец: следующий удар по нему слабее.</summary>
    public bool Napping { get; private set; }

    // Дремал ли он уже в прошлый ход
    private bool _hasNapped;

    /// <summary>Кто в свой ход не нападал, тот успел подремать. Два хода подряд это не выходит.</summary>
    internal void Nap(bool attacked)
    {
        _hasNapped = !attacked && !_hasNapped && Profile.NapPercent > 0;
        Napping |= _hasNapped;
    }

    /// <summary>Удар будит. Возвращает, на сколько процентов он из-за дремоты слабее.</summary>
    internal int WakeFromNap()
    {
        var percent = Napping ? Profile.NapPercent : 0;
        Napping = false;
        return percent;
    }

    // Сколько ходов черта «Непротивление» ещё отдыхает
    private int _nonResistanceRest;

    /// <summary>Последний приём бойца: его может повторить противник.</summary>
    public string? LastSkill { get; private set; }

    /// <summary>Действия приёмов, которые ещё в пути.</summary>
    public IReadOnlyList<Later> Pending => _pending;

    public bool Reflecting => Effects.ReflectPercent > 0;

    /// <summary>Доля оставшейся воли в процентах.</summary>
    public int WillPercent => Will * 100 / Profile.Will;

    /// <summary>Цена приёма с учётом «Подполья».</summary>
    public int CostOf(Skill skill) => IsFree(skill) ? 0
        : Math.Clamp(
            skill.Cost - Effects.Discount - (Profile.Underground && Wounded ? 1 : 0), Math.Min(1, skill.Cost), skill.Cost);

    private bool IsFree(Skill skill) => Effects.FreeSkillTurns > 0
        || (Effects.FreePhaseTurns > 0 && !skill.OncePerBattle)
        // Своё из сундука забирают даром
        || (skill.ChestLimit > 0 && Chest is not null)
        // Зажжённый луч уже оплачен
        || (skill.ChargeLimit > 0 && Charge is not null);

    /// <summary>Хватает ли ресурса, не потрачена ли ульта и не запрещено ли это эффектами.</summary>
    public bool CanUse(Skill skill) =>
        Resource >= CostOf(skill)
        && !_spentUltimates.Contains(skill.Id)
        && !IsGone(skill)
        && (Effects.LockTurns == 0 || CostOf(skill) <= CheapCost)
        && Effects is { GuardOnlyTurns: 0, NoSkillTurns: 0, StrikeOnlyTurns: 0, NoSkills: false }
        && MutedFor(skill) == 0
        && (!skill.TellsSecret || Secrets > 0)
        && !_usedThisTurn.Contains(skill.Id)
        && (Effects.SoloBook is null || Effects.SoloBook == skill.Book)
        && (Daze == Daze.None || !skill.IsAttack);

    /// <summary>Сколько ходов приём ещё молчит.</summary>
    public int MutedFor(Skill skill) => _muted.GetValueOrDefault(skill.Id);

    /// <summary>Может ли боец ударить.</summary>
    public bool CanStrike => Effects.GuardOnlyTurns == 0 && Daze == Daze.None;

    /// <summary>Потрачена ли ульта в этом бою.</summary>
    public bool HasSpent(Skill skill) => _spentUltimates.Contains(skill.Id);

    /// <summary>Пропал ли приём до конца боя.</summary>
    public bool IsGone(Skill skill) => _gone.Contains(skill.Id);

    /// <summary>Сколько разных приёмов будет сыграно вместе с этим.</summary>
    public int PlayedWith(Skill skill) => _uses.Keys.Append(skill.Id).Distinct().Count();

    /// <summary>Как часто боец сейчас бьёт мимо, в процентах.</summary>
    public int MissPercent { get; private set; } = profile.MissPercent;

    /// <summary>Промахнувшись, боец целится точнее.</summary>
    internal void AimBetter() => MissPercent = Math.Max(0, MissPercent - Profile.AimsBy);

    /// <summary>Приёмы пропадают до конца боя. Возвращает, сколько пропало впервые.</summary>
    internal int Forget(IEnumerable<string> skills) => skills.Count(_gone.Add);

    /// <summary>Пропадает всё сыгранное, кроме самого этого приёма.</summary>
    internal int ForgetPlayed(Skill except) => Forget(_uses.Keys.Where(id => id != except.Id));

    /// <summary>Последняя потраченная ульта другой книги, которую ещё можно вернуть.</summary>
    public string? LastUltimate(string ownBook, IReadOnlyDictionary<string, Skill> skills) =>
        _spentUltimates.LastOrDefault(id =>
            Profile.Skills.Contains(id) && skills[id].Book != ownBook && !_gone.Contains(id));

    /// <summary>Возвращает последнюю потраченную ульту другой книги; null, если возвращать нечего.</summary>
    internal string? ReturnUltimate(string ownBook, IReadOnlyDictionary<string, Skill> skills)
    {
        var returned = LastUltimate(ownBook, skills);
        if (returned is not null)
        {
            _spentUltimates.Remove(returned);
        }

        return returned;
    }

    /// <summary>Платит за приём и возвращает, сколько ресурса ушло.</summary>
    internal int Pay(Skill skill)
    {
        var paid = skill.DamagePerResource > 0 ? Resource : CostOf(skill);
        Resource -= paid;
        Wounded = false;
        LastSkill = skill.CopyPercent > 0 ? LastSkill : skill.Id;
        Secrets -= skill.TellsSecret ? 1 : 0;
        if (skill.OncePerBattle)
        {
            _spentUltimates.Add(skill.Id);
        }

        if (skill.OncePerTurn)
        {
            _usedThisTurn.Add(skill.Id);
        }

        _uses[skill.Id] = _uses.GetValueOrDefault(skill.Id) + 1;
        return paid;
    }

    /// <summary>Сколько предела воли стоит только что применённый приём.</summary>
    internal int TollOf(Skill skill) =>
        skill.TollGrows ? skill.WillToll * _uses.GetValueOrDefault(skill.Id, 1) : skill.WillToll;

    /// <summary>Отдаёт свою волю, но последнюю единицу оставляет: её ещё можно вылечить.</summary>
    internal int SpendWill(int amount)
    {
        // У павшего отдавать нечего: отрицательная плата подняла бы его
        var spent = Math.Max(0, Math.Min(amount, Will - 1));
        Hurt(spent);
        return spent;
    }

    internal void BeginTurn() => _usedThisTurn.Clear();

    /// <summary>Начинает считать потери нового хода.</summary>
    internal void CountLossesAnew() => _losses.Add(0);

    /// <summary>Сколько воли потеряно за столько прошлых ходов и за текущий.</summary>
    internal int LostOver(int turns) => _losses.TakeLast(turns + 1).Sum();

    /// <summary>Кто выходит теперь вместо бойца: у каждого своя слабость.</summary>
    internal void TurnInto(Face face) => Profile = Profile with { Weakness = face.Weakness };

    /// <summary>Прячет весь запас в сундук.</summary>
    internal void Hide(int limit)
    {
        (Chest, _chestLimit) = (Math.Min(limit, Resource), limit);
        Resource = 0;
    }

    /// <summary>Зажигает луч: дальше он копит силу сам.</summary>
    internal void StartCharge(int limit) => (Charge, _chargeLimit) = (0, limit);

    internal void GrowCharge() => Charge = Charge is { } turns ? Math.Min(_chargeLimit, turns + 1) : null;

    /// <summary>Гасит луч и отвечает, сколько ходов он копился.</summary>
    internal int SpendCharge()
    {
        var turns = Charge ?? 0;
        Charge = null;
        return turns;
    }

    internal void GrowChest() => Chest = Chest is { } amount ? Math.Min(_chestLimit, amount + 1) : null;

    /// <summary>Забирает всё из сундука и отвечает, сколько там было. Что не удержать в руках, пропадёт.</summary>
    internal int TakeChest()
    {
        var amount = Chest ?? 0;
        Chest = null;
        Gain(amount);
        return amount;
    }

    /// <summary>Ломает сундуки по одному и отвечает, сколько открылось.</summary>
    internal int StrikeCoffers(int damage)
    {
        _cofferDamage += damage;
        var opened = Math.Min(Coffers, _cofferDamage / Profile.CofferWill);
        Coffers -= opened;
        _cofferDamage -= opened * Profile.CofferWill;
        return opened;
    }

    /// <summary>Злится: до конца боя бьёт сильнее.</summary>
    internal void Anger(int amount) => Grown += amount;

    /// <summary>Считает, сколько раз подряд повторено одно действие.</summary>
    internal void Repeat(string act)
    {
        _repeats = act == _lastAct ? _repeats + 1 : 0;
        _lastAct = act;
    }

    /// <summary>Сколько процентов прибавит «Многоголосие», если заговорить теперь на эту тему.</summary>
    internal int Voice(Theme theme)
    {
        var changed = _voice != Theme.None && _voice != theme;
        _voice = theme;
        // Кто выбрал верность одному, тот от многоголосия отказался
        return changed && Effects.RepeatPercent == 0 ? Profile.VoicePercent : 0;
    }

    /// <summary>Замолчавшие приёмы ждут на ход меньше.</summary>
    internal void TickMuted() =>
        _muted = _muted.Where(m => m.Value > 1).ToDictionary(m => m.Key, m => m.Value - 1);

    /// <summary>Приём замолкает: столько следующих ходов применить его нельзя.</summary>
    internal void Mute(Skill skill, int turns) =>
        // Отсчёт идёт с начала следующего хода, поэтому текущий прибавляем
        _muted[skill.Id] = turns + 1;

    /// <summary>Свеча прогорает на ход. Возвращает true, если она уже догорела.</summary>
    internal bool BurnCandle()
    {
        Candle = Candle is > 0 and var left ? left - 1 : Candle;
        return Candle == 0;
    }

    /// <summary>Снижает предел воли, и сама она не может быть выше. Возвращает, на сколько он упал.</summary>
    internal int CutMaxWill(int amount)
    {
        var least = Effects.UndyingTurns > 0 ? 1 : 0;
        var cut = Math.Min(amount, MaxWill - least);
        MaxWill -= cut;
        Hurt(Math.Max(0, Will - MaxWill));
        return cut;
    }

    /// <summary>Сколько воли останется, если она упадёт до этой доли от полной.</summary>
    public int WillAfterDrop(int percent) => Math.Min(Will, Profile.Will * percent / 100);

    /// <summary>Лечение, которого не дождались, пропадает.</summary>
    internal IReadOnlyList<Later> LoseFragile()
    {
        var lost = _pending.Where(l => l.BreaksOnHeal).ToArray();
        _pending = [.. _pending.Except(lost)];
        return lost;
    }

    /// <summary>Атака закончена: натиск растёт, усиление тратится, сон проходит.</summary>
    internal void AfterAttack()
    {
        Streak++;
        Drowsiness = 0;
        Effects = Effects.AfterAttack();
        _pending = [.. _pending.Select(l =>
            l.SpoiledByAttack ? l with { Heal = l.Heal / 2, SpoiledByAttack = false } : l)];
    }

    internal void BreakStreak() => Streak = 0;

    /// <summary>Клонит бойца в сон. Возвращает true, если он уснул.</summary>
    internal bool Drowse()
    {
        Drowsiness = (Drowsiness + 1) % SleepsAt;
        return Drowsiness == 0;
    }

    internal void Lend(int amount) => Lent += amount;

    internal int TakeLent()
    {
        var lent = Lent;
        Lent = 0;
        return lent;
    }

    /// <summary>Считает удар по ловкому бойцу и отвечает, увернулся ли он.</summary>
    internal bool SlipAway()
    {
        var slips = Slips;
        _blowsMet++;
        return slips;
    }

    internal void Await(Later later) => _pending.Add(later);

    /// <summary>Отсчитывает ход и забирает то, чему пора случиться.</summary>
    internal IReadOnlyList<Later> TakeDue()
    {
        var moved = _pending.Select(l => l with { Turns = l.Turns - 1 }).ToLookup(l => l.Turns <= 0);
        _pending = [.. moved[false]];
        return [.. moved[true]];
    }

    internal void Gain(int amount)
    {
        // Пока за двоих работает двойник, запас не растёт
        amount = Effects.DoubleTurns > 0 ? Math.Min(0, amount) : amount;
        Resource = Math.Clamp(Resource + amount, 0, MaxResource);
    }

    internal void DropResource() => Resource = 0;

    internal void Hurt(int amount)
    {
        // «По грани»: последнюю единицу отнять нельзя
        amount = Effects.UndyingTurns > 0 ? Math.Min(amount, Math.Max(0, Will - 1)) : amount;
        LostLately += Math.Min(Will, amount);
        LostInBattle += Math.Min(Will, amount);
        _losses[^1] += Math.Min(Will, amount);
        Will = Math.Max(0, Will - amount);
        Wounded |= amount > 0;
    }

    internal int Heal(int amount)
    {
        var before = Will;
        Will = Math.Min(MaxWill, Will + amount);
        HealedInBattle += Will - before;
        return Will - before;
    }

    internal void Revive()
    {
        Will = Math.Min(MaxWill, Effects.ReviveWill);
        Gain(Effects.ReviveResource);
        Effects = Effects with { ReviveWill = 0, ReviveResource = 0 };
    }

    /// <summary>Поднимается с меньшими силами: столько воли у него теперь и будет.</summary>
    internal void Rise()
    {
        RisesLeft--;
        MaxWill = Math.Max(1, MaxWill * Profile.RisePercent / 100);
        Will = MaxWill;
    }

    /// <summary>Удар с учётом того, что боец разошёлся или, наоборот, стал меньше.</summary>
    internal int PowerOf(int damage)
    {
        var power = damage + Grown + (Resource * Profile.PowerPerResource);
        return Profile.Rises > 0 ? power * (100 + MaxWill * 100 / Profile.Will) / 200 : power;
    }

    internal void Grow() => Grown += Profile.GrowsBy;

    internal void CalmDown() => Grown = 0;

    internal void ForgetLosses() => LostLately = 0;

    internal void RestNonResistance() => _nonResistanceRest = Math.Max(0, _nonResistanceRest - 1);

    /// <summary>Срабатывает ли «Непротивление» сейчас; сработав, оно отдыхает.</summary>
    internal bool UseNonResistance()
    {
        if (Profile.NonResistanceEvery == 0 || _nonResistanceRest > 0)
        {
            return false;
        }

        _nonResistanceRest = Profile.NonResistanceEvery;
        return true;
    }

    /// <summary>Запоминает всё, что возвращает отмотка. Потраченные ульты не возвращаются.</summary>
    internal FighterMemory Remember() =>
        new(Will, MaxWill, Resource, Conviction, Effects, _pending, RisesLeft, Secrets, Grown,
            Streak, Drowsiness, Lent, _blowsMet, LostInBattle, Candle, _muted, MissPercent,
            HealedInBattle, Chest, Coffers, [.. _losses], Charge, BestBlow);

    internal void Return(FighterMemory past)
    {
        (Will, MaxWill, Resource, Conviction) = (past.Will, past.MaxWill, past.Resource, past.Conviction);
        (Effects, _pending) = (past.Effects, [.. past.Pending]);
        (RisesLeft, Secrets, Grown, Streak) = (past.RisesLeft, past.Secrets, past.Grown, past.Streak);
        (Drowsiness, Lent, _blowsMet) = (past.Drowsiness, past.Lent, past.BlowsMet);
        (LostInBattle, Candle, _muted) = (past.LostInBattle, past.Candle, new(past.Muted));
        MissPercent = past.MissPercent;
        (HealedInBattle, Chest, Coffers) = (past.HealedInBattle, past.Chest, past.Coffers);
        _losses = [.. past.Losses];
        (Charge, BestBlow) = (past.Charge, past.BestBlow);
        (Guarding, Daze, LosesNextTurn, LostLately) = (false, Daze.None, false, 0);
    }

    /// <summary>Отнимает волю вместе с её пределом: вылечить это до конца боя нельзя.</summary>
    internal int PayToll(int amount)
    {
        // Собственный приём не должен убивать хозяина
        var paid = Math.Min(amount, Will - 1);
        MaxWill -= paid;
        Will -= paid;
        return paid;
    }

    internal void LoseConviction() => Conviction = Math.Max(0, Conviction - 1);

    internal void DropConviction() => Conviction = 0;

    internal void RestoreConviction() => Conviction = Profile.Conviction;

    /// <summary>Заканчивает ход: растерянность проходит, но сразу повторить её нельзя.</summary>
    internal void Recover()
    {
        Steady = Daze != Daze.None;
        Daze = Daze.None;
    }

    /// <summary>Показатели на этот момент.</summary>
    public FighterSnapshot Snapshot() =>
        new(Will, MaxWill, Resource, Conviction, Guarding, Daze, Effects, SureHits, [.. _pending],
            Secrets, RisesLeft)
        {
            Bonus = Bonus,
            Underground = Profile.Underground && Wounded && Profile.Skills.Count > 0,
            Drowsiness = Drowsiness,
            Lent = Lent,
            Slips = Slips,
            Candle = Candle,
            Chest = Chest,
            Charge = Charge,
            Anger = Profile.GrowsBy == 0 ? Grown : 0,
            Coffers = Profile.Coffers > 0 ? Coffers : null,
            Aim = Profile.AimsBy > 0 ? 100 - MissPercent : null,
            Frenzied = Frenzied,
            Repeats = Repeats,
            Napping = Napping,
            Layers = Layers,
        };
}

/// <summary>Состояние бойца в начале одного из прошлых ходов.</summary>
internal sealed record FighterMemory(
    int Will,
    int MaxWill,
    int Resource,
    int Conviction,
    Effects Effects,
    IReadOnlyList<Later> Pending,
    int RisesLeft,
    int Secrets,
    int Grown,
    int Streak,
    int Drowsiness,
    int Lent,
    int BlowsMet,
    int LostInBattle,
    int? Candle,
    IReadOnlyDictionary<string, int> Muted,
    int MissPercent,
    int HealedInBattle,
    int? Chest,
    int Coffers,
    IReadOnlyList<int> Losses,
    int? Charge,
    int BestBlow);

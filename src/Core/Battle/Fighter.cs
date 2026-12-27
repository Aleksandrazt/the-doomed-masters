namespace DoomedMasters.Core.Battle;

/// <summary>Состояние бойца в текущем бою.</summary>
public sealed class Fighter(FighterProfile profile, int startResource)
{
    public const int MaxResource = 5;

    private readonly HashSet<string> _spentUltimates = [];
    private List<Later> _pending = [];

    public FighterProfile Profile { get; } = profile;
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
    public int CostOf(Skill skill) =>
        Profile.Underground && Wounded ? Math.Max(1, skill.Cost - 1) : skill.Cost;

    /// <summary>Хватает ли ресурса, не потрачена ли ульта и не запрещено ли это эффектами.</summary>
    public bool CanUse(Skill skill) =>
        Resource >= CostOf(skill)
        && !_spentUltimates.Contains(skill.Id)
        && Effects.GuardOnlyTurns == 0
        && (!skill.TellsSecret || Secrets > 0)
        && (Daze == Daze.None || !skill.IsAttack);

    /// <summary>Может ли боец ударить.</summary>
    public bool CanStrike => Effects.GuardOnlyTurns == 0 && Daze == Daze.None;

    /// <summary>Потрачена ли ульта в этом бою.</summary>
    public bool HasSpent(Skill skill) => _spentUltimates.Contains(skill.Id);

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

        return paid;
    }

    internal void Await(Later later) => _pending.Add(later);

    /// <summary>Отсчитывает ход и забирает то, чему пора случиться.</summary>
    internal IReadOnlyList<Later> TakeDue()
    {
        var moved = _pending.Select(l => l with { Turns = l.Turns - 1 }).ToLookup(l => l.Turns <= 0);
        _pending = [.. moved[false]];
        return [.. moved[true]];
    }

    internal void Gain(int amount) => Resource = Math.Clamp(Resource + amount, 0, MaxResource);

    internal void DropResource() => Resource = 0;

    internal void Hurt(int amount)
    {
        LostLately += Math.Min(Will, amount);
        Will = Math.Max(0, Will - amount);
        Wounded |= amount > 0;
    }

    internal int Heal(int amount)
    {
        var before = Will;
        Will = Math.Min(MaxWill, Will + amount);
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
    internal int PowerOf(int damage) => Profile.Rises > 0
        ? (damage + Grown) * (100 + MaxWill * 100 / Profile.Will) / 200
        : damage + Grown;

    internal void Grow() => Grown += Profile.GrowsBy;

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
        new(Will, MaxWill, Resource, Conviction, Effects, _pending, RisesLeft, Secrets, Grown);

    internal void Return(FighterMemory past)
    {
        (Will, MaxWill, Resource, Conviction) = (past.Will, past.MaxWill, past.Resource, past.Conviction);
        (Effects, _pending) = (past.Effects, [.. past.Pending]);
        (RisesLeft, Secrets, Grown) = (past.RisesLeft, past.Secrets, past.Grown);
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
            Secrets, RisesLeft);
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
    int Grown);

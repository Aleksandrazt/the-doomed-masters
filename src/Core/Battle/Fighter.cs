namespace DoomedMasters.Core.Battle;

/// <summary>Состояние бойца в текущем бою.</summary>
public sealed class Fighter(FighterProfile profile, int startResource)
{
    public const int MaxResource = 5;

    private readonly HashSet<string> _spentUltimates = [];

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
        && (Daze == Daze.None || !skill.IsAttack);

    /// <summary>Может ли боец ударить.</summary>
    public bool CanStrike => Effects.GuardOnlyTurns == 0 && Daze == Daze.None;

    /// <summary>Потрачена ли ульта в этом бою.</summary>
    public bool HasSpent(Skill skill) => _spentUltimates.Contains(skill.Id);

    internal void Pay(Skill skill)
    {
        Resource -= CostOf(skill);
        Wounded = false;
        if (skill.OncePerBattle)
        {
            _spentUltimates.Add(skill.Id);
        }
    }

    internal void Gain(int amount) => Resource = Math.Clamp(Resource + amount, 0, MaxResource);

    internal void DropResource() => Resource = 0;

    internal void Hurt(int amount)
    {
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
        Effects = Effects with { ReviveWill = 0 };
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
        new(Will, MaxWill, Resource, Conviction, Guarding, Daze, Effects);
}

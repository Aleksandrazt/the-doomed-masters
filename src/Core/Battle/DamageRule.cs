namespace DoomedMasters.Core.Battle;

/// <summary>Итог расчёта удара.</summary>
public readonly record struct Hit(int Damage, bool HitsWeakness, bool Resisted, bool IsDispute);

/// <summary>Формула урона: слабость, стойкость, личный спор и защита.</summary>
public static class DamageRule
{
    private const int Full = 100;
    private const int Bonus = 50;
    private const int Halved = 50;

    /// <summary>Считает урон одного удара. Бонусы слабости и личного спора складываются.</summary>
    /// <param name="damage">Сила удара.</param>
    /// <param name="theme">Его тема.</param>
    /// <param name="attacker">Кто бьёт.</param>
    /// <param name="target">Кого бьют.</param>
    /// <param name="guarded">Закрылся ли тот, кого бьют.</param>
    /// <param name="skillDisputes">Спорит ли с ним сам приём, а не только боец.</param>
    public static Hit Resolve(
        int damage, Theme theme, FighterProfile attacker, FighterProfile target, bool guarded,
        bool skillDisputes = false)
    {
        var themed = theme != Theme.None;
        var dispute = themed && (skillDisputes || attacker.DisputesWith.Contains(target.Id));
        var weakness = themed && theme == target.Weakness && !guarded;
        var resisted = themed && theme == target.Resistance && !dispute;

        var percent = Full + (weakness ? Bonus : 0) + (dispute ? Bonus : 0);
        percent = resisted ? Halved : percent;
        percent = guarded ? percent / 2 : percent;

        var total = (int)Math.Round(damage * percent / 100.0, MidpointRounding.AwayFromZero);
        return new Hit(total, weakness, resisted, dispute);
    }
}

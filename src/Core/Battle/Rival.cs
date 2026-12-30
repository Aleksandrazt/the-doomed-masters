namespace DoomedMasters.Core.Battle;

/// <summary>Чем писатель отличается, когда он противник, а не герой.</summary>
/// <param name="Will">Его воля.</param>
/// <param name="Hint">Подсказка, как с ним драться.</param>
/// <param name="Lines">Реплики по событиям боя.</param>
/// <param name="StrikeDamage">Урон удара, если он не такой, как у героя.</param>
public sealed record RivalData(
    int Will,
    string Hint,
    IReadOnlyDictionary<string, IReadOnlyList<string>> Lines,
    int? StrikeDamage = null);

/// <summary>Собирает из писателя противника: приёмы те же, что у героя, только все сразу.</summary>
public static class Rival
{
    private const int StrikeWeight = 4;
    private const int GuardWeight = 2;
    private const int SkillWeight = 2;

    // Ульта дорога и бывает раз за бой, поэтому выпадать должна чаще, когда на неё хватает
    private const int UltimateWeight = 6;

    private const int AlwaysAgrees = 100;

    /// <summary>Готовит писателя к бою с гостем.</summary>
    /// <param name="author">Писатель, каким за него играют.</param>
    /// <param name="data">Что в нём меняется.</param>
    /// <param name="skills">Его приёмы: светлые или те, что испортил гость.</param>
    /// <param name="all">Все приёмы игры: из них берутся варианты приёма с выбором.</param>
    /// <param name="canTalk">Согласится ли он остановить бой разговором.</param>
    public static FighterProfile Prepare(
        FighterProfile author, RivalData data, IEnumerable<Skill> skills,
        IReadOnlyDictionary<string, Skill> all, bool canTalk)
    {
        var known = skills.ToArray();
        // Герой выбирает между вариантами приёма, а у противника каждый вариант — свой приём
        var habits = known.Concat(known.SelectMany(s => s.Choices).Select(id => all[id])).Where(CanWield).ToDictionary(
            s => s.Id, s => s.OncePerBattle ? UltimateWeight : SkillWeight);
        habits[Duel.StrikeHabit] = StrikeWeight;
        habits[Duel.GuardHabit] = GuardWeight;
        return author with
        {
            Will = data.Will,
            StrikeDamage = data.StrikeDamage ?? author.StrikeDamage,
            Hint = data.Hint,
            Lines = Voice(data, known),
            Skills = [.. known.Select(s => s.Id)],
            Habits = habits,
            TalkEndsAt = canTalk ? AlwaysAgrees : 0,
            // Свеча горит только у героя, а на панели закрыла бы убеждённость противника
            CandleTurns = 0,
        };
    }

    /// <summary>Приём он сопровождает теми же словами, что и герой.</summary>
    private static Dictionary<string, IReadOnlyList<string>> Voice(RivalData data, IEnumerable<Skill> skills)
    {
        var lines = new Dictionary<string, IReadOnlyList<string>>(data.Lines);
        foreach (var skill in skills.Where(s => s.Quote.Length > 0))
        {
            lines.TryAdd(skill.Id, [skill.Quote]);
        }

        return lines;
    }

    /// <summary>
    /// Есть ли противнику толк от приёма. Одни нужны, чтобы читать намерения, другие требуют выбора,
    /// третьи дают лишнее действие, а четвёртые зовут второго бойца: ни того ни другого у противника не бывает.
    /// </summary>
    internal static bool CanWield(Skill skill) =>
        skill is
        {
            NeedsPick: false,
            Dreams: false,
            Postpones: false,
            Cradles: false,
            RepeatsIntent: false,
            Scatters: false,
            ReturnsUltimate: false,
            RewindTurns: 0,
            ForesightTurns: 0,
            ActionsEachTurn: 0,
            FreesBelow: 0,
            SkipTurns: 0,
            LosesBook: false,
            FreeSkillTurns: 0,
            LightningDamage: 0,
            AllyTurns: 0,
            PuppetTurns: 0,
        }
        && skill.DiagnosisPercent == 0
        && (skill.MoreActions == 0 || skill.IsAttack || skill.IsHealing || skill.ArmorTurns > 0
            || skill.MirrorTurns > 0 || skill.SilentTurns > 0 || skill.BoostHits > 0
            || skill.DodgeHits > 0 || skill.UndyingTurns > 0);
}

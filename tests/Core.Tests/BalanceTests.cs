using DoomedMasters.Core.Battle;
using Xunit.Abstractions;

namespace DoomedMasters.Core.Tests;

/// <summary>Сотни боёв с разной тактикой: думать должно быть выгоднее, чем просто бить.</summary>
public class BalanceTests(ITestOutputHelper output)
{
    private const int Fights = 400;
    private static readonly PlayerAction Strike = new(ActionKind.Strike);
    private static readonly PlayerAction Guard = new(ActionKind.Guard);

    [Fact]
    public void Учебный_бой_нельзя_провалить_защищаясь_от_топора()
    {
        var (wins, turns) = Play("raskolnikov", [], 0, Careful);
        Assert.True(wins >= 95, $"побед {wins}%");
        Assert.InRange(turns, 4, 10);
        var (blunt, _) = Play("raskolnikov", [], 0, d => d.Player.CanStrike ? Strike : Guard);
        Assert.True(blunt >= 70, $"новичок одними ударами выигрывает {blunt}%");
    }

    [Fact]
    public void Против_Свидригайлова_тактика_важнее_напора()
    {
        string[] skills = ["right", "trembling"];
        var (strikes, _) = Play("svidrigailov", skills, 0, d => d.Player.CanStrike ? Strike : Guard);
        var (greedy, _) = Play("svidrigailov", skills, 0, Greedy);
        var (careful, turns) = Play("svidrigailov", skills, 0, Careful);
        var (prepared, _) = Play("svidrigailov", skills, 3, Careful);
        output.WriteLine($"удары {strikes}, напор {greedy}, с умом {careful}, с запасом {prepared}");

        Assert.True(strikes <= 10, $"одними ударами {strikes}%");
        Assert.True(careful >= greedy + 10, $"с умом {careful}%, напором {greedy}%");
        Assert.InRange(careful, 80, 98);
        Assert.InRange(turns, 6, 14);
    }

    public static TheoryData<string, string[]> Bosses() => new()
    {
        { "devil", ["devil"] },
        { "devil", ["right", "trembling", "spider", "devil"] },
        { "devil", ["temptation", "demons", "go", "brother", "beauty", "idiot", "devil"] },
        { "verkhovensky", ["temptation"] },
        { "verkhovensky", ["right", "trembling", "lazarus", "temptation"] },
        { "verkhovensky", ["devil", "sins", "ticket", "brother", "beauty", "resurrection", "temptation"] },
        { "svidrigailov", ["devil", "sins", "inquisitor", "right", "trembling"] },
    };

    [Theory]
    [MemberData(nameof(Bosses))]
    public void Босса_побеждают_умом_в_любом_порядке_книг(string enemy, string[] skills)
    {
        var (strikes, _) = Play(enemy, skills, 0, d => d.Player.CanStrike ? Strike : Guard);
        var (careful, turns) = Play(enemy, skills, 0, Thoughtful);
        output.WriteLine($"удары {strikes}, с умом {careful}, ходов {turns}");
        Assert.True(strikes <= 15, $"одними ударами {strikes}%");
        Assert.InRange(careful, 70, 100);
        Assert.InRange(turns, 5, 24);
    }

    private (int Wins, double Turns) Play(
        string enemy, string[] skills, int resource, Func<Duel, PlayerAction> tactic)
    {
        var (wins, turns) = (0, 0);
        for (var seed = 0; seed < Fights; seed++)
        {
            var duel = TestData.Fight(enemy, skills, seed, resource);
            while (duel.Phase is BattlePhase.PlayerTurn or BattlePhase.LastWord)
            {
                var action = duel.Phase == BattlePhase.LastWord
                    ? new PlayerAction(ActionKind.Argue)
                    : tactic(duel);
                turns += duel.Act(action).Count(e => e.Kind == BattleEventKind.TurnStarted);
            }

            wins += duel.Outcome == BattleOutcome.Lost ? 0 : 1;
        }

        output.WriteLine($"{enemy}: побед {wins * 100 / Fights}%, ходов {turns / (double)Fights}");
        return (wins * 100 / Fights, turns / (double)Fights);
    }

    private static PlayerAction Greedy(Duel duel) => BestSkill(duel) ?? Strike;

    private static PlayerAction Careful(Duel duel)
    {
        if (duel.Enemy.Reflecting)
        {
            return Strike;
        }

        var axeIsComing = duel.EnemyIntent is not (Duel.StrikeHabit or Duel.GuardHabit);
        if (axeIsComing && !duel.Player.Reflecting)
        {
            var trembling = new PlayerAction(ActionKind.Skill, "trembling");
            return duel.CanAct(trembling) ? trembling : Guard;
        }

        return duel.Enemy.Guarding ? Strike : BestSkill(duel) ?? Strike;
    }

    /// <summary>Человек с полным набором: лечится вовремя, бьёт в слабость, защищается от приёмов.</summary>
    private static PlayerAction Thoughtful(Duel duel)
    {
        var skills = duel.Player.Profile.Skills
            .Select(id => TestData.Game.Skills[id])
            .Where(s => duel.CanAct(new PlayerAction(ActionKind.Skill, s.Id)))
            .ToArray();
        var (hero, enemy) = (duel.Player, duel.Enemy);
        var danger = duel.EnemyIntent is not (Duel.StrikeHabit or Duel.GuardHabit or Duel.LostHabit);
        var hurt = hero.WillPercent < 45 && hero.Effects is { HealingWounds: false, RegenTurns: 0 };
        var heal = skills.Where(s => (s.IsHealing || s.HealsByDamage) && s.HealFoe == 0)
            .MaxBy(s => s.Cost);
        // Возврат ловит только первый удар, против «Легиона» он бесполезен
        var swarm = danger && TestData.Game.Skills[duel.EnemyIntent].Hits > 1;
        var mirror = skills.Where(s => s.ReflectPercent > 0 && !hero.Reflecting && !swarm)
            .MaxBy(Power);
        var control = skills.Where(s => s.Daze != Daze.None).MaxBy(Power);
        var attack = skills.Where(s => s.IsAttack && !s.HealsFully).MaxBy(Power);
        var pick = enemy.Reflecting ? null
            : hurt && heal is not null ? heal
            : danger && hero.Reflecting && !swarm ? attack
            : danger ? mirror ?? (enemy.Steady ? null : control)
            : enemy.Guarding ? null
            : attack;
        return pick is not null ? new PlayerAction(ActionKind.Skill, pick.Id)
            : !hero.CanStrike || (danger && !enemy.Reflecting && (swarm || !hero.Reflecting)) ? Guard
            : Strike;

        // Слабость ценнее урона: даёт ещё действие и приближает «Последнее слово»
        double Power(Skill skill) => (skill.SwarmTurns * skill.SwarmDamage
            + (skill.Theme == enemy.Profile.Weakness ? skill.Damage * 1.5 + 16 : skill.Damage))
            / hero.CostOf(skill);
    }

    private static PlayerAction? BestSkill(Duel duel) => duel.Player.Profile.Skills
        .Select(id => new PlayerAction(ActionKind.Skill, id))
        .LastOrDefault(duel.CanAct);
}

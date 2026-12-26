using DoomedMasters.Core.Battle;

namespace DoomedMasters.Core.Tests;

public class DuelTests
{
    private static readonly PlayerAction Strike = new(ActionKind.Strike);
    private static readonly PlayerAction Guard = new(ActionKind.Guard);

    private static FighterProfile Dummy(string habit = Duel.GuardHabit, int will = 500) =>
        TestData.Game.Fighters["svidrigailov"] with
        {
            Will = will,
            Habits = new Dictionary<string, int> { [habit] = 1 },
        };

    private static PlayerAction Use(string skill) => new(ActionKind.Skill, skill);

    [Theory]
    [InlineData(Theme.None, false, 20)]
    [InlineData(Theme.Guilt, false, 30)]
    [InlineData(Theme.Fear, false, 10)]
    [InlineData(Theme.Faith, false, 20)]
    [InlineData(Theme.Guilt, true, 10)]
    public void Урон_зависит_от_темы_и_защиты(Theme theme, bool guarded, int expected)
    {
        var fighters = TestData.Game.Fighters;
        var hit = DamageRule.Resolve(
            20, theme, fighters["dostoevsky"], fighters["svidrigailov"], guarded);
        Assert.Equal(expected, hit.Damage);
    }

    [Fact]
    public void Личный_спор_отменяет_стойкость_и_складывается_со_слабостью()
    {
        var hero = TestData.Game.Fighters["dostoevsky"];
        var enemy = TestData.Game.Fighters["svidrigailov"];
        Assert.Equal(30, DamageRule.Resolve(20, Theme.Guilt, enemy, hero, false).Damage);
        Assert.Equal(40, DamageRule.Resolve(20, Theme.Absurd, enemy, hero, false).Damage);
    }

    [Fact]
    public void Слабость_даёт_одно_дополнительное_действие_за_ход()
    {
        var duel = TestData.Fight(Dummy(Duel.StrikeHabit), ["right"], 1, 5);
        Assert.Contains(duel.Act(Use("right")), e => e.Kind == BattleEventKind.ExtraAction);
        Assert.Equal(2, duel.Enemy.Conviction);
        Assert.DoesNotContain(duel.Act(Use("right")), e => e.Kind == BattleEventKind.ExtraAction);
        Assert.Equal(82, duel.Player.Will);
    }

    [Fact]
    public void Подполье_удешевляет_приём_после_раны_но_не_ниже_единицы()
    {
        var duel = TestData.Fight(Dummy(Duel.StrikeHabit), ["right"], 1, 2);
        var skill = TestData.Game.Skills["right"];
        Assert.Equal(2, duel.Player.CostOf(skill));
        duel.Act(Strike);
        Assert.Equal(1, duel.Player.CostOf(skill));
        duel.Act(Use("right"));
        Assert.Equal(2, duel.Player.CostOf(skill));
    }

    [Fact]
    public void Возврат_отдаёт_один_удар_нападавшему()
    {
        var duel = TestData.Fight(Dummy(Duel.StrikeHabit), ["trembling"], 1, 5);
        duel.Act(Use("trembling"));
        var before = duel.Enemy.Will;
        duel.Act(Guard);
        Assert.Equal(100, duel.Player.Will);
        Assert.Equal(before - 18, duel.Enemy.Will);
        Assert.False(duel.Player.Reflecting);
        duel.Act(Strike);
        Assert.Equal(82, duel.Player.Will);
    }

    [Fact]
    public void Лазарь_лечит_на_величину_удара_и_только_раз_за_бой()
    {
        var duel = TestData.Fight(Dummy(Duel.StrikeHabit), ["lazarus"], 1, 0);
        while (duel.Player.Will > 40 || duel.Player.Resource < 5)
        {
            duel.Act(Strike);
        }

        var before = duel.Player.Will;
        var healed = duel.Act(Use("lazarus")).Single(e => e.Kind == BattleEventKind.Healed);
        Assert.Equal(53, healed.Amount);
        Assert.Equal(before + 53, healed.Player.Will);
        for (var i = 0; i < 5; i++)
        {
            duel.Act(Guard);
        }

        Assert.False(duel.CanAct(Use("lazarus")));
    }

    [Fact]
    public void Паук_отнимает_предел_воли_но_не_убивает_хозяина()
    {
        var duel = TestData.Fight(Dummy(), ["spider"], 1, 5);
        duel.Act(Use("spider"));
        Assert.Equal((80, 80), (duel.Player.Will, duel.Player.MaxWill));

        var fighter = new Fighter(TestData.Game.Fighters["dostoevsky"], 0);
        fighter.Hurt(95);
        fighter.PayToll(20);
        Assert.Equal(1, fighter.Will);
    }

    [Fact]
    public void Выдержанный_приём_отнимает_убеждённость_и_ведёт_к_последнему_слову()
    {
        var duel = TestData.Fight("raskolnikov", []);
        while (duel.Phase == BattlePhase.PlayerTurn)
        {
            duel.Act(Guard);
        }

        Assert.Equal(BattlePhase.LastWord, duel.Phase);
        Assert.False(duel.CanAct(Strike));
        var will = duel.Enemy.Will;
        duel.Act(new PlayerAction(ActionKind.Argue));
        Assert.Equal(will - 25, duel.Enemy.Will);
        Assert.Equal(duel.Enemy.Profile.Conviction, duel.Enemy.Conviction);
        Assert.Equal(BattlePhase.PlayerTurn, duel.Phase);
    }

    [Theory]
    [InlineData(ActionKind.Spare, BattleOutcome.Spared)]
    [InlineData(ActionKind.Finish, BattleOutcome.Killed)]
    public void Свидригайлов_просит_закончить_и_исход_решает_игрок(
        ActionKind choice, BattleOutcome expected)
    {
        var duel = TestData.Fight(Dummy(will: 60) with { PleadsAt = 90 }, [], 1, 0);
        duel.Act(Strike);
        Assert.Equal(BattlePhase.FinalChoice, duel.Phase);
        duel.Act(new PlayerAction(choice));
        Assert.Equal((BattlePhase.Over, expected), (duel.Phase, duel.Outcome));
        Assert.Throws<InvalidOperationException>(() => duel.Act(Strike));
    }

    [Fact]
    public void Поражение_заканчивает_бой()
    {
        var duel = TestData.Fight(Dummy(Duel.StrikeHabit), [], 1, 0);
        while (duel.Phase != BattlePhase.Over)
        {
            duel.Act(Strike);
        }

        Assert.Equal(BattleOutcome.Lost, duel.Outcome);
    }
}

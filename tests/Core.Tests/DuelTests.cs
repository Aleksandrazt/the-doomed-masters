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
        var hit = duel.Act(Strike);
        Assert.Contains(hit, e => e.Player.Underground);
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
    [InlineData(ActionKind.Argue)]
    [InlineData(ActionKind.Speak)]
    public void Засомневавшись_после_своего_хода_противник_теряет_следующий(ActionKind word)
    {
        var duel = TestData.Fight("raskolnikov", []);
        while (duel.Phase == BattlePhase.PlayerTurn)
        {
            duel.Act(Guard);
        }

        duel.Act(new PlayerAction(word));
        Assert.Equal(Duel.LostHabit, duel.EnemyIntent);
        var will = duel.Player.Will;
        var events = duel.Act(Strike);
        Assert.Contains(events, e => e is { Kind: BattleEventKind.TurnLost, Subject: Side.Enemy });
        Assert.Equal(will, duel.Player.Will);
        Assert.NotEqual(Duel.LostHabit, duel.EnemyIntent);
    }

    [Fact]
    public void Засомневавшись_в_ход_игрока_противник_теряет_ход_сразу()
    {
        var duel = TestData.Fight(Dummy(will: 500), [], 1, 0);
        duel.Enemy.DropConviction();
        while (duel.Enemy.Conviction > 0)
        {
            duel.Enemy.DropConviction();
        }

        duel.Act(Strike);
        Assert.Equal(BattlePhase.LastWord, duel.Phase);
        var events = duel.Act(new PlayerAction(ActionKind.Argue));
        Assert.Contains(events, e => e is { Kind: BattleEventKind.TurnLost, Subject: Side.Enemy });
        Assert.NotEqual(Duel.LostHabit, duel.EnemyIntent);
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

    [Theory]
    [InlineData(0, false)]
    [InlineData(40, true)]
    public void Несогласного_не_уговорить_даже_на_последней_воле(int talkEndsAt, bool agrees)
    {
        var hero = TestData.Game.Fighters["dostoevsky"] with { Will = 5000, Skills = [] };
        var foe = TestData.Game.Fighters["raskolnikov"] with
        {
            Will = 1 + (hero.StrikeDamage * 20),
            TalkEndsAt = talkEndsAt,
            Conviction = 1,
            Weakness = Theme.None,
            Habits = new Dictionary<string, int> { ["right"] = 1 },
        };
        var duel = new Duel(hero, foe, TestData.Game.Skills, new Random(1));
        while (duel.Phase == BattlePhase.PlayerTurn)
        {
            duel.Act(duel.Enemy.Will > 1 && duel.CanAct(Strike) ? Strike : Guard);
        }

        Assert.Equal((BattlePhase.LastWord, 1), (duel.Phase, duel.Enemy.Will));
        Assert.Equal(agrees, duel.CanTalkOut);
        duel.Act(new PlayerAction(ActionKind.Speak));
        Assert.Equal(agrees, duel.Outcome == BattleOutcome.Talked);
    }

    [Fact]
    public void Обещанный_порог_разговора_точен()
    {
        var foe = Dummy(will: 145) with { TalkEndsAt = 40, Conviction = 0 };
        var limit = TestData.Fight(foe, [], 1, 0).TalkLimit;
        Assert.True(limit * 100 / 145 <= 40);
        Assert.True((limit + 1) * 100 / 145 > 40);
    }

    [Fact]
    public void Бой_нельзя_тянуть_бесконечно()
    {
        // Ни тот ни другой не может победить: защита гасит всё, а лечение возвращает остальное
        var foe = Dummy(Duel.GuardHabit, will: 5000) with { Conviction = 0, Skills = [], StrikeDamage = 0 };
        var duel = TestData.Fight(foe, [], 1, 0);
        var turns = 0;
        var tired = new List<int>();
        while (duel.Phase != BattlePhase.Over && ++turns < 200)
        {
            tired.AddRange(duel.Act(Guard).Where(e => e is { Kind: BattleEventKind.Tired, Subject: Side.Player })
                .Select(e => e.Amount));
            Assert.True(turns > 20 || tired.Count == 0, "обычный бой усталости не знает");
        }

        Assert.InRange(turns, 30, 60);
        Assert.Equal(tired.Order(), tired);
    }

    [Fact]
    public void С_Ларрой_говорят_хотя_бы_трижды() =>
        Assert.Equal(3, TestData.Game.Fighters["larra"].WithEdge(3).Talks);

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

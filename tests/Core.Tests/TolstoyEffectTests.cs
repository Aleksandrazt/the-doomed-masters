using DoomedMasters.Core.Battle;

namespace DoomedMasters.Core.Tests;

public class TolstoyEffectTests
{
    private static readonly PlayerAction Strike = new(ActionKind.Strike);
    private static readonly PlayerAction Guard = new(ActionKind.Guard);
    private static readonly PlayerAction Read = new(ActionKind.Read);

    private static PlayerAction Use(string skill) => new(ActionKind.Skill, skill);

    /// <summary>Противник без слабостей, который только бьёт на 20.</summary>
    private static FighterProfile Foe(string habit = Duel.StrikeHabit) => TestData.Game.Fighters["past"] with
    {
        Will = 500,
        Weakness = Theme.None,
        Resistance = Theme.None,
        StrikeDamage = 20,
        Rises = 0,
        WillPerExtraSkill = 0,
        Skills = ["care", "pity", "secret"],
        Habits = new Dictionary<string, int> { [habit] = 1 },
    };

    private static Duel Against(FighterProfile foe, params string[] skills) =>
        TestData.Fight(foe, skills, 1, 5);

    [Fact]
    public void Игрушка_лечит_и_снимает_только_самое_тяжёлое()
    {
        var duel = Against(Foe(), "toy");
        duel.Act(Strike);
        duel.Act(Strike);
        duel.Player.Effects = new Effects { NoHealing = true, WeakTurns = 5 };
        duel.Act(Use("toy"));
        Assert.False(duel.Player.Effects.NoHealing);
        Assert.True(duel.Player.Effects.WeakTurns > 0);
    }

    [Fact]
    public void Свеча_поднимает_с_полным_запасом()
    {
        var duel = Against(Foe() with { StrikeDamage = 200 }, "candle");
        duel.Act(Use("candle"));
        Assert.Equal((40, 5), (duel.Player.Will, duel.Player.Resource));
        duel.Act(Strike);
        Assert.Equal(BattleOutcome.Lost, duel.Outcome);
    }

    [Fact]
    public void Не_помню_стирает_эффекты_у_обоих_и_чужой_запас()
    {
        var duel = Against(Foe("care") with { StartResource = 5 }, "forget");
        duel.Player.Effects = new Effects { WeakTurns = 3 };
        duel.Enemy.Effects = new Effects { RegenTurns = 3, RegenAmount = 5 };
        duel.Act(Use("forget"));
        Assert.Equal(Effects.Empty, duel.Player.Effects);
        Assert.Equal(Effects.Empty, duel.Enemy.Effects);
        Assert.Equal(1, duel.Enemy.Resource);
    }

    [Fact]
    public void Дуб_бьёт_через_ход_и_пока_держит_удар()
    {
        var duel = Against(Foe(), "oak");
        duel.Act(Use("oak"));
        Assert.Equal((88, 500), (duel.Player.Will, duel.Enemy.Will));
        duel.Act(Strike);
        Assert.Equal((76, 500 - 8 - 42), (duel.Player.Will, duel.Enemy.Will));
        duel.Act(Strike);
        Assert.Equal(56, duel.Player.Will);
    }

    [Fact]
    public void В_мире_два_хода_никто_не_бьёт_а_потом_приходит_удар()
    {
        var duel = Against(Foe(), "peace", "war");
        duel.Player.Await(new Later("war", 1, 32, 0, false, Theme.Fear));
        duel.Act(Use("peace"));
        Assert.Equal(Duel.WaitHabit, duel.ShownIntent);
        Assert.False(duel.CanAct(Strike));
        Assert.False(duel.CanAct(Use("war")));
        duel.Act(Guard);
        Assert.Equal((100, 500 - 66 - 32), (duel.Player.Will, duel.Enemy.Will));
        duel.Act(Strike);
        Assert.Equal(80, duel.Player.Will);
    }

    [Fact]
    public void Вечное_небо_забирает_следующий_ход()
    {
        var duel = Against(Foe(), "sky");
        duel.Act(Use("sky"));
        Assert.Equal((60, 0, 500 - 82), (duel.Player.Will, duel.Player.Resource, duel.Enemy.Will));
    }

    [Fact]
    public void Сто_рублей_возвращают_половину_потерянного_за_прошлый_ход()
    {
        var duel = Against(Foe() with { StrikeDamage = 40 }, "rubles");
        duel.Act(Strike);
        var events = duel.Act(Use("rubles"));
        Assert.Contains(events, e => e is { Kind: BattleEventKind.Healed, Amount: 12 + 20 });
    }

    [Fact]
    public void Жить_дальше_даёт_ровно_два_действия()
    {
        var duel = Against(Foe(), "live_on");
        duel.Act(Use("live_on"));
        duel.Act(Strike);
        Assert.Equal(100, duel.Player.Will);
        duel.Act(Strike);
        Assert.Equal(80, duel.Player.Will);
        duel.Act(Strike);
        Assert.Equal(60, duel.Player.Will);
    }

    [Fact]
    public void Следом_возвращает_обоих_на_три_хода_назад_но_не_ульту()
    {
        var duel = Against(Foe(), "follow");
        for (var turn = 0; turn < 4; turn++)
        {
            duel.Act(Strike);
        }

        var events = duel.Act(Use("follow"));
        var after = events.Single(e => e.Kind == BattleEventKind.Rewound);
        Assert.Equal((80, 500 - 8), (after.Player.Will, after.Enemy.Will));
        // Ход остаётся за игроком: новое намерение он видит до удара, а не после
        Assert.Equal((80, 5), (duel.Player.Will, duel.Player.Resource));
        Assert.False(duel.CanAct(Use("follow")));
        duel.Act(Strike);
        Assert.Equal(60, duel.Player.Will);
    }

    [Fact]
    public void Следом_возвращает_и_того_кто_уже_вставал()
    {
        var duel = Against(Foe() with { Will = 20, Rises = 1, StrikeDamage = 0 }, "follow");
        duel.Act(Strike);
        duel.Act(Strike);
        duel.Act(Strike);
        Assert.Equal(0, duel.Enemy.RisesLeft);
        duel.Act(Use("follow"));
        Assert.Equal((20, 1), (duel.Enemy.Will, duel.Enemy.RisesLeft));
    }

    [Fact]
    public void Ширма_не_продлевает_себя_за_счёт_Дуба()
    {
        var duel = Against(Foe(), "screen", "oak");
        duel.Act(Use("screen"));
        duel.Act(Use("oak"));
        Assert.Equal(90, duel.Player.Will);
        duel.Act(Strike);
        Assert.Equal(78, duel.Player.Will);
        duel.Act(Strike);
        Assert.Equal(58, duel.Player.Will);
    }

    [Fact]
    public void Ширма_не_занимает_хода_и_гасит_половину_одного_ответа()
    {
        var duel = Against(Foe(), "screen");
        duel.Act(Use("screen"));
        Assert.Equal(100, duel.Player.Will);
        duel.Act(Strike);
        Assert.Equal(90, duel.Player.Will);
        duel.Act(Strike);
        Assert.Equal(70, duel.Player.Will);
    }

    [Fact]
    public void Свет_возвращает_удар_и_не_пускает_урон()
    {
        var duel = Against(Foe(), "light");
        duel.Act(Use("light"));
        duel.Act(Guard);
        Assert.Equal((100, 500 - 30), (duel.Player.Will, duel.Enemy.Will));
        duel.Act(Strike);
        Assert.Equal(80, duel.Player.Will);
    }

    [Fact]
    public void Прилично_копит_урон_три_хода_и_отдаёт_весь_сразу()
    {
        var duel = Against(Foe(), "decorously");
        duel.Act(Use("decorously"));
        duel.Act(Strike);
        duel.Act(Strike);
        Assert.Equal((100, 40), (duel.Player.Will, duel.Player.Effects.DeferredDamage));
        var events = duel.Act(Strike);
        Assert.Contains(events, e => e is { Kind: BattleEventKind.DeferredCame, Amount: 60 });
        Assert.Equal((40, 0), (duel.Player.Will, duel.Player.Effects.DeferredDamage));
    }

    [Fact]
    public void Непротивление_отнимает_убеждённость_не_чаще_раза_в_три_хода()
    {
        var duel = Against(Foe() with { StrikeDamage = 2 });
        duel.Act(Guard);
        Assert.Equal(2, duel.Enemy.Conviction);
        duel.Act(Guard);
        duel.Act(Guard);
        Assert.Equal(2, duel.Enemy.Conviction);
        duel.Act(Guard);
        Assert.Equal(1, duel.Enemy.Conviction);
    }

    [Fact]
    public void У_других_писателей_непротивления_нет()
    {
        var duel = TestData.Fight(TestData.Game.Fighters["buyer"] with
        {
            Habits = new Dictionary<string, int> { [Duel.StrikeHabit] = 1 },
        }, [], 1, 0);
        var before = duel.Enemy.Conviction;
        duel.Act(Guard);
        Assert.Equal(before, duel.Enemy.Conviction);
    }

    [Fact]
    public void Слух_растёт_с_каждым_ходом()
    {
        var duel = Against(Foe() with { StrikeDamage = 10, GrowsBy = 3 });
        duel.Act(Strike);
        Assert.Equal(90, duel.Player.Will);
        duel.Act(Strike);
        Assert.Equal(77, duel.Player.Will);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void Каждую_тайну_произносят_один_раз(int secrets)
    {
        var foe = Foe("secret") with { StartResource = 5, StrikeDamage = 1, Conviction = 0, Edge = EdgeKind.Secrets };
        var duel = Against(foe.WithEdge(secrets));
        var told = 0;
        for (var turn = 0; turn < 5 && duel.Outcome == BattleOutcome.None; turn++)
        {
            told += duel.Act(Guard).Count(e => e is { Kind: BattleEventKind.SkillUsed, SkillId: "secret" });
        }

        Assert.Equal(secrets, told);
    }

    [Fact]
    public void Тень_повторяет_прошлое_действие_игрока()
    {
        var shadow = TestData.Game.Fighters["father_shadow"] with { Will = 500, WillPerExtraSkill = 0 };
        var duel = Against(shadow, "war", "toy");
        Assert.Equal(Duel.StrikeHabit, duel.EnemyIntent);
        duel.Act(Use("war"));
        Assert.Equal("war", duel.EnemyIntent);
        var events = duel.Act(Guard);
        Assert.Contains(events, e => e is { Kind: BattleEventKind.Damaged, Subject: Side.Player, Amount: 10 });
        Assert.Equal(Duel.GuardHabit, duel.EnemyIntent);
        duel.Act(Guard);
        Assert.Equal(Duel.StrikeHabit, duel.EnemyIntent);
        duel.Act(Use("toy"));
        Assert.Equal("toy", duel.EnemyIntent);
        Assert.Contains(duel.Act(Strike), e => e is { Kind: BattleEventKind.Healed, Subject: Side.Enemy });
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(2, 4)]
    public void Прошлое_встаёт_ещё_раз_за_каждый_непрошеный_подарок(int gifts, int falls)
    {
        var past = TestData.Game.Fighters["past"] with { Will = 8, StrikeDamage = 0, Skills = [] };
        var duel = Against(past.WithEdge(gifts) with { Habits = Foe().Habits });
        var strikes = 0;
        while (duel.Outcome == BattleOutcome.None)
        {
            duel.Act(Strike);
            strikes++;
        }

        Assert.Equal(falls, strikes);
    }

    [Fact]
    public void Приличие_сначала_пугает_зря_и_правду_видно_после_чтения()
    {
        var liar = TestData.Game.Fighters["decorum"] with { LiePercent = 100, StartResource = 5 };
        var duel = Against(liar with { Habits = new Dictionary<string, int> { ["courtesy"] = 1 } });
        Assert.Equal((Duel.StrikeHabit, "courtesy", false),
            (duel.EnemyIntent, duel.ShownIntent, duel.IntentIsSure));
        duel.Act(Strike);
        Assert.Equal(("courtesy", Duel.GuardHabit, false),
            (duel.EnemyIntent, duel.ShownIntent, duel.IntentIsSure));
        duel.Act(Read);
        Assert.Equal(("courtesy", true), (duel.ShownIntent, duel.IntentIsSure));
        duel.Act(Guard);
        Assert.False(duel.IntentIsSure);
    }

    [Fact]
    public void Точный_перевод_раскрывает_один_настоящий_удар()
    {
        var liar = TestData.Game.Fighters["decorum"] with { LiePercent = 100, StartResource = 5 };
        var duel = Against(liar.WithEdge(1) with { Habits = new Dictionary<string, int> { ["courtesy"] = 1 } });
        Assert.False(duel.IntentIsSure);
        duel.Act(Guard);
        Assert.Equal(("courtesy", true), (duel.ShownIntent, duel.IntentIsSure));
        duel.Act(Guard);
        Assert.False(duel.IntentIsSure);
    }
}

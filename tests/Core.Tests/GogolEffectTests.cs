using DoomedMasters.Core.Battle;

namespace DoomedMasters.Core.Tests;

public class GogolEffectTests
{
    private static readonly PlayerAction Strike = new(ActionKind.Strike);
    private static readonly PlayerAction Guard = new(ActionKind.Guard);
    private static readonly PlayerAction Look = new(ActionKind.Look);

    private static PlayerAction Use(string skill) => new(ActionKind.Skill, skill);

    /// <summary>Противник без слабостей, который делает только одно.</summary>
    private static FighterProfile Foe(string habit = Duel.StrikeHabit) => TestData.Game.Fighters["buyer"] with
    {
        Will = 500,
        Weakness = Theme.None,
        Resistance = Theme.None,
        StrikeDamage = 10,
        TalkEndsAt = 0,
        WillPerExtraSkill = 0,
        Skills = ["concession", "rank", "loan", "lure"],
        Habits = new Dictionary<string, int> { [habit] = 1 },
    };

    private static Duel Against(FighterProfile foe, params string[] skills) =>
        TestData.Fight(foe, skills, 1, 5);

    [Fact]
    public void Морок_уводит_мимо_ровно_один_удар()
    {
        var duel = Against(Foe(), "haze");
        var events = duel.Act(Use("haze"));
        Assert.Contains(events, e => e is { Kind: BattleEventKind.Missed, Subject: Side.Enemy });
        Assert.Equal(100, duel.Player.Will);
        duel.Act(Strike);
        Assert.Equal(90, duel.Player.Will);
    }

    [Fact]
    public void Круг_два_хода_держит_удар_и_чужие_эффекты()
    {
        var duel = Against(Foe(), "circle");
        duel.Act(Use("circle"));
        Assert.Equal(100, duel.Player.Will);
        duel.Act(Strike);
        Assert.Equal(95, duel.Player.Will);
        duel.Act(Strike);
        Assert.Equal(85, duel.Player.Will);

        var called = Against(Foe("lure") with { StartResource = 5 }, "circle");
        called.Act(Use("circle"));
        var held = called.Act(Strike);
        Assert.Contains(held, e => e is { Kind: BattleEventKind.Unshaken, Subject: Side.Player });
        Assert.Equal(Daze.None, called.Player.Daze);
    }

    [Fact]
    public void Петух_снимает_дурное_и_оставляет_хорошее()
    {
        var duel = Against(Foe(), "rooster");
        duel.Player.Effects = new Effects { NoHealing = true, SkillToll = 8, WeakTurns = 3, ReviveWill = 30 };
        duel.Act(Use("rooster"));
        Assert.Equal((false, 0, 0, 30), (duel.Player.Effects.NoHealing, duel.Player.Effects.SkillToll,
            duel.Player.Effects.WeakTurns, duel.Player.Effects.ReviveWill));
        Assert.True(duel.Enemy.Effects.SwarmTurns > 0);
    }

    [Fact]
    public void Взгляд_Вия_бьёт_через_ход_а_от_закрытого_возвращается()
    {
        var duel = Against(Foe(), "viy");
        var gaze = duel.Act(Use("viy"));
        Assert.Contains(gaze, e => e is { Kind: BattleEventKind.LaterCame, SkillId: "viy" });
        Assert.Equal(500 - 78, duel.Enemy.Will);

        var closed = Against(Foe(Duel.GuardHabit), "viy");
        var back = closed.Act(Use("viy"));
        Assert.Contains(back, e => e is { Kind: BattleEventKind.Backfired, Amount: 39 });
        Assert.Equal((500, 61), (closed.Enemy.Will, closed.Player.Will));
    }

    [Fact]
    public void Без_месяца_противник_один_ход_бьёт_вдвое_слабее()
    {
        var duel = Against(Foe(), "moon");
        duel.Act(Use("moon"));
        Assert.Equal(95, duel.Player.Will);
        duel.Act(Strike);
        Assert.Equal(85, duel.Player.Will);
    }

    [Fact]
    public void Хворостина_бьёт_трижды_и_забирает_весь_запас()
    {
        var duel = Against(Foe() with { StartResource = 4 }, "birch");
        var events = duel.Act(Use("birch"));
        Assert.Equal(3, events.Count(e => e is { Kind: BattleEventKind.Damaged, Subject: Side.Enemy }));
        Assert.Contains(events, e => e is { Kind: BattleEventKind.Stolen, Amount: 4 });
        Assert.Equal(1, duel.Player.Resource);
    }

    [Fact]
    public void Должок_берёт_волю_за_каждый_следующий_приём()
    {
        var duel = Against(Foe(), "debt", "deed");
        duel.Act(Use("debt"));
        Assert.Equal(100, duel.Player.MaxWill);
        duel.Act(Guard);
        duel.Act(Guard);
        duel.Act(Use("deed"));
        Assert.Equal(92, duel.Player.MaxWill);
    }

    [Fact]
    public void Купчая_забирает_запас_и_срывает_задуманный_приём()
    {
        var duel = Against(Foe("concession") with { StartResource = 2 }, "deed");
        Assert.Equal("concession", duel.EnemyIntent);
        var events = duel.Act(Use("deed"));
        Assert.DoesNotContain(events, e => e is { Kind: BattleEventKind.SkillUsed, Subject: Side.Enemy });
        Assert.Equal(5, duel.Player.Resource);
    }

    [Fact]
    public void Тройка_налетает_через_ход()
    {
        var duel = Against(Foe(), "troika");
        duel.Act(Use("troika"));
        Assert.Equal(490, duel.Enemy.Will);
        duel.Act(Guard);
        Assert.Equal(490 - 26, duel.Enemy.Will);
        duel.Act(Guard);
        Assert.Equal(490 - 26, duel.Enemy.Will);
    }

    [Theory]
    [InlineData(1, 12)]
    [InlineData(5, 60)]
    public void Второй_том_сжигает_всё_что_накоплено(int resource, int damage)
    {
        var duel = TestData.Fight(Foe(), ["second_volume"], 1, resource);
        duel.Act(Use("second_volume"));
        Assert.Equal((500 - damage, 0), (duel.Enemy.Will, duel.Player.Resource));
    }

    [Fact]
    public void После_сделки_лечение_не_действует()
    {
        var duel = Against(Foe(), "nose", "bargain");
        duel.Act(Use("nose"));
        duel.Player.Effects = new Effects { NoHealing = true };
        var events = duel.Act(Strike);
        Assert.Contains(events, e => e.Kind == BattleEventKind.HealingBlocked);
        Assert.Equal(80, duel.Player.Will);
    }

    [Fact]
    public void Нос_возвращается_через_ход_с_лечением()
    {
        var duel = Against(Foe() with { StrikeDamage = 30 }, "nose");
        Assert.DoesNotContain(duel.Act(Use("nose")), e => e.Kind == BattleEventKind.Healed);
        Assert.Contains(duel.Act(Strike), e => e is { Kind: BattleEventKind.Healed, Amount: 34 });
    }

    [Theory]
    [InlineData(10, false)]
    [InlineData(20, true)]
    public void Шинель_срывает_только_сильный_удар(int damage, bool torn)
    {
        var duel = Against(Foe() with { StrikeDamage = damage }, "overcoat");
        var events = duel.Act(Use("overcoat"));
        Assert.Equal(torn, events.Any(e => e.Kind == BattleEventKind.RegenTorn));
        Assert.Equal(torn, duel.Player.Effects.RegenTurns == 0);
    }

    [Fact]
    public void Портрет_повторяет_чужой_приём_вдвое_сильнее()
    {
        var duel = Against(Foe("rank") with { StartResource = 2 }, "portrait");
        Assert.False(duel.CanAct(Use("portrait")));
        duel.Act(Guard);
        var events = duel.Act(Use("portrait"));
        Assert.Contains(events, e => e is { Kind: BattleEventKind.SkillUsed, Subject: Side.Player, SkillId: "rank" });
        Assert.Contains(events, e => e is { Kind: BattleEventKind.Damaged, Subject: Side.Enemy, Amount: 32 });
    }

    [Fact]
    public void Из_шкафа_два_хода_дерутся_вещи()
    {
        var duel = Against(Foe(), "wardrobe");
        var events = duel.Act(Use("wardrobe"));
        Assert.Equal(2, events.Count(e => e.Kind == BattleEventKind.PuppetsFought));
        Assert.Equal(500 - 16 - 52, duel.Enemy.Will);
        Assert.Equal(70, duel.Player.Will);
        Assert.True(duel.CanAct(Strike));
    }

    [Fact]
    public void Слепая_попадает_столько_раз_сколько_на_неё_взглянули()
    {
        var blind = Foe() with { MissPercent = 100, Edge = EdgeKind.SureHits };
        var duel = Against(blind.WithEdge(2));
        for (var i = 0; i < 4; i++)
        {
            duel.Act(Strike);
        }

        Assert.Equal(80, duel.Player.Will);
    }

    [Fact]
    public void Удар_ростовщика_лечит_его_самого()
    {
        var duel = Against(Foe() with { DrainPercent = 50 });
        duel.Act(Strike);
        Assert.Equal(500 - 8 + 5, duel.Enemy.Will);
    }

    [Fact]
    public void Вия_нельзя_ранить_но_можно_выстоять()
    {
        var viy = TestData.Game.Fighters["viy"] with { StrikeDamage = 0, Habits = Foe().Habits };
        var duel = Against(viy, "haze", "viy", "moon");
        Assert.False(duel.CanAct(new PlayerAction(ActionKind.Read)));
        duel.Act(Use("moon"));
        for (var turn = 1; turn < viy.EnduresFor; turn++)
        {
            Assert.Equal(BattleOutcome.None, duel.Outcome);
            duel.Act(Strike);
        }

        Assert.Equal((BattleOutcome.Endured, 300), (duel.Outcome, duel.Enemy.Will));
    }

    [Fact]
    public void Взглянуть_можно_только_на_Вия_и_бой_сразу_кончается()
    {
        Assert.False(Against(Foe()).CanAct(Look));
        var duel = Against(TestData.Game.Fighters["viy"]);
        duel.Act(Look);
        Assert.Equal(BattleOutcome.Looked, duel.Outcome);
    }

    [Fact]
    public void Принятые_услуги_прибавляют_удары()
    {
        var foe = Foe("favour") with { StartResource = 5, Skills = ["favour"], Edge = EdgeKind.MoreHits };
        var events = Against(foe.WithEdge(2)).Act(Guard);
        Assert.Equal(4, events.Count(e => e is { Kind: BattleEventKind.Damaged, Subject: Side.Player }));
    }

    [Fact]
    public void Последнее_слово_от_тройки_не_начинает_ход_игрока_дважды()
    {
        var foe = Foe() with { Weakness = Theme.Absurd, Conviction = 1, StrikeDamage = 0 };
        var duel = Against(foe, "troika");
        duel.Player.Await(new Later("troika", 1, 10, 0, false, Theme.Absurd));
        duel.Player.Effects = new Effects { CircleTurns = 3 };
        duel.Act(Strike);
        Assert.Equal(BattlePhase.LastWord, duel.Phase);
        duel.Act(new PlayerAction(ActionKind.Argue));
        Assert.Equal(BattlePhase.PlayerTurn, duel.Phase);
        Assert.Equal(2, duel.Player.Effects.CircleTurns);
    }
}

using DoomedMasters.Core.Battle;

namespace DoomedMasters.Core.Tests;

public class GorkyEffectTests
{
    private static readonly PlayerAction Strike = new(ActionKind.Strike);
    private static readonly PlayerAction Guard = new(ActionKind.Guard);
    private static readonly PlayerAction Talk = new(ActionKind.Talk);

    private static PlayerAction Use(string skill) => new(ActionKind.Skill, skill);

    /// <summary>Противник без слабостей, который только бьёт на 20.</summary>
    private static FighterProfile Foe(string habit = Duel.StrikeHabit) => TestData.Game.Fighters["luka"] with
    {
        Will = 500,
        Weakness = Theme.None,
        Resistance = Theme.None,
        StrikeDamage = 20,
        GrowsBy = 0,
        WillPerExtraSkill = 0,
        Skills = ["comfort", "righteous_land"],
        Habits = new Dictionary<string, int> { [habit] = 1 },
    };

    private static Duel Against(FighterProfile foe, params string[] skills) =>
        TestData.Fight(foe, skills, 1, 5);

    private static Duel Larra(int guests = 0, params string[] skills) => TestData.Fight(
        TestData.Game.Fighters["larra"].WithEdge(guests) with { StrikeDamage = 1, Habits = new Dictionary<string, int> { ["strike"] = 1 } },
        skills, 1, 5);

    [Fact]
    public void Атаки_подряд_сильнее_а_защита_начинает_счёт_заново()
    {
        var duel = Against(Foe());
        var dealt = new List<int>();
        foreach (var action in new[] { Strike, Strike, Strike, Strike, Strike, Guard, Strike })
        {
            var before = duel.Enemy.Will;
            duel.Act(action);
            dealt.Add(before - duel.Enemy.Will);
            duel.Player.Heal(100);
        }

        Assert.Equal([8, 9, 10, 10, 10, 0, 8], dealt);
    }

    [Fact]
    public void Отмотка_возвращает_сон_долг_и_счёт_ударов()
    {
        var duel = Against(Foe("comfort") with { SlipsEvery = 2 }, "follow");
        duel.Player.Hurt(60);
        duel.Act(Strike);
        Assert.True(duel.Enemy.Slips);
        duel.Act(Guard);
        Assert.Equal(2, duel.Player.Drowsiness);
        Assert.True(duel.Enemy.Lent > 0);
        duel.Act(Use("follow"));

        Assert.Equal(0, duel.Player.Drowsiness);
        Assert.Equal(0, duel.Enemy.Lent);
        Assert.False(duel.Enemy.Slips);
    }

    [Fact]
    public void Отверженного_не_ранить_но_и_не_вылечить()
    {
        var duel = Against(Foe(), "outcast", "grass_snake");
        duel.Player.Hurt(50);
        duel.Act(Use("outcast"));
        Assert.Equal(BattlePhase.PlayerTurn, duel.Phase);
        duel.Act(Strike);
        Assert.Equal(50, duel.Player.Will);
        // Уж укрывает, но лечить пока не может
        duel.Act(Use("grass_snake"));
        Assert.Equal(38, duel.Player.Will);
        duel.Act(Strike);
        duel.Player.Gain(5);
        duel.Act(Use("grass_snake"));
        Assert.Equal(38 - 20 + 16 - 12, duel.Player.Will);
    }

    [Fact]
    public void Молодость_усиливает_три_атаки_а_потом_приходит_усталость()
    {
        var foe = Foe();
        var duel = Against(foe, "youth");
        duel.Act(Use("youth"));
        Assert.Equal(50, duel.Player.Bonus);
        for (var i = 0; i < 3; i++)
        {
            duel.Act(Strike);
            duel.Player.Heal(100);
        }

        Assert.Equal(500 - 12 - 13 - 14, duel.Enemy.Will);
        duel.Act(Strike);
        duel.Player.Heal(100);
        Assert.Equal(500 - 39 - 5, duel.Enemy.Will);
        duel.Act(Strike);
        duel.Player.Heal(100);
        duel.Act(Strike);
        Assert.Equal(500 - 39 - 5 - 5 - 10, duel.Enemy.Will);
    }

    [Theory]
    [InlineData(100, 65, 70)]
    [InlineData(11, 45, 1)]
    public void Сердце_Данко_отдаёт_волю_в_удар_но_не_последнюю(int will, int damage, int left)
    {
        var duel = Against(Foe(Duel.GuardHabit), "danko_heart");
        duel.Player.Hurt(100 - will);
        duel.Act(Use("danko_heart"));
        Assert.Equal((500 - damage, left, 100), (duel.Enemy.Will, duel.Player.Will, duel.Player.MaxWill));
    }

    [Fact]
    public void Сам_по_себе_бьёт_вдвое_сильнее_но_забывает_другие_книги()
    {
        var duel = Against(Foe(Duel.GuardHabit), "alone", "youth", "oar", "lower_depths");
        duel.Act(Use("alone"));
        duel.Player.Gain(5);
        Assert.False(duel.CanAct(Use("oar")));
        Assert.False(duel.CanAct(Use("lower_depths")));
        Assert.True(duel.CanAct(Use("youth")));
        duel.Act(Strike);
        Assert.Equal(500 - 16, duel.Enemy.Will);
    }

    [Theory]
    [InlineData("lower_depths", 2)]
    [InlineData("plain_truth", 3)]
    public void Правда_не_даёт_противнику_лечиться_несколько_ходов(string skill, int turns)
    {
        var duel = Against(Foe("comfort"), skill);
        duel.Act(Use(skill));
        for (var turn = 1; turn < turns; turn++)
        {
            Assert.True(duel.Enemy.Effects.CannotHeal);
            duel.Act(Guard);
        }

        var healed = duel.Act(Guard).First(e => e.Kind == BattleEventKind.Healed);
        Assert.Equal((Side.Enemy, 9), (healed.Subject, healed.Amount));
    }

    [Fact]
    public void Правда_бьёт_сквозь_защиту_а_На_дне_нет()
    {
        Assert.Equal(20, DealtToGuarding("plain_truth"));
        Assert.Equal(7, DealtToGuarding("lower_depths"));

        static int DealtToGuarding(string skill)
        {
            var duel = Against(Foe(), skill);
            duel.Enemy.Guarding = true;
            duel.Act(Use(skill));
            return 500 - duel.Enemy.Will;
        }
    }

    [Fact]
    public void После_испорченной_песни_противник_молчит_ровно_два_хода()
    {
        var duel = Against(Foe(), "spoiled_song");
        duel.Act(Use("spoiled_song"));
        Assert.Equal(Duel.LostHabit, duel.EnemyIntent);
        duel.Act(Guard);
        Assert.Equal(Duel.LostHabit, duel.EnemyIntent);
        duel.Act(Strike);
        Assert.Equal((100, Duel.StrikeHabit), (duel.Player.Will, duel.EnemyIntent));
        duel.Act(Strike);
        Assert.Equal(80, duel.Player.Will);
    }

    [Fact]
    public void Весло_не_занимает_хода_но_взмахнуть_им_можно_раз_за_ход()
    {
        var duel = Against(Foe(), "oar");
        duel.Act(Use("oar"));
        Assert.Equal((100, 494), (duel.Player.Will, duel.Enemy.Will));
        Assert.False(duel.CanAct(Use("oar")));
        duel.Act(Strike);
        Assert.True(duel.CanAct(Use("oar")));
    }

    [Fact]
    public void Доля_возвращает_запас_за_удар_и_берёт_его_у_того_у_кого_он_есть()
    {
        var duel = Against(Foe() with { StartResource = 1 }, "share");
        duel.Act(Use("share"));
        Assert.Equal(4, duel.Player.Resource);
        // Единицу отобрали, а ещё одну противник получил за свой удар
        Assert.Equal(1, duel.Enemy.Resource);
    }

    [Fact]
    public void Брат_три_хода_бьётся_рядом_и_принимает_один_удар()
    {
        var duel = Against(Foe(), "sworn_brother");
        duel.Act(Use("sworn_brother"));
        for (var turn = 0; turn < 4; turn++)
        {
            duel.Act(Guard);
        }

        Assert.Equal((500 - (3 * 14), 100 - (3 * 10)), (duel.Enemy.Will, duel.Player.Will));
    }

    [Fact]
    public void Ещё_одно_дело_даёт_два_действия_раз_за_ход_и_каждый_раз_дорожает()
    {
        var duel = Against(Foe(Duel.GuardHabit), "one_more");
        duel.Act(Use("one_more"));
        Assert.Equal((94, 94), (duel.Player.Will, duel.Player.MaxWill));
        duel.Act(Strike);
        Assert.False(duel.CanAct(Use("one_more")));
        duel.Act(Strike);
        Assert.True(duel.CanAct(Use("one_more")));
        duel.Act(Use("one_more"));
        Assert.Equal((82, 82), (duel.Player.Will, duel.Player.MaxWill));
    }

    [Fact]
    public void С_последней_волей_Ещё_одно_дело_не_даёт_ходить_без_конца()
    {
        var duel = Against(Foe(Duel.GuardHabit), "one_more");
        duel.Player.Hurt(99);
        var actions = 0;
        var answered = false;
        while (!answered && actions < 20)
        {
            var action = duel.CanAct(Use("one_more")) ? Use("one_more") : Strike;
            answered = duel.Act(action).Any(e => e.Kind == BattleEventKind.TurnStarted);
            actions++;
        }

        Assert.Equal(3, actions);
    }

    [Fact]
    public void Небо_сначала_снимает_запрет_а_потом_лечит()
    {
        var duel = Against(Foe(Duel.GuardHabit), "outcast", "open_sky");
        duel.Player.Hurt(70);
        duel.Act(Use("outcast"));
        duel.Player.Gain(5);
        duel.Act(Use("open_sky"));
        Assert.Equal(90, duel.Player.Will);
        Assert.False(duel.Player.Effects.CannotHeal);
    }

    [Theory]
    [InlineData("petrel")]
    [InlineData("icarus")]
    [InlineData("danko_heart")]
    [InlineData("one_more")]
    public void Когда_отдать_нечего_о_плате_не_сообщают(string skill)
    {
        var duel = Against(Foe(Duel.GuardHabit), skill);
        duel.Player.Hurt(99);
        Assert.DoesNotContain(duel.Act(Use(skill)), e => e.Kind == BattleEventKind.TollPaid);
    }

    [Theory]
    [InlineData("petrel", 28, 92)]
    [InlineData("icarus", 70, 1)]
    public void Птичьи_удары_ранят_самого_Горького(string skill, int damage, int left)
    {
        var duel = Against(Foe(Duel.GuardHabit), skill);
        duel.Act(Use(skill));
        Assert.Equal((500 - damage, left), (duel.Enemy.Will, duel.Player.Will));
    }

    [Fact]
    public void С_Ларрой_нужно_договорить_и_гости_говорят_за_вас()
    {
        Assert.Equal(4, TalksUntilEnd(0));
        Assert.Equal(3, TalksUntilEnd(1));
        Assert.Equal(3, TalksUntilEnd(3));

        static int TalksUntilEnd(int guests)
        {
            var duel = Larra(guests);
            var said = 0;
            while (duel.Phase == BattlePhase.PlayerTurn)
            {
                duel.Act(Talk);
                said++;
            }

            Assert.Equal(BattleOutcome.Talked, duel.Outcome);
            return said;
        }
    }

    [Fact]
    public void Пока_Ларра_готовит_Сына_орла_слов_он_не_слышит()
    {
        var duel = TestData.Fight(
            TestData.Game.Fighters["larra"] with { Habits = new Dictionary<string, int> { ["eagle_son"] = 1 } }, [], 1, 5);
        var events = duel.Act(Talk);
        Assert.Contains(events, e => e.Kind == BattleEventKind.TalkDrowned);
        Assert.Equal(4, duel.TalksLeft);
    }

    [Fact]
    public void Удар_начинает_разговор_с_Ларрой_заново_а_третий_всё_кончает()
    {
        var duel = Larra(0, "oar", "outcast");
        duel.Act(Talk);
        duel.Act(Strike);
        Assert.Equal((4, 2, 100), (duel.TalksLeft, duel.BlowsLeft, duel.Enemy.Will));
        duel.Act(Use("outcast"));
        duel.Act(Guard);
        duel.Act(Use("oar"));
        Assert.Equal(1, duel.BlowsLeft);
        duel.Act(Strike);
        Assert.Equal(BattleOutcome.Alike, duel.Outcome);
    }

    [Fact]
    public void Заговорить_можно_только_с_тем_кого_не_взять_силой()
    {
        Assert.False(Against(Foe()).CanAct(Talk));
        Assert.False(Larra().CanAct(new PlayerAction(ActionKind.Look)));
        Assert.False(Larra().CanAct(new PlayerAction(ActionKind.Read)));
    }

    [Fact]
    public void Три_утешения_подряд_отнимают_ход_а_собственный_удар_прогоняет_сон()
    {
        var duel = Against(Foe("comfort"));
        duel.Act(Guard);
        duel.Act(Guard);
        Assert.Equal(2, duel.Player.Drowsiness);
        var events = duel.Act(Guard);
        Assert.Contains(events, e => e is { Kind: BattleEventKind.TurnLost, Subject: Side.Player });

        var awake = Against(Foe("comfort"));
        awake.Act(Guard);
        awake.Act(Guard);
        awake.Act(Strike);
        Assert.Equal(1, awake.Player.Drowsiness);
    }

    [Fact]
    public void Лука_забирает_всё_что_успел_вылечить()
    {
        var duel = Against(Foe("comfort"));
        duel.Player.Hurt(50);
        duel.Act(Guard);
        duel.Act(Guard);
        Assert.Equal((66, 16), (duel.Player.Will, duel.Enemy.Lent));

        var tale = Against(Foe("righteous_land") with { StartResource = 2 });
        tale.Player.Hurt(50);
        tale.Enemy.Lend(16);
        tale.Act(Guard);
        var land = TestData.Game.Skills["righteous_land"].LaterDamage;
        Assert.Equal(land + 16, tale.Enemy.Pending.Single().Damage);
        Assert.Equal(0, tale.Enemy.Lent);
    }

    [Fact]
    public void Гаврила_бьёт_тем_сильнее_чем_больше_у_него_в_руках()
    {
        var gavrila = TestData.Game.Fighters["gavrila"] with
        {
            Habits = new Dictionary<string, int> { ["strike"] = 1 },
        };
        var poor = TestData.Fight(gavrila, [], 1, 0);
        var rich = TestData.Fight(gavrila with { StartResource = 3 }, [], 1, 0);
        poor.Act(Strike);
        rich.Act(Strike);
        Assert.Equal(3 * gavrila.PowerPerResource, poor.Player.Will - rich.Player.Will);
    }

    [Fact]
    public void От_каждого_второго_удара_Челкаш_уходит()
    {
        var chelkash = TestData.Game.Fighters["chelkash"] with
        {
            StrikeDamage = 0,
            Habits = new Dictionary<string, int> { ["strike"] = 1 },
        };
        var duel = TestData.Fight(chelkash, [], 1, 0);
        var missed = Enumerable.Range(0, 4)
            .Select(_ => duel.Act(Strike).Any(e => e is { Kind: BattleEventKind.Missed, Subject: Side.Player }));
        Assert.Equal([false, true, false, true], missed.ToArray());
    }
}

using DoomedMasters.Core.Battle;

namespace DoomedMasters.Core.Tests;

public class PushkinEffectTests
{
    private const int FoeWill = 500;
    private static readonly PlayerAction Strike = new(ActionKind.Strike);
    private static readonly PlayerAction Guard = new(ActionKind.Guard);
    private static readonly PlayerAction Grab = new(ActionKind.Grab);
    private static readonly PlayerAction Release = new(ActionKind.Release);

    private static PlayerAction Use(string skill, string? pick = null) => new(ActionKind.Skill, skill, Pick: pick);

    /// <summary>Противник без правил и слабостей, который всегда бьёт на 20.</summary>
    private static FighterProfile Foe(params string[] pattern) => TestData.Game.Fighters["pugachev"] with
    {
        Will = FoeWill,
        Conviction = 0,
        Weakness = Theme.None,
        Resistance = Theme.None,
        StrikeDamage = 20,
        WillPerExtraSkill = 0,
        Pattern = pattern.Length > 0 ? pattern : [Duel.StrikeHabit],
    };

    private static Duel Against(FighterProfile foe, params string[] skills) => TestData.Fight(foe, skills, 1, 5);

    private static void Free(Duel duel) =>
        duel.Player.Effects = duel.Player.Effects with { FreeSkillTurns = 99 };

    [Fact]
    public void Многоголосие_усиливает_приём_с_новой_темой()
    {
        var duel = Against(Foe() with { StrikeDamage = 0 }, "eagle_raven", "poison", "no_rhyme");
        Free(duel);
        duel.Act(Use("eagle_raven", "eagle"));
        Assert.Equal(FoeWill - 30, duel.Enemy.Will);
        duel.Act(Use("eagle_raven", "eagle"));
        Assert.Equal(FoeWill - 60, duel.Enemy.Will);
        duel.Act(Use("poison"));
        duel.Act(Use("eagle_raven", "eagle"));
        Assert.Equal(FoeWill - 60 - 36, duel.Enemy.Will);
    }

    [Fact]
    public void Сундук_копит_сам_отдаёт_даром_и_не_больше_чем_удержать()
    {
        var duel = Against(Foe(Duel.GuardHabit), "chest");
        duel.Act(Use("chest"));
        Assert.Equal((0, 4), (duel.Player.Resource, duel.Player.Chest!.Value));
        for (var i = 0; i < 4; i++)
        {
            duel.Act(Guard);
        }

        Assert.Equal(6, duel.Player.Chest);
        var opened = duel.Act(Use("chest"));
        Assert.DoesNotContain(opened, e => e.Kind == BattleEventKind.TurnStarted);
        Assert.Equal(Fighter.MaxResource, duel.Player.Resource);
        Assert.Null(duel.Player.Chest);
        // Противник в защите: от 24 остаётся половина
        Assert.Equal(FoeWill - 12, duel.Enemy.Will);
    }

    [Fact]
    public void Яд_ранит_за_каждую_потраченную_единицу()
    {
        var foe = Foe("fork") with { StartResource = 5 };
        var duel = Against(foe, "poison");
        duel.Act(Use("poison"));
        Assert.Equal(FoeWill - 12, duel.Enemy.Will);
    }

    [Theory]
    [InlineData("baron")]
    [InlineData("pugachev")]
    [InlineData("monsters")]
    [InlineData("chernomor")]
    public void Яд_действует_на_каждого_противника_Пушкина(string enemy)
    {
        var foe = TestData.Game.Fighters[enemy] with { Will = FoeWill, StartResource = 5 };
        var poisoned = Enumerable.Range(0, 20).Count(seed =>
        {
            var duel = TestData.Fight(foe, ["poison"], seed, 5);
            var events = duel.Act(Use("poison")).ToList();
            for (var i = 0; i < 3 && duel.CanAct(Guard); i++)
            {
                events.AddRange(duel.Act(Guard));
            }

            return events.Any(e => e is { Kind: BattleEventKind.Poisoned, Subject: Side.Enemy });
        });
        Assert.True(poisoned >= 10, $"яд сработал в {poisoned} боях из 20");
    }

    [Fact]
    public void Бесплатный_приём_отравленного_считается_за_единицу()
    {
        var duel = Against(Foe("gallows"), "poison");
        duel.Act(Use("poison"));
        Assert.Equal(FoeWill - 6, duel.Enemy.Will);
    }

    [Fact]
    public void Без_рифмы_бьёт_всем_что_потеряно_но_не_больше_предела()
    {
        var duel = Against(Foe(), "no_rhyme");
        Assert.Equal(0, duel.MemoryDamage(Side.Player, TestData.Game.Skills["no_rhyme"]));
        duel.Act(Strike);
        duel.Act(Strike);
        duel.Act(Use("no_rhyme"));
        Assert.Equal(FoeWill - 16 - 40, duel.Enemy.Will);
        duel.Act(Guard);
        duel.Act(Strike);
        Assert.Equal(60, duel.MemoryDamage(Side.Player, TestData.Game.Skills["no_rhyme"]));
    }

    [Fact]
    public void Гимн_сильнее_когда_хуже_и_лечиться_не_даёт()
    {
        var duel = Against(Foe() with { StrikeDamage = 50 }, "plague_hymn", "raven", "eagle_raven");
        duel.Act(Use("plague_hymn"));
        duel.Act(Strike);
        // Осталась половина воли: удар в полтора раза сильнее
        Assert.Equal(FoeWill - 12, duel.Enemy.Will);
        Assert.True(duel.Player.Effects.CannotHeal);
    }

    [Fact]
    public void Тулуп_лечит_врага_и_останавливает_один_его_удар()
    {
        var duel = Against(Foe(), "coat");
        duel.Act(Strike);
        var (will, foe) = (duel.Player.Will, duel.Enemy.Will);
        duel.Act(Use("coat"));
        Assert.Equal((will, foe + 8), (duel.Player.Will, duel.Enemy.Will));
        duel.Act(Guard);
        Assert.Equal(will - 10, duel.Player.Will);
    }

    [Fact]
    public void Дочка_бьёт_всем_что_враг_вылечил()
    {
        var duel = Against(Foe() with { StrikeDamage = 0 }, "coat", "masha_story");
        Free(duel);
        Assert.Equal(0, duel.MemoryDamage(Side.Player, TestData.Game.Skills["masha_story"]));
        for (var i = 0; i < 5; i++)
        {
            duel.Act(Strike);
        }

        duel.Act(Use("coat"));
        duel.Act(Use("coat"));
        duel.Act(Use("coat"));
        var before = duel.Enemy.Will;
        duel.Act(Use("masha_story"));
        Assert.Equal(before - 36, duel.Enemy.Will);
    }

    [Fact]
    public void Стекло_держит_три_хода_и_бьётся_вдвое_больнее()
    {
        var duel = Against(Foe(), "behind_glass");
        duel.Act(Use("behind_glass"));
        duel.Act(Strike);
        duel.Act(Strike);
        Assert.Equal(100, duel.Player.Will);
        duel.Act(Strike);
        Assert.Equal(60, duel.Player.Will);
        duel.Act(Strike);
        Assert.Equal(40, duel.Player.Will);
    }

    [Fact]
    public void Письмо_приходит_через_два_хода_даром()
    {
        var duel = Against(Foe(), "letter", "eagle_raven", "masha_story");
        Assert.Equal(["eagle", "raven"], duel.PicksFor(TestData.Game.Skills["letter"]));
        Assert.False(duel.CanAct(Use("letter", "masha_story")));
        duel.Act(Use("letter", "eagle"));
        Assert.Equal(FoeWill, duel.Enemy.Will);
        var resource = duel.Player.Resource;
        duel.Act(Guard);
        Assert.Equal(FoeWill - 30, duel.Enemy.Will);
        Assert.Equal(resource + 1, duel.Player.Resource);
    }

    [Fact]
    public void Письмо_некому_слать_если_других_приёмов_нет() =>
        Assert.False(Against(Foe(), "letter").CanAct(Use("letter")));

    [Fact]
    public void Сундук_присланный_письмом_лишнего_хода_не_даёт()
    {
        var duel = Against(Foe(Duel.GuardHabit), "chest", "letter");
        duel.Act(Use("letter", "chest"));
        duel.Act(Use("chest"));
        Assert.Null(duel.Player.Chest);
        Assert.Contains(duel.Act(Guard), e => e.Kind == BattleEventKind.TurnStarted);
    }

    [Fact]
    public void Сон_за_два_хода_показывает_все_темы_и_даёт_одно_действие()
    {
        for (var seed = 0; seed < 20; seed++)
        {
            var duel = TestData.Fight(Foe() with { Weakness = Theme.Faith }, ["dream"], seed, 5);
            var first = duel.DreamThemes;
            duel.Act(Guard);
            Assert.Equal(6, first.Concat(duel.DreamThemes).Distinct().Count());
            var before = duel.Enemy.Will;
            var hits = duel.DreamThemes.Contains(Theme.Faith);
            var events = duel.Act(Use("dream"));
            Assert.Equal(before - (hits ? 28 : 24), duel.Enemy.Will);
            Assert.Equal(hits ? 1 : 0, events.Count(e => e.Kind == BattleEventKind.ExtraAction));
        }
    }

    [Fact]
    public void Век_верна_отключает_многоголосие_и_усиливает_повторы()
    {
        var duel = Against(Foe() with { StrikeDamage = 0 }, "ever_true", "eagle_raven");
        Free(duel);
        duel.Act(Use("ever_true"));
        duel.Act(Use("eagle_raven", "eagle"));
        Assert.Equal(FoeWill - 30, duel.Enemy.Will);
        duel.Act(Strike);
        duel.Act(Strike);
        Assert.Equal(FoeWill - 30 - 8 - 10, duel.Enemy.Will);
        for (var i = 0; i < 5; i++)
        {
            duel.Act(Strike);
        }

        var before = duel.Enemy.Will;
        duel.Act(Strike);
        Assert.Equal(before - 16, duel.Enemy.Will);
    }

    [Fact]
    public void Измена_забирает_приём_и_три_хода_не_берёт_платы()
    {
        var duel = Against(Foe() with { StrikeDamage = 0 }, "betrayal", "coat", "poison", "no_rhyme");
        duel.Act(Use("betrayal", "coat"));
        Assert.False(duel.CanAct(Use("coat")));
        Assert.False(duel.CanAct(Use("no_rhyme")));
        for (var i = 0; i < 3; i++)
        {
            Assert.True(duel.CanAct(Use("poison")));
            duel.Act(Use("poison"));
        }

        Assert.False(duel.CanAct(Use("poison")));
    }

    [Fact]
    public void Невидимка_прячет_на_ход_усиливает_удар_и_отдыхает()
    {
        var duel = Against(Foe(), "unseen");
        duel.Act(Use("unseen"));
        Assert.Equal(100, duel.Player.Will);
        Assert.False(duel.CanAct(Use("unseen")));
        duel.Act(Strike);
        Assert.Equal((80, FoeWill - 12), (duel.Player.Will, duel.Enemy.Will));
        Assert.True(duel.CanAct(Use("unseen")));
    }

    [Fact]
    public void Живая_вода_лечит_через_ход_а_после_удара_вдвое_меньше()
    {
        var duel = Against(Foe(), "living_water", "chest");
        duel.Act(Strike);
        duel.Act(Strike);
        duel.Act(Use("living_water"));
        Assert.Equal(60 - 20 + 32, duel.Player.Will);

        var later = new Later("living_water", 1, 0, 32, false, Theme.Absurd, SpoiledByAttack: true);
        var hasty = Against(Foe(), "living_water");
        hasty.Act(Strike);
        hasty.Act(Strike);
        hasty.Player.Await(later);
        hasty.Act(Strike);
        Assert.Equal(60 - 20 + 16, hasty.Player.Will);
    }

    [Theory]
    [InlineData("plague_hymn")]
    [InlineData("behind_glass")]
    public void Живая_вода_не_отменяет_плату_за_ульту(string ultimate)
    {
        var duel = Against(Foe(Duel.GuardHabit), ultimate, "living_water");
        Free(duel);
        duel.Act(Use(ultimate));
        duel.Act(Use("living_water"));
        Assert.True(duel.Player.Effects.CannotHeal);
    }

    [Fact]
    public void Орёл_присланный_письмом_тоже_отнимает_волю()
    {
        var duel = Against(Foe(Duel.GuardHabit), "letter", "eagle_raven");
        duel.Act(Use("letter", "eagle"));
        duel.Act(Guard);
        Assert.Equal(90, duel.Player.Will);
    }

    [Fact]
    public void С_цепи_дешевле_но_не_даром()
    {
        var duel = Against(Foe(), "off_chain", "living_water", "unseen");
        duel.Act(Use("off_chain"));
        Assert.Equal(2, duel.Player.CostOf(TestData.Game.Skills["living_water"]));
        Assert.Equal(1, duel.Player.CostOf(TestData.Game.Skills["unseen"]));
        duel.Player.Effects = duel.Player.Effects with { Discount = 5 };
        Assert.Equal(1, duel.Player.CostOf(TestData.Game.Skills["living_water"]));
    }

    [Fact]
    public void Вечная_весна_лечит_каждый_ход_и_ослабляет_удар()
    {
        var duel = Against(Foe(), "eternal_spring");
        duel.Act(Use("eternal_spring"));
        Assert.Equal(89, duel.Player.Will);
        duel.Act(Strike);
        Assert.Equal((78, FoeWill - 5), (duel.Player.Will, duel.Enemy.Will));
    }

    [Fact]
    public void Урон_уходит_в_сундуки_Барона_пока_они_закрыты()
    {
        var foe = TestData.Game.Fighters["baron"] with { Coffers = 2, CofferWill = 9, StrikeDamage = 10, CofferAnger = 3, Habits = Always(Duel.StrikeHabit) };
        var duel = TestData.Fight(foe, [], 1, 0);
        duel.Act(Strike);
        Assert.Equal((foe.Will, 2, 90), (duel.Enemy.Will, duel.Enemy.Coffers, duel.Player.Will));
        duel.Act(Strike);
        // Сундук открылся: золото рассыпалось, а Барон бьёт сильнее
        Assert.Equal((foe.Will, 1, 77, 3), (duel.Enemy.Will, duel.Enemy.Coffers, duel.Player.Will, duel.Player.Resource));
        duel.Act(Strike);
        Assert.Equal((foe.Will, 0), (duel.Enemy.Will, duel.Enemy.Coffers));
        duel.Act(Strike);
        Assert.Equal(foe.Will - 12, duel.Enemy.Will);
    }

    [Fact]
    public void Пойманные_детали_открывают_сундуки_до_боя() =>
        Assert.Equal((3, 0), (TestData.Game.Fighters["baron"].WithEdge(3).Coffers,
            new Fighter(TestData.Game.Fighters["baron"].WithEdge(3), 0).Grown));

    [Fact]
    public void Подарок_Пугачёва_берут_в_долг_а_ударом_отказываются()
    {
        var foe = Foe("coat_gift", Duel.StrikeHabit) with { Gifts = 2 };
        var duel = Against(foe, "coat");
        duel.Act(Guard);
        Assert.Equal((4, 1), (duel.Enemy.Grown, duel.GiftsLeft));
        duel.Act(Strike);
        Assert.Equal(76, duel.Player.Will);
        duel.Act(Strike);
        Assert.Equal((76, 4, 0), (duel.Player.Will, duel.Enemy.Grown, duel.GiftsLeft));
        duel.Act(Strike);
        // Дарить больше нечего, остались одни удары
        Assert.Equal(Duel.StrikeHabit, duel.EnemyIntent);
    }

    [Fact]
    public void Чудовища_выходят_по_одному_а_последнее_остаётся()
    {
        var foe = TestData.Game.Fighters["monsters"].WithEdge(2) with { Will = FoeWill, Conviction = 0 };
        var duel = TestData.Fight(foe, ["unseen"], 1, 0);
        var seen = new List<(string, bool)>();
        for (var i = 0; i < 8; i++)
        {
            Assert.Equal(duel.Face!.Weakness, duel.Enemy.Profile.Weakness);
            seen.Add((duel.Face.Id, duel.WeaknessKnown));
            duel.Player.Heal(100);
            duel.Act(Guard);
        }

        Assert.Equal(
            [("dog_horned", false), ("goat_witch", false), ("skeleton", true), ("crab", true),
                ("goose_skull", true), ("mill", true), ("mill", true), ("mill", true)], seen);
        Assert.Null(duel.NextFace);
    }

    [Fact]
    public void Черномора_в_воздухе_не_достать_а_промахнувшись_он_падает()
    {
        var duel = Dive(out var foe);
        Assert.Equal(foe.Will, duel.Enemy.Will);
        Assert.Equal(Flight.Grounded, duel.Flight);
        Assert.True(duel.CanAct(Grab));
        duel.Act(Strike);
        Assert.Equal((foe.Will - 8, Flight.Air), (duel.Enemy.Will, duel.Flight));
        Assert.False(duel.CanAct(Grab));
    }

    [Fact]
    public void Схваченный_Черномор_теряет_волю_и_откупается_подарком()
    {
        var duel = Dive(out var foe);
        duel.Act(Grab);
        Assert.Equal(foe.Will - foe.DragDamage, duel.Enemy.Will);
        Assert.True(duel.OffersDeal);
        duel.Act(Strike);
        Assert.Equal(foe.Will - (2 * foe.DragDamage) - 8, duel.Enemy.Will);
        var will = duel.Player.Will;
        var events = duel.Act(Release);
        Assert.DoesNotContain(events, e => e.Kind == BattleEventKind.TurnStarted);
        Assert.Equal((will + foe.DealWill, Flight.Air), (duel.Player.Will, duel.Flight));
        Assert.False(duel.CanAct(Release));
    }

    [Fact]
    public void Держать_Черномора_вечно_нельзя()
    {
        var duel = Dive(out var foe);
        duel.Act(Grab);
        for (var i = 1; i < foe.HoldTurns; i++)
        {
            Assert.Equal(Flight.Held, duel.Flight);
            duel.Act(Guard);
        }

        Assert.Equal(Flight.Air, duel.Flight);
        Assert.Equal("beard_wind", duel.EnemyIntent);
    }

    [Fact]
    public void Кто_не_закрылся_тот_получает_булавой()
    {
        var duel = TestData.Fight(TestData.Game.Fighters["chernomor"] with { Pattern = ["mace_dive"] }, ["unseen"], 1, 0);
        duel.Act(Strike);
        Assert.Equal((58, Flight.Air), (duel.Player.Will, duel.Flight));
    }

    private static Duel Dive(out FighterProfile foe)
    {
        foe = TestData.Game.Fighters["chernomor"] with { Conviction = 0 };
        var duel = TestData.Fight(foe, ["unseen"], 1, 0);
        while (duel.EnemyIntent != "mace_dive")
        {
            duel.Act(Strike);
        }

        duel.Act(Guard);
        return duel;
    }

    private static Dictionary<string, int> Always(string habit) => new() { [habit] = 1 };
}

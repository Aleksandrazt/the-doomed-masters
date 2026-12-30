using DoomedMasters.Core.Battle;

namespace DoomedMasters.Core.Tests;

public class BulgakovEffectTests
{
    private const int FoeWill = 500;
    private static readonly PlayerAction Strike = new(ActionKind.Strike);
    private static readonly PlayerAction Guard = new(ActionKind.Guard);
    private static readonly PlayerAction Read = new(ActionKind.Read);
    private static readonly PlayerAction Confess = new(ActionKind.Confess);
    private static readonly PlayerAction Catch = new(ActionKind.Catch);

    private static PlayerAction Use(string skill) => new(ActionKind.Skill, skill);

    private static Dictionary<string, int> Always(string habit) => new() { [habit] = 1 };

    /// <summary>Противник без слабостей и своих правил, который всегда бьёт на 20.</summary>
    private static FighterProfile Foe() => Mirror with { HiddenWoundPercent = 0 };

    private static FighterProfile Mirror => Plain("mirror_doctor", 20);

    private static FighterProfile Misprinting => Plain("misprint", 0);

    private static FighterProfile Cheater => Plain("behemoth", 10) with { CheatPercent = 100 };

    private static FighterProfile Plain(string id, int strike) => TestData.Game.Fighters[id] with
    {
        Will = FoeWill,
        Conviction = 0,
        Weakness = Theme.None,
        Resistance = Theme.None,
        StrikeDamage = strike,
        WillPerExtraSkill = 0,
        Habits = Always(Duel.StrikeHabit),
    };

    private static Duel Against(FighterProfile foe, params string[] skills) => TestData.Fight(foe, skills, 1, 5);

    private static void Free(Duel duel) =>
        duel.Player.Effects = duel.Player.Effects with { FreeSkillTurns = 99 };

    [Fact]
    public void Диагноз_ослабляет_названное_действие_и_каждый_раз_стоит_воли()
    {
        var duel = Against(Foe(), "diagnosis");
        duel.Act(Use("diagnosis"));
        Assert.Equal((88, FoeWill - 8), (duel.Player.Will, duel.Enemy.Will));
        var events = duel.Act(Guard);
        Assert.Contains(events, e => e is { Kind: BattleEventKind.DiagnosisProved, Amount: 8 });
        Assert.Equal((82, FoeWill - 16), (duel.Player.Will, duel.Enemy.Will));
    }

    [Fact]
    public void Диагноз_не_трогает_других_действий()
    {
        var duel = Against(Foe(), "diagnosis");
        duel.Enemy.Effects = duel.Enemy.Effects with { Diagnosis = new Diagnosis(Duel.GuardHabit, 40, 8) };
        duel.Act(Guard);
        Assert.Equal((90, FoeWill), (duel.Player.Will, duel.Enemy.Will));
    }

    [Fact]
    public void Стальное_горло_ещё_и_снимает_дурное()
    {
        var duel = Against(Foe(), "steel_throat");
        duel.Player.Effects = duel.Player.Effects with { WoundDamage = 5 };
        duel.Act(Use("steel_throat"));
        Assert.Equal((0, 88), (duel.Player.Effects.WoundDamage, duel.Player.Will));
        Assert.NotNull(duel.Enemy.Effects.Diagnosis);
    }

    [Fact]
    public void Впишите_меня_лечит_тем_сильнее_чем_хуже_но_ход_пропадает()
    {
        var duel = Against(Foe() with { StrikeDamage = 10 }, "write_me_in");
        duel.Player.Hurt(80);
        var events = duel.Act(Use("write_me_in"));
        // Вернулось 80% от потерянных 80, потом два удара подряд: свой ход он пролежал
        Assert.Contains(events, e => e is { Kind: BattleEventKind.Healed, Amount: 64 });
        Assert.Equal(64, duel.Player.Will);
        Assert.False(duel.CanAct(Use("write_me_in")));
    }

    [Fact]
    public void Твёрдая_рука_откладывает_боль_на_три_хода_и_бьёт_сильнее()
    {
        var duel = Against(Foe(), "steady_hand");
        duel.Act(Use("steady_hand"));
        Assert.Equal(100, duel.Player.Will);
        duel.Act(Strike);
        Assert.Equal((100, FoeWill - 12), (duel.Player.Will, duel.Enemy.Will));
        duel.Act(Strike);
        duel.Act(Strike);
        duel.Act(Strike);
        Assert.True(duel.Player.Will <= 40, $"накопленное пришло разом: {duel.Player.Will}");
    }

    [Fact]
    public void Надпись_лечит_через_два_хода()
    {
        var duel = Against(Foe() with { StrikeDamage = 0 }, "inscription");
        duel.Player.Hurt(50);
        duel.Act(Use("inscription"));
        Assert.Equal(50, duel.Player.Will);
        duel.Act(Strike);
        Assert.Equal(74, duel.Player.Will);
    }

    [Fact]
    public void Печь_ест_чернила_и_гаснет_когда_их_нет()
    {
        var duel = Against(Foe() with { StrikeDamage = 0 }, "stove");
        duel.Player.Hurt(90);
        duel.Act(Use("stove"));
        // Было пять, три стоила печь, одну она съела
        Assert.Equal((22, 1), (duel.Player.Will, duel.Player.Resource));
        duel.Act(Read);
        Assert.Equal((34, 0), (duel.Player.Will, duel.Player.Resource));
        var events = duel.Act(Read);
        Assert.Contains(events, e => e.Kind == BattleEventKind.StoveOut);
        Assert.Equal((34, 0), (duel.Player.Will, duel.Player.Effects.StoveTurns));
    }

    [Fact]
    public void Печь_противника_не_уводит_его_запас_в_минус()
    {
        // Запаса хватает на приём впритык, а печь в начале хода съедает единицу
        var foe = Foe() with
        {
            StrikeDamage = 0,
            StartResource = 5,
            Habits = new Dictionary<string, int> { ["stove"] = 1, ["inscription"] = 1 },
        };
        for (var seed = 0; seed < 40; seed++)
        {
            var duel = TestData.Fight(foe, [], seed, 5);
            duel.Enemy.Hurt(FoeWill / 2);
            for (var turn = 0; turn < 20 && duel.Phase == BattlePhase.PlayerTurn; turn++)
            {
                Assert.All(duel.Act(Guard), e => Assert.InRange(e.Enemy.Resource, 0, Fighter.MaxResource));
            }
        }
    }

    [Fact]
    public void Впишите_меня_стоит_хода_и_противнику()
    {
        var foe = Foe() with { StartResource = 5, Habits = Always("write_me_in") };
        var duel = TestData.Fight(foe, [], 1, 0);
        duel.Enemy.Hurt(FoeWill / 2);
        // Первое намерение задумано, когда он был цел и лечиться ему было незачем
        duel.Act(Guard);
        Assert.Contains(duel.Act(Guard), e => e is { Kind: BattleEventKind.Healed, Subject: Side.Enemy });
        Assert.Equal(Duel.LostHabit, duel.EnemyIntent);
        Assert.Contains(duel.Act(Guard), e => e is { Kind: BattleEventKind.TurnLost, Subject: Side.Enemy });
        Assert.NotEqual(Duel.LostHabit, duel.EnemyIntent);
    }

    [Fact]
    public void Луч_противника_копит_силу_каждый_ход()
    {
        var foe = Foe() with { StartResource = 5, StrikeDamage = 0 };
        var duel = TestData.Fight(foe, [], 1, 0);
        duel.Enemy.StartCharge(3);
        duel.Act(Guard);
        duel.Act(Guard);
        Assert.Equal(2, duel.Enemy.Charge);
    }

    [Fact]
    public void Печь_не_горит_вечно()
    {
        var duel = Against(Foe() with { StrikeDamage = 0 }, "stove");
        duel.Player.Hurt(99);
        duel.Act(Use("stove"));
        for (var turn = 0; turn < 8; turn++)
        {
            duel.Player.Gain(5);
            duel.Act(Strike);
        }

        Assert.Equal(1 + (5 * 12), duel.Player.Will);
    }

    [Fact]
    public void Билет_сбывается_для_обоих()
    {
        var duel = Against(Foe() with { StrikeDamage = 0 }, "aida_ticket");
        duel.Player.Hurt(60);
        duel.Act(Use("aida_ticket"));
        duel.Act(Guard);
        Assert.Equal((75, FoeWill - 35), (duel.Player.Will, duel.Enemy.Will));
    }

    [Fact]
    public void Под_стеклом_никого_не_ранить_и_не_вылечить_а_запас_растёт()
    {
        var duel = Against(Foe(), "hands_off", "inscription");
        duel.Player.Hurt(30);
        duel.Act(Use("hands_off"));
        Assert.Equal((70, 2), (duel.Player.Will, duel.Player.Resource));
        duel.Act(Strike);
        Assert.Equal((70, FoeWill), (duel.Player.Will, duel.Enemy.Will));
        duel.Act(Strike);
        duel.Act(Strike);
        Assert.True(duel.Player.Will < 70);
    }

    [Fact]
    public void В_ящике_каждый_раз_не_то_но_всегда_что_то_из_трёх()
    {
        var found = Enumerable.Range(0, 60).Select(seed =>
        {
            var duel = TestData.Fight(Foe(), ["wrong_crate"], seed, 5);
            duel.Act(Use("wrong_crate"));
            return FoeWill - duel.Enemy.Will;
        });
        Assert.Equal([10, 18, 28], found.Distinct().Order());
    }

    [Theory]
    [InlineData(0, 24)]
    [InlineData(1, 34)]
    [InlineData(2, 44)]
    [InlineData(5, 44)]
    public void Луч_набирает_силу_и_бьёт_даром_когда_решит_игрок(int waits, int damage)
    {
        var duel = Against(Foe() with { StrikeDamage = 0 }, "red_ray");
        duel.Act(Use("red_ray"));
        Assert.Equal(FoeWill, duel.Enemy.Will);
        for (var i = 0; i < waits; i++)
        {
            duel.Act(Guard);
        }

        var resource = duel.Player.Resource;
        duel.Act(Use("red_ray"));
        Assert.Equal((FoeWill - damage, resource), (duel.Enemy.Will, duel.Player.Resource));
        Assert.Null(duel.Player.Charge);
    }

    [Theory]
    [InlineData(false, 30)]
    [InlineData(true, 44)]
    public void Подпись_повторяет_лучший_удар(bool withRay, int damage)
    {
        var duel = Against(Foe() with { StrikeDamage = 0 }, "red_ray", "signature");
        Free(duel);
        duel.Act(withRay ? Use("red_ray") : Strike);
        duel.Act(Guard);
        duel.Act(Guard);
        if (withRay)
        {
            duel.Act(Use("red_ray"));
        }

        var before = duel.Enemy.Will;
        duel.Act(Use("signature"));
        Assert.Equal(damage, before - duel.Enemy.Will);
    }

    [Fact]
    public void По_бумагам_любой_удар_отнимает_пять_а_потом_приходит_полтора()
    {
        var duel = Against(Foe(), "by_the_papers");
        duel.Act(Use("by_the_papers"));
        duel.Act(Strike);
        duel.Act(Strike);
        Assert.Equal(85, duel.Player.Will);
        duel.Act(Strike);
        Assert.Equal(55, duel.Player.Will);
        duel.Act(Strike);
        Assert.Equal(35, duel.Player.Will);
    }

    [Fact]
    public void Свободен_тот_у_кого_осталось_мало_воли()
    {
        var duel = Against(Foe(), "set_free");
        duel.Enemy.Hurt(351);
        var events = duel.Act(Use("set_free"));
        Assert.Contains(events, e => e.Kind == BattleEventKind.Freed);
        Assert.Equal(BattleOutcome.Won, duel.Outcome);
    }

    [Fact]
    public void Рано_отпущенный_не_уходит_но_всё_начинается_начисто()
    {
        var duel = Against(Foe(), "set_free", "diagnosis");
        duel.Player.Hurt(50);
        duel.Enemy.Effects = duel.Enemy.Effects with { Diagnosis = new Diagnosis(Duel.StrikeHabit, 40, 8) };
        duel.Act(Use("set_free"));
        Assert.Equal((55, FoeWill), (duel.Player.Will, duel.Enemy.Will));
        Assert.Null(duel.Enemy.Effects.Diagnosis);
        Assert.Equal(BattlePhase.PlayerTurn, duel.Phase);
    }

    [Fact]
    public void По_заслугам_возвращает_потерянное_за_три_хода()
    {
        var duel = Against(Foe() with { StrikeDamage = 9 }, "deserts");
        for (var i = 0; i < 4; i++)
        {
            duel.Act(Strike);
        }

        var before = duel.Enemy.Will;
        duel.Act(Use("deserts"));
        Assert.Equal(27, before - duel.Enemy.Will);
    }

    [Fact]
    public void Рукописи_не_горят_ослабленный_приём_можно_повторить_один_раз()
    {
        var duel = Against(Foe() with { StrikeDamage = 0, Resistance = Theme.Guilt }, "behemoth_trick");
        Free(duel);
        duel.Act(Use("behemoth_trick"));
        Assert.Equal((BattlePhase.Encore, "behemoth_trick"), (duel.Phase, duel.Encore?.Id));
        Assert.False(duel.CanAct(Strike));
        duel.Act(new(ActionKind.Again));
        Assert.Equal((BattlePhase.PlayerTurn, FoeWill - 16), (duel.Phase, duel.Enemy.Will));
        duel.Act(Use("behemoth_trick"));
        Assert.Equal(BattlePhase.PlayerTurn, duel.Phase);
    }

    [Fact]
    public void Повтор_можно_сберечь()
    {
        var duel = Against(Foe() with { StrikeDamage = 0, Resistance = Theme.Guilt }, "behemoth_trick");
        Free(duel);
        duel.Act(Use("behemoth_trick"));
        duel.Act(new(ActionKind.Keep));
        Assert.Equal((BattlePhase.PlayerTurn, FoeWill - 8), (duel.Phase, duel.Enemy.Will));
        duel.Act(Use("behemoth_trick"));
        Assert.Equal(BattlePhase.Encore, duel.Phase);
    }

    [Fact]
    public void За_скрытые_раны_двойник_бьёт_сильнее_а_признание_его_останавливает()
    {
        var duel = Against(Mirror);
        Assert.False(duel.CanAct(Confess));
        duel.Act(Strike);
        Assert.Equal((80, 1), (duel.Player.Will, duel.HiddenWounds));
        duel.Act(Strike);
        Assert.Equal((57, 2), (duel.Player.Will, duel.HiddenWounds));
        duel.Act(Confess);
        Assert.Equal((57, 0), (duel.Player.Will, duel.HiddenWounds));
        duel.Act(Strike);
        Assert.Equal((37, 1), (duel.Player.Will, duel.HiddenWounds));
    }

    [Fact]
    public void Одна_рана_двойника_не_смущает_и_признаваться_подряд_нельзя()
    {
        var duel = Against(Mirror);
        duel.Act(Strike);
        duel.Act(Confess);
        Assert.Equal((60, 1), (duel.Player.Will, duel.HiddenWounds));
        Assert.False(duel.CanAct(Confess));
    }

    [Fact]
    public void Гладкие_записи_становятся_ранами_ещё_до_боя()
    {
        var duel = Against(Mirror.WithEdge(3));
        Assert.Equal((3, 45), (duel.HiddenWounds, duel.WoundBonus));
        duel.Act(Strike);
        Assert.Equal(71, duel.Player.Will);
    }

    [Fact]
    public void Подменённая_кнопка_делает_то_что_написано_на_другой()
    {
        var duel = Against(Misprinting);
        Assert.Null(duel.Swap);
        duel.Act(Strike);
        Assert.NotNull(duel.Swap);
        Assert.Equal((Guard, Strike), (duel.Behind(Strike), duel.Behind(Guard)));
        var before = duel.Enemy.Will;
        var events = duel.Press(Strike);
        Assert.Equal(BattleEventKind.Misprinted, events[0].Kind);
        Assert.Equal(before, duel.Enemy.Will);
        Assert.Null(duel.Swap);
    }

    [Fact]
    public void Опечатка_не_трогает_приёмы_которые_сначала_спрашивают()
    {
        var asking = TestData.Game.Skills.Values.Where(s => s.NeedsPick || s.LosesBook).Select(s => s.Id).ToArray();
        Assert.NotEmpty(asking);
        for (var seed = 0; seed < 200; seed++)
        {
            var duel = TestData.Fight(Misprinting.WithEdge(4), asking, seed, 5, "pushkin");
            Assert.NotNull(duel.Swap);
            Assert.All(asking, id => Assert.Equal(Use(id), duel.Behind(Use(id))));
        }
    }

    [Fact]
    public void Вчитавшись_два_хода_видишь_слова_как_есть()
    {
        var duel = Against(Misprinting.WithEdge(4));
        Assert.NotNull(duel.Swap);
        duel.Act(Read);
        Assert.Null(duel.Swap);
        duel.Act(Strike);
        Assert.Null(duel.Swap);
        duel.Act(Strike);
        Assert.NotNull(duel.Swap);
    }

    [Theory]
    [InlineData("Удар", "Удор")]
    [InlineData("Защита", "Зощита")]
    public void Подмену_выдаёт_одна_неверная_буква(string word, string misprint) =>
        Assert.Equal(misprint, Misprint.Of(word));

    [Fact]
    public void Опечатка_видна_в_названии_каждого_приёма() =>
        Assert.All(TestData.Game.Skills.Values, s =>
        {
            var wrong = Misprint.Of(s.Name);
            Assert.Equal(s.Name.Length, wrong.Length);
            Assert.Equal(1, s.Name.Zip(wrong).Count(pair => pair.First != pair.Second));
        });

    [Fact]
    public void Пойманный_вовремя_жулик_теряет_ход_а_пойманный_зря_злится()
    {
        var duel = Against(Cheater);
        Assert.Equal(Cheat.None, duel.Cheat);
        var events = duel.Act(Catch);
        Assert.Contains(events, e => e.Kind == BattleEventKind.CatchFailed);
        Assert.Equal(88, duel.Player.Will);
        Assert.NotEqual(Cheat.None, duel.Cheat);
        Assert.Contains(duel.Sign!, Cheater.CheatSigns);
        events = duel.Act(Catch);
        Assert.Contains(events, e => e.Kind == BattleEventKind.Caught);
        Assert.Equal(88, duel.Player.Will);
        // Два раза подряд он не рискует
        Assert.Equal(Cheat.None, duel.Cheat);
    }

    [Fact]
    public void Украденное_возвращается_когда_кота_поймали()
    {
        for (var seed = 0; seed < 50; seed++)
        {
            var duel = TestData.Fight(Cheater with { StrikeDamage = 0 }, [], seed, 5);
            duel.Act(Read);
            if (duel.Cheat != Cheat.Steal)
            {
                continue;
            }

            duel.Act(Strike);
            Assert.Equal(3, duel.Player.Resource);
            duel.Act(Guard);
            Assert.NotEqual(Cheat.None, duel.Cheat);
            var before = duel.Player.Resource;
            duel.Act(Catch);
            Assert.Equal(Math.Min(5, before + 2), duel.Player.Resource);
            return;
        }

        Assert.Fail("Кот ни разу не украл");
    }

    [Fact]
    public void Гость_подсказывает_столько_раз_сколько_раз_его_услышали()
    {
        var duel = Against(Cheater.WithEdge(1) with { StrikeDamage = 0 });
        duel.Act(Strike);
        Assert.True(duel.IsCheatHinted);
        duel.Act(Strike);
        Assert.False(duel.IsCheatHinted);
        duel.Act(Strike);
        Assert.NotEqual(Cheat.None, duel.Cheat);
        Assert.False(duel.IsCheatHinted);
    }
}

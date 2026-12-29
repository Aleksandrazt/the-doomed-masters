using DoomedMasters.Core.Battle;

namespace DoomedMasters.Core.Tests;

public class LermontovEffectTests
{
    private const int FoeWill = 500;
    private static readonly PlayerAction Strike = new(ActionKind.Strike);
    private static readonly PlayerAction Guard = new(ActionKind.Guard);
    private static readonly PlayerAction Read = new(ActionKind.Read);

    private static PlayerAction Use(string skill) => new(ActionKind.Skill, skill);

    private static Dictionary<string, int> Always(string habit) => new() { [habit] = 1 };

    /// <summary>Противник без правил и слабостей, который всегда бьёт на 20.</summary>
    private static FighterProfile Foe(string habit = Duel.StrikeHabit) => TestData.Game.Fighters["leopard"] with
    {
        Will = FoeWill,
        Conviction = 0,
        Weakness = Theme.None,
        Resistance = Theme.None,
        StrikeDamage = 20,
        StartResource = 5,
        WoundedPercent = 0,
        FrenzyBelow = 0,
        GuardAnswer = null,
        WillPerExtraSkill = 0,
        Habits = Always(habit),
    };

    private static FighterProfile Idle => Foe() with { StrikeDamage = 0 };

    private static Duel Against(FighterProfile foe, params string[] skills) => TestData.Fight(foe, skills, 1, 5);

    private static void Free(Duel duel) =>
        duel.Player.Effects = duel.Player.Effects with { FreeSkillTurns = 99 };

    [Fact]
    public void Изгнанник_бьёт_сильнее_за_каждое_потерянное_деление()
    {
        var duel = Against(Foe("ray"));
        duel.Act(Strike);
        Assert.Equal((FoeWill - 8, 2, 10), (duel.Enemy.Will, duel.Player.Conviction, duel.Player.Bonus));
        duel.Act(Strike);
        duel.Act(Strike);
        // 8, потом 8,8 и 9,6
        Assert.Equal(FoeWill - 8 - 9 - 10, duel.Enemy.Will);
    }

    [Fact]
    public void Гроза_сильнее_от_потерянной_воли_но_до_предела()
    {
        var duel = Against(Foe(), "thunderstorm");
        Free(duel);
        duel.Act(Use("thunderstorm"));
        Assert.Equal(FoeWill - 12, duel.Enemy.Will);
        duel.Act(Use("thunderstorm"));
        Assert.Equal(FoeWill - 12 - 16, duel.Enemy.Will);
        duel.Player.Hurt(70);
        Assert.Equal(16, duel.MemoryDamage(Side.Player, TestData.Game.Skills["thunderstorm"]));
    }

    [Fact]
    public void Барс_ранит_обоих()
    {
        var duel = Against(Idle, "clinch");
        duel.Act(Use("clinch"));
        Assert.Equal((88, FoeWill - 24), (duel.Player.Will, duel.Enemy.Will));
    }

    [Fact]
    public void Дома_возвращает_только_три_последних_хода()
    {
        var duel = Against(Foe() with { StrikeDamage = 10 }, "home");
        for (var i = 0; i < 5; i++)
        {
            duel.Act(Strike);
        }

        Assert.Equal(50, duel.Player.Will);
        duel.Act(Use("home"));
        // Вернулось 30, и ещё 10 отнял ответный удар
        Assert.Equal(70, duel.Player.Will);
    }

    [Fact]
    public void Три_дня_вдвое_сильнее_а_потом_одна_воля()
    {
        var duel = Against(Idle, "three_days");
        duel.Act(Use("three_days"));
        for (var i = 1; i <= 3; i++)
        {
            Assert.Equal(100, duel.Player.Will);
            duel.Act(Strike);
            Assert.Equal(FoeWill - 16 * i, duel.Enemy.Will);
        }

        Assert.Equal(1, duel.Player.Will);
        duel.Act(Strike);
        Assert.Equal((1, FoeWill - 48 - 8), (duel.Player.Will, duel.Enemy.Will));
    }

    [Fact]
    public void Осечка_половина_на_половину_и_щелчок_возвращает_запас()
    {
        var clicks = 0;
        for (var seed = 0; seed < 400; seed++)
        {
            var duel = TestData.Fight(Idle, ["misfire"], seed, 5);
            var events = duel.Act(Use("misfire"));
            var clicked = events.Any(e => e.Kind == BattleEventKind.Misfired);
            clicks += clicked ? 1 : 0;
            Assert.Equal(clicked ? (4, FoeWill) : (3, FoeWill - 32), (duel.Player.Resource, duel.Enemy.Will));
        }

        Assert.InRange(clicks, 160, 240);
    }

    [Fact]
    public void Щелчок_не_тратит_усиление()
    {
        for (var seed = 0; seed < 20; seed++)
        {
            var duel = TestData.Fight(Idle, ["flight", "misfire"], seed, 5);
            duel.Act(Use("flight"));
            var clicked = duel.Act(Use("misfire")).Any(e => e.Kind == BattleEventKind.Misfired);
            Assert.Equal(clicked ? 1 : 0, duel.Player.Effects.BoostHits);
        }
    }

    [Theory]
    [InlineData("pechorin")]
    [InlineData("leopard")]
    [InlineData("guardian")]
    public void Фаталист_показывает_три_хода_и_они_сбываются(string enemy)
    {
        for (var seed = 0; seed < 60; seed++)
        {
            var foe = TestData.Game.Fighters[enemy] with { Will = FoeWill, StrikeDamage = 0, FrenzyBelow = 0 };
            var duel = TestData.Fight(foe, ["fatalist"], seed, 5);
            duel.Act(Use("fatalist"));
            if (duel.Phase != BattlePhase.PlayerTurn)
            {
                continue;
            }

            string[] promised = [duel.EnemyIntent, .. duel.Foretold];
            Assert.Equal(3, promised.Length);
            foreach (var intent in promised)
            {
                Assert.Equal(intent, duel.EnemyIntent);
                duel.Act(Strike);
            }

            Assert.Empty(duel.Foretold);
        }
    }

    [Fact]
    public void Пока_видно_наперёд_осечек_нет()
    {
        for (var seed = 0; seed < 30; seed++)
        {
            var duel = TestData.Fight(Idle, ["misfire", "fatalist"], seed, 5);
            Free(duel);
            duel.Act(Use("fatalist"));
            for (var i = 0; i < 3; i++)
            {
                duel.Act(Use("misfire"));
            }

            Assert.Equal(FoeWill - 96, duel.Enemy.Will);
        }
    }

    [Fact]
    public void Обе_руки_лечат_обоих_и_дают_два_тихих_хода()
    {
        var duel = Against(Foe(), "both_hands");
        duel.Act(Strike);
        duel.Player.Hurt(40);
        duel.Enemy.Hurt(60);
        duel.Act(Use("both_hands"));
        duel.Act(Strike);
        Assert.Equal((80, FoeWill - 68 + 40 - 8), (duel.Player.Will, duel.Enemy.Will));
        duel.Act(Strike);
        Assert.Equal(60, duel.Player.Will);
    }

    [Fact]
    public void Журнал_бьёт_третью_пережитого_но_не_больше_шестидесяти()
    {
        var journal = TestData.Game.Skills["journal"];
        var duel = Against(Idle, "journal");
        Assert.Equal(0, duel.MemoryDamage(Side.Player, journal));
        duel.Player.Hurt(90);
        Assert.Equal(30, duel.MemoryDamage(Side.Player, journal));
        duel.Player.Heal(90);
        duel.Player.Hurt(90);
        duel.Act(Use("journal"));
        Assert.Equal(FoeWill - 60, duel.Enemy.Will);
    }

    [Fact]
    public void Полёт_уводит_от_удара_и_усиливает_следующий()
    {
        var duel = Against(Foe(), "flight");
        duel.Act(Use("flight"));
        Assert.Equal(100, duel.Player.Will);
        duel.Act(Strike);
        Assert.Equal((80, FoeWill - 10), (duel.Player.Will, duel.Enemy.Will));
    }

    [Fact]
    public void Буря_срывает_защиту_и_бьёт_сама_три_хода()
    {
        var duel = Against(Foe(Duel.GuardHabit) with { StartResource = 0 }, "tempest");
        duel.Act(Strike);
        Assert.True(duel.Enemy.Guarding);
        var events = duel.Act(Use("tempest"));
        Assert.Contains(events, e => e.Kind == BattleEventKind.GuardBroken);
        for (var i = 0; i < 4; i++)
        {
            duel.Act(Guard);
        }

        Assert.Equal(FoeWill - 8 - 24, duel.Enemy.Will);
    }

    [Fact]
    public void Пешком_два_действия_за_ход_слабее_и_без_полёта()
    {
        var duel = Against(Idle, "on_foot", "flight");
        duel.Act(Use("on_foot"));
        Assert.True(duel.Player.IsGone(TestData.Game.Skills["flight"]));
        for (var i = 1; i <= 3; i++)
        {
            Assert.DoesNotContain(duel.Act(Strike), e => e.Kind == BattleEventKind.TurnStarted);
            Assert.Contains(duel.Act(Strike), e => e.Kind == BattleEventKind.TurnStarted);
            Assert.Equal(FoeWill - 12 * i, duel.Enemy.Will);
        }
    }

    [Fact]
    public void Изгнанник_рая_остаётся_без_опоры_и_бьёт_сильнее()
    {
        var duel = Against(Idle, "paradise_exile");
        duel.Act(Use("paradise_exile"));
        Assert.Equal((FoeWill - 50, 0, 30), (duel.Enemy.Will, duel.Player.Conviction, duel.Player.Bonus));
        Assert.Equal(BattlePhase.PlayerTurn, duel.Phase);
    }

    [Fact]
    public void Утёс_держит_два_хода()
    {
        var duel = Against(Foe(), "lone_cliff");
        duel.Act(Use("lone_cliff"));
        duel.Act(Strike);
        Assert.Equal(100 - 6 - 6, duel.Player.Will);
        duel.Act(Strike);
        Assert.Equal(68, duel.Player.Will);
    }

    [Fact]
    public void Листок_отдаёт_раны_и_лечит_за_каждую()
    {
        var duel = Against(Idle, "oak_leaf");
        duel.Player.Hurt(60);
        duel.Player.Effects = duel.Player.Effects with { WoundDamage = 4, WeakTurns = 2, BoostHits = 1, BoostPercent = 30 };
        duel.Act(Use("oak_leaf"));
        Assert.Equal(40 + 12 + 12, duel.Player.Will);
        Assert.Equal((0, 0, 1), (duel.Player.Effects.WoundDamage, duel.Player.Effects.WeakTurns, duel.Player.Effects.BoostHits));
        Assert.Equal((FoeWill - 4, 2), (duel.Enemy.Will, duel.Enemy.Effects.WeakTurns));
    }

    [Fact]
    public void Листок_без_бед_просто_лечит()
    {
        var duel = Against(Idle, "oak_leaf");
        duel.Player.Hurt(60);
        Assert.DoesNotContain(duel.Act(Use("oak_leaf")), e => e.Kind == BattleEventKind.EffectsPassed);
        Assert.Equal(52, duel.Player.Will);
    }

    [Fact]
    public void Листок_не_отдаёт_цену_трёх_дней()
    {
        var duel = Against(Idle, "three_days", "oak_leaf");
        Free(duel);
        duel.Act(Use("three_days"));
        duel.Act(Use("oak_leaf"));
        Assert.Equal((3 - 1, 0), (duel.Player.Effects.BurnTurns, duel.Enemy.Effects.BurnTurns));
    }

    [Fact]
    public void Под_дубом_лечит_каждый_ход()
    {
        var duel = Against(Foe(), "under_oak");
        duel.Act(Strike);
        duel.Act(Use("under_oak"));
        Assert.Equal(100 - 40 + 9, duel.Player.Will);
        duel.Act(Strike);
        Assert.Equal(58, duel.Player.Will);
    }

    [Fact]
    public void Молния_два_раза_из_трёх_бьёт_противника_и_может_добить_хозяина()
    {
        var (foe, self) = (0, 0);
        for (var seed = 0; seed < 100; seed++)
        {
            var duel = TestData.Fight(Idle, ["asks_storm"], seed, 5);
            var events = duel.Act(Use("asks_storm")).ToList();
            for (var i = 0; i < 4; i++)
            {
                events.AddRange(duel.Act(Guard));
            }

            foe += events.Count(e => e is { Kind: BattleEventKind.LightningStruck, Subject: Side.Enemy });
            self += events.Count(e => e is { Kind: BattleEventKind.LightningStruck, Subject: Side.Player });
        }

        Assert.Equal(500, foe + self);
        Assert.InRange(self, 125, 205);

        var last = Enumerable.Range(0, 20).Select(seed =>
        {
            var duel = TestData.Fight(Idle, ["asks_storm"], seed, 5);
            duel.Player.Hurt(90);
            duel.Act(Use("asks_storm"));
            return duel.Outcome;
        });
        Assert.Contains(BattleOutcome.Lost, last);
    }

    [Fact]
    public void Барс_бьёт_сильнее_раненый_и_дважды_на_последней_трети()
    {
        var foe = Foe() with { Will = 100, StrikeDamage = 10, WoundedPercent = 60, FrenzyBelow = 34 };
        var duel = Against(foe);
        duel.Enemy.Hurt(42);
        duel.Act(Strike);
        // Осталась половина воли: на 30% сильнее
        Assert.Equal(87, duel.Player.Will);
        Assert.False(duel.Enemy.Frenzied);
        duel.Enemy.Hurt(12);
        duel.Act(Strike);
        Assert.True(duel.Enemy.Frenzied);
        // Осталось 30: по 14 дважды
        Assert.Equal(87 - 28, duel.Player.Will);
    }

    [Fact]
    public void Барс_прыгает_на_того_кто_закрылся()
    {
        var foe = Foe() with { GuardAnswer = "leap" };
        var duel = Against(foe);
        duel.Act(Strike);
        Assert.Equal(Duel.StrikeHabit, duel.EnemyIntent);
        duel.Act(Guard);
        Assert.Equal("leap", duel.EnemyIntent);
    }

    [Fact]
    public void Спешка_отнимает_волю_ещё_до_боя()
    {
        var duel = Against(TestData.Game.Fighters["leopard"].WithEdge(2), "thunderstorm");
        Assert.Equal(84, duel.Player.Will);
        Assert.Equal(16, duel.Player.LostInBattle);
    }

    [Fact]
    public void Бойцы_сходятся_и_бьют_сильнее_до_последнего_шага()
    {
        var duel = Against(Foe() with { Paces = 6, PacePercent = 15 });
        Assert.Equal((6, 0), (duel.PacesLeft, duel.PaceBonus));
        duel.Act(Strike);
        Assert.Equal((FoeWill - 8, 80), (duel.Enemy.Will, duel.Player.Will));
        duel.Act(Read);
        Assert.Equal(80 - 23, duel.Player.Will);
        for (var i = 0; i < 6; i++)
        {
            duel.Player.Heal(100);
            duel.Act(Guard);
        }

        Assert.Equal((1, 75), (duel.PacesLeft, duel.PaceBonus));
    }

    [Fact]
    public void Третье_одинаковое_действие_подряд_встречает_двойной_ответ()
    {
        var duel = Against(Foe() with { PunishesRepeat = 3, StrikeDamage = 10 });
        duel.Act(Strike);
        Assert.False(duel.RepeatIsWatched);
        duel.Act(Strike);
        Assert.True(duel.RepeatIsWatched);
        Assert.Equal(80, duel.Player.Will);
        Assert.Contains(duel.Act(Strike), e => e.Kind == BattleEventKind.RepeatPunished);
        Assert.Equal(60, duel.Player.Will);
        duel.Act(Guard);
        Assert.Equal(55, duel.Player.Will);
        Assert.False(duel.RepeatIsWatched);
    }

    [Fact]
    public void Прямые_фразы_смущают_Печорина_но_разговор_не_выигрывают()
    {
        var pechorin = TestData.Game.Fighters["pechorin"];
        var doubting = pechorin.WithEdge(4);
        Assert.Equal((1, pechorin.Will - 20), (doubting.Conviction, doubting.Will));
        Assert.Equal(1, pechorin.WithEdge(9).Conviction);
    }

    [Fact]
    public void Ангел_возвращает_половину_сильного_удара_а_слабый_терпит()
    {
        var foe = Idle with { ReturnsOver = 14, ReturnPercent = 50 };
        var duel = Against(foe, "clinch");
        duel.Act(Strike);
        Assert.Equal((100, FoeWill - 8), (duel.Player.Will, duel.Enemy.Will));
        duel.Act(Use("clinch"));
        Assert.Equal((100 - 12 - 12, FoeWill - 8 - 12), (duel.Player.Will, duel.Enemy.Will));
    }

    [Fact]
    public void Победный_удар_по_ангелу_не_возвращается()
    {
        var duel = Against(Idle with { Will = 10, ReturnsOver = 14, ReturnPercent = 50 }, "clinch");
        duel.Player.Hurt(87);
        duel.Act(Use("clinch"));
        Assert.Equal(BattleOutcome.Won, duel.Outcome);
    }

    [Fact]
    public void Отмотка_возвращает_и_счёт_потерь()
    {
        var fighter = new Fighter(TestData.Game.Fighters["lermontov"], 0);
        fighter.Hurt(5);
        var past = fighter.Remember();
        fighter.CountLossesAnew();
        fighter.Hurt(30);
        fighter.Return(past);
        Assert.Equal(5, fighter.LostOver(3));
    }
}

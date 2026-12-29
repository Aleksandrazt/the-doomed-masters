using DoomedMasters.Core.Battle;

namespace DoomedMasters.Core.Tests;

public class GoncharovEffectTests
{
    private const int FoeWill = 500;
    private static readonly PlayerAction Strike = new(ActionKind.Strike);
    private static readonly PlayerAction Guard = new(ActionKind.Guard);
    private static readonly PlayerAction Read = new(ActionKind.Read);

    private static PlayerAction Use(string skill) => new(ActionKind.Skill, skill);

    private static Dictionary<string, int> Always(string habit) => new() { [habit] = 1 };

    /// <summary>Противник без слоёв, слабостей и помощников, который всегда бьёт на 20.</summary>
    private static FighterProfile Foe(string habit = Duel.StrikeHabit) => Robe with
    {
        Will = FoeWill,
        Conviction = 0,
        Weakness = Theme.None,
        Resistance = Theme.None,
        StrikeDamage = 20,
        GrowsBy = 0,
        LayersLimit = 0,
        Helpers = [],
        WillPerExtraSkill = 0,
        Habits = Always(habit),
    };

    private static FighterProfile Robe => TestData.Game.Fighters["living_robe"];

    private static FighterProfile Idle => Foe() with { StrikeDamage = 0 };

    /// <summary>Настоящий халат, но слабый и неубиваемый: видны только слои.</summary>
    private static FighterProfile Wrapping => Robe with
    {
        Will = FoeWill,
        StrikeDamage = 0,
        GrowsBy = 0,
        Conviction = 9,
        Habits = Always(Duel.StrikeHabit),
        WillPerExtraSkill = 0,
    };

    private static FighterProfile Adviser => TestData.Game.Fighters["pyotr"] with
    {
        Will = FoeWill,
        StrikeDamage = 0,
        GrowsBy = 0,
        Conviction = 9,
        Habits = Always(Duel.StrikeHabit),
        WillPerExtraSkill = 0,
    };

    private static Duel Against(FighterProfile foe, params string[] skills) => TestData.Fight(foe, skills, 1, 5);

    private static void Free(Duel duel) =>
        duel.Player.Effects = duel.Player.Effects with { FreeSkillTurns = 99 };

    [Fact]
    public void Кто_не_нападал_тот_подремал_но_не_два_хода_подряд()
    {
        var duel = Against(Foe());
        duel.Act(Read);
        Assert.Equal(86, duel.Player.Will);
        duel.Act(Read);
        Assert.Equal(66, duel.Player.Will);
        duel.Act(Guard);
        Assert.Equal(59, duel.Player.Will);
        duel.Act(Strike);
        Assert.Equal(39, duel.Player.Will);
    }

    [Fact]
    public void Халат_забирает_первые_пятнадцать_урона()
    {
        var duel = Against(Foe() with { StrikeDamage = 10 }, "robe");
        duel.Act(Use("robe"));
        // Дремота оставила от десяти семь, и все их забрал халат
        Assert.Equal((100, 8), (duel.Player.Will, duel.Player.Effects.Absorb));
        duel.Act(Strike);
        Assert.Equal((98, 0), (duel.Player.Will, duel.Player.Effects.Absorb));
    }

    [Fact]
    public void Обломовщина_переносит_удар_на_завтра_вполсилы()
    {
        var duel = Against(Foe(), "oblomovism");
        Free(duel);
        duel.Act(Use("oblomovism"));
        Assert.Equal(100, duel.Player.Will);
        Assert.False(duel.CanAct(Use("oblomovism")));
        duel.Act(Strike);
        // Вчерашний удар вполсилы, ослабленный дремотой, и сегодняшний целиком
        Assert.Equal(100 - 7 - 20, duel.Player.Will);
        duel.Act(Strike);
        Assert.True(duel.CanAct(Use("oblomovism")));
    }

    [Fact]
    public void После_рукава_теряет_волю_тот_кто_не_бьёт()
    {
        var duel = Against(Wrapping with { Habits = Always("sleeve") });
        while (duel.Player.Effects.IdleTurns == 0)
        {
            duel.Act(Strike);
        }

        Assert.DoesNotContain(duel.Act(Strike), e => e.Kind == BattleEventKind.Idled);
        while (duel.Player.Effects.IdleTurns == 0)
        {
            duel.Act(Strike);
        }

        Assert.Equal(4, duel.Act(Guard).Single(e => e.Kind == BattleEventKind.Idled).Amount);
    }

    [Fact]
    public void Отложенное_сжатие_не_повторяется_сразу_же()
    {
        var duel = Against(Wrapping with { Layers = 4 }, "oblomovism");
        duel.Act(Strike);
        while (duel.EnemyIntent != "squeeze")
        {
            duel.Act(Strike);
        }

        Free(duel);
        duel.Act(Use("oblomovism"));
        Assert.Equal((2, Duel.StrikeHabit), (duel.Player.Layers, duel.EnemyIntent));
    }

    [Fact]
    public void Отложенное_предупреждение_сбрасывает_счёт()
    {
        var duel = Against(Adviser, "oblomovism");
        for (var i = 0; i < 20 && duel.EnemyIntent != "told_you"; i++)
        {
            duel.Act(duel.Advice is { Kind: ActionKind.Guard } ? Guard : Strike);
        }

        Free(duel);
        duel.Act(Use("oblomovism"));
        Assert.Equal((0, Duel.StrikeHabit), (duel.Rightness, duel.EnemyIntent));
    }

    [Fact]
    public void Посижу_даёт_два_хода_тишины_и_бесплатных_приёмов()
    {
        var duel = Against(Foe(), "sit_by", "precipice");
        duel.Enemy.Hurt(100);
        duel.Act(Use("sit_by"));
        duel.Act(Use("precipice"));
        Assert.Equal((100, FoeWill - 100 + 16 - 12), (duel.Player.Will, duel.Enemy.Will));
        duel.Act(Use("precipice"));
        Assert.True(duel.Player.Will < 100);
        Assert.False(duel.CanAct(Use("precipice")));
    }

    [Fact]
    public void Сон_Обломова_бьёт_после_сна()
    {
        var duel = Against(Foe(), "oblomov_dream");
        duel.Act(Use("oblomov_dream"));
        Assert.Equal((100, FoeWill), (duel.Player.Will, duel.Enemy.Will));
        duel.Act(Guard);
        Assert.Equal((100, FoeWill - 50), (duel.Player.Will, duel.Enemy.Will));
    }

    [Fact]
    public void Стойки_меняют_силу_и_защиту_а_смена_даёт_запас()
    {
        var duel = Against(Foe(), "nephew", "uncle");
        duel.Act(Use("nephew"));
        Assert.Equal((76, 3, 30), (duel.Player.Will, duel.Player.Resource, duel.Player.Bonus));
        duel.Act(Use("uncle"));
        // Урон ещё с силой племянника, а терпит уже дядя
        Assert.Equal(FoeWill - 18 - 16, duel.Enemy.Will);
        Assert.Equal((62, 3, -15), (duel.Player.Will, duel.Player.Resource, duel.Player.Bonus));
        duel.Act(Strike);
        duel.Act(Strike);
        Assert.Null(duel.Player.Effects.Stance);
    }

    [Fact]
    public void Вслух_держится_до_конца_и_стойки_его_не_сменяют()
    {
        var duel = Against(Foe(), "read_aloud", "nephew");
        duel.Act(Use("read_aloud"));
        Free(duel);
        duel.Act(Use("nephew"));
        Assert.Equal((30, -30), (duel.Player.Bonus, duel.Player.Effects.Stance!.Taken));
        Assert.Equal(FoeWill - 23, duel.Enemy.Will);
    }

    [Fact]
    public void Двойник_повторяет_удары_три_хода_а_запас_не_растёт()
    {
        var duel = Against(Idle, "all_me");
        duel.Act(Use("all_me"));
        Assert.Equal(FoeWill - 34, duel.Enemy.Will);
        for (var i = 0; i < 3; i++)
        {
            duel.Act(Strike);
        }

        Assert.Equal((FoeWill - 34 - 36, 0), (duel.Enemy.Will, duel.Player.Resource));
        duel.Act(Strike);
        Assert.Equal((FoeWill - 34 - 44, 1), (duel.Enemy.Will, duel.Player.Resource));
    }

    [Fact]
    public void Обрыв_растёт_с_каждым_ходом_но_до_предела()
    {
        var duel = Against(Idle, "precipice");
        var precipice = TestData.Game.Skills["precipice"];
        Assert.Equal(0, duel.MemoryDamage(Side.Player, precipice));
        duel.Act(Strike);
        duel.Act(Use("precipice"));
        Assert.Equal(FoeWill - 8 - 12, duel.Enemy.Will);
        for (var i = 0; i < 12; i++)
        {
            duel.Act(Strike);
        }

        Assert.Equal(18, duel.MemoryDamage(Side.Player, precipice));
    }

    [Fact]
    public void Бабушка_лечит_вдвое_больше_когда_дело_плохо()
    {
        var duel = Against(Idle, "grandmother");
        duel.Player.Hurt(60);
        duel.Act(Use("grandmother"));
        Assert.Equal(60, duel.Player.Will);
        duel.Player.Hurt(28);
        duel.Act(Use("grandmother"));
        Assert.Equal(72, duel.Player.Will);
    }

    [Theory]
    [InlineData(0, 70, 55, 55)]
    [InlineData(60, 0, 85, 455)]
    public void И_у_меня_делит_волю_поровну_но_не_без_меры(int lost, int foeLost, int will, int foeWill)
    {
        var duel = Against(Idle with { Will = foeLost > 0 ? 80 : FoeWill }, "me_too");
        duel.Player.Hurt(lost);
        duel.Enemy.Hurt(foeLost);
        duel.Act(Use("me_too"));
        Assert.Equal((will, foeWill), (duel.Player.Will, duel.Enemy.Will));
    }

    [Theory]
    [InlineData(false, 70)]
    [InlineData(true, 85)]
    public void Всё_хорошо_лечит_в_долг(bool guards, int left)
    {
        var duel = Against(Idle, "all_fine");
        duel.Player.Hurt(60);
        duel.Act(Use("all_fine"));
        for (var i = 0; i < 4; i++)
        {
            duel.Act(Strike);
        }

        Assert.Equal(100, duel.Player.Will);
        duel.Act(guards ? Guard : Strike);
        Assert.Equal(left, duel.Player.Will);
    }

    [Theory]
    [InlineData(ActionKind.Argue)]
    [InlineData(ActionKind.Speak)]
    public void Последнее_слово_не_прощает_долг(ActionKind word)
    {
        var duel = Against(Idle with { Conviction = 9 }, "all_fine");
        duel.Player.Hurt(60);
        duel.Act(Use("all_fine"));
        for (var i = 0; i < 4; i++)
        {
            duel.Act(Strike);
        }

        duel.Enemy.DropConviction();
        duel.Act(Strike);
        Assert.Equal((BattlePhase.LastWord, 100), (duel.Phase, duel.Player.Will));
        duel.Act(new PlayerAction(word));
        Assert.Equal((BattlePhase.PlayerTurn, 70), (duel.Phase, duel.Player.Will));
    }

    [Fact]
    public void Последнее_слово_в_начале_хода_не_торопит_долг()
    {
        // Убеждённость кончается от отложенного удара, когда ход игрока уже начался
        var duel = Against(Idle with { Conviction = 1, Weakness = Theme.Rebellion }, "all_fine");
        duel.Player.Hurt(60);
        duel.Act(Use("all_fine"));
        for (var i = 0; i < 3; i++)
        {
            duel.Act(Strike);
        }

        duel.Player.Await(new Later("all_fine", 1, 10, 0, false, Theme.Rebellion));
        duel.Act(Strike);
        Assert.Equal((BattlePhase.LastWord, 1), (duel.Phase, duel.Player.Effects.DebtTurns));
        duel.Act(new PlayerAction(ActionKind.Argue));
        Assert.Equal((1, 100), (duel.Player.Effects.DebtTurns, duel.Player.Will));
        duel.Act(Strike);
        Assert.Equal(70, duel.Player.Will);
    }

    [Fact]
    public void Долг_нельзя_смыть()
    {
        var duel = Against(Idle, "all_fine", "get_up");
        duel.Player.Hurt(60);
        duel.Act(Use("all_fine"));
        Free(duel);
        duel.Act(Use("get_up"));
        Assert.Equal(30, duel.Player.Effects.DebtDamage);
    }

    [Fact]
    public void Кувшин_смывает_одно_и_отдыхает_три_хода()
    {
        var duel = TestData.Fight(Idle, ["jug"], 1, 0);
        duel.Player.Effects = duel.Player.Effects with { WeakTurns = 9, WoundDamage = 1 };
        duel.Act(Use("jug"));
        Assert.Equal((2, 0), (duel.Player.Resource, duel.Player.Effects.WoundDamage));
        Assert.True(duel.Player.Effects.WeakTurns > 0);
        for (var i = 0; i < 3; i++)
        {
            Assert.False(duel.CanAct(Use("jug")));
            duel.Act(Strike);
        }

        Assert.True(duel.CanAct(Use("jug")));
    }

    [Fact]
    public void Свежий_ветер_распахивает_того_кто_закрылся()
    {
        var open = Against(Idle, "fresh_wind");
        open.Act(Use("fresh_wind"));
        Assert.Equal(FoeWill - 16, open.Enemy.Will);
        var closed = Against(Foe(Duel.GuardHabit), "fresh_wind");
        closed.Act(Read);
        closed.Act(Use("fresh_wind"));
        Assert.Equal(FoeWill - 4 - 8, closed.Enemy.Will);
    }

    [Fact]
    public void Вставай_снимает_дурное_и_даёт_сил_на_ещё_одну_ульту()
    {
        var duel = Against(Foe(), "get_up", "all_me");
        duel.Player.Effects = duel.Player.Effects with { WeakTurns = 5 };
        duel.Act(Use("get_up"));
        Assert.Equal((5, 0, 100), (duel.Player.Resource, duel.Player.Effects.WeakTurns, duel.Player.Will));
        duel.Act(Use("all_me"));
        Assert.Equal(FoeWill - 34, duel.Enemy.Will);
    }

    [Fact]
    public void Колыбель_усыпляет_обоих_в_разный_черёд()
    {
        var duel = Against(Foe() with { StrikeDamage = 1 }, "cradle");
        var events = duel.Act(Use("cradle")).ToList();
        Assert.Equal((1, 2), (duel.EnemySleepsIn, duel.PlayerSleepsIn));
        for (var i = 0; i < 7; i++)
        {
            events.AddRange(duel.Act(Strike));
        }

        // После «Колыбели»: он спит в 1, 4, 7 ход, Гончаров в 3, 6, 9
        var sleeps = events.Where(e => e.Kind is BattleEventKind.TurnLost or BattleEventKind.TurnStarted).ToList();
        var turn = 0;
        List<int> foe = [], hero = [];
        foreach (var e in sleeps)
        {
            turn += e.Kind == BattleEventKind.TurnStarted ? 1 : 0;
            if (e.Kind == BattleEventKind.TurnLost)
            {
                (e.Subject == Side.Enemy ? foe : hero).Add(turn);
            }
        }

        Assert.Equal([1, 4, 7, 10], foe);
        Assert.Equal([3, 6, 9], hero);
    }

    [Fact]
    public void Слои_греют_ослабляют_и_наконец_сжимают()
    {
        var duel = Against(Wrapping);
        duel.Player.Hurt(60);
        duel.Act(Strike);
        Assert.Equal((1, 43, -10), (duel.Player.Layers, duel.Player.Will, duel.Player.Bonus));
        duel.Act(Strike);
        duel.Act(Strike);
        duel.Act(Strike);
        Assert.Equal((4, "squeeze"), (duel.Player.Layers, duel.EnemyIntent));
        var will = duel.Player.Will;
        duel.Act(Strike);
        Assert.Equal((2, will - 36 + 6), (duel.Player.Layers, duel.Player.Will));
    }

    [Fact]
    public void Бунт_снимает_слой_за_каждый_удар_и_халату_нечем_сжать()
    {
        var duel = Against(Wrapping, "fresh_wind");
        for (var i = 0; i < 4; i++)
        {
            duel.Act(Strike);
        }

        Assert.Equal("squeeze", duel.EnemyIntent);
        duel.Act(Use("fresh_wind"));
        Assert.Equal((2, Duel.StrikeHabit), (duel.Player.Layers, duel.EnemyIntent));
    }

    [Fact]
    public void Помощниц_зовут_по_разу_и_хода_это_не_занимает()
    {
        var duel = Against(Wrapping with { Layers = 2 });
        var agafya = Use("call_agafya");
        duel.Act(agafya);
        Assert.Equal(1, duel.Player.Layers);
        Assert.False(duel.CanAct(agafya));
        duel.Act(Strike);
        duel.Act(Strike);
        Assert.Equal(1, duel.Player.Layers);
        duel.Act(Strike);
        Assert.Equal(2, duel.Player.Layers);
        var will = duel.Player.Will;
        duel.Act(Use("call_olga"));
        Assert.Equal((0, will - 12), (duel.Player.Layers, duel.Player.Will));
        Assert.False(Against(Foe()).CanAct(agafya));
    }

    [Fact]
    public void Угощение_прибавляет_сил_и_слоёв_но_слоёв_не_больше_двух()
    {
        var duel = Against(Robe.WithEdge(4));
        Assert.Equal((124, 124, 2), (duel.Player.Will, duel.Player.MaxWill, duel.Player.Layers));
        Assert.Equal((100, 0), (Against(Robe).Player.Will, Against(Robe).Player.Layers));
    }

    [Fact]
    public void Совет_усиливает_а_четвёртая_правота_бьёт()
    {
        var duel = Against(Adviser);
        for (var right = 1; right <= 4; right++)
        {
            Assert.Equal(new Advice(ActionKind.Strike), duel.Advice);
            duel.Act(Strike);
            Assert.Equal((right, FoeWill - (11 * right)), (duel.Rightness, duel.Enemy.Will));
        }

        Assert.Equal(("told_you", new Advice(ActionKind.Guard)), (duel.EnemyIntent, duel.Advice));
        duel.Act(Guard);
        // 38 вдвое меньше от защиты, ещё на 40% от совета и на 30% от дремоты
        Assert.Equal((0, 93), (duel.Rightness, duel.Player.Will));
    }

    [Fact]
    public void Кто_поступил_по_своему_тот_сбивает_правоту()
    {
        var duel = Against(Adviser);
        duel.Act(Strike);
        duel.Act(Guard);
        Assert.Equal(0, duel.Rightness);
        duel.Act(Guard);
        Assert.Equal(0, duel.Rightness);
    }

    [Fact]
    public void Дядя_советует_тему_самого_сильного_приёма()
    {
        var duel = Against(Adviser, "uncle", "nephew");
        Assert.Equal(new Advice(ActionKind.Skill, Theme.Rebellion), duel.Advice);
        duel.Act(Use("nephew"));
        Assert.Equal(FoeWill - 25, duel.Enemy.Will);
    }
}

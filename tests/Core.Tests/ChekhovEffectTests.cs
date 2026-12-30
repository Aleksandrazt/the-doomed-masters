using DoomedMasters.Core.Battle;
using DoomedMasters.Core.State;

namespace DoomedMasters.Core.Tests;

public class ChekhovEffectTests
{
    private static readonly PlayerAction Strike = new(ActionKind.Strike);
    private static readonly PlayerAction Guard = new(ActionKind.Guard);

    private static PlayerAction Use(string skill) => new(ActionKind.Skill, skill);

    /// <summary>Противник без правил и слабостей, который всегда делает одно и то же на 20.</summary>
    private static FighterProfile Foe(params string[] habits) => TestData.Game.Fighters["natalya"] with
    {
        Will = 500,
        Conviction = 0,
        Weakness = Theme.None,
        Resistance = Theme.None,
        StrikeDamage = 20,
        AsksEvery = 0,
        WillPerExtraSkill = 0,
        Habits = (habits.Length > 0 ? habits : [Duel.StrikeHabit]).ToDictionary(h => h, _ => 1),
    };

    private static Duel Against(FighterProfile foe, params string[] skills) => TestData.Fight(foe, skills, 1, 5);

    [Fact]
    public void Рана_отнимает_волю_каждый_ход_пока_враг_не_закроется()
    {
        var duel = Against(Foe(), "gull");
        duel.Act(Use("gull"));
        Assert.Equal(500 - 8 - 7, duel.Enemy.Will);
        duel.Act(Guard);
        Assert.Equal(500 - 8 - 14, duel.Enemy.Will);

        var closing = Against(Foe(Duel.GuardHabit), "gull");
        closing.Act(Use("gull"));
        var after = closing.Enemy.Will;
        closing.Act(Guard);
        Assert.Equal(after, closing.Enemy.Will);
        Assert.Equal(0, closing.Enemy.Effects.WoundDamage);
    }

    [Fact]
    public void Чучело_бьёт_тем_что_отняла_рана_и_один_раз()
    {
        var duel = Against(Foe(), "gull", "stuffed_gull");
        duel.Act(Use("gull"));
        duel.Act(Guard);
        Assert.Equal(14, duel.MemoryDamage(Side.Player, TestData.Game.Skills["stuffed_gull"]));
        var before = duel.Enemy.Will;
        duel.Act(Use("stuffed_gull"));
        // Удар, накопленное и ещё один ход раны
        Assert.Equal(before - 10 - 14 - 7, duel.Enemy.Will);
        Assert.Equal(7, duel.Enemy.Effects.WoundTaken);
    }

    [Fact]
    public void Занавес_сильнее_за_каждый_разный_приём()
    {
        var alone = Against(Foe(), "curtain");
        alone.Act(Use("curtain"));
        Assert.Equal(500 - 30 - 9, alone.Enemy.Will);

        var duel = Against(Foe() with { StrikeDamage = 0 }, "all_same", "gull", "curtain");
        duel.Player.Effects = duel.Player.Effects with { FreeSkillTurns = 9 };
        duel.Act(Use("gull"));
        duel.Act(Use("gull"));
        var before = duel.Enemy.Will;
        duel.Act(Use("curtain"));
        Assert.Equal(before - 30 - 18 - 7, duel.Enemy.Will);
    }

    [Fact]
    public void Пустой_зал_забирает_только_сыгранное()
    {
        var duel = Against(Foe() with { StrikeDamage = 0 }, "gull", "keys", "empty_hall");
        duel.Player.Effects = duel.Player.Effects with { FreeSkillTurns = 9 };
        duel.Act(Use("gull"));
        duel.Act(Use("empty_hall"));
        Assert.False(duel.CanAct(Use("gull")));
        Assert.True(duel.CanAct(Use("keys")));
    }

    [Fact]
    public void Наливка_лечит_и_портит_один_следующий_удар()
    {
        var missed = 0;
        for (var seed = 0; seed < 200; seed++)
        {
            var duel = TestData.Fight(Foe() with { StrikeDamage = 0 }, ["cordial"], seed, 5);
            duel.Player.Hurt(50);
            duel.Act(Use("cordial"));
            Assert.Equal(80, duel.Player.Will);
            duel.Act(Strike);
            missed += duel.Enemy.Will == 500 ? 1 : 0;
            var before = duel.Enemy.Will;
            duel.Act(Strike);
            Assert.True(duel.Enemy.Will < before);
        }

        Assert.InRange(missed, 55, 105);
    }

    [Fact]
    public void Ружьё_стреляет_через_три_хода_даже_из_дрожащей_руки()
    {
        var duel = Against(Foe() with { StrikeDamage = 0 }, "wall_gun", "cordial");
        duel.Act(Use("wall_gun"));
        duel.Act(Use("cordial"));
        Assert.Equal(500, duel.Enemy.Will);
        duel.Act(Guard);
        Assert.Equal(500 - 62, duel.Enemy.Will);
        Assert.Equal(40, duel.Player.Effects.UnsteadyPercent);
    }

    [Fact]
    public void Защита_врага_ослабляет_ружьё_вдвое()
    {
        var duel = Against(Foe(Duel.GuardHabit) with { StrikeDamage = 0 }, "wall_gun");
        for (var i = 0; i < 12 && duel.Enemy.Will == 500; i++)
        {
            duel.Act(i == 0 ? Use("wall_gun") : Guard);
        }

        Assert.Contains(duel.Enemy.Will, new[] { 500 - 31, 500 - 62 });
    }

    [Fact]
    public void Уехал_и_два_удара_приходятся_в_пустое_место()
    {
        var duel = Against(Foe(), "left");
        duel.Player.Hurt(40);
        duel.Player.Effects = duel.Player.Effects with { WoundDamage = 5, WoundTaken = 5 };
        duel.Act(Use("left"));
        Assert.Equal(75, duel.Player.Will);
        Assert.Equal(0, duel.Player.Effects.WoundDamage);
        duel.Act(Guard);
        duel.Act(Guard);
        Assert.Equal(75, duel.Player.Will);
        duel.Act(Guard);
        Assert.Equal(65, duel.Player.Will);
    }

    [Fact]
    public void По_старому_враг_повторяет_атаку_до_последнего_слова()
    {
        for (var seed = 0; seed < 40; seed++)
        {
            var duel = TestData.Fight(
                Foe(Duel.StrikeHabit, Duel.GuardHabit) with { Conviction = 1, StrikeDamage = 1, Weakness = Theme.Guilt },
                ["as_before", "gull"], seed, 5);
            if (duel.EnemyIntent != Duel.StrikeHabit)
            {
                Assert.False(duel.CanAct(Use("as_before")));
                continue;
            }

            duel.Act(Use("as_before"));
            for (var i = 0; i < 4; i++)
            {
                Assert.Equal(Duel.StrikeHabit, duel.EnemyIntent);
                duel.Act(Guard);
            }

            duel.Act(Use("gull"));
            Assert.Equal(BattlePhase.LastWord, duel.Phase);
            duel.Act(new PlayerAction(ActionKind.Argue));
            Assert.Null(duel.Enemy.Effects.Habit);
        }
    }

    [Fact]
    public void Попал_не_бывает_мимо_а_вина_оставляет_последнюю_волю()
    {
        var duel = Against(Foe(Duel.GuardHabit) with { StrikeDamage = 0 }, "he_hit");
        duel.Enemy.Effects = duel.Enemy.Effects with { DodgeHits = 0 };
        duel.Player.Effects = duel.Player.Effects with { UnsteadyPercent = 100 };
        duel.Act(Use("he_hit"));
        Assert.Equal(420, duel.Enemy.Will);
        Assert.Equal(94, duel.Player.Will);
        duel.Player.Hurt(90);
        duel.Act(Guard);
        duel.Act(Guard);
        Assert.Equal(1, duel.Player.Will);
        Assert.Equal(BattlePhase.PlayerTurn, duel.Phase);
    }

    [Fact]
    public void Всё_равно_ослабляет_обоих_на_два_хода_и_не_трогает_рану()
    {
        var duel = Against(Foe(), "all_same", "gull");
        duel.Enemy.Effects = duel.Enemy.Effects with { WoundDamage = 7 };
        duel.Act(Use("all_same"));
        duel.Act(Strike);
        Assert.Equal((90, 500 - 4 - 7), (duel.Player.Will, duel.Enemy.Will));
        duel.Act(Strike);
        Assert.Equal((80, 500 - 8 - 14), (duel.Player.Will, duel.Enemy.Will));
        duel.Act(Strike);
        Assert.Equal((60, 500 - 16 - 21), (duel.Player.Will, duel.Enemy.Will));
    }

    [Fact]
    public void Часы_приближают_рану_и_ружьё_а_враг_дважды_не_ходит()
    {
        var duel = Against(Foe(), "wall_gun", "clock");
        duel.Player.Effects = duel.Player.Effects with { FreeSkillTurns = 9 };
        duel.Act(Use("wall_gun"));
        duel.Enemy.Effects = duel.Enemy.Effects with { WoundDamage = 7 };
        duel.Act(Use("clock"));
        // Два хода раны пришли сразу, и ружьё выстрелило, а противник ответил только на ружьё
        Assert.Equal(500 - 14 - 62 - 14, duel.Enemy.Will);
        Assert.Equal(80, duel.Player.Will);
        Assert.Equal(BattlePhase.PlayerTurn, duel.Phase);
    }

    [Fact]
    public void Часы_могут_кончить_бой_сами()
    {
        var duel = Against(Foe() with { Will = 20 }, "clock");
        duel.Enemy.Effects = duel.Enemy.Effects with { WoundDamage = 7 };
        duel.Act(Use("clock"));
        Assert.Equal(BattleOutcome.Won, duel.Outcome);
    }

    [Fact]
    public void Сёстры_помогают_по_очереди()
    {
        var duel = Against(Foe(), "sisters");
        duel.Player.Hurt(50);
        duel.Act(Use("sisters"));
        duel.Act(Guard);
        Assert.Equal((46, 500 - 34), (duel.Player.Will, duel.Enemy.Will));
        duel.Act(Guard);
        Assert.Equal(46 - 4 + 30, duel.Player.Will);
    }

    [Fact]
    public void Цветочки_забирают_приёмы_врага_и_названную_книгу()
    {
        var duel = Against(Foe("fork", "for_sophie", Duel.StrikeHabit), "gull", "keys", "flowers");
        Assert.False(duel.CanAct(new PlayerAction(ActionKind.Skill, "flowers", "Дядя Ваня")));
        duel.Act(new PlayerAction(ActionKind.Skill, "flowers", "Чайка"));
        Assert.All(duel.Enemy.Profile.Skills, s => Assert.True(duel.Enemy.IsGone(TestData.Game.Skills[s])));
        Assert.True(duel.Player.IsGone(TestData.Game.Skills["gull"]));
        Assert.False(duel.Player.IsGone(TestData.Game.Skills["keys"]));
        for (var i = 0; i < 6; i++)
        {
            Assert.DoesNotContain(duel.EnemyIntent, duel.Enemy.Profile.Skills);
            duel.Act(Guard);
        }
    }

    [Fact]
    public void Ключи_два_хода_не_дают_дорогого()
    {
        for (var seed = 0; seed < 30; seed++)
        {
            var duel = TestData.Fight(Foe("fork", Duel.StrikeHabit) with { StartResource = 4 }, ["keys"], seed, 5);
            duel.Act(Use("keys"));
            Assert.NotEqual("fork", duel.EnemyIntent);
            Assert.True(duel.Enemy.Effects.LockTurns > 0);
            duel.Act(Guard);
            Assert.Equal(0, duel.Enemy.Effects.LockTurns);
        }
    }

    [Fact]
    public void Забыли_один_ответ_мимо_и_удар_вдвое()
    {
        var duel = Against(Foe(), "forgotten");
        duel.Act(Use("forgotten"));
        Assert.Equal(100, duel.Player.Will);
        duel.Act(Strike);
        Assert.Equal((80, 500 - 16), (duel.Player.Will, duel.Enemy.Will));
        duel.Act(Strike);
        Assert.Equal(500 - 24, duel.Enemy.Will);
    }

    [Fact]
    public void Ружьё_не_тратит_удар_вдвое()
    {
        var duel = Against(Foe() with { StrikeDamage = 0 }, "forgotten", "wall_gun");
        duel.Player.Effects = duel.Player.Effects with { FreeSkillTurns = 9 };
        duel.Act(Use("forgotten"));
        duel.Act(Use("wall_gun"));
        Assert.Equal(1, duel.Player.Effects.BoostHits);
    }

    [Fact]
    public void Вернулись_возвращает_последнюю_ульту_другой_книги()
    {
        var duel = Against(Foe() with { StrikeDamage = 0 }, "curtain", "came_back");
        duel.Player.Effects = duel.Player.Effects with { FreeSkillTurns = 9 };
        duel.Act(Use("curtain"));
        Assert.False(duel.CanAct(Use("curtain")));
        duel.Act(Use("came_back"));
        Assert.True(duel.CanAct(Use("curtain")));
        Assert.False(duel.CanAct(Use("came_back")));
    }

    [Fact]
    public void Вернулись_без_ульты_всё_равно_лечит()
    {
        var duel = Against(Foe(), "came_back");
        duel.Player.Hurt(60);
        duel.Act(Use("came_back"));
        Assert.Equal((75, 3), (duel.Player.Will, duel.Player.Resource));
    }

    [Fact]
    public void Отправили_три_хода_не_замечают_пока_сам_не_ударишь()
    {
        var hiding = Against(Foe(), "sent_away");
        hiding.Act(Use("sent_away"));
        for (var i = 0; i < 3; i++)
        {
            hiding.Act(Guard);
            Assert.Equal(100, hiding.Player.Will);
        }

        hiding.Act(Guard);
        Assert.Equal(90, hiding.Player.Will);

        var striking = Against(Foe(), "sent_away");
        striking.Act(Use("sent_away"));
        striking.Act(Strike);
        Assert.Equal(80, striking.Player.Will);
    }

    [Fact]
    public void Кто_бережёт_силы_до_полного_запаса_тот_их_упускает()
    {
        var duel = Against(Foe() with { StartResource = 5 }, "gull");
        var events = duel.Act(Guard);
        Assert.Contains(events, e => e is { Kind: BattleEventKind.Wasted, Amount: 2 });
        Assert.True(duel.Enemy.Resource < Fighter.MaxResource);
        Assert.Equal(Fighter.MaxResource, duel.Player.Resource);
    }

    private static Duel Hostess(int edge, params string[] skills) => TestData.Fight(
        (TestData.Game.Fighters["natalya"] with { Will = 500, StrikeDamage = 0, Conviction = 0, Habits = new Dictionary<string, int> { [Duel.StrikeHabit] = 1 } })
            .WithEdge(edge),
        skills, 1, 3);

    [Theory]
    [InlineData("dostoevsky", "brother", "beauty", "idiot")]
    [InlineData("andreev", "uninvited", "thought", "cell", "my_castle")]
    public void Гостю_у_Наташи_всегда_есть_что_сделать(string hero, params string[] skills)
    {
        PlayerAction[] all = [Strike, Guard, new(ActionKind.Read), .. skills.Select(Use)];
        for (var seed = 0; seed < 3000; seed++)
        {
            var random = new Random(seed);
            var duel = TestData.Fight(TestData.Game.Fighters["natalya"].WithEdge(2), skills, seed, 0, hero);
            for (var turn = 0; turn < 60 && duel.Phase == BattlePhase.PlayerTurn; turn++)
            {
                var open = all.Where(duel.CanAct).ToArray();
                Assert.True(open.Length > 0, $"Бой {seed}, ход {turn}: ни одного действия");
                duel.Act(open[random.Next(open.Length)]);
            }
        }
    }

    [Fact]
    public void Наташа_забирает_то_что_уступили_и_отступает_от_удара()
    {
        var duel = Hostess(0, "all_same", "clock");
        Assert.Null(duel.Asked);
        duel.Act(Strike);
        Assert.NotNull(duel.Asked);
        Assert.Contains(duel.Act(Strike), e => e.Kind == BattleEventKind.AskRefused);
        Assert.Null(duel.Asked);
        duel.Act(Guard);
        var asked = duel.Asked!;
        duel.Act(new PlayerAction(asked.Kind == ActionKind.Guard ? ActionKind.Read : ActionKind.Guard));
        Assert.True(duel.IsTaken(asked.Kind == ActionKind.Skill ? Use("clock") : asked));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void Наташа_всегда_оставляет_хотя_бы_два_действия(int edge)
    {
        for (var seed = 0; seed < 30; seed++)
        {
            var duel = TestData.Fight(
                TestData.Game.Fighters["natalya"].WithEdge(edge) with { Will = 900, StrikeDamage = 0 },
                ["gull", "all_same", "clock"], seed, 3);
            for (var turn = 0; turn < 20 && duel.Phase == BattlePhase.PlayerTurn; turn++)
            {
                Assert.False(duel.IsTaken(Strike) && duel.IsTaken(Guard));
                duel.Act(duel.CanAct(Guard) ? Guard : Strike);
            }
        }
    }

    [Fact]
    public void Осколки_про_сейчас_возвращают_уступленное_а_про_прошлое_нет()
    {
        Assert.Equal(3, Returned(0));
        Assert.Equal(0, Returned(3));

        static int Returned(int edge)
        {
            var duel = Hostess(edge, "gull", "keys", "all_same", "clock");
            return Enumerable.Range(0, 20).Sum(_ => duel.Act(duel.CanAct(Guard) ? Guard : Strike)
                .Count(e => e.Kind == BattleEventKind.ActionReturned));
        }
    }

    [Fact]
    public void Кто_трижды_не_уступил_Наташе_тот_слышит_её_последнее_слово()
    {
        var duel = TestData.Fight(TestData.Game.Fighters["natalya"] with { Will = 500, StrikeDamage = 0, Skills = [], Habits = new Dictionary<string, int> { [Duel.StrikeHabit] = 1 } }, [], 1, 0);
        for (var turn = 0; turn < 12 && duel.Phase == BattlePhase.PlayerTurn; turn++)
        {
            duel.Act(duel.Asked is null ? Guard : Strike);
        }

        Assert.Equal(BattlePhase.LastWord, duel.Phase);
    }

    [Fact]
    public void Ваня_с_каждым_промахом_целится_точнее_а_ошибки_в_счёте_ему_помогают()
    {
        var vanya = TestData.Game.Fighters["vanya"];
        Assert.Equal(vanya.MissPercent - (3 * vanya.AimPerEdge), vanya.WithEdge(3).MissPercent);
        var duel = TestData.Fight(vanya with { StrikeDamage = 0, Habits = new Dictionary<string, int> { [Duel.StrikeHabit] = 1 } }, [], 1, 0);
        var aim = 100 - vanya.MissPercent;
        for (var i = 0; i < 8; i++)
        {
            var missed = duel.Act(Guard).Any(e => e.Kind == BattleEventKind.Missed);
            aim += missed ? vanya.AimsBy : 0;
            Assert.Equal(Math.Min(100, aim), duel.Enemy.Snapshot().Aim);
        }
    }

    [Fact]
    public void Отмотка_возвращает_и_прицел()
    {
        var fighter = new Fighter(TestData.Game.Fighters["vanya"], 0);
        var past = fighter.Remember();
        fighter.AimBetter();
        fighter.Return(past);
        Assert.Equal(fighter.Profile.MissPercent, fighter.MissPercent);
    }
}

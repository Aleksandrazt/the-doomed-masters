using DoomedMasters.Core.Battle;
using DoomedMasters.Core.State;

namespace DoomedMasters.Core.Tests;

public class AndreevEffectTests
{
    private static readonly PlayerAction Strike = new(ActionKind.Strike);
    private static readonly PlayerAction Guard = new(ActionKind.Guard);

    private static PlayerAction Use(string skill) => new(ActionKind.Skill, skill);

    /// <summary>Противник без правил и слабостей, который всегда делает одно и то же на 20.</summary>
    private static FighterProfile Foe(params string[] habits) => TestData.Game.Fighters["thought"] with
    {
        Will = 500,
        Conviction = 0,
        Weakness = Theme.None,
        Resistance = Theme.None,
        StrikeDamage = 20,
        ForeseenDamage = 0,
        WillPerExtraSkill = 0,
        Habits = (habits.Length > 0 ? habits : [Duel.StrikeHabit]).ToDictionary(h => h, _ => 1),
    };

    /// <summary>Этот только закрывается: бить ему нечем.</summary>
    private static FighterProfile Passive() => Foe(Duel.GuardHabit) with { StrikeDamage = 0 };

    private static Duel Against(FighterProfile foe, params string[] skills) =>
        TestData.Fight(foe, skills, 1, 5);

    private static Duel Boss(string id, params string[] skills) => Against(
        TestData.Game.Fighters[id] with
        {
            Will = 500,
            Weakness = Theme.None,
            Resistance = Theme.None,
            WillPerExtraSkill = 0,
        },
        skills);

    [Fact]
    public void Красный_смех_ранит_врага_два_его_удара_подряд()
    {
        var duel = Against(Foe(), "red_laugh");
        duel.Act(Use("red_laugh"));
        Assert.Equal(500 - 9 - 9, duel.Enemy.Will);
        duel.Act(Guard);
        Assert.Equal(500 - 9 - 18, duel.Enemy.Will);
        duel.Act(Guard);
        Assert.Equal(500 - 9 - 18, duel.Enemy.Will);
    }

    [Fact]
    public void Молчание_берёт_волю_только_у_того_кто_не_нападает()
    {
        var idle = Against(Passive(), "silence");
        idle.Act(Use("silence"));
        Assert.Equal(500 - 9 - 12, idle.Enemy.Will);

        var striking = Against(Foe(), "silence");
        striking.Act(Use("silence"));
        Assert.Equal(500 - 9, striking.Enemy.Will);
    }

    [Fact]
    public void По_грани_три_ответа_не_убивают_а_четвёртый_может()
    {
        var duel = Against(Foe(), "on_the_edge");
        duel.Player.Hurt(90);
        duel.Act(Use("on_the_edge"));
        Assert.Equal(BattlePhase.PlayerTurn, duel.Phase);
        for (var i = 0; i < 3; i++)
        {
            duel.Act(Strike);
            Assert.Equal(1, duel.Player.Will);
        }

        duel.Act(Strike);
        Assert.Equal(BattleOutcome.Lost, duel.Outcome);
    }

    [Fact]
    public void Смеюсь_я_два_хода_бьёт_без_игрока()
    {
        var duel = Against(Foe(), "i_laugh");
        var events = duel.Act(Use("i_laugh"));
        Assert.Equal(2, events.Count(e => e.Kind == BattleEventKind.PuppetsFought));
        Assert.Equal(500 - 62 - 20, duel.Enemy.Will);
        Assert.Equal(100 - 60, duel.Player.Will);
    }

    [Fact]
    public void Ни_звука_три_хода_враг_без_приёмов_и_без_лечения_сам_Андреев()
    {
        var duel = Against(Foe("proof") with { StartResource = 5 }, "not_a_sound", "cell");
        Assert.Equal("proof", duel.EnemyIntent);
        duel.Act(Use("not_a_sound"));
        for (var i = 0; i < 3; i++)
        {
            Assert.NotEqual("proof", duel.EnemyIntent);
            duel.Act(Guard);
        }

        Assert.Equal("proof", duel.EnemyIntent);
    }

    [Fact]
    public void Незваный_бьёт_три_хода_и_каждый_раз_тянет_волю()
    {
        var duel = Against(Passive(), "uninvited");
        duel.Act(Use("uninvited"));
        for (var i = 0; i < 4; i++)
        {
            duel.Act(Guard);
        }

        Assert.Equal(100 - 9, duel.Player.Will);
        // Первый удар маски застаёт врага открытым, остальные приходятся в защиту или мимо неё
        Assert.InRange(500 - duel.Enemy.Will, 15, 33);
    }

    [Fact]
    public void Двойник_делит_урон_с_тем_кто_бил()
    {
        var duel = Against(Foe(), "double");
        duel.Act(Use("double"));
        Assert.Equal(90, duel.Player.Will);
        Assert.Equal(500 - 12 - 10, duel.Enemy.Will);
        duel.Act(Strike);
        Assert.Equal(80, duel.Player.Will);
        duel.Act(Strike);
        Assert.Equal(60, duel.Player.Will);
    }

    [Theory]
    [InlineData(0, 28)]
    [InlineData(40, 48)]
    [InlineData(95, 68)]
    public void Тень_сильнее_от_потерянной_воли_но_не_без_предела(int lost, int damage)
    {
        var duel = Against(Passive(), "my_shadow");
        duel.Player.Hurt(lost);
        duel.Player.Heal(100);
        duel.Act(Use("my_shadow"));
        Assert.Equal(500 - damage, duel.Enemy.Will);
    }

    [Fact]
    public void Нет_змей_оставляет_только_удар_и_защиту()
    {
        var duel = Against(Foe(), "no_snakes", "thought");
        duel.Act(Use("no_snakes"));
        duel.Player.Gain(5);
        Assert.False(duel.CanAct(Use("thought")));
        Assert.True(duel.CanAct(Strike));
        Assert.True(duel.CanAct(Guard));
    }

    [Fact]
    public void Мысль_меняет_намерение_врага_на_другое()
    {
        var duel = Against(Foe("proof", Duel.StrikeHabit) with { StartResource = 5 }, "thought");
        var intent = duel.EnemyIntent;
        var events = duel.Act(Use("thought"));
        Assert.Contains(events, e => e.Kind == BattleEventKind.Scattered);
        Assert.Contains(events, e => intent == "proof"
            ? e is { Kind: BattleEventKind.Struck, Subject: Side.Enemy }
            : e is { Kind: BattleEventKind.SkillUsed, Subject: Side.Enemy });
    }

    [Fact]
    public void От_Мысли_тот_кто_умеет_одно_закрывается()
    {
        var duel = Against(Foe(), "thought");
        duel.Act(Use("thought"));
        Assert.Equal(100, duel.Player.Will);
        Assert.True(duel.Enemy.Guarding);
    }

    [Fact]
    public void Камера_лечит_три_защиты_и_не_дольше()
    {
        var duel = Against(Foe() with { StrikeDamage = 2 }, "cell");
        duel.Player.Hurt(80);
        duel.Act(Use("cell"));
        Assert.Equal(20 + 14 - 1, duel.Player.Will);
        for (var i = 0; i < 4; i++)
        {
            duel.Act(Guard);
        }

        Assert.Equal(20 + (4 * 14) - 5, duel.Player.Will);
    }

    [Fact]
    public void Любое_другое_действие_обрывает_Камеру()
    {
        var duel = Against(Foe() with { StrikeDamage = 2 }, "cell");
        duel.Player.Hurt(80);
        duel.Act(Use("cell"));
        duel.Act(Strike);
        var before = duel.Player.Will;
        duel.Act(Guard);
        Assert.Equal(before - 1, duel.Player.Will);
    }

    [Fact]
    public void Вопреки_три_хода_приёмы_бесплатны()
    {
        var duel = Against(Passive(), "in_spite", "gaze");
        duel.Act(Use("in_spite"));
        Assert.Equal(0, duel.Player.Resource);
        for (var i = 0; i < 3; i++)
        {
            duel.Act(Use("gaze"));
        }

        Assert.False(duel.CanAct(Use("gaze")));
    }

    [Fact]
    public void В_своём_замке_не_ранить_но_и_делать_можно_только_одно()
    {
        var duel = Against(Foe(), "my_castle", "gaze");
        duel.Act(Use("my_castle"));
        duel.Player.Gain(5);
        for (var i = 0; i < 3; i++)
        {
            Assert.False(duel.CanAct(Guard));
            Assert.False(duel.CanAct(Use("gaze")));
            duel.Act(Strike);
            Assert.Equal(100, duel.Player.Will);
        }

        Assert.True(duel.CanAct(Guard));
        duel.Act(Strike);
        Assert.Equal(80, duel.Player.Will);
    }

    [Fact]
    public void Верую_вернёт_волю_через_три_хода()
    {
        var duel = Against(Passive(), "credo");
        duel.Player.Hurt(70);
        duel.Act(Use("credo"));
        duel.Act(Guard);
        Assert.Equal(30, duel.Player.Will);
        duel.Act(Guard);
        Assert.Equal(75, duel.Player.Will);
    }

    [Fact]
    public void Кто_вылечился_раньше_тот_Верую_не_дождётся()
    {
        var duel = Against(Passive(), "credo", "cell");
        duel.Player.Hurt(70);
        duel.Act(Use("credo"));
        var events = duel.Act(Use("cell"));
        Assert.Contains(events, e => e is { Kind: BattleEventKind.LaterLost, SkillId: "credo" });
        Assert.Empty(duel.Player.Pending);
    }

    [Fact]
    public void Взгляд_слабеет_врага_каждый_ход_но_не_до_конца()
    {
        var duel = Against(Foe(), "gaze");
        var taken = new List<int>();
        duel.Act(Use("gaze"));
        taken.Add(100 - duel.Player.Will);
        for (var i = 0; i < 6; i++)
        {
            duel.Player.Heal(100);
            duel.Act(Strike);
            taken.Add(100 - duel.Player.Will);
        }

        Assert.Equal([18, 16, 14, 12, 10, 10, 10], taken);
    }

    [Fact]
    public void Без_чуда_чужое_дурное_не_ложится_а_удар_ранит()
    {
        var duel = Against(Foe("no_answer") with { StartResource = 5, Skills = ["no_answer"] }, "no_miracle");
        duel.Act(Use("no_miracle"));
        var events = duel.Act(Guard);
        Assert.Contains(events, e => e is { Kind: BattleEventKind.Unshaken, Subject: Side.Player });
        Assert.Equal(0, duel.Player.Effects.IdleTurns);
        Assert.True(duel.Player.Will < 100);
    }

    [Fact]
    public void Встань_роняет_обоих_до_четверти_но_никого_не_поднимает()
    {
        var duel = Against(Passive(), "arise");
        duel.Player.Hurt(90);
        Assert.Equal(10, duel.Player.WillAfterDrop(25));
        var events = duel.Act(Use("arise"));
        Assert.Equal(125, duel.Enemy.Will);
        Assert.Equal(10, duel.Player.Will);
        // Кому терять нечего, над тем и «Воля упала» не всплывает
        Assert.Equal(Side.Enemy, Assert.Single(events, e => e.Kind == BattleEventKind.WillDropped).Subject);
    }

    [Fact]
    public void Со_Смехом_каждая_атака_ранит_бьющего_а_защита_нет()
    {
        var duel = Boss("laughter");
        var events = duel.Act(Strike);
        Assert.Contains(events, e => e is { Kind: BattleEventKind.Recoiled, Subject: Side.Player, Amount: 5 });
        Assert.DoesNotContain(duel.Act(Guard), e => e.Kind == BattleEventKind.Recoiled);
    }

    [Fact]
    public void Победный_удар_по_Смеху_не_стоит_победы()
    {
        var duel = Boss("laughter");
        duel.Enemy.Hurt(495);
        duel.Player.Hurt(97);
        duel.Act(Strike);
        Assert.Equal(BattleOutcome.Won, duel.Outcome);
    }

    [Fact]
    public void С_Молчанием_приём_замолкает_на_два_хода()
    {
        var duel = Boss("stillness", "red_laugh", "silence");
        duel.Act(Use("red_laugh"));
        for (var i = 0; i < 2; i++)
        {
            duel.Player.Gain(5);
            Assert.False(duel.CanAct(Use("red_laugh")));
            Assert.True(duel.CanAct(Use("silence")));
            duel.Act(Guard);
        }

        Assert.True(duel.CanAct(Use("red_laugh")));
    }

    [Fact]
    public void Смех_и_Молчание_меняются_каждые_два_хода_и_это_видно_заранее()
    {
        var duel = Boss("laugh_silence", "red_laugh");
        var seen = new List<string>();
        for (var i = 0; i < 6; i++)
        {
            seen.Add(duel.Mood!.Name);
            Assert.NotEqual(duel.Mood.Name, duel.NextMood!.Name);
            duel.Player.Gain(5);
            Assert.Equal(!duel.Mood.MutesAll, duel.CanAct(Use("red_laugh")));
            duel.Player.Heal(100);
            duel.Act(Guard);
        }

        Assert.Equal(["Смех", "Смех", "Молчание", "Молчание", "Смех", "Смех"], seen);
    }

    [Fact]
    public void Кто_сделал_по_писаному_бьёт_вполсилы_и_получает_сдачи()
    {
        var duel = Boss("thought");
        while (duel.Foreseen != Strike)
        {
            duel.Act(Guard);
        }

        var (will, conviction) = (duel.Enemy.Will, duel.Enemy.Conviction);
        var guarding = duel.Enemy.Guarding;
        var events = duel.Act(Strike);
        Assert.Contains(events, e => e is { Kind: BattleEventKind.Foreseen, Amount: > 0 });
        Assert.Equal(will - (guarding ? 2 : 4), duel.Enemy.Will);
        Assert.Equal(conviction, duel.Enemy.Conviction);
    }

    [Fact]
    public void Кто_поступил_иначе_лишает_Мысль_уверенности()
    {
        var duel = Boss("thought");
        var other = duel.Foreseen == Strike ? Guard : Strike;
        var events = duel.Act(other);
        Assert.Contains(events, e => e.Kind == BattleEventKind.Surprised);
        Assert.Equal(3, duel.Enemy.Conviction);
    }

    [Fact]
    public void Мысль_не_пишет_одно_и_то_же_дважды_подряд()
    {
        var duel = Boss("thought", "thought", "cell");
        PlayerAction? last = null;
        for (var i = 0; i < 8 && duel.Phase == BattlePhase.PlayerTurn; i++)
        {
            Assert.NotNull(duel.Foreseen);
            Assert.NotEqual(last, duel.Foreseen);
            last = duel.Foreseen;
            duel.Player.Heal(100);
            duel.Act(last!);
        }
    }

    [Fact]
    public void Взгляд_Елеазара_тяжелеет_пока_не_отведёшь_глаза()
    {
        var duel = Boss("eleazar");
        var limits = new List<int>();
        foreach (var action in new[] { Strike, Strike, Strike, Guard, Strike })
        {
            duel.Act(action);
            limits.Add(duel.Player.MaxWill);
            Assert.Equal(duel.Player.MaxWill, duel.Player.Will);
        }

        // 4, 7, 10, потом глаза отвели, и взгляд ослаб до 7
        Assert.Equal([96, 89, 79, 79, 72], limits);
    }

    [Fact]
    public void Взгляд_Елеазара_может_убить()
    {
        var duel = Boss("eleazar");
        while (duel.Phase == BattlePhase.PlayerTurn)
        {
            duel.Act(Strike);
        }

        Assert.Equal(BattleOutcome.Lost, duel.Outcome);
    }

    [Fact]
    public void Елеазар_не_бьёт_даже_когда_остался_без_приёмов()
    {
        var duel = Boss("eleazar", "not_a_sound");
        duel.Act(Use("not_a_sound"));
        var events = duel.Act(Strike);
        Assert.DoesNotContain(events, e => e is { Kind: BattleEventKind.Struck, Subject: Side.Enemy });
    }

    [Fact]
    public void Свеча_горит_восемь_ходов_а_потом_волю_теряют_оба()
    {
        var duel = Against(Passive());
        for (var turn = 1; turn < 8; turn++)
        {
            Assert.Equal(9 - turn, duel.Player.Candle);
            duel.Act(Guard);
        }

        Assert.Equal((100, 500), (duel.Player.Will, duel.Enemy.Will));
        duel.Act(Guard);
        Assert.Equal((96, 496), (duel.Player.Will, duel.Enemy.Will));
        duel.Act(Guard);
        Assert.Equal((92, 492), (duel.Player.Will, duel.Enemy.Will));
    }

    [Fact]
    public void У_остальных_писателей_свечи_нет() => Assert.All(
        TestData.Game.Fighters.Values.Where(f => f.Id != "andreev"), f => Assert.Equal(0, f.CandleTurns));

    [Theory]
    [InlineData("on_the_edge", QuestOutcome.Light)]
    [InlineData("i_laugh", QuestOutcome.Dark)]
    [InlineData("not_a_sound", QuestOutcome.OtherDark)]
    public void Третий_исход_книги_переживает_сохранение(string ultimate, QuestOutcome outcome)
    {
        var quest = TestData.Game.Quests.Single(q => q.Id == "red_laugh_book");
        var progress = new RouteProgress("andreev");
        progress.Unlock(ultimate);
        progress.Finish(quest.Id);
        var loaded = RouteProgress.From(
            SaveData.Parse(progress.ToSave(DateTime.UnixEpoch).ToJson()), TestData.Game);
        Assert.Equal(outcome, loaded.OutcomeOf(quest));
    }
}

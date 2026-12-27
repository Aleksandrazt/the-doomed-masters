using DoomedMasters.Core.Battle;

namespace DoomedMasters.Core.Tests;

public class EffectTests
{
    private static readonly PlayerAction Strike = new(ActionKind.Strike);
    private static readonly PlayerAction Guard = new(ActionKind.Guard);

    private static PlayerAction Use(string skill) => new(ActionKind.Skill, skill);

    /// <summary>Противник без слабостей, который всегда бьёт на 10.</summary>
    private static Duel Against(params string[] skills) => TestData.Fight(
        TestData.Game.Fighters["svidrigailov"] with
        {
            Will = 500,
            Weakness = Theme.None,
            Resistance = Theme.None,
            StrikeDamage = 10,
            PleadsAt = 0,
            WillPerExtraSkill = 0,
            Habits = new Dictionary<string, int> { [Duel.StrikeHabit] = 1 },
        },
        skills, 1, 5);

    [Fact]
    public void Чёрт_отнимает_ход_но_не_два_подряд()
    {
        var duel = Against("devil");
        duel.Act(Use("devil"));
        Assert.Equal(100, duel.Player.Will);
        Assert.Contains(duel.Act(Use("devil")), e => e.Kind == BattleEventKind.Unshaken);
        Assert.Equal(90, duel.Player.Will);
        duel.Act(Strike);
        duel.Act(Strike);
        var will = duel.Player.Will;
        duel.Act(Use("devil"));
        Assert.Equal(will, duel.Player.Will);
    }

    [Fact]
    public void Соблазн_запрещает_нападать_но_не_защищаться()
    {
        var duel = Against("temptation");
        var events = duel.Act(Use("temptation"));
        Assert.Equal(100, duel.Player.Will);
        Assert.Contains(events, e => e is { Kind: BattleEventKind.GuardRaised, Subject: Side.Enemy });
    }

    [Fact]
    public void Бесы_терзают_ровно_три_хода()
    {
        var duel = Against("demons");
        var bites = duel.Act(Use("demons")).Count(e => e.Kind == BattleEventKind.Swarmed);
        for (var i = 0; i < 4; i++)
        {
            bites += duel.Act(Guard).Count(e => e.Kind == BattleEventKind.Swarmed);
        }

        Assert.Equal(3, bites);
        Assert.Equal(500 - 10 - 21, duel.Enemy.Will);
    }

    [Fact]
    public void Грехи_отца_передают_все_эффекты()
    {
        var duel = Against("trembling", "sins");
        duel.Player.Effects = new Effects { ReviveWill = 30, HealingWounds = true, ReflectPercent = 100 };
        duel.Act(Use("sins"));
        Assert.Equal(Effects.Empty, duel.Player.Effects);
        Assert.Equal((30, true, 100),
            (duel.Enemy.Effects.ReviveWill, duel.Enemy.Effects.HealingWounds, duel.Enemy.Effects.ReflectPercent));
    }

    [Fact]
    public void Билет_возвращает_удар_вдвойне_и_стоит_хода()
    {
        var duel = Against("ticket");
        var events = duel.Act(Use("ticket"));
        Assert.Equal(100, duel.Player.Will);
        Assert.Equal(500 - 22 - 20, duel.Enemy.Will);
        Assert.Contains(events, e => e is { Kind: BattleEventKind.TurnLost, Subject: Side.Player });
    }

    [Fact]
    public void Крестовый_брат_лечит_противника_вполовину_слабее()
    {
        var duel = Against("brother");
        duel.Player.Hurt(50);
        duel.Enemy.Hurt(50);
        duel.Act(Use("brother"));
        Assert.Equal((50 + 24 - 10, 450 + 12), (duel.Player.Will, duel.Enemy.Will));
    }

    [Fact]
    public void Красота_лечит_ещё_три_хода()
    {
        var duel = Against("beauty");
        duel.Player.Hurt(90);
        var heals = duel.Act(Use("beauty")).Count(e => e.Kind == BattleEventKind.Healed);
        for (var i = 0; i < 4; i++)
        {
            heals += duel.Act(Guard).Count(e => e.Kind == BattleEventKind.Healed);
        }

        Assert.Equal(4, heals);
    }

    [Fact]
    public void Воскрешение_поднимает_один_раз()
    {
        var duel = Against("resurrection");
        duel.Act(Use("resurrection"));
        duel.Player.Hurt(duel.Player.Will - 1);
        duel.Player.Effects = duel.Player.Effects with { RegenTurns = 0 };
        Assert.Contains(duel.Act(Strike), e => e is { Kind: BattleEventKind.Revived, Amount: 30 });
        duel.Player.Hurt(29);
        duel.Act(Strike);
        Assert.Equal(BattleOutcome.Lost, duel.Outcome);
    }

    [Fact]
    public void Идиот_три_хода_разрешает_только_защиту()
    {
        var duel = Against("idiot", "right");
        duel.Act(Use("idiot"));
        for (var i = 0; i < 3; i++)
        {
            Assert.False(duel.CanAct(Strike));
            Assert.False(duel.CanAct(new PlayerAction(ActionKind.Read)));
            duel.Act(Guard);
        }

        Assert.True(duel.CanAct(Strike));
    }

    [Fact]
    public void После_легиона_лечение_ранит()
    {
        var duel = Against("my_name", "brother");
        duel.Act(Use("my_name"));
        duel.Act(Strike);
        duel.Act(Strike);
        var will = duel.Player.Will;
        var events = duel.Act(Use("brother"));
        Assert.Contains(events, e => e is { Kind: BattleEventKind.HealingHurt, Amount: 24 });
        Assert.True(duel.Player.Will <= will - 24);
    }

    [Theory]
    [InlineData(0, 5)]
    [InlineData(2, 3)]
    public void Освобождённые_не_бьют_в_легионе(int freed, int hits)
    {
        var enemy = TestData.Game.Fighters["verkhovensky"] with
        {
            ExtraHits = -freed,
            Habits = new Dictionary<string, int> { ["legion"] = 1 },
        };
        var duel = TestData.Fight(enemy, [], 1, 0);
        for (var i = 0; i < 10; i++)
        {
            var events = duel.Act(Guard);
            if (events.Any(e => e.SkillId == "legion"))
            {
                Assert.Equal(hits, events.Count(e => e is { Kind: BattleEventKind.Damaged, Subject: Side.Player }));
                return;
            }
        }

        Assert.Fail("Легион не случился");
    }
}

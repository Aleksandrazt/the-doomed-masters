using DoomedMasters.Core.Battle;
using Xunit.Abstractions;

namespace DoomedMasters.Core.Tests;

/// <summary>Сотни боёв с разной тактикой: думать должно быть выгоднее, чем просто бить.</summary>
public partial class BalanceTests(ITestOutputHelper output)
{
    private const int Fights = 400;

    // Дольше человек играть не станет: такой бой нужно чинить, а не выигрывать
    private const int MaxActions = 300;
    private static readonly PlayerAction Strike = new(ActionKind.Strike);
    private static readonly PlayerAction Guard = new(ActionKind.Guard);

    [Fact]
    public void Учебный_бой_нельзя_провалить_защищаясь_от_топора()
    {
        var (wins, turns) = Play("raskolnikov", [], 0, Careful);
        Assert.True(wins >= 95, $"побед {wins}%");
        Assert.InRange(turns, 4, 10);
        var (blunt, _) = Play("raskolnikov", [], 0, d => d.Player.CanStrike ? Strike : Guard);
        Assert.True(blunt >= 70, $"новичок одними ударами выигрывает {blunt}%");
    }

    [Fact]
    public void Против_Свидригайлова_тактика_важнее_напора()
    {
        string[] skills = ["right", "trembling"];
        var (strikes, _) = Play("svidrigailov", skills, 0, d => d.Player.CanStrike ? Strike : Guard);
        var (greedy, _) = Play("svidrigailov", skills, 0, Greedy);
        var (careful, turns) = Play("svidrigailov", skills, 0, Careful);
        var (prepared, _) = Play("svidrigailov", skills, 3, Careful);
        output.WriteLine($"удары {strikes}, напор {greedy}, с умом {careful}, с запасом {prepared}");

        Assert.True(strikes <= 10, $"одними ударами {strikes}%");
        Assert.True(careful >= greedy + 10, $"с умом {careful}%, напором {greedy}%");
        Assert.InRange(careful, 80, 98);
        Assert.InRange(turns, 6, 14);
    }

    public static TheoryData<string, string[]> Bosses() => new()
    {
        { "devil", ["devil"] },
        { "devil", ["right", "trembling", "spider", "devil"] },
        { "devil", ["temptation", "demons", "go", "brother", "beauty", "idiot", "devil"] },
        { "verkhovensky", ["temptation"] },
        { "verkhovensky", ["right", "trembling", "lazarus", "temptation"] },
        { "verkhovensky", ["devil", "sins", "ticket", "brother", "beauty", "resurrection", "temptation"] },
        { "svidrigailov", ["devil", "sins", "inquisitor", "right", "trembling"] },
    };

    [Theory]
    [MemberData(nameof(Bosses))]
    public void Босса_побеждают_умом_в_любом_порядке_книг(string enemy, string[] skills)
    {
        var (strikes, _) = Play(enemy, skills, 0, d => d.Player.CanStrike ? Strike : Guard);
        var (careful, turns) = Play(enemy, skills, 0, Thoughtful);
        output.WriteLine($"удары {strikes}, с умом {careful}, ходов {turns}");
        Assert.True(strikes <= 15, $"одними ударами {strikes}%");
        Assert.InRange(careful, 70, 100);
        Assert.InRange(turns, 5, 24);
    }

    /// <summary>Последняя книга рута: три другие пройдены, а в сценах выбрано худшее.</summary>
    [Theory]
    [InlineData("svidrigailov", 0)]
    [InlineData("pannochka", 3)]
    [InlineData("false_vakula", 2)]
    [InlineData("buyer", 3)]
    [InlineData("molva", 3)]
    public void Полный_набор_приёмов_не_делает_худшие_сцены_безнадёжными(string enemy, int edge)
    {
        var own = TestData.Game.Quests.Single(q => q.Enemy == enemy);
        string[] skills = [.. TestData.Game.QuestsOf(own.Author).Where(q => q != own)
            .SelectMany(q => q.Phases.Append(q.Light!)), .. own.Phases];
        var best = Manners.Append(Careful).Max(manner => WinsOver(TestData.Game.Fighters[enemy].WithEdge(edge), own.Author, skills, manner));
        output.WriteLine($"{enemy}: {best}%");
        Assert.True(best >= 60, $"{enemy}: осторожная игра побеждает в {best}%");
    }

    public static TheoryData<string, string[], int> GogolBosses() => new()
    {
        { "pannochka", ["haze"], 1 },
        { "pannochka", ["haze"], 3 },
        { "pannochka", ["moon", "ride", "debt", "nose", "overcoat", "wardrobe", "haze"], 1 },
        { "false_vakula", ["moon", "ride"], 0 },
        { "false_vakula", ["moon", "ride"], 2 },
        { "false_vakula", ["deed", "troika", "bargain", "haze", "circle", "viy", "moon", "ride"], 1 },
        { "buyer", ["deed", "troika"], 0 },
        { "buyer", ["deed", "troika"], 3 },
        { "buyer", ["nose", "overcoat", "portrait", "haze", "circle", "rooster", "deed", "troika"], 2 },
        { "moneylender", ["nose", "overcoat"], 0 },
        { "moneylender", ["moon", "ride", "birch", "deed", "troika", "second_volume", "nose", "overcoat"], 0 },
    };

    [Theory]
    [MemberData(nameof(GogolBosses))]
    public void Боссов_Гоголя_побеждают_умом_при_любых_ошибках_в_сценах(
        string enemy, string[] skills, int edge)
    {
        var (strikes, _) = Play(enemy, skills, 0, d => d.Player.CanStrike ? Strike : Guard, edge);
        var (careful, turns) = Play(enemy, skills, 0, Thoughtful, edge);
        output.WriteLine($"удары {strikes}, с умом {careful}, ходов {turns}");
        Assert.True(strikes <= 15, $"одними ударами {strikes}%");
        Assert.InRange(careful, 70, 100);
        Assert.InRange(turns, 5, 24);
    }

    public static TheoryData<string, string[], int> TolstoyBosses() => new()
    {
        { "molva", ["toy", "mowing"], 0 },
        { "molva", ["toy", "mowing"], 3 },
        { "molva", ["war", "oak", "sky", "rubles", "verdict", "follow", "toy", "mowing"], 1 },
        { "father_shadow", ["war", "oak"], 0 },
        { "father_shadow", ["war", "oak"], 3 },
        { "father_shadow", ["toy", "mowing", "candle", "screen", "shoulders", "light", "war", "oak"], 1 },
        { "past", ["rubles", "verdict"], 0 },
        { "past", ["rubles", "verdict"], 2 },
        { "past", ["rubles", "verdict"], 3 },
        { "past", ["war", "oak", "peace", "toy", "mowing", "forget", "rubles", "verdict"], 1 },
        { "decorum", ["screen", "shoulders"], 0 },
        { "decorum", ["screen", "shoulders"], 3 },
        { "decorum", ["war", "oak", "peace", "rubles", "verdict", "live_on", "screen", "shoulders"], 1 },
    };

    [Theory]
    [MemberData(nameof(TolstoyBosses))]
    public void Боссов_Толстого_побеждают_умом_при_любых_ошибках_в_сценах(
        string enemy, string[] skills, int edge)
    {
        var (strikes, _) = Play(enemy, skills, 0, d => d.Player.CanStrike ? Strike : Guard, edge);
        var (careful, turns) = Play(enemy, skills, 0, Thoughtful, edge);
        output.WriteLine($"удары {strikes}, с умом {careful}, ходов {turns}");
        Assert.True(strikes <= 15, $"одними ударами {strikes}%");
        Assert.InRange(careful, 70, 100);
        Assert.InRange(turns, 5, 24);
    }

    public static TheoryData<string, string[], int> GorkyBosses() => new()
    {
        { "luka", ["lower_depths", "plain_truth"], 0 },
        { "luka", ["oar", "share", "sworn_brother", "grass_snake", "petrel", "lower_depths", "plain_truth"], 0 },
        { "luka", ["outcast", "youth", "alone", "oar", "share", "one_more", "lower_depths", "plain_truth"], 0 },
        { "gavrila", ["oar", "share"], 0 },
        { "gavrila", ["oar", "share"], 3 },
        { "gavrila", ["outcast", "youth", "danko_heart", "lower_depths", "plain_truth", "stood_up", "oar", "share"], 2 },
        { "chelkash", ["oar", "share"], 0 },
        { "chelkash", ["oar", "share"], 3 },
        { "chelkash", ["grass_snake", "petrel", "open_sky", "lower_depths", "plain_truth", "oar", "share"], 2 },
    };

    [Theory]
    [MemberData(nameof(GorkyBosses))]
    public void Боссов_Горького_побеждают_умом_при_любых_ошибках_в_сценах(
        string enemy, string[] skills, int edge)
    {
        var (strikes, _) = Play(enemy, skills, 0, d => d.Player.CanStrike ? Strike : Guard, edge);
        var (careful, turns) = Play(enemy, skills, 0, Proud, edge);
        output.WriteLine($"удары {strikes}, с умом {careful}, ходов {turns}");
        Assert.True(strikes <= 15, $"одними ударами {strikes}%");
        Assert.InRange(careful, 70, 100);
        Assert.InRange(turns, 5, 24);
    }

    public static TheoryData<string, string[], int> AndreevBosses() => new()
    {
        { "laughter", ["red_laugh", "silence"], 0 },
        { "laughter", ["thought", "cell", "in_spite", "credo", "gaze", "no_miracle", "red_laugh", "silence"], 0 },
        { "stillness", ["red_laugh", "silence"], 0 },
        { "stillness", ["uninvited", "double", "my_shadow", "credo", "gaze", "arise", "red_laugh", "silence"], 0 },
        { "laugh_silence", ["red_laugh", "silence"], 0 },
        { "laugh_silence", ["uninvited", "double", "no_snakes", "thought", "cell", "my_castle", "red_laugh", "silence"], 0 },
        { "thought", ["thought", "cell"], 0 },
        { "thought", ["thought", "cell"], 3 },
        { "thought", ["red_laugh", "silence", "i_laugh", "uninvited", "double", "my_shadow", "thought", "cell"], 1 },
        { "eleazar", ["credo", "gaze"], 0 },
        { "eleazar", ["credo", "gaze"], 3 },
        { "eleazar", ["red_laugh", "silence", "not_a_sound", "thought", "cell", "in_spite", "credo", "gaze"], 1 },
    };

    [Theory]
    [MemberData(nameof(AndreevBosses))]
    public void Боссов_Андреева_побеждают_умом_при_любых_ошибках_в_сценах(
        string enemy, string[] skills, int edge)
    {
        var (strikes, _) = Play(enemy, skills, 0, d => d.CanAct(Strike) ? Strike : Guard, edge);
        var (careful, turns) = Play(enemy, skills, 0, Uneasy, edge);
        output.WriteLine($"удары {strikes}, с умом {careful}, ходов {turns}");
        Assert.True(strikes <= 15, $"одними ударами {strikes}%");
        Assert.InRange(careful, 70, 100);
        Assert.InRange(turns, 5, 24);
    }

    public static TheoryData<string, string[], int> ChekhovBosses() => new()
    {
        { "natalya", ["all_same", "clock"], 0 },
        { "natalya", ["all_same", "clock"], 3 },
        { "natalya", ["gull", "stuffed_gull", "curtain", "keys", "forgotten", "came_back", "all_same", "clock"], 1 },
        { "natalya", ["cordial", "wall_gun", "left", "gull", "stuffed_gull", "empty_hall", "all_same", "clock"], 2 },
        { "natalya", ["cordial", "wall_gun", "he_hit", "keys", "forgotten", "sent_away", "all_same", "clock"], 3 },
        { "vanya", ["cordial", "wall_gun"], 0 },
        { "vanya", ["cordial", "wall_gun"], 3 },
        { "vanya", ["gull", "stuffed_gull", "curtain", "all_same", "clock", "sisters", "cordial", "wall_gun"], 2 },
        { "vanya", ["all_same", "clock", "flowers", "keys", "forgotten", "came_back", "cordial", "wall_gun"], 3 },
    };

    [Theory]
    [MemberData(nameof(ChekhovBosses))]
    public void Боссов_Чехова_побеждают_умом_при_любых_ошибках_в_сценах(
        string enemy, string[] skills, int edge)
    {
        var (strikes, _) = Play(enemy, skills, 1, d => d.CanAct(Strike) ? Strike : Guard, edge);
        var (careful, turns) = Play(enemy, skills, 1, Patient, edge);
        output.WriteLine($"удары {strikes}, с умом {careful}, ходов {turns}");
        // Ваня сам промахивается, поэтому везение в этом бою весомее
        var (luck, least) = enemy == "vanya" ? (25, 65) : (15, 70);
        Assert.True(strikes <= luck, $"одними ударами {strikes}%");
        Assert.InRange(careful, least, 100);
        Assert.InRange(turns, 5, 24);
    }

    public static TheoryData<string, string[], int> PushkinBosses() => new()
    {
        { "baron", ["chest"], 0 },
        { "baron", ["chest"], 3 },
        { "baron", ["letter", "dream", "ever_true", "coat", "eagle_raven", "masha_story", "chest"], 0 },
        { "baron", ["letter", "dream", "betrayal", "unseen", "living_water", "eternal_spring", "chest"], 2 },
        { "baron", ["coat", "eagle_raven", "behind_glass", "unseen", "living_water", "off_chain", "chest"], 1 },
        { "pugachev", ["coat", "eagle_raven"], 0 },
        { "pugachev", ["coat", "eagle_raven"], 3 },
        { "pugachev", ["chest", "poison", "no_rhyme", "letter", "dream", "ever_true", "coat", "eagle_raven"], 1 },
        { "pugachev", ["chest", "poison", "plague_hymn", "unseen", "living_water", "eternal_spring", "coat", "eagle_raven"], 3 },
        { "monsters", ["letter", "dream"], 0 },
        { "monsters", ["letter", "dream"], 3 },
        { "monsters", ["chest", "poison", "no_rhyme", "coat", "eagle_raven", "masha_story", "letter", "dream"], 1 },
        { "monsters", ["chest", "poison", "plague_hymn", "unseen", "living_water", "off_chain", "letter", "dream"], 3 },
        { "chernomor", ["unseen"], 0 },
        { "chernomor", ["unseen"], 2 },
        { "chernomor", ["chest", "poison", "no_rhyme", "coat", "eagle_raven", "masha_story", "unseen"], 1 },
        { "chernomor", ["chest", "poison", "plague_hymn", "letter", "dream", "betrayal", "unseen"], 2 },
    };

    [Theory]
    [MemberData(nameof(PushkinBosses))]
    public void Боссов_Пушкина_побеждают_умом_при_любых_ошибках_в_сценах(
        string enemy, string[] skills, int edge)
    {
        var (strikes, _) = Play(enemy, skills, 0, d => d.CanAct(Strike) ? Strike : Guard, edge);
        var (careful, turns) = Play(enemy, skills, 0, Artful, edge);
        output.WriteLine($"удары {strikes}, с умом {careful}, ходов {turns}");
        Assert.True(strikes <= 15, $"одними ударами {strikes}%");
        Assert.InRange(careful, 70, 100);
        Assert.InRange(turns, 5, 24);
    }

    public static TheoryData<string, string[], int> LermontovBosses() => new()
    {
        { "leopard", ["thunderstorm"], 0 },
        { "leopard", ["thunderstorm"], 3 },
        { "leopard", ["thunderstorm", "clinch"], 0 },
        { "leopard", ["thunderstorm", "clinch"], 3 },
        { "leopard", ["misfire", "fatalist", "both_hands", "flight", "tempest", "on_foot", "thunderstorm", "clinch"], 1 },
        { "leopard", ["misfire", "fatalist", "journal", "flight", "tempest", "paradise_exile", "thunderstorm", "clinch"], 3 },
        { "leopard", ["lone_cliff", "oak_leaf", "under_oak", "thunderstorm", "clinch"], 2 },
        { "leopard", ["lone_cliff", "oak_leaf", "asks_storm", "thunderstorm", "clinch"], 2 },
        { "guardian", ["lone_cliff", "oak_leaf", "under_oak"], 0 },
        { "guardian", ["lone_cliff", "oak_leaf", "asks_storm"], 0 },
        { "pechorin", ["misfire", "fatalist"], 0 },
        { "pechorin", ["misfire", "fatalist"], 4 },
        { "pechorin", ["thunderstorm", "clinch", "home", "flight", "tempest", "on_foot", "misfire", "fatalist"], 0 },
        { "pechorin", ["thunderstorm", "clinch", "three_days", "flight", "tempest", "paradise_exile", "misfire", "fatalist"], 2 },
        { "pechorin", ["lone_cliff", "oak_leaf", "under_oak", "misfire", "fatalist"], 0 },
        { "guardian", ["flight", "tempest"], 0 },
        { "guardian", ["flight", "tempest"], 4 },
        { "guardian", ["thunderstorm", "clinch", "home", "misfire", "fatalist", "both_hands", "flight", "tempest"], 2 },
        { "guardian", ["thunderstorm", "clinch", "three_days", "misfire", "fatalist", "journal", "flight", "tempest"], 4 },
        { "guardian", ["lone_cliff", "oak_leaf", "asks_storm", "flight", "tempest"], 2 },
    };

    [Theory]
    [MemberData(nameof(LermontovBosses))]
    public void Боссов_Лермонтова_побеждают_умом_при_любых_ошибках_в_сценах(
        string enemy, string[] skills, int edge)
    {
        var (strikes, _) = Play(enemy, skills, 0, d => d.CanAct(Strike) ? Strike : Guard, edge);
        var (careful, turns) = Play(enemy, skills, 0, Lonely, edge);
        output.WriteLine($"удары {strikes}, с умом {careful}, ходов {turns}");
        Assert.True(strikes <= 15, $"одними ударами {strikes}%");
        Assert.InRange(careful, 70, 100);
        Assert.InRange(turns, 5, 24);
    }

    public static TheoryData<string, string[], int> GoncharovBosses() => new()
    {
        { "living_robe", ["robe", "oblomovism"], 0 },
        { "living_robe", ["robe", "oblomovism"], 1 },
        { "living_robe", ["robe", "oblomovism"], 4 },
        { "living_robe", ["nephew", "uncle", "read_aloud", "precipice", "grandmother", "me_too", "robe", "oblomovism"], 0 },
        { "living_robe", ["nephew", "uncle", "all_me", "precipice", "grandmother", "all_fine", "robe", "oblomovism"], 2 },
        { "living_robe", ["jug", "fresh_wind", "get_up", "robe", "oblomovism"], 2 },
        { "living_robe", ["jug", "fresh_wind", "cradle", "robe", "oblomovism"], 0 },
        { "living_robe", ["jug", "fresh_wind", "get_up"], 0 },
        { "living_robe", ["jug", "fresh_wind", "cradle"], 0 },
        { "living_robe", ["robe", "oblomovism", "sit_by"], 0 },
        { "living_robe", ["robe", "oblomovism", "oblomov_dream"], 0 },
        { "pyotr", ["nephew", "uncle"], 0 },
        { "pyotr", ["nephew", "uncle", "read_aloud"], 0 },
        { "pyotr", ["nephew", "uncle", "all_me"], 0 },
        { "pyotr", ["precipice", "grandmother", "me_too"], 0 },
        { "pyotr", ["precipice", "grandmother", "all_fine"], 0 },
        { "pyotr", ["robe", "oblomovism", "sit_by", "nephew", "uncle"], 0 },
        { "pyotr", ["robe", "oblomovism", "oblomov_dream", "jug", "fresh_wind", "get_up", "nephew", "uncle"], 0 },
        { "pyotr", ["robe", "oblomovism", "sit_by", "precipice", "grandmother", "me_too", "jug", "fresh_wind", "cradle", "nephew", "uncle"], 0 },
        { "pyotr", ["robe", "oblomovism", "sit_by", "precipice", "grandmother", "all_fine", "jug", "fresh_wind", "get_up", "nephew", "uncle", "read_aloud"], 0 },
        { "living_robe", ["robe", "oblomovism", "sit_by", "precipice", "grandmother", "me_too", "jug", "fresh_wind", "cradle", "nephew", "uncle", "read_aloud"], 0 },
    };

    [Theory]
    [MemberData(nameof(GoncharovBosses))]
    public void Боссов_Гончарова_побеждают_умом_при_любых_угощениях(string enemy, string[] skills, int edge)
    {
        var (strikes, _) = Play(enemy, skills, 0, d => d.CanAct(Strike) ? Strike : Guard, edge);
        var (careful, turns) = Play(enemy, skills, 0, Sleepy, edge);
        output.WriteLine($"удары {strikes}, с умом {careful}, ходов {turns}");
        Assert.True(strikes <= 15, $"одними ударами {strikes}%");
        Assert.InRange(careful, 70, 100);
        Assert.InRange(turns, 4.5, 24);
    }

    [Theory]
    [InlineData("living_robe", 0)]
    [InlineData("living_robe", 4)]
    [InlineData("pyotr", 0)]
    public void Боссов_Гончарова_нельзя_победить_одной_защитой(string enemy, int edge)
    {
        var (wins, _) = Play(enemy, ["robe", "oblomovism"], 2, _ => Guard, edge);
        Assert.True(wins <= 15, $"одной защитой {wins}%");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void Ангела_побеждает_тот_кто_слушает_подсказку(int missed)
    {
        // «Буря», когда хватает сил, защита от тяжёлого хода, в остальное время простой удар
        var storm = new PlayerAction(ActionKind.Skill, "tempest");
        string[] all = ["thunderstorm", "clinch", "three_days", "misfire", "fatalist", "journal", "flight", "tempest"];
        foreach (var skills in new[] { ["flight", "tempest"], all })
        {
            var (wins, _) = Play("guardian", skills, 2, d =>
                d.CanAct(storm) ? storm
                : d.EnemyIntent is not (Duel.StrikeHabit or Duel.GuardHabit or Duel.LostHabit) || !d.CanAct(Strike) ? Guard : Strike,
                missed);
            Assert.True(wins >= 50, $"приёмов {skills.Length}, пропущено {missed}: побед {wins}%");
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    public void Ларру_нельзя_переговорить_не_закрываясь(int guests)
    {
        var talk = new PlayerAction(ActionKind.Talk);
        var (hasty, _) = Play("larra", ["outcast"], 0, _ => talk, guests);
        var (careful, _) = Play("larra", ["outcast"], 0, d =>
            d.EnemyIntent == Duel.StrikeHabit ? talk : Guard, guests);
        output.WriteLine($"напролом {hasty}, закрываясь {careful}");
        Assert.InRange(hasty, 0, 35);
        Assert.InRange(careful, guests == 0 ? 60 : 85, 100);
    }

    [Fact]
    public void Нос_побеждают_и_без_приёмов()
    {
        var (wins, turns) = Play("nose", [], 0, Careful);
        Assert.True(wins >= 90, $"побед {wins}%");
        Assert.InRange(turns, 4, 12);
    }

    [Theory]
    [InlineData(0, 85, 100)]
    [InlineData(3, 45, 99)]
    public void До_петуха_можно_дотянуть_но_чем_больше_смотрели_тем_труднее(int looks, int from, int to)
    {
        var (wins, _) = Play("viy", ["haze", "circle"], 0, HoldOn, looks);
        Assert.InRange(wins, from, to);
        var (strikes, _) = Play("viy", ["haze", "circle"], 0, d => d.Player.CanStrike ? Strike : Guard, looks);
        output.WriteLine($"выстоял {wins}%, одними ударами {strikes}%");
        Assert.True(strikes < wins);
    }

    private static PlayerAction HoldOn(Duel duel)
    {
        var circle = new PlayerAction(ActionKind.Skill, "circle");
        return duel.CanAct(circle) && duel.Player.Effects.CircleTurns == 0 ? circle : Guard;
    }

    private (int Wins, double Turns) Play(
        string enemy, string[] skills, int resource, Func<Duel, PlayerAction> tactic, int edge = 0) =>
        Play(TestData.Game.Fighters[enemy].WithEdge(edge), skills, resource, tactic);

    private (int Wins, double Turns) Play(
        FighterProfile enemy, string[] skills, int resource, Func<Duel, PlayerAction> tactic, string? hero = null)
    {
        // Бои друг от друга не зависят, а зерно у каждого своё: итог тот же, только быстрее.
        // Половина ядер остаётся компьютеру
        var fights = Enumerable.Range(0, Fights).AsParallel()
            .WithDegreeOfParallelism(Math.Max(1, Environment.ProcessorCount / 2))
            .Select(FightOnce).ToArray();
        var (wins, turns) = (fights.Count(f => f.IsWon), fights.Sum(f => f.Turns));
        output.WriteLine($"{enemy.Id}: побед {wins * 100 / Fights}%, ходов {turns / (double)Fights}");
        return (wins * 100 / Fights, turns / (double)Fights);

        (bool IsWon, int Turns) FightOnce(int seed)
        {
            var duel = TestData.Fight(enemy, skills, seed, resource, hero);
            var (actions, turns) = (0, 0);
            while (duel.Phase is BattlePhase.PlayerTurn or BattlePhase.LastWord or BattlePhase.Encore)
            {
                Assert.True(++actions < MaxActions, $"Бой с «{enemy.Id}» не кончается, зерно {seed}");
                var action = duel.Phase == BattlePhase.LastWord
                    ? new PlayerAction(ActionKind.Argue)
                    : duel.Phase == BattlePhase.Encore ? new PlayerAction(ActionKind.Again)
                    : tactic(duel);
                turns += duel.Act(action).Count(e => e.Kind == BattleEventKind.TurnStarted);
            }

            return (duel.Outcome != BattleOutcome.Lost, turns);
        }
    }

    private static PlayerAction Greedy(Duel duel) => BestSkill(duel) ?? Strike;

    private static PlayerAction Careful(Duel duel)
    {
        if (duel.Enemy.Reflecting)
        {
            return Strike;
        }

        var axeIsComing = duel.EnemyIntent is not (Duel.StrikeHabit or Duel.GuardHabit or Duel.LostHabit);
        if (axeIsComing && !duel.Player.Reflecting)
        {
            var trembling = new PlayerAction(ActionKind.Skill, "trembling");
            return duel.CanAct(trembling) ? trembling : Guard;
        }

        return duel.Enemy.Guarding ? Strike : BestSkill(duel) ?? Strike;
    }

    /// <summary>Человек с полным набором: лечится вовремя, бьёт в слабость, защищается от приёмов.</summary>
    private static PlayerAction Thoughtful(Duel duel)
    {
        if (duel.Player.Effects.TruceTurns > 0)
        {
            return Guard;
        }

        var skills = duel.Player.Profile.Skills
            .Select(id => TestData.Game.Skills[id])
            .Where(s => duel.CanAct(new PlayerAction(ActionKind.Skill, s.Id)))
            .ToArray();
        var (hero, enemy) = (duel.Player, duel.Enemy);
        // Лжец пугает зря, а обещает пустяк, когда готов ударить всерьёз
        var danger = TestData.Game.Skills.ContainsKey(duel.ShownIntent) == duel.IntentIsSure;
        // Рассказ и утешение ещё не удар, зато удар приходит, когда рассказ кончился
        if (duel.IntentIsSure && TestData.Game.Skills.TryGetValue(duel.EnemyIntent, out var planned))
        {
            danger = !planned.LaterTakesBack && (planned.HealFoe == 0 || planned.IsAttack);
        }

        danger |= enemy.Profile.Id == "luka" && enemy.Pending.Any(l => l is { Turns: 1, Damage: > 0 });
        var hurt = hero.WillPercent < 45 && hero.Effects is { HealingWounds: false, RegenTurns: 0, NoHealing: false };
        var heal = skills.Where(s => (s.IsHealing || s.HealsByDamage) && s.HealFoe == 0
                && hero.Pending.All(l => l.Heal == 0))
            .MaxBy(s => s.Cost);
        // Возврат ловит только первый удар, против «Легиона» он бесполезен
        var swarm = danger && duel.IntentIsSure && TestData.Game.Skills.GetValueOrDefault(duel.EnemyIntent)?.Hits > 1;
        var mirror = skills.Where(s => s.ReflectPercent > 0 && !hero.Reflecting && !swarm)
            .MaxBy(Power);
        var control = skills.Where(s => s.Daze != Daze.None).MaxBy(Power);
        // Без запаса противник не сделает того, что задумал
        var disarm = danger && !swarm && duel.IntentIsSure && TestData.Game.Skills.ContainsKey(duel.EnemyIntent)
            ? skills.FirstOrDefault(s => enemy.Resource - (s.EmptiesFoe ? enemy.Resource : s.Steals)
                < enemy.CostOf(TestData.Game.Skills[duel.EnemyIntent]))
            : null;
        var shield = skills.Where(s => (s.DodgeHits > 0 && hero.Effects.DodgeHits == 0 && !swarm)
                || (s.MoreActions > 0 && !s.IsAttack && s.RewindTurns == 0
                    && hero.Effects is { Armor: null, MirrorTurns: 0, UntouchedTurns: 0 } && !s.IsHealing
                    && s is { SoloPercent: 0, TollGrows: false }))
            .MaxBy(s => s.Cost);
        var attack = skills.Where(s => s.IsAttack && !s.HealsFully).MaxBy(Power);
        var pick = enemy.Reflecting ? null
            : hurt && heal is not null ? heal
            : danger && hero.Reflecting && !swarm ? attack
            : danger ? disarm ?? mirror ?? shield ?? (enemy.Steady ? null : control)
            : enemy.Guarding ? null
            : attack;
        return pick is not null ? new PlayerAction(ActionKind.Skill, pick.Id)
            : !hero.CanStrike || (danger && !enemy.Reflecting && (swarm || !hero.Reflecting)) ? Guard
            : Strike;

        // Слабость ценнее урона: даёт ещё действие и приближает «Последнее слово»
        double Power(Skill skill) => (skill.SwarmTurns * skill.SwarmDamage + skill.LaterDamage
            + (skill.DamagePerResource * hero.Resource)
            + (skill.Theme == enemy.Profile.Weakness ? skill.Damage * 1.5 + 16 : skill.Damage))
            / (skill.DamagePerResource > 0 ? hero.Resource : hero.CostOf(skill));
    }

    /// <summary>Горький начинает ход с «Весла», а от ловкого противника мимо пускает слабый удар.</summary>
    private static PlayerAction Proud(Duel duel)
    {
        var oar = new PlayerAction(ActionKind.Skill, "oar");
        var enemy = duel.Enemy;
        if (duel.CanAct(oar) && (enemy.Profile.SlipsEvery == 0 || enemy.Slips))
        {
            return oar;
        }

        var safe = !TestData.Game.Skills.ContainsKey(duel.EnemyIntent);
        return enemy.Slips && safe ? Strike : Thoughtful(duel);
    }

    /// <summary>
    /// Против Андреева дерутся правила: от взгляда отводят глаза через раз, с Мыслью не делают того,
    /// что написано, при Смехе бьют редко, а при Молчании копят.
    /// </summary>
    private static PlayerAction Uneasy(Duel duel)
    {
        var (hero, enemy) = (duel.Player, duel.Enemy);
        if (hero.Effects.StrikeOnlyTurns > 0)
        {
            return Strike;
        }

        var danger = TestData.Game.Skills.ContainsKey(duel.EnemyIntent);
        var actions = hero.Profile.Skills
            .Select(id => (Action: new PlayerAction(ActionKind.Skill, id), Worth: Worth(TestData.Game.Skills[id])))
            .Append((Action: Strike, Worth: enemy.Guarding ? 5 : 9 - (duel.Mood?.Recoil ?? 0) - (danger ? 6 : 0)))
            .Append((Action: Guard, Worth: Shelter()));
        return actions.Where(a => duel.CanAct(a.Action))
            .MaxBy(a => a.Action == duel.Foreseen ? (a.Worth / 2) - enemy.Profile.ForeseenDamage : a.Worth).Action;

        // Сколько спасает защита: половину удара или весь взгляд
        double Shelter() => (hero.Effects.VigilTurns > 0 && hero.Will < hero.MaxWill - 10 ? 12 : 0)
            + (enemy.Profile.StrikeDamage == 0 ? enemy.Grown > 3 ? 20 : 4
                : danger ? 12 : hero.Resource < 2 ? 7 : 5);

        double Worth(Skill s)
        {
            var hits = duel.EnemyIntent is Duel.StrikeHabit || danger;
            var worth = s.Damage * (enemy.Guarding ? 0.5 : 1) * (s.Theme == enemy.Profile.Weakness ? 1.5 : 1)
                - (s.IsAttack ? duel.Mood?.Recoil ?? 0 : 0) - (s.Cost * 1.5);
            worth += s.RecoilTurns > 0 && enemy.Effects.RecoilTurns == 0 && hits ? 11 : 0;
            worth += s.IdleTurns > 0 && enemy.Effects.IdleTurns <= 1
                ? enemy.Profile.StrikeDamage == 0 ? 24 : hits ? 0 : 13 : 0;
            worth += s.AllyTurns > 0 && hero.Effects.AllyTurns == 0 ? 26 : 0;
            worth += s.ShareTurns > 0 && hits && hero.Effects.ShareTurns == 0 ? 12 : 0;
            worth += s.Scatters && danger ? 14 : 0;
            worth += s.FadeStep > 0 && enemy.Effects.FadeStep == 0 && enemy.Profile.StrikeDamage > 0 ? 14 : 0;
            worth += s.Guards ? hero.Will < hero.MaxWill - 20 ? (hero.MaxWill - hero.Will) * 0.8 : -20 : 0;
            worth += s.LaterHeal > 0 && hero.Pending.Count == 0 && hero.Will < hero.MaxWill - 25 ? 24 : 0;
            worth += s.FreeSkillTurns > 0 || s.FoeNoSkillTurns > 0 ? 24 : 0;
            worth += s.UntouchedTurns > 0 && hero.Will < 40 ? 50 : 0;
            worth += s.DropsWillTo > 0 ? enemy.Will - enemy.WillAfterDrop(25) - (hero.Will - hero.WillAfterDrop(25)) : 0;
            // Приёмы ещё пригодятся: отказываться от них стоит только ради последнего удара
            return worth - (s.NoSkills && enemy.Will > s.Damage ? 60 : 0);
        }
    }

    /// <summary>
    /// Чехов выигрывает ожиданием: повесил ружьё или ранил, потом закрывается и лечится, пока время работает.
    /// Наташе не уступает того, без чего не обойтись.
    /// </summary>
    private static PlayerAction Patient(Duel duel)
    {
        var (hero, enemy) = (duel.Player, duel.Enemy);
        var danger = TestData.Game.Skills.TryGetValue(duel.EnemyIntent, out var planned) && planned.Damage > 20;
        var hits = danger || duel.EnemyIntent == Duel.StrikeHabit;
        var hidden = hero.Effects.Unnoticed || hero.Effects.DodgeHits > 0;
        var refuse = duel.Asked is null ? 0 : 12;
        // До сильного приёма осталось чуть-чуть: на мелочи запас уже не тратят
        var saves = hero.Resource >= 3 && hero.Profile.Skills.Select(id => TestData.Game.Skills[id])
            .Any(s => s.OncePerBattle && !hero.HasSpent(s) && !hero.IsGone(s));
        return hero.Profile.Skills
            .Select(id => (Action: new PlayerAction(ActionKind.Skill, id), Worth: Worth(TestData.Game.Skills[id])))
            .Append((Action: Strike, Worth: Blow(hero.Effects.WeakTurns > 0 ? 4 : 8) + refuse))
            .Append((Action: Guard, Worth: hidden ? 6 : danger ? planned!.Damage / (enemy.Effects.WeakTurns > 0 ? 4.0 : 2.0) * (100 - enemy.MissPercent) / 100 : hits ? 5 : 2))
            .Where(a => duel.CanAct(a.Action))
            .MaxBy(a => a.Worth).Action;

        double Blow(double damage) => damage * (enemy.Guarding ? 0.5 : 1) * (100 + hero.Bonus) / 100
            * (hero.Effects.UnsteadyPercent > 0 ? 0.6 : 1) - (hero.Effects.Unnoticed ? 12 : 0);

        double Worth(Skill s)
        {
            var lost = hero.MaxWill - hero.Will;
            var damage = s.Damage + duel.MemoryDamage(Side.Player, s);
            var worth = damage > 0 ? Blow(damage * (s.Theme == enemy.Profile.Weakness ? 1.5 : 1)) + refuse : 0;
            worth += s.WoundDamage > 0 && enemy.Effects.WoundDamage == 0 ? 16 : 0;
            worth += s.LaterDamage > 0 && hero.Pending.Count == 0 ? 40 : 0;
            worth += s.Heal > 0 && lost > s.Heal ? s.Heal * (hero.Will < 45 ? 1.6 : 0.8) : 0;
            worth += s.OwnWeakTurns > 0 && hits && enemy.Effects.WeakTurns == 0 ? danger ? 18 : 9 : 0;
            worth += s.SkipTurns > 0 ? 2 * enemy.Effects.WoundDamage + (hero.Pending.Any(l => l.Damage > 0) ? 18 : 0) : 0;
            worth += s.UnnoticedTurns * (danger ? 18 : hits ? 9 : 3) * (100 - enemy.MissPercent) / 100;
            worth += s.DodgeHits > 0 && danger ? 28 : 0;
            worth += s.Brings.Count > 0 ? 45 : 0;
            worth += s.TakesSkills > 0 ? 40 : 0;
            worth += s.LockTurns > 0 && danger && planned!.Cost > 1 ? 10 : 0;
            worth -= s.DrainDamage > 0 && enemy.Will > damage ? 20 : 0;
            worth -= saves && !s.OncePerBattle && s.Theme != enemy.Profile.Weakness ? 6 : 0;
            return worth - (s.Cost * 1.5);
        }
    }

    /// <summary>
    /// Пушкин видит намерение и отвечает на него: от сильного удара прячется, на подарок бьёт,
    /// летуна ждёт на земле, а в остальное время говорит то, что сильнее задевает.
    /// </summary>
    private static PlayerAction Artful(Duel duel)
    {
        var (hero, enemy) = (duel.Player, duel.Enemy);
        if (duel.Flight == Flight.Grounded)
        {
            return new PlayerAction(ActionKind.Grab);
        }

        if (duel is { OffersDeal: true, HoldLeft: 1 } && hero.Will < 80 && enemy.Will > enemy.Profile.DragDamage + 12)
        {
            return new PlayerAction(ActionKind.Release);
        }

        var planned = TestData.Game.Skills.GetValueOrDefault(duel.EnemyIntent);
        var fear = planned?.Theme == hero.Profile.Weakness ? 1.5 : 1;
        var incoming = duel.EnemyIntent == Duel.StrikeHabit ? enemy.Profile.StrikeDamage + enemy.Grown
            : planned is { Damage: > 0 } ? (planned.Damage + enemy.Grown) * planned.Hits * fear : 0;
        incoming *= (100 + enemy.Bonus) / 100.0;
        var dives = planned is { Dives: true };
        var (lost, reach) = (hero.MaxWill - hero.Will, duel.Flight == Flight.Air ? 0 : enemy.Guarding ? 0.5 : 1);
        return hero.Profile.Skills.Select(id => TestData.Game.Skills[id])
            .SelectMany(s => duel.PicksFor(s).DefaultIfEmpty(null!)
                .Select(p => (Action: new PlayerAction(ActionKind.Skill, s.Id, Pick: p), Worth: Worth(s, p) - (hero.CostOf(s) * 2.5))))
            .Append((Action: Strike, Worth: Blow(hero.Profile.StrikeDamage) + 2.5))
            .Append((Action: Guard, Worth: (dives ? 60 : incoming * (fear > 1 ? 0.67 : 0.5)) + 2.5))
            .Where(a => duel.CanAct(a.Action))
            .MaxBy(a => a.Worth).Action;

        double Blow(double damage) => damage * reach * (100 + hero.Bonus) / 100;

        double Worth(Skill s, string? pick)
        {
            if (s.Choices.Count > 0)
            {
                return Worth(TestData.Game.Skills[pick!], null);
            }

            var themes = s.Dreams ? duel.DreamThemes : [s.Theme];
            var hitsWeakness = themes.Contains(enemy.Profile.Weakness) && !enemy.Guarding && reach > 0;
            var damage = s.Damage + duel.MemoryDamage(Side.Player, s);
            var worth = Blow(damage * s.Hits) + (damage > 0 && hitsWeakness ? (damage * 0.5) + 12 : 0);
            worth += s.Heal > 0 ? Math.Min(lost, s.Heal) : 0;
            worth -= s.SpendsWill * (hero.Will < 30 ? 5 : 1);
            worth += s.ChestLimit > 0 ? hero.Chest is { } kept ? kept > 4 ? 40 : 0 : (hero.Resource < 4 || hero.Profile.Skills.Count == 1) && incoming < 14 ? 22 : 0 : 0;
            worth += s.PoisonTurns > 0 && enemy.Effects.PoisonTurns == 0 && enemy.Profile.Id == "baron" ? 18 : 0;
            worth += s.Blunts && !dives ? incoming - 10 : 0;
            worth += s.LaterHeal > 0 && hero.Pending.All(l => l.Heal == 0) ? Math.Min(lost * 0.8, s.LaterHeal) : 0;
            worth += s.UntouchedTurns == 1 ? dives ? 70 : incoming + 5 : 0;
            worth += s.UntouchedTurns > 1 ? incoming > 20 || hero.Will < 40 ? 45 : 0 : 0;
            worth += s.SendTurns > 0 && hero.Pending.Count == 0 ? 0.7 * Worth(TestData.Game.Skills[pick!], null) : 0;
            worth += s.DespairPercent > 0 && hero.Will < 60 ? 25 : 0;
            worth += s.RepeatPercent > 0 && enemy.Will > 60 ? 20 : 0;
            worth += s.GivesSkill && pick != "eagle_raven" && pick != "dream" ? 30 : 0;
            worth += s.Discount > 0 && enemy.Will > 60 ? 28 : 0;
            worth += s.SpringHeal > 0 && lost > 30 ? 30 : 0;
            return worth - (s.LostAsDamage > 0 && damage < 35 && enemy.Will > damage ? 40 : 0);
        }
    }

    /// <summary>
    /// Лермонтов считает: не повторяется трижды у Печорина, не бьёт ангела слишком сильно,
    /// от тяжёлого удара улетает или закрывается, а раненый бьёт сам.
    /// </summary>
    private static PlayerAction Lonely(Duel duel)
    {
        var (hero, enemy) = (duel.Player, duel.Enemy);
        var planned = TestData.Game.Skills.GetValueOrDefault(duel.EnemyIntent);
        var fear = planned?.Theme == hero.Profile.Weakness ? 1.5 : 1;
        var pace = (100 + duel.PaceBonus) / 100.0;
        var incoming = duel.EnemyIntent == Duel.StrikeHabit
            ? enemy.Profile.StrikeDamage * (enemy.Frenzied ? 2 : 1)
            : planned is { Damage: > 0 } ? planned.Damage * fear : 0;
        incoming *= pace * (100 + enemy.Bonus) / 100 * (100 - (hero.Effects.Armor?.Percent ?? 0)) / 100;
        incoming *= hero.Effects.UntouchedTurns > 1 || hero.Guarding ? 0.5 : 1;
        var lost = hero.MaxWill - hero.Will;
        var burning = hero.Effects.BurnTurns > 0;
        // Закрываться, чтобы переждать, во время «Трёх дней» нельзя: они не ждут
        var shelter = incoming * (fear > 1 ? 0.67 : 0.5) + (planned is { Damage: > 0 } ? 3 : 0)
            + (hero.Effects.WoundDamage * 2) - (enemy.Profile.GuardAnswer is null ? 0 : 3) - (burning ? 10 : 0);
        return hero.Profile.Skills.Select(id => TestData.Game.Skills[id])
            .Select(s => (Action: new PlayerAction(ActionKind.Skill, s.Id), Worth: Worth(s) - (hero.CostOf(s) * 2.5)))
            .Append((Action: Strike, Worth: Blow(hero.Profile.StrikeDamage) + 2.5))
            .Append((Action: Guard, Worth: shelter + 2.5))
            .Where(a => duel.CanAct(a.Action))
            .MaxBy(a => a.Worth - Repeated(a.Action)).Action;

        double Repeated(PlayerAction action) => duel.RepeatIsWatched && hero.LastAct == (action.SkillId ?? action.Kind.ToString())
            ? incoming : 0;

        double Blow(double damage)
        {
            var blow = damage * (enemy.Guarding ? 0.5 : 1) * pace * (100 + hero.Bonus) / 100;
            return enemy.Profile.ReturnsOver > 0 && blow > enemy.Profile.ReturnsOver && blow / 2 < enemy.Will ? 0 : Math.Min(blow, enemy.Will + 10);
        }

        double Worth(Skill s)
        {
            var hitsWeakness = s.Theme == enemy.Profile.Weakness && !enemy.Guarding;
            var damage = s.Damage + duel.MemoryDamage(Side.Player, s);
            damage = s.MisfirePercent > 0 && hero.Effects.ForesightTurns == 0 ? damage / 2 : damage;
            var worth = damage > 0 ? Blow(damage * (hitsWeakness ? 1.5 : 1)) + (hitsWeakness ? 12 : 0) : 0;
            worth += s.Heal > 0 ? Math.Min(lost, s.Heal + (s.HealPerHarm * hero.Effects.HarmCount)) + (s.PassesHarm ? hero.Effects.HarmCount * 4 : 0) : 0;
            worth -= s.HealFoe > 0 ? 12 : 0;
            worth += s.SilentTurns * incoming;
            worth += s.RecallTurns > 0 && hero.Will < 60 ? hero.LostOver(3) : 0;
            worth -= s.SpendsWill * (hero.Will < 30 ? 5 : 1);
            worth += s.UntouchedTurns > 0 ? incoming + 5 : 0;
            worth += s.ArmorTurns > 0 && hero.Effects.Armor is null ? (incoming * 0.7) + 6 : 0;
            worth += s.SwarmTurns > 0 && enemy.Effects.SwarmTurns <= 1 ? 24 : 0;
            worth += s.ForesightTurns > 0 && hero.Effects.ForesightTurns == 0 && hero.Profile.Skills.Contains("misfire") ? 16 : 0;
            // «Три дня» хороши, когда их хватит до победы
            worth += s.BurnTurns > 0 && enemy.Will < 75 && hero.Will > 25 ? 45 : 0;
            worth += s.ActionsEachTurn > 0 && enemy.Will > 45 ? 40 : 0;
            worth += s.SpringHeal > 0 && enemy.Will > 35 ? 40 : 0;
            worth += s.LightningDamage > 0 && enemy.Will > 30 && hero.Will > 40 ? 45 : 0;
            return worth - (s.LostAsDamage > 0 && s.OncePerBattle && damage < 40 && enemy.Will > damage ? 40 : 0);
        }
    }

    /// <summary>
    /// Гончаров ждёт: снимает слои, пока халат не сжал, слушает дядю через раз, стойки чередует,
    /// а тяжёлый удар встречает закрывшись или откладывает.
    /// </summary>
    private static PlayerAction Sleepy(Duel duel)
    {
        var (hero, enemy) = (duel.Player, duel.Enemy);
        var planned = TestData.Game.Skills.GetValueOrDefault(duel.EnemyIntent);
        var incoming = duel.EnemyIntent == Duel.StrikeHabit ? enemy.Profile.StrikeDamage
            : planned is { Damage: > 0 } ? planned.Damage * planned.Hits : 0.0;
        incoming += enemy.Pending.Where(l => l.Turns == 1).Sum(l => l.Damage);
        incoming *= (100 + (hero.Effects.Stance?.Taken ?? 0)) / 100.0;
        var lost = hero.MaxWill - hero.Will;
        var (olga, agafya) = (new PlayerAction(ActionKind.Skill, "call_olga"), new PlayerAction(ActionKind.Skill, "call_agafya"));
        if (hero.Layers >= 3 && duel.CanAct(agafya))
        {
            return agafya;
        }

        if (hero.Layers == 4 && hero.Will > 40 && duel.CanAct(olga))
        {
            return olga;
        }

        return hero.Profile.Skills.Select(id => TestData.Game.Skills[id])
            .Select(s => (Action: new PlayerAction(ActionKind.Skill, s.Id), Worth: Worth(s) - (hero.CostOf(s) * 2.5)))
            .Append((Action: Strike, Worth: Blow(hero.Profile.StrikeDamage) + 2.5))
            .Append((Action: Guard, Worth: (incoming * 0.5) + 2.5 + (planned is { Damage: > 0 } ? 3 : 0)
                - (hero.Effects.IdleTurns > 0 ? hero.Effects.IdleDamage : 0)))
            .Where(a => duel.CanAct(a.Action))
            .MaxBy(a => a.Worth + Heeded(a.Action)).Action;

        // Послушаться выгодно, пока он не оказался прав трижды
        double Heeded(PlayerAction action) => duel.Advice is not { } advice ? 0
            : advice.Kind != action.Kind || (action.SkillId is { } id && TestData.Game.Skills[id].Theme != advice.Theme)
                ? duel.Rightness * 2
                : duel.Rightness == 3 ? -8 : 4;

        double Blow(double damage) => Math.Min(enemy.Will + 5,
            damage * (enemy.Guarding ? 0.5 : 1) * (100 + hero.Bonus) / 100 * (hero.Effects.DoubleTurns > 0 ? 1.6 : 1));

        double Worth(Skill s)
        {
            var hitsWeakness = s.Theme == enemy.Profile.Weakness && !enemy.Guarding;
            var damage = (s.Damage * s.Hits) + duel.MemoryDamage(Side.Player, s);
            var worth = damage > 0
                ? Blow(damage * (hitsWeakness ? 1.5 : s.Theme == enemy.Profile.Resistance ? 0.5 : 1)) + (hitsWeakness ? 12 : 0) : 0;
            worth += hitsWeakness ? Math.Min(hero.Layers, s.Hits) * 5 : 0;
            var heal = s.HealsFully ? lost * 0.6 : hero.WillPercent < s.NeedyBelow ? s.NeedyHeal : s.Heal;
            worth += Math.Min(lost, heal);
            worth += s.Absorbs > 0 && hero.Effects.Absorb == 0 ? Math.Min(15, incoming) * 0.7 : 0;
            worth += s.Postpones ? incoming * 0.6 : 0;
            worth += s.SilentTurns > 0 ? (incoming * 2) - 10 + (s.LaterDamage * 0.9) + (s.FreeSkillTurns > 0 && hero.Profile.Skills.Any(id => TestData.Game.Skills[id].HitsNow) ? 20 : -20) : 0;
            worth += s.Stance is { } stance && !(hero.Effects.Stance is { IsLasting: true })
                ? stance.IsLasting ? enemy.Will > 40 ? 45 : 0
                    : hero.Effects.Stance is { } old && old.Name != s.Name ? 5 : 0
                : 0;
            worth += s.DoubleTurns > 0 ? 12 : 0;
            worth += s.SharesWill > 0 ? Math.Clamp((enemy.Will - hero.Will) / 2, -45, 45) * 1.6 : 0;
            worth += s.Gives > 0 && hero.Resource < 4 ? s.Gives * 3 : 0;
            worth += s.Cradles && enemy.Will > 50 ? 35 : 0;
            return worth;
        }
    }

    public static TheoryData<string, string[], int> BulgakovBosses()
    {
        string[][] sets =
        [
            ["diagnosis", "steel_throat"],
            ["diagnosis", "steel_throat", "write_me_in"],
            ["diagnosis", "steel_throat", "steady_hand"],
            ["inscription", "stove", "aida_ticket"],
            ["inscription", "stove", "hands_off"],
            ["wrong_crate", "red_ray"],
            ["wrong_crate", "red_ray", "signature"],
            ["wrong_crate", "red_ray", "by_the_papers"],
            ["behemoth_trick", "open_window"],
            ["behemoth_trick", "open_window", "set_free"],
            ["behemoth_trick", "open_window", "deserts"],
            ["diagnosis", "steel_throat", "write_me_in", "inscription", "stove", "aida_ticket", "wrong_crate", "red_ray", "signature", "behemoth_trick", "open_window", "set_free"],
            ["diagnosis", "steel_throat", "steady_hand", "inscription", "stove", "hands_off", "wrong_crate", "red_ray", "by_the_papers", "behemoth_trick", "open_window", "deserts"],
        ];
        var data = new TheoryData<string, string[], int>();
        foreach (var (enemy, own) in new[] { ("mirror_doctor", "diagnosis"), ("misprint", "wrong_crate"), ("behemoth", "behemoth_trick") })
        {
            foreach (var skills in sets)
            {
                // В бою своей книги её приёмы уже есть, даже если до неё прошли другую
                var known = skills.Contains(own) ? skills
                    : [.. skills, .. TestData.Game.Quests.Single(q => q.Phases[0] == own).Phases];
                data.Add(enemy, known, 0);
                data.Add(enemy, known, 4);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(BulgakovBosses))]
    public void Боссов_Булгакова_побеждают_умом_при_любых_записях(string enemy, string[] skills, int edge)
    {
        var (strikes, _) = Play(enemy, skills, 0, d => d.CanAct(Strike) ? Strike : Guard, edge);
        var (careful, turns) = Play(enemy, skills, 0, Inky, edge);
        output.WriteLine($"удары {strikes}, с умом {careful}, ходов {turns}");
        Assert.True(strikes <= 15, $"одними ударами {strikes}%");
        Assert.InRange(careful, 70, 100);
        Assert.InRange(turns, 4.5, 24);
    }

    [Theory]
    [InlineData("mirror_doctor", "diagnosis", "steel_throat")]
    [InlineData("misprint", "wrong_crate", "red_ray")]
    [InlineData("behemoth", "behemoth_trick", "open_window")]
    public void Боссов_Булгакова_нельзя_победить_одной_защитой(string enemy, string first, string second)
    {
        var (wins, _) = Play(enemy, [first, second], 2, _ => Guard);
        Assert.True(wins <= 15, $"одной защитой {wins}%");
    }

    /// <summary>
    /// Булгаков читает внимательно: признаётся, когда ран накопилось, находит подменённую кнопку,
    /// ловит кота по приметам и ставит диагноз тому, что повторяется чаще всего.
    /// </summary>
    private static PlayerAction Inky(Duel duel)
    {
        var (hero, enemy) = (duel.Player, duel.Enemy);
        var planned = TestData.Game.Skills.GetValueOrDefault(duel.EnemyIntent);
        var incoming = duel.EnemyIntent == Duel.StrikeHabit ? enemy.Profile.StrikeDamage + enemy.Grown
            : planned is { Damage: > 0 } ? planned.Damage * planned.Hits : 0.0;
        incoming *= (100 + duel.WoundBonus) / 100.0;
        incoming *= enemy.Effects.Diagnosis?.Habit == duel.EnemyIntent ? 0.6 : 1;
        incoming = hero.Effects.StillTurns > 1 ? 0 : hero.Effects.PaperTurns > 1 ? 5 : incoming;
        var lost = hero.MaxWill - hero.Will;
        var (confess, grab) = (new PlayerAction(ActionKind.Confess), new PlayerAction(ActionKind.Catch));
        if (duel.Cheat != Cheat.None && duel.CanAct(grab))
        {
            return grab;
        }

        if (duel.HiddenWounds >= 3 && enemy.Will > 16 && duel.CanAct(confess))
        {
            return confess;
        }

        return hero.Profile.Skills.Select(id => TestData.Game.Skills[id])
            .Select(s => (Action: new PlayerAction(ActionKind.Skill, s.Id), Worth: Worth(s) - (hero.CostOf(s) * 2.5)))
            .Append((Action: Strike, Worth: Blow(hero.Profile.StrikeDamage) + 2.5))
            .Append((Action: Guard, Worth: (incoming * 0.5) + 2.5 + (planned is { Damage: > 0 } ? 3 : 0)))
            .Where(a => duel.CanAct(a.Action))
            .MaxBy(a => a.Worth).Action;

        double Blow(double damage) => enemy.Effects.StillTurns > 0 ? 0 : Math.Min(enemy.Will + 5,
            damage * (enemy.Guarding ? 0.5 : 1) * (100 + hero.Bonus) / 100);

        double Worth(Skill s)
        {
            var hitsWeakness = s.Theme == enemy.Profile.Weakness && !enemy.Guarding;
            var damage = s.Damage + duel.MemoryDamage(Side.Player, s);
            damage = s.Surprises.Count > 0 ? (int)s.Surprises.Average(x => x.Damage) : damage;
            var worth = 0.0;
            if (s.ChargeLimit > 0)
            {
                damage = hero.Charge is { } turns && (turns == s.ChargeLimit || enemy.Will <= 24)
                    ? s.ChargeBase + (s.ChargeStep * turns) : 0;
                worth += hero.Charge is null && enemy.Will > 25 ? 30 : 0;
            }

            worth += damage > 0
                ? Blow(damage * (hitsWeakness ? 1.5 : s.Theme == enemy.Profile.Resistance ? 0.5 : 1)) + (hitsWeakness ? 12 : 0) : 0;
            worth += s.DiagnosisPercent > 0 && enemy.Effects.Diagnosis is null
                && enemy.Profile.Habits.GetValueOrDefault(duel.EnemyIntent) >= 4 ? 40 : 0;
            worth += hero.Will < 55 ? Math.Min(lost, Math.Max(s.Heal, s.LaterHeal)) * 0.9 : 0;
            worth += s.LaterDamage * 0.8;
            worth += s.StoveTurns > 0 && hero.Effects.StoveTurns == 0 && hero.Will < 50 ? 32 : 0;
            worth += hero.Will < 45 ? lost * s.MissingHealPercent / 100.0 : 0;
            worth += s.DeferTurns > 0 && enemy.Will is < 70 and > 20 ? 40 : 0;
            worth += s.StillTurns > 0 && hero.Will < 35 ? 32 : 0;
            worth += s.PaperTurns > 0 && hero.Will < 70 && enemy.Will > 25 ? 35 : 0;
            worth += s.DodgeHits > 0 ? incoming + 4 : 0;
            worth += s.FreesBelow >= enemy.WillPercent ? 200 : 0;
            return worth - (s.ReturnsTurns > 0 && damage < 35 && enemy.Will > damage ? 40 : 0);
        }
    }

    private static PlayerAction? BestSkill(Duel duel) => duel.Player.Profile.Skills
        .Select(id => new PlayerAction(ActionKind.Skill, id))
        .LastOrDefault(duel.CanAct);
}

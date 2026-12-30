using DoomedMasters.Core.Battle;
using DoomedMasters.Core.State;
using DoomedMasters.Core.Story;

namespace DoomedMasters.Core.Tests;

/// <summary>Встречи писателей: сцены, судьбы, союзы и финалы.</summary>
[Collection(TestData.Ink)]
public class TravelsTests
{
    private const int MaxLineLength = 260;

    private static readonly GameData Game = TestData.Game;

    // Проверки в этой коллекции идут по одной, поэтому тексты достаточно разобрать один раз
    private static readonly StoryRunner Told = TestData.Story();

    private static string[] Writers => [.. Game.Authors.Where(a => a.Open).Select(a => a.Id)];

    public static TheoryData<string> Hosts() => [.. Writers];

    private static StoryRunner StoryOf(string guest, int allies = 0, bool beaten = false)
    {
        var story = Told.Rewind();
        story.Guest = null;
        story.Set("guest", guest);
        story.Set("allies", allies);
        story.Set("beaten", beaten);
        return story;
    }

    private static List<string> Walk(string knot, int answer, string result, string end, StoryRunner story) =>
        StoryTests.Walk(knot, new StoryTests.Stubborn(answer), result, end, story);

    [Theory]
    [MemberData(nameof(Hosts))]
    public void Каждого_гостя_встречают_своими_словами(string host)
    {
        var greetings = new HashSet<string>();
        foreach (var guest in Writers.Where(id => id != host))
        {
            Assert.Empty(Walk($"wr_meet_{host}", 0, "", "yard", StoryOf(guest)));
            var story = StoryOf(guest);
            story.Start($"wr_meet_{host}");
            var name = Game.Author(guest).Name;
            var words = Enumerable.Range(0, 20).Select(_ => story.Next()).OfType<StoryLine>()
                .Where(l => l.Speaker == name).Select(l => l.Text).ToArray();
            greetings.Add(Assert.Single(words));
        }

        Assert.Equal(Writers.Length - 1, greetings.Count);
    }

    [Theory]
    [MemberData(nameof(Hosts))]
    public void Договориться_можно_одним_ответом_из_трёх(string host)
    {
        foreach (var guest in Writers.Where(id => id != host))
        {
            var united = Enumerable.Range(0, 3).Count(answer =>
            {
                var story = StoryOf(guest);
                story.Start($"wr_talk_{host}");
                while (true)
                {
                    switch (story.Next())
                    {
                        case StoryChoices choices:
                            Assert.Equal(3, choices.Options.Count);
                            Assert.All(choices.Options, o => Assert.True(o.Length <= 48, o));
                            story.Choose(answer);
                            break;
                        case StoryCommand { Name: "ally" } ally:
                            Assert.Equal(host, ally.Argument);
                            return true;
                        case StoryCommand { Name: "yard" }:
                            return false;
                    }
                }
            });
            Assert.Equal(1, united);
        }
    }

    [Theory]
    [MemberData(nameof(Hosts))]
    public void Бой_кончается_уничтожением_союзом_или_дорогой_домой(string host)
    {
        foreach (var guest in Writers.Where(id => id != host))
        {
            Assert.Equal([$"destroy {host}"], Walk($"wr_fight_{host}", 0, "won", "map", StoryOf(guest)));
            Assert.Equal([$"ally {host}"], Walk($"wr_fight_{host}", 0, "talked", "map", StoryOf(guest)));
            Assert.Empty(Walk($"wr_fight_{host}", 0, "lost", "home", StoryOf(guest, beaten: true)));
        }
    }

    [Fact]
    public void Союзник_уходит_только_если_ему_солгали_или_выбрали_не_его()
    {
        var guest = "nobody";
        foreach (var (ally, lost) in Game.Relations.Bonds.SelectMany(b => new[] { (b.First, b.Second), (b.Second, b.First) }))
        {
            var knot = $"wr_demand_{ally}_{lost}";
            // Один ответ удерживает, другой прогоняет, а какой из них первый, у каждого по-своему
            var answers = Enumerable.Range(0, 2)
                .Select(i => string.Join(",", Walk(knot, i, "", "map", StoryOf(guest))));
            Assert.Equal(new[] { "", $"part {ally}" }.Order(), answers.Order());
        }

        foreach (var (first, second) in Game.Relations.Quarrels)
        {
            var ends = Enumerable.Range(0, 3)
                .Select(i => string.Join(",", Walk($"wr_quarrel_{first}_{second}", i, "", "map", StoryOf(guest))));
            Assert.Equal(new[] { "", $"part {first}", $"part {second}" }.Order(), ends.Order());
        }
    }

    private static List<string> LinesOf(string knot, StoryRunner story)
    {
        var lines = new List<string>();
        story.Start(knot);
        while (story.Next() is var step && step is not StoryEnd and not StoryCommand { Name: "ending" })
        {
            if (step is StoryLine line)
            {
                lines.Add(line.Text);
            }
            else if (step is StoryChoices)
            {
                story.Choose(0);
            }
        }

        return lines;
    }

    [Theory]
    [MemberData(nameof(Hosts))]
    public void После_победы_виден_погасший_мир_и_потеря_на_улице(string host)
    {
        var guest = Writers.First(id => id != host);
        var story = StoryOf(guest);
        story.Set("battle_result", "won");
        story.Start($"wr_fight_{host}");
        var shown = new List<string>();
        while (story.Next() is var step && step is not StoryCommand { Name: "map" })
        {
            if (step is StoryCommand { Name: "destroy" or "world" or "street" } command)
            {
                shown.Add($"{command.Name} {command.Argument}");
            }
        }

        Assert.Equal([$"destroy {host}", $"world {host}", $"street {host}"], shown);
        Assert.Equal("destroyed", story.Get<string>($"fate_{host}"));
        Assert.Equal(1, story.Get<int>("lost"));
    }

    [Theory]
    [MemberData(nameof(Hosts))]
    public void После_поражения_гость_видит_свой_мир_а_не_пустой_экран(string host)
    {
        var story = StoryOf(Writers.First(id => id != host));
        story.Set("battle_result", "lost");
        story.Start($"wr_fight_{host}");
        var commands = new List<string>();
        while (story.Next() is var step && step is not StoryCommand { Name: "home" })
        {
            if (step is StoryCommand command)
            {
                commands.Add($"{command.Name} {command.Argument}".Trim());
            }
        }

        Assert.Equal("world", commands[^1]);
    }

    [Theory]
    [MemberData(nameof(Hosts))]
    public void Чем_больше_погибших_миров_тем_громче_идея_победителя(string hero)
    {
        var heard = new[] { 1, 4, 7 }.Select(lost =>
        {
            var story = StoryOf(hero);
            story.Set("lost", lost);
            story.Start("re_rule");
            return Assert.IsType<StoryLine>(story.Next()).Text;
        });
        Assert.Equal(3, heard.Distinct().Count());
    }

    [Theory]
    [MemberData(nameof(Hosts))]
    public void Финал_показывает_все_чужие_миры_и_улицу(string hero)
    {
        List<string> Seen(string fate, int lost)
        {
            var story = StoryOf(hero);
            foreach (var author in Writers.Where(id => id != hero))
            {
                story.Set($"fate_{author}", fate);
            }

            story.Set("lost", lost);
            story.Start($"fi_{hero}_compromise");
            var worlds = new List<string>();
            while (story.Next() is var step && step is not StoryCommand { Name: "ending" })
            {
                if (step is StoryCommand { Name: "world" or "street" } command)
                {
                    worlds.Add(command.Argument);
                }
                else if (step is StoryChoices)
                {
                    story.Choose(0);
                }
            }

            Assert.Equal([.. Writers.Where(id => id != hero).Order(), ""], worlds.Order().OrderBy(w => w.Length == 0));
            return LinesOf($"fi_{hero}_compromise", story);
        }

        // Девять миров и улица: у спасённых и погибших слова разные
        Assert.True(Seen("ally", 0).Except(Seen("destroyed", 9)).Count() >= 10);
    }

    [Theory]
    [InlineData(0, "won")]
    [InlineData(0, "talked")]
    [InlineData(1, "won")]
    public void Вступление_доводит_до_выбора_писателя(int answer, string result) =>
        Assert.Empty(Walk("in_start", answer, result, "ending", StoryOf("reader")));

    [Fact]
    public void Урок_можно_пройти_шаг_за_шагом_в_любом_бою()
    {
        for (var seed = 0; seed < 50; seed++)
        {
            var duel = new Duel(
                Game.Fighters["reader"] with { Skills = ["kind_word"] }, Game.Fighters["yaga"], Game.Skills, new Random(seed));
            foreach (var kind in Game.Lessons["yaga"].Select(s => s.Action).OfType<ActionKind>())
            {
                var events = duel.Act(new PlayerAction(kind, kind == ActionKind.Skill ? "kind_word" : null));
                Assert.Equal(kind == ActionKind.Skill, events.Any(e => e.Kind == BattleEventKind.ExtraAction));
                Assert.Equal(BattlePhase.PlayerTurn, duel.Phase);
            }

            Assert.True(duel.WeaknessKnown);
            // После урока её можно уговорить, как и обещано
            while (duel.Phase == BattlePhase.PlayerTurn)
            {
                var word = new PlayerAction(ActionKind.Skill, "kind_word");
                duel.Act(duel.CanAct(word) ? word : new PlayerAction(ActionKind.Guard));
            }

            Assert.Equal(BattlePhase.LastWord, duel.Phase);
            duel.Act(new PlayerAction(ActionKind.Speak));
            Assert.Equal(BattleOutcome.Talked, duel.Outcome);
        }
    }

    [Fact]
    public void Прерванное_знакомство_начинается_снова_после_загрузки()
    {
        var progress = new RouteProgress("chekhov");
        Assert.False(progress.Travels.IsStranger);
        progress.Travels.Visit("tolstoy");
        var loaded = RouteProgress.From(SaveData.Parse(progress.ToSave(DateTime.Now).ToJson()), Game).Travels;
        Assert.True(loaded.IsStranger);
        loaded.Meet("tolstoy");
        Assert.False(loaded.IsStranger);
        loaded.Visit("gorky");
        loaded.Destroy("gorky");
        Assert.False(loaded.IsStranger);
    }

    [Fact]
    public void Недосмотренный_тёмный_исход_не_портит_книгу()
    {
        var progress = new RouteProgress("gogol");
        var quest = Game.QuestsOf("chekhov").First();
        progress.Travels.Witness(quest.Dark!);
        progress.LeaveToYard();
        progress.Travels.Witness(quest.Light!);
        progress.Finish(quest.Id);
        Assert.Equal(QuestOutcome.Light, progress.OutcomeOf(quest));

        // А до отметки дошедшее остаётся: книга могла выдать исход и продолжиться
        var kept = new RouteProgress("gogol");
        kept.Travels.Witness(quest.Dark!);
        kept.Reach(quest.Id, quest.Start, new Dictionary<string, object>());
        kept.LeaveToYard();
        kept.Finish(quest.Id);
        Assert.Equal(QuestOutcome.Dark, kept.OutcomeOf(quest));
    }

    [Theory]
    [MemberData(nameof(Hosts))]
    public void У_каждого_писателя_три_финала(string hero)
    {
        foreach (var ending in Enum.GetValues<Ending>())
        {
            foreach (var allies in new[] { 0, 4, 9 })
            {
                Assert.Empty(Walk(
                    $"fi_{hero}_{ending.ToString().ToLowerInvariant()}", 0, "", "ending", StoryOf(hero, allies)));
            }
        }
    }

    [Theory]
    [InlineData(Rehearsal.Compromise, Ending.Compromise)]
    [InlineData(Rehearsal.Tragedy, Ending.Tragedy)]
    [InlineData(Rehearsal.Triumph, Ending.Triumph)]
    public void Финал_зависит_от_судьбы_всех_девяти(Rehearsal kind, Ending ending) =>
        Assert.All(Writers, hero =>
        {
            var progress = Rehearsals.Prepare(Game, hero, kind);
            Assert.Equal(ending, Crossroads.NextTalk(Game, progress)?.Ending);
            // Рут кончается один раз
            progress.Travels.Finish(ending);
            Assert.Null(Crossroads.NextTalk(Game, progress));
        });

    [Fact]
    public void Пока_хоть_с_кем_то_не_решено_финала_нет()
    {
        var progress = Rehearsals.Prepare(Game, "gogol", Rehearsal.Compromise);
        progress.Travels.Part("chekhov");
        Assert.Null(Crossroads.NextTalk(Game, progress));
        progress.Travels.Destroy("chekhov");
        // Гончарову Чехов был дорог, поэтому сначала спросит он
        var talk = Crossroads.NextTalk(Game, progress)!;
        Assert.Equal("wr_demand_goncharov_chekhov", talk.Knot);
        progress.Travels.Answer(talk.Id);
        Assert.Equal(Ending.Tragedy, Crossroads.NextTalk(Game, progress)?.Ending);
    }

    [Fact]
    public void Ответа_требуют_в_каком_бы_порядке_ни_решались_судьбы()
    {
        var progress = new RouteProgress("gorky");
        progress.Travels.Destroy("pushkin");
        Assert.Null(Crossroads.NextTalk(Game, progress));
        progress.Travels.Unite("lermontov");
        Assert.Equal("wr_demand_lermontov_pushkin", Crossroads.NextTalk(Game, progress)?.Knot);
    }

    [Fact]
    public void Поссорившихся_союзников_приходится_мирить()
    {
        var progress = new RouteProgress("gogol");
        progress.Travels.Unite("tolstoy");
        progress.Travels.Unite("gorky");
        Assert.Equal("wr_quarrel_tolstoy_gorky", Crossroads.NextTalk(Game, progress)?.Knot);
        progress.Travels.Part("gorky");
        Assert.Null(Crossroads.NextTalk(Game, progress));
    }

    [Fact]
    public void Союз_возможен_только_если_все_четыре_книги_светлые()
    {
        var progress = Rehearsals.Prepare(Game, "gogol", Rehearsal.Alliance);
        Assert.All(Writers.Where(id => id != "gogol"), id => Assert.True(Crossroads.CanUnite(Game, progress, id)));

        var stained = new RouteProgress("gogol");
        foreach (var skill in new[] { "ever_true", "masha_story", "no_rhyme", "eternal_spring" })
        {
            stained.Travels.Witness(skill);
        }

        foreach (var quest in Game.QuestsOf("pushkin"))
        {
            stained.Finish(quest.Id);
        }

        Assert.Equal(3, Crossroads.LightBooks(Game, stained, "pushkin"));
        Assert.False(Crossroads.CanUnite(Game, stained, "pushkin"));
        // Испорченная книга даёт противнику тёмную ульту, остальные остаются светлыми
        var rival = Game.RivalOf("pushkin", stained);
        Assert.Contains("eternal_spring", rival.Skills);
        Assert.DoesNotContain("off_chain", rival.Skills);
        Assert.Contains("no_rhyme", rival.Skills);
        Assert.Equal((12, 0), (rival.Skills.Count, rival.TalkEndsAt));
        Assert.Equal(100, Game.RivalOf("pushkin", progress).TalkEndsAt);
    }

    [Fact]
    public void Судьбу_решают_один_раз()
    {
        var travels = new Travels("gogol");
        travels.Part("chekhov");
        Assert.Equal(Fate.Open, travels.FateOf("chekhov"));
        travels.Unite("chekhov");
        travels.Part("chekhov");
        travels.Unite("chekhov");
        Assert.Equal(Fate.Broken, travels.FateOf("chekhov"));
        travels.Destroy("chekhov");
        travels.Unite("chekhov");
        Assert.Equal(Fate.Destroyed, travels.FateOf("chekhov"));
        Assert.Throws<InvalidOperationException>(() => travels.Unite("gogol"));
    }

    [Fact]
    public void Гостю_есть_что_сказать_в_каждой_чужой_книге()
    {
        Assert.Equal(Writers.Order(), Game.Guests.Keys.Order());
        Assert.All(Game.Guests, pair =>
        {
            var (guest, lines) = pair;
            Assert.Equal(Game.Quests.Where(q => q.Author != guest).Select(q => q.Id).Order(), lines.Books.Keys.Order());
            Assert.All(
                new[] { lines.Books.Values, lines.Fight, lines.Phase, lines.Light, lines.Dark }.SelectMany(words => words),
                text => Assert.InRange(text.Length, 1, MaxLineLength));
            // Одни и те же слова в каждой из тридцати шести книг быстро надоедают
            Assert.All(
                new[] { lines.Fight, lines.Phase, lines.Light, lines.Dark },
                words => Assert.InRange(words.Distinct().Count(), 3, int.MaxValue));
        });
    }

    [Theory]
    [InlineData("rooster", "lines.Light")]
    [InlineData("viy", "lines.Dark")]
    public void Гость_говорит_в_начале_перед_боем_и_в_конце(string reward, string end)
    {
        var lines = Game.Guests["tolstoy"];
        var voice = new GuestVoice("Толстой", lines, "viy", "rooster", isStart: true);
        Assert.Null(voice.Before(new StoryLine(null, "раз")));
        Assert.Null(voice.Before(new StoryLine(null, "два")));
        Assert.Equal(lines.Books["viy"], voice.Before(new StoryLine(null, "три"))?.Text);
        Assert.Null(voice.Before(new StoryLine(null, "четыре")));
        Assert.Equal(lines.Phase[0], voice.Before(new StoryCommand("phase", ""))?.Text);
        Assert.Null(voice.Before(new StoryCommand("phase", "")));
        Assert.Equal(lines.Fight[0], voice.Before(new StoryCommand("battle", "viy"))?.Text);
        Assert.Null(voice.Before(new StoryCommand("battle", "viy")));
        voice.Before(new StoryCommand("unlock", reward));
        Assert.Equal(end == "lines.Light" ? lines.Light[0] : lines.Dark[0], voice.Before(new StoryCommand("ending", ""))?.Text);
    }

    [Fact]
    public void Гость_ждёт_своего_места_если_сцена_просит()
    {
        var lines = Game.Guests["tolstoy"];
        var voice = new GuestVoice("Толстой", lines, "viy", "rooster", isStart: true);
        Assert.Null(voice.Before(new StoryCommand("guest", "wait")));
        Assert.All(Enumerable.Repeat(new StoryLine(null, "раз"), 5), line => Assert.Null(voice.Before(line)));
        // Пока не поздоровался, на передышке тоже молчит
        Assert.Null(voice.Before(new StoryCommand("phase", "2")));
        Assert.Equal(lines.Books["viy"], voice.Before(new StoryCommand("guest", ""))?.Text);

        // Книгу могли оставить до этого места и продолжить с отметки
        var back = new GuestVoice("Толстой", lines, "viy", "rooster", isStart: false);
        Assert.Equal(lines.Books["viy"], back.Before(new StoryCommand("guest", ""))?.Text);
    }

    [Fact]
    public void От_книги_к_книге_гость_говорит_разное()
    {
        var lines = Game.Guests["gogol"];
        string? Fight(int turn) => new GuestVoice("Гоголь", lines, "anna", null, isStart: true, turn)
            .Before(new StoryCommand("battle", "molva"))?.Text;
        Assert.NotEqual(Fight(0), Fight(1));
        Assert.Equal(Fight(0), Fight(lines.Fight.Count));
    }

    [Theory]
    [MemberData(nameof(Hosts))]
    public void Чужие_книги_с_гостем_проходятся_до_конца_и_он_в_них_говорит(string guest)
    {
        var lines = Game.Guests[guest];
        Assert.All(Game.Quests.Where(q => q.Author != guest), quest =>
        {
            var story = StoryOf(guest);
            story.Guest = new GuestVoice(Game.Author(guest).Name, lines, quest.Id, quest.Light, isStart: true);
            Assert.Equal(3, StoryTests.Walk(quest.Start, new Random(3), "won", "ending", story).Count);

            var again = StoryOf(guest);
            again.Guest = new GuestVoice(Game.Author(guest).Name, lines, quest.Id, quest.Light, isStart: true);
            again.Start(quest.Start);
            var heard = false;
            again.Set("battle_result", "won");
            for (var i = 0; i < 600 && !heard; i++)
            {
                var step = again.Next();
                heard = step is StoryLine line && line.Text == lines.Books[quest.Id];
                if (step is StoryChoices)
                {
                    again.Choose(0);
                }
            }

            Assert.True(heard, $"{guest} молчит в «{quest.Name}»");
        });
    }

    [Fact]
    public void Соперники_и_союзники_описаны_целиком()
    {
        Assert.Equal(Writers.Order(), Game.Rivals.Keys.Order());
        Assert.All(Writers, id =>
        {
            Assert.Contains(GameData.AllySkill(id), Game.Skills[GameData.CallAlly].Choices);
            Assert.Equal(Game.Author(id).Name, Game.Skills[GameData.AllySkill(id)].Speaker);
            Assert.Contains($"yard.ruin.{id}", Game.Texts);
            Assert.All(
                new[] { "start", "strike", "guard", "guardHeld", "weakness", "argued", "spoke", "half" },
                key => Assert.Contains(key, Game.Rivals[id].Lines));
        });
        Assert.All(Game.Skills.Values, s => Assert.All(s.DisputesWith, id => Assert.Contains(id, Writers)));
        Assert.All(
            Game.Relations.Bonds.Concat(Game.Relations.Quarrels).SelectMany(p => new[] { p.First, p.Second }),
            id => Assert.Contains(id, Writers));
    }

    [Fact]
    public void Союзника_зовут_один_раз_и_только_своего()
    {
        var game = Game.WithAllies("lermontov", ["gorky", "chekhov"]);
        var enemy = Game.RivalOf("gogol", new RouteProgress("tolstoy")) with { Helpers = [GameData.CallAlly] };
        var duel = new Duel(Game.Fighters["lermontov"], enemy, game.Skills, new Random(1), 5);
        var call = new PlayerAction(ActionKind.Skill, GameData.CallAlly, Pick: "ally_gorky");
        Assert.Equal(["ally_gorky", "ally_chekhov"], duel.PicksFor(game.Skills[GameData.CallAlly]));
        Assert.False(duel.CanAct(call with { Pick = "ally_pushkin" }));
        var before = duel.Enemy.Will;
        duel.Act(call);
        Assert.True(duel.Enemy.Will < before);
        Assert.False(duel.CanAct(call with { Pick = "ally_chekhov" }));
    }

    [Fact]
    public void Общий_приём_выходит_только_у_связанных_и_говорит_тот_кого_позвали()
    {
        var game = Game.WithAllies("gorky", ["andreev", "pushkin"]);
        Assert.Equal(["duo_gorky_andreev", "ally_pushkin"], game.Skills[GameData.CallAlly].Choices);
        var duo = Game.Relations.DuoOf("andreev", "gorky")!;
        Assert.Equal(("Андреев", duo.Words["andreev"]), (game.Skills[duo.Skill].Speaker, game.Skills[duo.Skill].Quote));
        Assert.Equal("Горький", Game.WithAllies("andreev", ["gorky"]).Skills[duo.Skill].Speaker);
    }

    [Fact]
    public void У_друзей_и_спорщиков_есть_общие_приёмы_со_словами_обоих()
    {
        Assert.All(
            Game.Relations.Bonds.Concat(Game.Relations.Quarrels),
            p => Assert.NotNull(Game.Relations.DuoOf(p.First, p.Second)));
        Assert.All(Game.Relations.Duos, duo =>
        {
            Assert.Equal(new[] { duo.First, duo.Second }.Order(), duo.Words.Keys.Order());
            Assert.All(duo.Words.Values, text => Assert.InRange(text.Length, 1, 110));
            Assert.All(duo.Words.Keys, id => Assert.Contains(id, Writers));
        });
        Assert.Equal(
            Game.Relations.Duos.Select(d => d.Skill).Order(),
            Game.Skills.Keys.Where(id => id.StartsWith("duo_", StringComparison.Ordinal)).Order());
    }

    [Fact]
    public void Два_суда_бьют_двумя_разными_темами()
    {
        var duel = Together("dostoevsky", "tolstoy", Game.Fighters["gogol"] with { Weakness = Theme.Faith, Resistance = Theme.Guilt });
        var hits = Call(duel, "duo_dostoevsky_tolstoy").Where(e => e.Kind == BattleEventKind.Damaged && e.Subject == Side.Enemy);
        Assert.Equal([12, 36], hits.Select(e => e.Amount));
    }

    [Fact]
    public void Палата_возвращает_то_что_вытерпели()
    {
        var enemy = Game.Fighters["gogol"] with
        {
            Will = 300,
            Weakness = Theme.None,
            Resistance = Theme.None,
            StrikeDamage = 20,
            Habits = new Dictionary<string, int> { [Duel.StrikeHabit] = 1 },
        };
        var duel = Together("chekhov", "tolstoy", enemy);
        var start = duel.Player.Will;
        Call(duel, "duo_chekhov_tolstoy");
        duel.Act(new PlayerAction(ActionKind.Read));
        var lost = start - duel.Player.Will;
        Assert.True(lost > 0);
        Assert.Equal(300 - Game.Skills["duo_chekhov_tolstoy"].LaterDamage - lost, duel.Enemy.Will);
    }

    [Fact]
    public void Полчаса_отнимают_у_противника_ход()
    {
        var duel = Together("goncharov", "chekhov", Game.Fighters["gogol"] with
        {
            Habits = new Dictionary<string, int> { [Duel.StrikeHabit] = 1 },
        });
        var before = duel.Player.Will;
        Call(duel, "duo_chekhov_goncharov");
        Assert.Equal(before, duel.Player.Will);
        duel.Act(new PlayerAction(ActionKind.Strike));
        Assert.True(duel.Player.Will < before);
    }

    [Fact]
    public void Рукопись_возвращает_потраченную_ульту()
    {
        var game = Game.WithAllies("gogol", ["bulgakov"]);
        var enemy = Game.Fighters["tolstoy"] with { Will = 900, Helpers = [GameData.CallAlly], Habits = new Dictionary<string, int> { [Duel.GuardHabit] = 1 } };
        var duel = new Duel(Game.Fighters["gogol"] with { Skills = ["birch"] }, enemy, game.Skills, new Random(1), 5);
        var birch = new PlayerAction(ActionKind.Skill, "birch");
        duel.Act(birch);
        while (duel.Player.Resource < 5)
        {
            duel.Act(new PlayerAction(ActionKind.Guard));
        }

        Assert.False(duel.CanAct(birch));
        Call(duel, "duo_gogol_bulgakov");
        Assert.True(duel.Player.Resource >= 5);
        Assert.True(duel.CanAct(birch));
    }

    private static Duel Together(string hero, string ally, FighterProfile enemy) => new(
        Game.Fighters[hero], enemy with { Helpers = [GameData.CallAlly] },
        Game.WithAllies(hero, [ally]).Skills, new Random(1), 5);

    private static IReadOnlyList<BattleEvent> Call(Duel duel, string duo) =>
        duel.Act(new PlayerAction(ActionKind.Skill, GameData.CallAlly, Pick: duo));

    [Theory]
    [InlineData("journal", "pushkin", 50)]
    [InlineData("journal", "tolstoy", 0)]
    public void Приём_из_личного_спора_бьёт_сильнее(string skill, string rival, int bonus)
    {
        var enemy = Game.RivalOf(rival, new RouteProgress("lermontov")) with { Weakness = Theme.None, Resistance = Theme.None };
        var plain = Lost(Game.Skills[skill] with { DisputesWith = [] });
        // Урон округляется после всех бонусов
        Assert.InRange(Lost(Game.Skills[skill]) - (plain * (100 + bonus) / 100), 0, 1);

        int Lost(Skill used)
        {
            var hero = Game.Fighters["lermontov"] with { Skills = [skill], ExilePercent = 0 };
            var duel = new Duel(hero, enemy, new Dictionary<string, Skill>(Game.Skills) { [skill] = used }, new Random(1), 5);
            return duel.Act(new PlayerAction(ActionKind.Skill, skill))
                .First(e => e.Kind == BattleEventKind.Damaged && e.Subject == Side.Enemy).Amount;
        }
    }

    [Theory]
    [MemberData(nameof(Hosts))]
    public void Случайная_игра_против_любого_писателя_не_ломает_бой(string hero)
    {
        var light = Rehearsals.Prepare(Game, hero, Rehearsal.Guest);
        var dark = new RouteProgress(hero);
        foreach (var quest in Game.Quests)
        {
            dark.Travels.Witness(quest.OtherDark ?? quest.Dark!);
            dark.Finish(quest.Id);
        }

        var others = Writers.Where(id => id != hero).ToArray();
        var game = Game.WithAllies(hero, others);
        // И боссы чужих книг, и сами писатели: гость теперь дерётся со всеми
        var enemies = others.SelectMany(id => new[] { game.RivalOf(id, light), game.RivalOf(id, dark) })
            .Concat(game.Quests.Where(q => q.Enemy is not null).Select(q => game.Fighters[q.Enemy!]));
        foreach (var enemy in enemies)
        {
            for (var seed = 0; seed < 15; seed++)
            {
                var random = new Random(seed);
                var duel = new Duel(
                    game.Fighters[hero] with { Skills = light.Skills }, enemy with { Helpers = [GameData.CallAlly] },
                    game.Skills, random, 3);
                for (var i = 0; i < 300 && duel.Phase != BattlePhase.Over; i++)
                {
                    var actions = Enum.GetValues<ActionKind>().Select(kind => new PlayerAction(kind))
                        .Concat(light.Skills.Append(GameData.CallAlly).SelectMany(id => duel.PicksFor(game.Skills[id])
                            .DefaultIfEmpty(null!).Select(pick => new PlayerAction(ActionKind.Skill, id, Pick: pick))))
                        .Where(duel.CanAct).ToArray();
                    Assert.True(actions.Length > 0, $"{hero} против {enemy.Id}: ходить нечем");
                    duel.Act(actions[random.Next(actions.Length)]);
                }
            }
        }
    }
}

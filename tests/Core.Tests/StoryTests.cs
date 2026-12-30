using DoomedMasters.Core.State;
using DoomedMasters.Core.Story;

namespace DoomedMasters.Core.Tests;

[Collection(TestData.Ink)]
public class StoryTests
{
    private const int MaxLineLength = 260;
    private const int MaxOptionLength = 48;
    private static readonly string[] Commands =
        ["scene", "title", "black", "phase", "recall", "veil", "quiet", "clock", "gloss",
            "wind", "thought", "cinema", "camera", "letters", "sound", "street", "world", "guest"];

    public static TheoryData<string, string> Routes()
    {
        var routes = new TheoryData<string, string>();
        foreach (var quest in TestData.Game.Quests)
        {
            foreach (var result in new[] { "lost", "won", "talked", "spared", "killed", "looked", "endured", "alike" })
            {
                routes.Add(quest.Id, result);
            }
        }

        return routes;
    }

    [Theory]
    [MemberData(nameof(Routes))]
    public void Любой_квест_при_любых_выборах_доходит_до_конца(string id, string battleResult)
    {
        var quest = TestData.Game.Quests.Single(q => q.Id == id);
        // У «Анны Карениной» исход решает бой, у «Вия» тоже, если Хома взглянул, у «Преступления» только удар насмерть, у остальных — выборы в сценах
        var decidedInBattle = (id == "crime" && battleResult == "killed") || id == "anna"
            || (id == "viy" && battleResult == "looked")
            || (id == "izergil" && battleResult == "alike");
        // У «Дяди Вани» один исход без боя, а два других делит между собой бой
        var outcomes = decidedInBattle ? 1 : quest.OtherDark is null || id == "uncle_vanya" ? 2 : 3;
        var ultimates = new HashSet<string>();
        var story = TestData.Story();
        // Светлый исход «Маленьких трагедий» наугад находят редко, поэтому ищем его дольше
        for (var seed = 0; seed < 60 || (seed < 2000 && ultimates.Count < outcomes); seed++)
        {
            // Терпение наугад не выпадает: после случайных игроков идут упрямые
            // Соседние зёрна Random дают похожие ответы, поэтому дальше берём перемешанные
            var player = seed is >= 60 and < 63 ? new Stubborn(seed - 60)
                : new Random(seed < 60 ? seed : new Random(seed).Next());
            var skills = Walk(quest.Start, player, battleResult, "ending", story.Rewind());
            Assert.Equal(quest.Phases, skills.Take(quest.Phases.Count));
            Assert.Equal(quest.Phases.Count + 1, skills.Count);
            Assert.Contains(skills[^1], quest.Skills.Skip(quest.Phases.Count));
            ultimates.Add(skills[^1]);
        }

        Assert.Equal(outcomes, ultimates.Count);
    }

    public static TheoryData<string> OpenAuthors() =>
        [.. TestData.Game.Authors.Where(a => a.Open).Select(a => a.Id)];

    [Theory]
    [MemberData(nameof(OpenAuthors))]
    public void Вступление_и_выход_к_другим_возвращают_к_книгам(string author)
    {
        var route = TestData.Game.Author(author).Route!;
        Assert.Empty(Walk(route.Prologue, new Random(1), "won", "yard"));
        Assert.Empty(Walk(route.FarDoor, new Random(1), "won", "map"));
        Assert.Equal(4, TestData.Game.QuestsOf(author).Count());
        Assert.Contains(author, TestData.Game.Fighters);
        Assert.Contains(TestData.Game.Characters, c => c.Id == author);
    }

    [Fact]
    public void Кто_не_взглянул_на_Вия_получает_петуха_а_кто_взглянул_самого_Вия()
    {
        Assert.Equal("rooster", Walk("vi_viy", new Random(1), "endured", "ending").Single());
        Assert.Equal("viy", Walk("vi_viy", new Random(1), "looked", "ending").Single());
    }

    [Theory]
    [InlineData("lost", "forget")]
    [InlineData("won", "candle")]
    [InlineData("talked", "candle")]
    public void Проигрыш_Молве_кончает_книгу_тёмным_исходом(string result, string skill) =>
        Assert.Equal(skill, Walk("an_fight", new Random(1), result, "ending").Single());

    [Theory]
    [InlineData(1, 0)]
    [InlineData(3, 1)]
    public void Досказанное_перед_боем_Молва_уже_не_произнесёт(int hidden, int left)
    {
        var story = TestData.Story();
        story.Start("an_station");
        story.Set("an_hidden", hidden);
        StoryStep step;
        do
        {
            step = story.Next();
            if (step is StoryChoices)
            {
                story.Choose(0);
            }
        }
        while (step is not StoryCommand { Name: "battle" });

        Assert.Equal(left, BattleRequest.Parse(((StoryCommand)step).Argument).Edge);
    }

    [Theory]
    [InlineData(1, 0, 0, "decorously")]
    [InlineData(1, 0, 1, "light")]
    [InlineData(2, 0, 0, "light")]
    [InlineData(2, 2, 0, "decorously")]
    [InlineData(2, 2, 1, "light")]
    public void Жену_уговорят_точные_переводы_если_злых_меньше(
        int accurate, int harsh, int answer, string skill)
    {
        var story = TestData.Story();
        story.Start("iv_choice");
        story.Set("iv_true", accurate);
        story.Set("iv_harsh", harsh);
        var asked = 0;
        StoryStep step;
        do
        {
            step = story.Next();
            if (step is StoryChoices)
            {
                story.Choose(asked++ == 0 ? 0 : answer);
            }
        }
        while (step is not StoryCommand { Name: "unlock" });

        Assert.Equal(skill, ((StoryCommand)step).Argument);
    }

    [Theory]
    [InlineData(0, 3, true)]
    [InlineData(1, 0, false)]
    public void Подарков_три_и_слух_идёт_только_за_посланными_деньгами(
        int answer, int gifts, bool rumour)
    {
        var story = TestData.Story();
        story.Start("re_start");
        var heard = false;
        StoryStep step;
        do
        {
            step = story.Next();
            heard |= step is StoryLine line && line.Text.Contains("богатый барин");
            if (step is StoryChoices { Options: var options })
            {
                var gift = options.ToList().FindIndex(o =>
                    o.StartsWith("«Пошлите") || o.StartsWith("«Подписывайте") || o.StartsWith("«Колите"));
                Assert.InRange(gift, 0, 1);
                story.Choose(answer == 0 ? gift : 1 - gift);
            }
        }
        while (step is not StoryCommand { Name: "battle" });

        Assert.Equal(gifts, story.Get<int>("re_gifts"));
        Assert.Equal(gifts, BattleRequest.Parse(((StoryCommand)step).Argument).Edge);
        Assert.Equal(rumour, heard);
    }

    private static readonly string[] ToldToChildren =
    [
        "Повернуть холст к свету", "«Серёжа, сядьте. Это и для вас»", "«Скажите это ей, а не мне»",
        "Рассказать всё, как сказал он", "«Подождём, пока сама захочешь»",
    ];

    private static readonly string[] HiddenFromChildren =
    [
        "Заслонить холст", "«Он говорит, что был занят делами»", "«Она ещё мала. Скажем, когда вырастет»",
        "Рассказать хорошее, а про осуждение умолчать", "Покачать головой",
    ];

    [Theory]
    [InlineData(0, 100)]
    [InlineData(1, 0)]
    public void Лицо_Анны_проступает_только_от_рассказанного(int answer, int shown)
    {
        var story = TestData.Story();
        story.Start("an_start");
        var seen = new List<int>();
        StoryStep step;
        do
        {
            step = story.Next();
            if (step is StoryCommand { Name: "recall" } recall)
            {
                seen.Add(RecallRequest.Parse(recall.Argument).Percent);
            }
            else if (step is StoryChoices { Options: var options })
            {
                // Порядок ответов в сценах разный, поэтому ищем по словам
                var told = options.ToList().FindIndex((answer == 0 ? ToldToChildren : HiddenFromChildren).Contains);
                story.Choose(Math.Max(0, told));
            }
        }
        while (step is not StoryCommand { Name: "title", Argument: "Часть третья. Молва" });

        Assert.Equal(0, seen[0]);
        Assert.Equal(shown, seen[^1]);
        Assert.Equal(seen.Order(), seen);
    }

    [Theory]
    [InlineData(0, "wardrobe")]
    [InlineData(1, "wardrobe")]
    [InlineData(2, "portrait")]
    public void Акакия_можно_написать_только_если_его_разглядели(int seen, string skill)
    {
        var story = TestData.Story();
        story.Start("ta_choice");
        story.Set("ta_seen", seen);
        StoryStep step;
        do
        {
            step = story.Next();
            if (step is StoryChoices)
            {
                story.Choose(0);
            }
        }
        while (step is not StoryCommand { Name: "unlock" });

        Assert.Equal(skill, ((StoryCommand)step).Argument);
    }

    [Theory]
    [InlineData("lo_ladder", "lo_deeds", 0, 0, "spoiled_song")]
    [InlineData("lo_ladder", "lo_deeds", 1, 0, "stood_up")]
    [InlineData("lo_ladder", "lo_deeds", 1, 1, "spoiled_song")]
    [InlineData("lo_ladder", "lo_deeds", 2, 1, "stood_up")]
    [InlineData("ck_night", "ck_refused", 0, 1, "one_more")]
    [InlineData("ck_night", "ck_refused", 1, 1, "sworn_brother")]
    [InlineData("ck_night", "ck_refused", 2, 0, "one_more")]
    [InlineData("sg_storm", "sg_seen", 0, 0, "icarus")]
    [InlineData("sg_storm", "sg_seen", 1, 0, "open_sky")]
    [InlineData("sg_storm", "sg_seen", 2, 1, "icarus")]
    [InlineData("iz_choice", "iz_guests", 0, 0, "alone")]
    [InlineData("iz_choice", "iz_guests", 0, 2, "danko_heart")]
    [InlineData("iz_choice", "iz_guests", 1, 0, "alone")]
    [InlineData("iz_choice", "iz_guests", 2, 0, "danko_heart")]
    [InlineData("iz_choice", "iz_guests", 3, 1, "alone")]
    [InlineData("rl_house", "rl_tilt", 0, 0, "on_the_edge")]
    [InlineData("rl_house", "rl_tilt", 1, 0, "i_laugh")]
    [InlineData("rl_house", "rl_tilt", 2, 2, "on_the_edge")]
    [InlineData("rl_house", "rl_tilt", 2, 1, "on_the_edge")]
    [InlineData("rl_house", "rl_tilt", 3, 2, "i_laugh")]
    [InlineData("rl_house", "rl_tilt", -1, 1, "not_a_sound")]
    [InlineData("rl_house", "rl_tilt", -2, 2, "on_the_edge")]
    [InlineData("rl_house", "rl_tilt", -3, 2, "not_a_sound")]
    [InlineData("bm_fire", "bm_known", 1, 0, "no_snakes")]
    [InlineData("bm_fire", "bm_known", 2, 0, "my_shadow")]
    [InlineData("bm_fire", "bm_known", 4, 1, "no_snakes")]
    [InlineData("th_after", "th_hard", 1, 0, "my_castle")]
    [InlineData("th_after", "th_hard", 2, 0, "in_spite")]
    [InlineData("th_after", "th_hard", 4, 1, "my_castle")]
    [InlineData("cs_play", "cs_held", 1, 0, "empty_hall")]
    [InlineData("cs_play", "cs_held", 2, 0, "curtain")]
    [InlineData("cs_play", "cs_held", 5, 1, "empty_hall")]
    [InlineData("ts_after", "ts_past", 1, 0, "sisters")]
    [InlineData("ts_after", "ts_past", 2, 0, "flowers")]
    [InlineData("co_house", "co_small", 1, 0, "sent_away")]
    [InlineData("co_house", "co_small", 2, 0, "came_back")]
    public void Книгу_решает_последний_выбор_и_то_что_было_до_него(
        string knot, string counter, int count, int answer, string skill)
    {
        var story = TestData.Story();
        story.Start(knot);
        story.Set(counter, count);
        StoryStep step;
        do
        {
            step = story.Next();
            if (step is StoryChoices)
            {
                story.Choose(answer);
            }
            else if (step is StoryCommand { Name: "battle" })
            {
                story.Set("battle_result", "won");
            }
        }
        while (step is not StoryCommand { Name: "unlock" });

        Assert.Equal(skill, ((StoryCommand)step).Argument);
    }

    [Theory]
    [InlineData(2, "stillness")]
    [InlineData(0, "laugh_silence")]
    [InlineData(-2, "laughter")]
    public void На_пороге_встречает_то_от_чего_отвернулись(int tilt, string enemy)
    {
        var story = TestData.Story();
        story.Start("rl_house");
        // Последний шаг делают туда же, куда и клонило
        story.Set("rl_tilt", tilt);
        StoryStep step;
        do
        {
            step = story.Next();
            if (step is StoryChoices)
            {
                story.Choose(tilt > 0 ? 0 : tilt < 0 ? 1 : 2);
            }
        }
        while (step is not StoryCommand { Name: "battle" });

        Assert.Equal(enemy, BattleRequest.Parse(((StoryCommand)step).Argument).Enemy);
    }

    [Theory]
    [InlineData(true, true, 1, "no_miracle")]
    [InlineData(true, false, 1, "arise")]
    [InlineData(false, true, 1, "arise")]
    [InlineData(true, true, 0, "arise")]
    public void Показать_можно_только_то_что_заметили(bool box, bool butterfly, int answer, string skill)
    {
        var story = TestData.Story();
        story.Start("el_church");
        story.Set("el_box", box);
        story.Set("el_butterfly", butterfly);
        StoryStep step;
        do
        {
            step = story.Next();
            if (step is StoryChoices)
            {
                story.Choose(answer);
            }
            else if (step is StoryCommand { Name: "battle" })
            {
                story.Set("battle_result", "won");
            }
        }
        while (step is not StoryCommand { Name: "unlock" });

        Assert.Equal(skill, ((StoryCommand)step).Argument);
    }

    [Theory]
    [InlineData(3, true, 0, "won", "left")]
    [InlineData(3, true, 1, "won", "as_before")]
    [InlineData(3, false, 0, "won", "as_before")]
    [InlineData(2, true, 0, "won", "as_before")]
    [InlineData(3, false, 0, "lost", "he_hit")]
    [InlineData(5, true, 1, "lost", "he_hit")]
    public void Ваня_уезжает_если_счёт_сошёлся_и_его_спросили(
        int accurate, bool sale, int answer, string result, string skill)
    {
        var story = TestData.Story();
        story.Start("uv_station");
        story.Set("uv_true", accurate);
        story.Set("uv_sale", sale);
        StoryStep step;
        do
        {
            step = story.Next();
            if (step is StoryChoices)
            {
                story.Choose(answer);
            }
            else if (step is StoryCommand { Name: "battle" })
            {
                story.Set("battle_result", result);
            }
        }
        while (step is not StoryCommand { Name: "unlock" });

        Assert.Equal(skill, ((StoryCommand)step).Argument);
    }

    [Theory]
    [InlineData("0 0", 0, 0)]
    [InlineData("1 2", 1, 2)]
    public void Часы_понимают_сколько_каких_осколков(string argument, int past, int now) =>
        Assert.Equal(new ClockRequest(past, now), ClockRequest.Parse(argument));

    [Theory]
    [InlineData("1")]
    [InlineData("2 2")]
    [InlineData("-1 1")]
    public void Непонятные_часы_называют_ошибку(string argument) =>
        Assert.Throws<InvalidDataException>(() => ClockRequest.Parse(argument));

    [Theory]
    [InlineData("laugh 3", VeilKind.Laugh, 3)]
    [InlineData("hush 99", VeilKind.Hush, VeilRequest.Strongest)]
    [InlineData("bars 0", VeilKind.None, 0)]
    [InlineData("none 0", VeilKind.None, 0)]
    public void Завеса_понимает_вид_и_силу(string argument, VeilKind kind, int power) =>
        Assert.Equal(new VeilRequest(kind, power), VeilRequest.Parse(argument));

    [Theory]
    [InlineData("laugh")]
    [InlineData("fog 2")]
    public void Непонятная_завеса_называет_ошибку(string argument) =>
        Assert.Throws<InvalidDataException>(() => VeilRequest.Parse(argument));

    [Fact]
    public void У_разных_рутов_разные_автосохранения()
    {
        var files = TestData.Game.Authors.Where(a => a.Open).Select(a => a.Route!.AutoSave).ToArray();
        Assert.Equal(files.Length, files.Distinct().Count());
    }

    [Theory]
    [InlineData(6, true, 1, "no_rhyme")]
    [InlineData(6, true, 0, "plague_hymn")]
    [InlineData(5, true, 1, "no_rhyme")]
    [InlineData(8, false, 1, "no_rhyme")]
    [InlineData(4, true, 1, "plague_hymn")]
    public void Вальсингам_договорит_сам_если_его_расслышали_и_не_подсказали(
        int caught, bool last, int answer, string skill) =>
        Assert.Equal(skill, UltimateAfter("lt_priest", answer, ("lt_caught", caught), ("lt_last", last)));

    [Theory]
    [InlineData(3, true, 0, "masha_story")]
    [InlineData(3, true, 1, "behind_glass")]
    [InlineData(3, false, 0, "masha_story")]
    [InlineData(2, true, 0, "behind_glass")]
    public void Маша_расскажет_если_ей_вернули_вещи_и_спросили(
        int hers, bool jacket, int answer, string skill) =>
        Assert.Equal(skill, UltimateAfter("cd_question", answer, ("cd_hers", hers), ("cd_warm", jacket)));

    [Theory]
    [InlineData(0, 1, "ever_true")]
    [InlineData(2, 1, "ever_true")]
    [InlineData(3, 1, "betrayal")]
    [InlineData(2, 0, "betrayal")]
    [InlineData(0, 0, "betrayal")]
    public void Правка_у_мельницы_или_любые_три_ведут_к_счастливому_концу(int edits, int answer, string skill) =>
        Assert.Equal(skill, UltimateAfter("eo_shot", answer, ("eo_edits", edits)));

    [Theory]
    [InlineData(4, 1, 0, "off_chain")]
    [InlineData(3, 1, 0, "off_chain")]
    [InlineData(5, 1, 1, "off_chain")]
    [InlineData(5, 0, 0, "off_chain")]
    [InlineData(2, 1, 0, "eternal_spring")]
    [InlineData(4, 1, 1, "eternal_spring")]
    public void Кота_снимет_с_цепи_последний_вопрос_если_на_него_хватило(
        int heard, int left, int answer, string skill) =>
        Assert.Equal(skill, UltimateAfter("ft_chain", answer, ("ft_heard", heard), ("ft_left", left)));

    [Theory]
    [InlineData(3, 0, 0, "home")]
    [InlineData(2, 0, 1, "three_days")]
    [InlineData(1, 0, 0, "home")]
    [InlineData(7, 0, 9, "three_days")]
    public void Монах_дойдёт_если_попросить_или_если_хватит_сил(int strength, int slow, int answer, string skill) =>
        Assert.Equal(skill, UltimateAfter("mt_ridge", answer, ("mt_strength", strength), ("mt_slow", slow)));

    [Fact]
    public void Без_единой_просьбы_до_аула_не_дойти()
    {
        // Два неспешных полудня из пяти переходов, остальные бегом: лучшее, что можно без людей
        const int crossings = 5;
        var story = TestData.Story();
        story.Start("mt_start");
        for (var step = story.Next(); step is not StoryCommand { Name: "scene" }; step = story.Next())
        {
        }

        Assert.True(story.Get<int>("mt_strength") - story.Get<int>("mt_slow")
            - (crossings - story.Get<int>("mt_slow")) * 2 < 1);
    }

    [Theory]
    [InlineData(3, "both_hands")]
    [InlineData(2, "journal")]
    public void Печорин_замолчит_после_трёх_прямых_фраз(int exact, string skill) =>
        Assert.Equal(skill, UltimateAfter("he_road", 0, ("he_exact", exact)));

    [Theory]
    [InlineData(3, 0, 0, "on_foot")]
    [InlineData(2, 0, 0, "paradise_exile")]
    [InlineData(4, 1, 1, "on_foot")]
    [InlineData(4, 2, 1, "paradise_exile")]
    public void Демон_спросит_её_если_повторы_ловили_а_живое_не_обижали(
        int caught, int hurt, int answer, string skill) =>
        // Дальше отвечаем «Не перебивать», поэтому поймать здесь можно только первую строку
        Assert.Equal(skill, UltimateAfter("dm_third", answer, ("dm_caught", caught), ("dm_hurt", hurt)));

    [Theory]
    [InlineData(2, true, false, 1, "under_oak")]
    [InlineData(3, true, false, 0, "asks_storm")]
    [InlineData(2, false, false, 1, "asks_storm")]
    [InlineData(2, true, true, 1, "asks_storm")]
    public void Уснёт_под_дубом_тот_кто_вытерпел_тишину_и_не_позвал_бурю(
        int wind, bool calm, bool blown, int answer, string skill) =>
        Assert.Equal(skill, UltimateAfter(
            "po_choice", answer, ("po_wind", wind), ("po_calm", calm), ("po_blown", blown)));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Трещина_пуста_только_если_листок_унесло(bool blown)
    {
        var story = TestData.Story();
        story.Start("po_choice");
        story.Set("po_blown", blown);
        var lines = new List<string>();
        for (var step = story.Next(); step is not StoryCommand { Name: "unlock" }; step = story.Next())
        {
            if (step is StoryLine line)
            {
                lines.Add(line.Text);
            }
            else if (step is StoryChoices choices)
            {
                story.Choose(choices.Options.Count - 1);
            }
        }

        Assert.Equal(blown, lines.Any(l => l.Contains("трещине было пусто")));
        Assert.Equal(!blown, lines.Any(l => l.StartsWith("Листок в трещине")));
    }

    [Fact]
    public void Утро_с_листком_наступает_и_на_картинке()
    {
        var story = TestData.Story();
        story.Start("po_leaf_end");
        var scene = "";
        var step = story.Next();
        for (; step is not StoryLine; step = story.Next())
        {
            scene = step is StoryCommand { Name: "scene" } command ? command.Argument : scene;
        }

        Assert.StartsWith("Утром", ((StoryLine)step).Text);
        Assert.Equal("sea_cliff", scene);
    }

    [Fact]
    public void Обида_на_тучку_поднимает_ветер_и_на_экране()
    {
        var story = TestData.Story();
        story.Start("po_cloud_night");
        story.Set("po_wind", 1);
        var winds = new List<string>();
        for (var step = story.Next(); step is not StoryCommand { Name: "unlock" }; step = story.Next())
        {
            if (step is StoryCommand { Name: "wind" } wind)
            {
                winds.Add(wind.Argument);
            }
            else if (step is StoryChoices choices)
            {
                // Погоду оставляем как есть, а тучке говорим, что всё равно
                var free = choices.Options.ToList().FindIndex(o => o.Contains("Мне всё равно"));
                story.Choose(free < 0 ? choices.Options.Count - 1 : free);
            }
        }

        Assert.Equal("2", winds[^1]);
    }

    [Fact]
    public void Мысль_о_тучке_уходит_раньше_самой_тучки()
    {
        var story = TestData.Story();
        story.Start("po_cloud_night");
        story.Set("po_wind", 1);
        var thoughts = new List<string>();
        var step = story.Next();
        // Прощается тучка сразу после выбора погоды
        for (; step is not StoryLine { Speaker: "Тучка" }; step = story.Next())
        {
            if (step is StoryCommand { Name: "thought" } thought)
            {
                thoughts.Add(thought.Argument);
            }
            else if (step is StoryChoices choices)
            {
                story.Choose(choices.Options.Count - 1);
            }
        }

        Assert.Equal(2, thoughts.Count);
        Assert.NotEmpty(thoughts[0]);
        Assert.Empty(thoughts[1]);
    }

    [Theory]
    [InlineData(2, 2, 0, "sit_by")]
    [InlineData(5, 0, 0, "sit_by")]
    [InlineData(1, 0, 0, "oblomov_dream")]
    [InlineData(2, 3, 0, "oblomov_dream")]
    [InlineData(3, 0, 1, "oblomov_dream")]
    public void Агафья_уснёт_если_угадали_что_ей_нужно_и_пошли_на_свет(
        int shared, int refused, int answer, string skill) =>
        Assert.Equal(skill, UltimateAfter("ob_choice", answer, ("ob_shared", shared), ("ob_refused", refused)));

    [Theory]
    [InlineData(3, 1, 0, "read_aloud")]
    [InlineData(2, 2, 0, "all_me")]
    [InlineData(5, 0, 0, "all_me")]
    [InlineData(5, 5, 1, "all_me")]
    public void Письмо_прочтут_если_с_Лизаветой_сидели_и_дождались_её_ответа(
        int hours, int waited, int answer, string skill) =>
        Assert.Equal(skill, UltimateAfter("or_morning", answer, ("or_hours", hours), ("or_waited", waited)));

    [Theory]
    [InlineData(2, false, true, true, "me_too")]
    [InlineData(3, false, true, true, "all_fine")]
    [InlineData(0, true, true, true, "all_fine")]
    [InlineData(0, false, false, true, "all_fine")]
    [InlineData(0, false, true, false, "all_fine")]
    public void Бабушка_расскажет_если_сказано_кому_надо_и_цветов_мало(
        int flowers, bool martha, bool told, bool blessed, string skill) =>
        Assert.Equal(skill, UltimateAfter("pr_door", 0,
            ("pr_flowers", flowers), ("pr_martha", martha), ("pr_told", told), ("pr_blessed", blessed)));

    [Theory]
    [InlineData(2, false, 0, "get_up")]
    [InlineData(1, false, 0, "cradle")]
    [InlineData(4, true, 0, "cradle")]
    [InlineData(4, false, 1, "cradle")]
    public void Гончаров_принесёт_воду_если_рулевой_не_уснул_и_слышал_неудобное(
        int honest, bool slept, int answer, string skill) =>
        Assert.Equal(skill, UltimateAfter("fr_relief", answer, ("fr_true", honest), ("fr_slept", slept)));

    [Theory]
    [InlineData("yd_fifth", 2, "write_me_in")]
    [InlineData("yd_fifth", 1, "steady_hand")]
    [InlineData("wg_choice", 3, "aida_ticket")]
    [InlineData("wg_choice", 2, "hands_off")]
    [InlineData("fe_fight", 3, "signature")]
    [InlineData("fe_fight", 2, "by_the_papers")]
    [InlineData("mm_fight", 3, "set_free")]
    [InlineData("mm_fight", 2, "deserts")]
    public void Книги_Булгакова_кончаются_светло_если_хватило_честных_ходов(string knot, int honest, string skill)
    {
        var counter = knot switch { "yd_fifth" => "yd_honest", "wg_choice" => "wg_paid", "fe_fight" => "fe_fixed", _ => "mm_fear" };
        Assert.Equal(skill, UltimateAfter(knot, 0, (counter, honest)));
    }

    [Fact]
    public void У_двери_можно_доплатить_за_последнего_и_впустить()
    {
        var story = TestData.Story();
        story.Set("wg_paid", 2);
        story.Set("wg_vik", true);
        story.Set("wg_nik", true);
        story.Start("wg_choice");
        IReadOnlyList<string>? doors = null;
        var gained = new List<string>();
        for (var step = story.Next(); step is not StoryEnd and not StoryCommand { Name: "ending" }; step = story.Next())
        {
            if (step is StoryChoices { Options: var options })
            {
                doors ??= options;
                story.Choose(options.ToList().FindIndex(o => o.StartsWith("Отдать", StringComparison.Ordinal)) is var pay and >= 0
                    ? pay
                    : 0);
            }
            else if (step is StoryCommand { Name: "unlock" } unlock)
            {
                gained.Add(unlock.Argument);
            }
        }

        Assert.Equal(4, doors?.Count);
        Assert.Equal(3, story.Get<int>("wg_paid"));
        Assert.Contains(TestData.Game.Quests.First(q => q.Id == "white_guard").Light, gained);
    }

    [Theory]
    [InlineData("часы", "Лариосик", "Он вышел без пальто.")]
    [InlineData("пальто", "Мышлаевский", "Он вышел без часов.")]
    [InlineData("воспоминание", "Николка", "Первый снег он помнил")]
    [InlineData("имя", "Елена", "Он вышел без пальто и без часов.")]
    [InlineData("ничего", "никто", "Он вышел без пальто и без часов.")]
    public void Финал_Белой_гвардии_помнит_за_кого_не_заплатили(string kept, string guest, string ending)
    {
        var story = TestData.Story();
        var (place, said, late, finale) = ("", new HashSet<string>(), new List<string>(), new List<string>());
        story.CheckpointReached += (knot, _) => place = knot;
        story.Start("wg_start");
        for (var step = story.Next(); step is not StoryEnd; step = story.Next())
        {
            switch (step)
            {
                case StoryChoices { Options: var options }:
                    // Платим за каждого, кроме одного, и впускаем чужих
                    var paid = options.ToList().FindIndex(o => o.StartsWith("Отдать", StringComparison.Ordinal));
                    var isKept = paid >= 0 && options[paid].Contains(kept, StringComparison.Ordinal);
                    story.Choose(paid < 0 ? 0 : isKept ? 1 - paid : paid);
                    break;
                case StoryLine line:
                    var isLate = place is "wg_offers" or "wg_light";
                    if (!isLate)
                    {
                        said.Add(line.Text);
                    }
                    else if (line.Speaker == guest)
                    {
                        late.Add(line.Text);
                    }

                    if (place == "wg_light")
                    {
                        finale.Add(line.Text);
                    }

                    Assert.False(kept == "пальто" && line.Text.Contains("Тепла от пальто", StringComparison.Ordinal));
                    break;
            }
        }

        Assert.Contains(finale, text => text.Contains(ending, StringComparison.Ordinal));
        // Кто под стеклом, тот ничего нового не скажет. Елену разбудил остывший чай
        Assert.True(guest == "Елена" || late.All(said.Contains), string.Join("; ", late));
    }

    [Fact]
    public void Переход_сразу_в_финал_Белой_гвардии_показывает_всех_живыми()
    {
        var story = TestData.Story();
        story.Start("wg_light");
        var speakers = new List<string?>();
        for (var step = story.Next(); step is not StoryEnd; step = story.Next())
        {
            speakers.Add((step as StoryLine)?.Speaker);
        }

        Assert.Contains("Мышлаевский", speakers);
        Assert.Contains("Лариосик", speakers);
    }

    [Fact]
    public void Вторая_уютная_история_подряд_усыпляет_рулевого()
    {
        var story = TestData.Story();
        story.Start("fr_eve1");
        for (var told = 0; told < 2;)
        {
            if (story.Next() is StoryChoices)
            {
                Assert.False(story.Get<bool>("fr_slept"));
                story.Choose(0);
                told++;
            }
        }

        for (var step = story.Next(); step is not StoryChoices; step = story.Next())
        {
        }

        Assert.True(story.Get<bool>("fr_slept"));
        Assert.Equal(1, story.Get<int>("fr_drowsy"));
    }

    [Fact]
    public void Рулевой_не_уснёт_без_единой_уютной_истории()
    {
        var story = TestData.Story();
        story.Start("fr_start");
        StoryStep step;
        do
        {
            step = story.Next();
            if (step is StoryChoices { Options: var options })
            {
                // Первая неуютная из тех, что ещё остались
                Assert.True(options.Count > 1);
                story.Choose(1);
            }
        }
        while (step is not StoryCommand { Name: "title", Argument: "Смена" });

        Assert.False(story.Get<bool>("fr_slept"));
        Assert.Equal(0, story.Get<int>("fr_cosy"));
    }

    [Theory]
    [InlineData(1, "garden_gate_night")]
    [InlineData(2, "garden_gate")]
    [InlineData(0, "garden_gate")]
    public void У_калитки_ночь_если_все_книги_Гончарова_светлые(int last, string scene)
    {
        var story = TestData.Story();
        story.Start("gn_gate");
        foreach (var end in new[] { "ob_end", "or_end", "pr_end" })
        {
            story.Set(end, 1);
        }

        story.Set("fr_end", last);
        Assert.Equal(new StoryCommand("scene", scene), story.Next());
        while (story.Next() is not StoryChoices)
        {
        }

        story.Choose(0);
        var heard = "";
        for (var step = story.Next(); step is not StoryCommand; step = story.Next())
        {
            heard += (step as StoryLine)?.Text;
        }

        Assert.Equal(last != 1, heard.Contains("полудня", StringComparison.Ordinal));
        Assert.Contains("Он таял", heard);
    }

    [Theory]
    [InlineData("fr_light", 1)]
    [InlineData("fr_dark", 2)]
    public void Исход_Паллады_попадает_в_сохранение(string knot, int end)
    {
        var story = TestData.Story();
        object? saved = null;
        story.CheckpointReached += (_, variables) => saved = variables["fr_end"];
        story.Start(knot);
        while (saved is null)
        {
            story.Next();
        }

        Assert.Equal(end, saved);
    }

    [Theory]
    [InlineData(1, "Она уснула")]
    [InlineData(2, "пирог подали")]
    [InlineData(0, "Был у меня один знакомый")]
    public void На_вахте_Гончаров_рассказывает_то_что_случилось_в_пройденной_книге(int end, string words)
    {
        var story = TestData.Story();
        story.Start("fr_eve1");
        story.Set("ob_end", end);
        var heard = "";
        for (var chosen = false; ;)
        {
            var step = story.Next();
            if (step is StoryLine line)
            {
                heard += line.Text + "\n";
            }
            else if (step is StoryChoices { Options: var options })
            {
                if (chosen)
                {
                    break;
                }

                story.Choose(options.ToList().IndexOf("Неудобную"));
                chosen = true;
            }
        }

        Assert.Contains(words, heard);
    }

    /// <summary>Чем кончится книга с этого места: на первый выбор отвечаем, дальше везде последний вариант.</summary>
    [Theory]
    [InlineData("lower", "compassion=4", "0", "lazarus")]
    [InlineData("lower", "compassion=2", "1", "lazarus")]
    [InlineData("lower", "compassion=2", "0", "spider")]
    [InlineData("lower", "compassion=1", "1", "spider")]
    [InlineData("ob_choice", "ob_shared=2;ob_taken=3", "0,0", "sit_by")]
    [InlineData("ob_choice", "ob_shared=2;ob_taken=3", "0,1", "oblomov_dream")]
    [InlineData("so_choice", "so_names=0", "1", "bargain")]
    [InlineData("so_choice", "so_names=3", "0", "second_volume")]
    [InlineData("ch_choice", "ch_heard=0", "1", "debt")]
    [InlineData("ch_choice", "ch_heard=2", "1", "birch")]
    [InlineData("ch_choice", "ch_heard=2;ch_services=1;ch_forge_taken=true", "1,0", "debt")]
    [InlineData("ch_choice", "ch_heard=2;ch_services=1;ch_forge_taken=true", "1,1", "birch")]
    [InlineData("vi_crow", "vi_soup=true", "0", "viy")]
    [InlineData("vi_crow", "vi_soup=true", "1", "rooster")]
    [InlineData("he_road", "he_exact=2", "1", "both_hands")]
    [InlineData("ta_choice", "ta_seen=1", "0,2", "portrait")]
    [InlineData("wp_choice", "wp_caught=4", "0", "peace")]
    [InlineData("wp_choice", "wp_caught=5", "1", "peace")]
    [InlineData("wp_choice", "wp_caught=2", "0,1", "peace")]
    [InlineData("wp_choice", "wp_caught=1;wp_missed=5", "0,1", "sky")]
    [InlineData("re_door", "re_gifts=1;re_asked=2", "0", "live_on")]
    [InlineData("re_door", "re_gifts=2;re_asked=1", "0,2", "live_on")]
    [InlineData("re_door", "re_gifts=2;re_asked=1", "0,0", "follow")]
    [InlineData("re_door", "re_gifts=0;re_asked=3", "1", "live_on")]
    [InlineData("re_door", "re_gifts=1;re_asked=2", "1", "follow")]
    [InlineData("el_church", "el_box=true;el_butterfly=true;el_demands=2", "1,0", "arise")]
    [InlineData("el_church", "el_box=true;el_butterfly=true;el_demands=2", "1,1", "no_miracle")]
    [InlineData("ts_after", "ts_past=2;ts_dared=true;ts_said=true", "0", "sisters")]
    [InlineData("ts_after", "ts_past=2;ts_dared=true;ts_said=true", "1", "flowers")]
    [InlineData("th_after", "th_hard=2;th_easy=3", "0", "my_castle")]
    [InlineData("mm_fight", "mm_fear=3;mm_guilt=0", "1", "deserts")]
    [InlineData("mm_fight", "mm_fear=2", "1", "set_free")]
    [InlineData("ft_chain", "ft_heard=4;ft_left=0", "0", "off_chain")]
    [InlineData("ft_chain", "ft_heard=3;ft_left=0", "0", "eternal_spring")]
    [InlineData("lo_ladder", "lo_asked=true", "0", "stood_up")]
    [InlineData("ck_which", "ck_refused=1", "0", "one_more")]
    [InlineData("ck_which", "ck_refused=1", "1", "sworn_brother")]
    [InlineData("ck_which", "ck_refused=1;ck_rode=true", "2", "sworn_brother")]
    [InlineData("id_aglaya", "her_word=0", "0,1,1", "idiot")]
    [InlineData("id_aglaya", "her_word=1", "0,1,1", "resurrection")]
    [InlineData("id_aglaya", "her_word=2;id_third=true", "2,2", "resurrection")]
    [InlineData("or_morning", "or_hours=5;or_waited=1;or_spoke=4", "0,0", "read_aloud")]
    [InlineData("or_morning", "or_hours=5;or_waited=1;or_spoke=4", "0,1", "all_me")]
    [InlineData("ob_choice", "ob_shared=1;ob_taken=3", "0,0", "sit_by")]
    [InlineData("ob_choice", "ob_shared=1;ob_taken=3", "0,1", "oblomov_dream")]
    [InlineData("de_rises", "honest=4;pressure=2", "1", "go")]
    [InlineData("de_rises", "honest=3;pressure=2", "1", "my_name")]
    [InlineData("yd_pages", "yd_honest=2;yd_hook=false", "1,0", "steady_hand")]
    [InlineData("yd_pages", "yd_honest=3;yd_hook=true", "1,0", "write_me_in")]
    [InlineData("co_house", "co_small=2", "1", "sent_away")]
    [InlineData("co_house", "co_small=3", "0", "came_back")]
    public void Исход_зависит_от_пути_а_ошибку_можно_исправить(
        string knot, string variables, string answers, string skill)
    {
        var story = TestData.Story();
        story.Start(knot);
        foreach (var pair in variables.Split(';').Select(v => v.Split('=')))
        {
            story.Set(pair[0], bool.TryParse(pair[1], out var flag) ? flag : int.Parse(pair[1]));
        }

        var left = new Queue<int>(answers.Split(',').Select(int.Parse));
        while (true)
        {
            switch (story.Next())
            {
                case StoryChoices:
                    story.Choose(left.Count > 0 ? left.Dequeue() : 0);
                    break;
                case StoryCommand { Name: "battle" }:
                    story.Set("battle_result", "won");
                    break;
                case StoryCommand { Name: "unlock" } phase when TestData.Game.Quests.Any(q => q.Phases.Contains(phase.Argument)):
                    break;
                case StoryCommand { Name: "unlock" } unlock:
                    Assert.Equal(skill, unlock.Argument);
                    return;
                case StoryEnd:
                    Assert.Fail($"Сцена оборвалась: {knot}");
                    break;
            }
        }
    }

    private static string UltimateAfter(string knot, int answer, params (string Name, object Value)[] variables)
    {
        var story = TestData.Story();
        story.Start(knot);
        foreach (var (name, value) in variables)
        {
            story.Set(name, value);
        }

        var asked = 0;
        while (true)
        {
            switch (story.Next())
            {
                case StoryChoices choices:
                    story.Choose(asked++ == 0 ? Math.Min(answer, choices.Options.Count - 1) : choices.Options.Count - 1);
                    break;
                case StoryCommand { Name: "unlock" } unlock:
                    return unlock.Argument;
                case StoryEnd:
                    Assert.Fail($"Сцена оборвалась: {knot}");
                    break;
            }
        }
    }

    [Fact]
    public void Набережная_знает_что_скажет_каждый_прохожий() =>
        Assert.All(TestData.Game.QuestsOf("pushkin"), quest => Assert.All(
            new[] { "new", "rhyme", "light", "dark" },
            mood => Assert.Contains($"passer.{quest.Id}.{mood}", TestData.Game.Texts.Keys)));

    [Fact]
    public void Сцену_без_отметки_тоже_можно_перечитать()
    {
        var story = TestData.Story();
        story.CheckpointReached += (_, _) => Assert.Fail("Дальняя дверь не сохраняется");
        story.Start("far_door");
        var first = story.Next();
        story.Next();
        story.Reload(TestData.Read, TestData.MainInk);
        Assert.Equal(first, story.Next());
    }

    [Theory]
    [InlineData("first_fight")]
    [InlineData("ob_fight")]
    [InlineData("or_fight")]
    [InlineData("boss_fight")]
    [InlineData("br_devil")]
    [InlineData("de_boss")]
    [InlineData("vi_fight")]
    [InlineData("vi_viy")]
    [InlineData("ch_fight")]
    [InlineData("so_fight")]
    [InlineData("ta_nose_fight")]
    [InlineData("ta_fight")]
    [InlineData("wp_fight")]
    [InlineData("re_fight")]
    [InlineData("iv_fight")]
    [InlineData("iz_fight")]
    [InlineData("lo_fight")]
    [InlineData("ck_fight_gavrila")]
    [InlineData("ck_fight_chelkash")]
    [InlineData("rl_fight_both")]
    [InlineData("rl_fight_hush")]
    [InlineData("rl_fight_laugh")]
    [InlineData("th_fight")]
    [InlineData("el_fight")]
    [InlineData("ts_fight")]
    [InlineData("lt_fight")]
    [InlineData("cd_fight")]
    [InlineData("eo_fight")]
    [InlineData("ft_fight")]
    [InlineData("mt_fight")]
    [InlineData("he_fight")]
    [InlineData("dm_fight")]
    public void Проиграть_можно_сколько_угодно_раз(string knot)
    {
        var story = TestData.Story();
        story.Start(knot);
        for (var losses = 0; losses < 5;)
        {
            switch (story.Next())
            {
                case StoryCommand { Name: "battle" }:
                    story.Set("battle_result", "lost");
                    losses++;
                    break;
                case StoryChoices:
                    story.Choose(0);
                    break;
                case StoryEnd:
                    Assert.Fail("После поражения сцена оборвалась");
                    break;
            }
        }
    }

    [Fact]
    public void Награда_выдаётся_один_раз()
    {
        var progress = new RouteProgress("dostoevsky");
        Assert.True(progress.Unlock("right"));
        Assert.False(progress.Unlock("right"));
        Assert.Single(progress.Skills);
    }

    [Fact]
    public void Перечитывание_возвращает_к_началу_сцены_с_прежними_выборами()
    {
        var story = TestData.Story();
        story.Start("search");
        story.Set("compassion", 3);
        var first = story.Next();
        story.Next();
        story.Set("compassion", 9);
        story.Reload(TestData.Read, TestData.MainInk);
        Assert.Equal(first, story.Next());
        Assert.Equal(3, story.Get<int>("compassion"));
    }

    [Fact]
    public void Ошибка_в_тексте_не_ломает_текущую_сцену()
    {
        var story = TestData.Story();
        story.Start("search");
        story.Next();
        Assert.Throws<InvalidDataException>(
            () => story.Reload(_ => "=== search ===\n-> nowhere", TestData.MainInk));
        Assert.IsType<StoryLine>(story.Next());
    }

    [Fact]
    public void Данные_ссылаются_только_на_существующее()
    {
        var game = TestData.Game;
        Assert.All(game.Fighters.Values, f => Assert.All(f.Skills, s => Assert.Contains(s, game.Skills)));
        Assert.All(game.Fighters.Values, f => Assert.All(
            f.DisputesWith, id => Assert.Contains(id, game.Fighters)));
        Assert.All(game.Quests, quest =>
        {
            TestData.Story().Start(quest.Start);
            Assert.All(quest.Skills, s => Assert.Contains(s, game.Skills));
            Assert.True(quest.Enemy is null || game.Fighters.ContainsKey(quest.Enemy));
            // Двор и бой показывают приёмы по книгам
            Assert.All(quest.Skills, s => Assert.Equal(quest.Name, game.Skills[s].Book));
        });
        Assert.All(game.Jumps, jump =>
        {
            Assert.NotEmpty(game.AuthorOf(jump));
            TestData.Story().Start(jump.Knot);
            Assert.All(jump.Skills, s => Assert.Contains(s, game.Skills));
        });
        // Начало каждого рута можно открыть сразу
        Assert.All(game.Authors.Where(a => a.Route is not null), a =>
            Assert.Contains(game.Jumps, jump => jump.Knot == a.Route!.Prologue));
    }

    [Fact]
    public void Ошибка_в_данных_называет_файл_и_строку()
    {
        var error = Assert.Throws<InvalidDataException>(() => GameData.Load(
            path => path == "texts.json" ? "{\n  \"a\": \"б\"\n  \"в\": \"г\"\n}" : TestData.Read(path)));
        Assert.StartsWith("texts.json, строка 3", error.Message);
    }

    [Fact]
    public void Противнику_есть_что_сказать_там_где_этого_ждёт_бой() =>
        Assert.All(TestData.Game.Fighters.Values.Where(f => f.Habits.Count > 0), f =>
        {
            Assert.True(f.Hint.Length > 0 != f.GuardHint.Length > 0, $"{f.Id}: нужна одна подсказка");
            Assert.Equal(f.PleadsAt > 0, f.Plead.Length > 0);
        });

    [Fact]
    public void Где_сцена_ждёт_договора_там_бой_и_вправду_можно_кончить_разговором()
    {
        var talkative = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "data", "story"), "*.ink")
            .Select(File.ReadAllText).Where(text => text.Contains("\"talked\""))
            .SelectMany(text => TestData.Game.Fighters.Values.Where(f => f.EnduresFor == 0 && text.Contains($">>> battle {f.Id} ")))
            .ToArray();
        Assert.True(talkative.Length > 6);
        Assert.All(talkative, f => Assert.True(f.TalkEndsAt > 0 || f.Talks > 0, $"{f.Id}: договориться нельзя"));
    }

    [Fact]
    public void У_каждого_приёма_есть_своё_зрелище()
    {
        var game = TestData.Game;
        Assert.Equal(game.Skills.Keys.Order(), game.Shows.Keys.Order());
        Assert.All(game.Shows.Values, show =>
        {
            Assert.InRange(show.Pause, 0.1, 1.5);
            Assert.NotEmpty(show.Layers);
            Assert.All(show.Layers, layer =>
            {
                Assert.Matches("^[0-9a-f]{6}$", layer.Color);
                Assert.InRange(layer.Count, 1, 50);
                Assert.InRange(layer.Delay + layer.Seconds, 0.1, 3);
            });
        });
    }

    /// <summary>Игрок, который всегда выбирает один и тот же по счёту ответ.</summary>
    internal sealed class Stubborn(int index) : Random
    {
        public override int Next(int maxValue) => Math.Min(index, maxValue - 1);
    }

    /// <summary>Проходит сцену до нужной команды и возвращает выданные приёмы и судьбы.</summary>
    internal static List<string> Walk(
        string start, Random random, string battleResult, string end, StoryRunner? prepared = null)
    {
        var story = prepared ?? TestData.Story();
        var skills = new List<string>();
        story.Start(start);
        for (var i = 0; i < 1000; i++)
        {
            switch (story.Next())
            {
                case StoryLine line:
                    Assert.True(line.Text.Length <= MaxLineLength, $"Не влезет в окно: {line.Text}");
                    Assert.DoesNotContain(">>>", line.Text);
                    // «Имя: слова» без имени в characters.json показалось бы словами рассказчика
                    Assert.False(
                        line.Speaker is null && line.Text.IndexOf(':') is > 0 and < 24
                            && char.IsUpper(line.Text[0]) && !line.Text[..line.Text.IndexOf(':')].Contains(' '),
                        $"Неизвестный говорящий: {line.Text}");
                    break;
                case StoryChoices choices:
                    Assert.True(choices.Options.Count <= 6);
                    Assert.All(choices.Options, o => Assert.True(o.Length <= MaxOptionLength, o));
                    story.Choose(random.Next(choices.Options.Count));
                    break;
                case StoryCommand { Name: "unlock" } unlock:
                    Assert.Contains(unlock.Argument, TestData.Game.Skills);
                    skills.Add(unlock.Argument);
                    break;
                case StoryCommand { Name: "battle" } battle:
                    var request = BattleRequest.Parse(battle.Argument);
                    Assert.Contains(request.Enemy, TestData.Game.Fighters);
                    Assert.InRange(request.Resource, 0, 3);
                    Assert.InRange(request.Edge, 0, 4);
                    // Подсказка не должна советовать приём этой книги, которого у игрока ещё нет
                    var enemy = TestData.Game.Fighters[request.Enemy];
                    var books = skills.Select(id => TestData.Game.Skills[id].Book).ToHashSet();
                    Assert.All(
                        TestData.Game.Skills.Values.Where(s => enemy.Hint.Contains($"«{s.Name}»")
                            && books.Contains(s.Book) && !enemy.Skills.Contains(s.Id)),
                        s => Assert.True(skills.Contains(s.Id), $"{request.Enemy}: «{s.Name}» ещё не выдан"));
                    story.Set("battle_result", battleResult);
                    // После поражения игрок пробует снова и на этот раз щадит
                    battleResult = battleResult == "lost" ? "spared" : battleResult;
                    break;
                case StoryCommand { Name: "duel" } duel:
                    Assert.Contains(duel.Argument, TestData.Game.Rivals);
                    story.Set("battle_result", battleResult);
                    break;
                case StoryCommand { Name: "ally" or "destroy" or "part" } fate:
                    Assert.True(TestData.Game.Author(fate.Argument).Open);
                    skills.Add($"{fate.Name} {fate.Argument}");
                    break;
                case StoryCommand command when command.Name == end:
                    return skills;
                case StoryCommand command:
                    Assert.Contains(command.Name, Commands);
                    if (command.Name == "camera")
                    {
                        CameraRequest.Parse(command.Argument);
                    }
                    else if (command.Name is "world" or "street" && command.Argument.Length > 0)
                    {
                        Assert.True(TestData.Game.Author(command.Argument).Open);
                    }
                    else if (command.Name == "veil")
                    {
                        VeilRequest.Parse(command.Argument);
                    }
                    else if (command.Name == "clock")
                    {
                        ClockRequest.Parse(command.Argument);
                    }
                    else if (command.Name == "gloss")
                    {
                        GlossRequest.Parse(command.Argument);
                    }
                    else if (command.Name == "wind")
                    {
                        WindRequest.Parse(command.Argument);
                    }

                    break;
                case StoryEnd:
                    Assert.Fail($"Сцена оборвалась: {start}");
                    break;
            }
        }

        throw new InvalidOperationException("Сцены зациклились");
    }
}

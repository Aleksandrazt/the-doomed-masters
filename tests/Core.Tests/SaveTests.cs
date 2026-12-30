using DoomedMasters.Core.State;
using DoomedMasters.Core.Story;

namespace DoomedMasters.Core.Tests;

[Collection(TestData.Ink)]
public class SaveTests
{
    private static Quest Quest(string id) => TestData.Game.Quests.Single(q => q.Id == id);

    [Fact]
    public void Сохранение_возвращает_к_той_же_сцене_с_теми_же_выборами()
    {
        var progress = new RouteProgress("dostoevsky");
        var story = TestData.Story();
        story.CheckpointReached += (knot, variables) => progress.Reach("crime", knot, variables);
        story.Start("search");
        story.Set("compassion", 3);
        story.Set("numbed", true);
        var first = story.Next();
        progress.Unlock("right");

        var loaded = RouteProgress.From(SaveData.Parse(progress.ToSave(DateTime.Now).ToJson()), TestData.Game);
        Assert.Equal(("crime", "search"), (loaded.Current, loaded.CheckpointOf("crime")));
        Assert.Equal(["right"], loaded.Skills);
        var again = TestData.Story();
        again.Restore(loaded.Variables);
        again.Start("search");
        Assert.Equal(first, again.Next());
        Assert.Equal(3, again.Get<int>("compassion"));
        Assert.True(again.Get<bool>("numbed"));
    }

    [Fact]
    public void Брошенный_квест_ждёт_на_своей_сцене_пока_идёт_другой()
    {
        var progress = new RouteProgress("dostoevsky");
        var none = new Dictionary<string, object>();
        progress.Reach("brothers", "br_table", none);
        progress.LeaveToYard();
        progress.Reach("demons", "de_liza", none);
        progress.Unlock("go");
        progress.Finish("demons");
        Assert.Equal("br_table", progress.CheckpointOf("brothers"));
        Assert.Equal(QuestOutcome.None, progress.OutcomeOf(Quest("brothers")));
        Assert.Equal(QuestOutcome.Light, progress.OutcomeOf(Quest("demons")));
        Assert.Null(progress.CheckpointOf("demons"));
    }

    [Fact]
    public void Книгу_можно_оставить_между_фазами_и_вернуться_после_другой()
    {
        var progress = new RouteProgress("dostoevsky");
        progress.Unlock("devil");
        progress.Reach("brothers", "br_table", new Dictionary<string, object>());
        progress.LeaveToYard();

        progress.Reach("demons", "de_start", new Dictionary<string, object>());
        foreach (var skill in new[] { "temptation", "demons", "my_name" })
        {
            progress.Unlock(skill);
        }

        progress.Finish("demons");
        var loaded = RouteProgress.From(progress.ToSave(DateTime.UnixEpoch), TestData.Game);

        Assert.Equal("br_table", loaded.CheckpointOf("brothers"));
        Assert.False(loaded.IsFinished("brothers"));
        Assert.Equal(QuestOutcome.Dark, loaded.OutcomeOf(Quest("demons")));
        Assert.Null(loaded.CheckpointOf("demons"));
    }

    [Fact]
    public void Убранную_из_текстов_сцену_видно_до_перехода_к_ней()
    {
        var story = TestData.Story();
        Assert.True(story.Has("br_table"));
        Assert.False(story.Has("fi_boss"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ \"version\": 1, \"skills\": [")]
    [InlineData("{ \"version\": 99 }")]
    [InlineData("null")]
    [InlineData("{ \"version\": 1, \"skills\": null }")]
    [InlineData("{ \"version\": 1, \"skills\": [\"brother\", null] }")]
    [InlineData("{ \"version\": 1, \"checkpoints\": { \"idiot\": null } }")]
    [InlineData("{ \"version\": 1, \"variables\": { \"numbed\": null } }")]
    [InlineData("{ \"version\": 1, \"variables\": { \"compassion\": 1e999 } }")]
    public void Испорченное_сохранение_объясняет_себя(string json) =>
        Assert.Throws<InvalidDataException>(() => SaveData.Parse(json));

    [Fact]
    public void Убранные_книги_и_приёмы_пропускаются_а_остальное_цело()
    {
        var save = new SaveData
        {
            Hero = "dostoevsky",
            Current = "finale",
            Skills = ["right", "нет_такого"],
            Finished = ["prologue", "crime", "finale"],
            Checkpoints = new Dictionary<string, string>
            {
                ["finale"] = "fi_boss",
                ["demons"] = "de_liza",
            },
        };
        var progress = RouteProgress.From(save, TestData.Game);
        Assert.Equal("", progress.Current);
        Assert.Equal(["right"], progress.Skills);
        Assert.True(progress.IsFinished("crime"));
        Assert.False(progress.IsFinished("finale"));
        Assert.Null(progress.CheckpointOf("finale"));
        Assert.Equal("de_liza", progress.CheckpointOf("demons"));
    }

    [Fact]
    public void Старое_сохранение_первой_версии_читается()
    {
        // Этот текст менять нельзя: так выглядят файлы, которые уже есть у игроков
        const string old = """
            {
              "version": 1,
              "savedAt": "2026-12-27T10:00:00",
              "current": "idiot",
              "skills": ["brother"],
              "finished": ["crime"],
              "checkpoints": { "idiot": "id_search" },
              "variables": { "her_word": 2, "numbed": true, "battle_result": "won", "исчезла": 1 }
            }
            """;
        var progress = RouteProgress.From(SaveData.Parse(old), TestData.Game);
        var story = TestData.Story();
        story.Restore(progress.Variables);
        story.Start(progress.CheckpointOf("idiot")!);
        Assert.IsType<StoryCommand>(story.Next());
        Assert.Equal(2, story.Get<int>("her_word"));
        // В первой версии играли только за Достоевского
        Assert.Equal("dostoevsky", progress.Hero);
        Assert.Equal(SaveData.CurrentVersion, progress.ToSave(DateTime.Now).Version);
    }

    [Fact]
    public void Сохранение_помнит_стоял_ли_герой_на_экране()
    {
        var none = new Dictionary<string, object>();
        var progress = new RouteProgress("bulgakov");
        progress.Reach("white_guard", "wg_lariosik", none, isHeroShown: true);
        progress.Reach("young_doctor", "yd_start", none);
        var loaded = RouteProgress.From(SaveData.Parse(progress.ToSave(DateTime.Now).ToJson()), TestData.Game);
        Assert.True(loaded.IsHeroShownIn("white_guard"));
        Assert.False(loaded.IsHeroShownIn("young_doctor"));

        // Сцена могла спрятать героя, тогда и после загрузки его быть не должно
        loaded.Reach("white_guard", "wg_cup", none, isHeroShown: false);
        Assert.False(loaded.IsHeroShownIn("white_guard"));
    }

    [Fact]
    public void Старое_сохранение_второй_версии_читается()
    {
        // Этот текст менять нельзя: так выглядят файлы, которые уже есть у игроков
        const string old = """
            {
              "version": 2,
              "savedAt": "2026-12-29T10:00:00",
              "hero": "bulgakov",
              "current": "white_guard",
              "skills": [],
              "finished": ["prologue"],
              "checkpoints": { "white_guard": "wg_lariosik" },
              "variables": { "wg_paid": 1 }
            }
            """;
        var progress = RouteProgress.From(SaveData.Parse(old), TestData.Game);
        Assert.Equal(("bulgakov", "wg_lariosik"), (progress.Hero, progress.CheckpointOf("white_guard")));
        Assert.False(progress.IsHeroShownIn("white_guard"));
        Assert.Equal(SaveData.CurrentVersion, progress.ToSave(DateTime.Now).Version);
    }

    [Fact]
    public void Гость_сохраняет_место_и_в_чужих_книгах()
    {
        var progress = new RouteProgress("gogol");
        progress.Reach("souls", "so_start", new Dictionary<string, object>());
        progress.Reach("crime", "stairs", new Dictionary<string, object>());
        progress.Reach("viy", "vi_start", new Dictionary<string, object>());
        var loaded = RouteProgress.From(SaveData.Parse(progress.ToSave(DateTime.Now).ToJson()), TestData.Game);
        Assert.Equal(("gogol", "viy"), (loaded.Hero, loaded.Current));
        Assert.Equal("so_start", loaded.CheckpointOf("souls"));
        Assert.Equal("stairs", loaded.CheckpointOf("crime"));
    }

    [Fact]
    public void Старое_сохранение_третьей_версии_читается()
    {
        // Этот текст менять нельзя: так выглядят файлы, которые уже есть у игроков
        const string old = """
            {
              "version": 3,
              "savedAt": "2026-12-30T10:00:00",
              "hero": "tolstoy",
              "current": "anna",
              "skills": ["toy"],
              "finished": ["prologue"],
              "checkpoints": { "anna": "an_station" },
              "heroShown": ["anna"],
              "variables": { "an_told": 1 }
            }
            """;
        var progress = RouteProgress.From(SaveData.Parse(old), TestData.Game);
        Assert.Equal(("tolstoy", "an_station"), (progress.Hero, progress.CheckpointOf("anna")));
        Assert.False(progress.Travels.IsGuest);
        Assert.Equal(Fate.Open, progress.Travels.FateOf("gogol"));
        Assert.Equal(SaveData.CurrentVersion, progress.ToSave(DateTime.Now).Version);
    }

    [Fact]
    public void Отношения_с_писателями_переживают_сохранение()
    {
        var progress = new RouteProgress("tolstoy");
        var travels = progress.Travels;
        travels.Visit("gogol");
        travels.Meet("gogol");
        travels.LoseTo("gogol");
        travels.Witness("rooster");
        progress.Finish("viy");
        travels.Unite("chekhov");
        travels.Unite("gorky");
        travels.Part("gorky");
        travels.Destroy("pushkin");
        travels.Answer("wr_demand_chekhov_goncharov");
        travels.Finish(Ending.Tragedy);
        var loaded = RouteProgress.From(SaveData.Parse(progress.ToSave(DateTime.Now).ToJson()), TestData.Game);
        var again = loaded.Travels;
        Assert.Equal(("gogol", true, true), (again.Place, again.HasMet("gogol"), again.WasBeatenBy("gogol")));
        Assert.Equal(QuestOutcome.Light, loaded.OutcomeOf(Quest("viy")));
        Assert.DoesNotContain("rooster", loaded.Skills);
        Assert.Equal(
            (Fate.Ally, Fate.Broken, Fate.Destroyed),
            (again.FateOf("chekhov"), again.FateOf("gorky"), again.FateOf("pushkin")));
        Assert.True(again.HasAnswered("wr_demand_chekhov_goncharov"));
        Assert.Equal(Ending.Tragedy, again.Ending);
    }

    [Fact]
    public void Книга_с_пропавшей_сценой_начинается_без_прежнего_исхода()
    {
        var progress = new RouteProgress("tolstoy");
        progress.Travels.Visit("dostoevsky");
        progress.Travels.Witness("resurrection");
        progress.Reach("idiot", "id_removed", new Dictionary<string, object>());
        var book = Quest("idiot");
        progress.StartOver(book);
        Assert.Null(progress.CheckpointOf("idiot"));
        progress.Travels.Witness("idiot");
        progress.Finish("idiot");
        Assert.Equal((false, true), (progress.HasReached(book.Light!), progress.HasReached(book.Dark!)));
    }

    [Theory]
    [InlineData("null")]
    [InlineData("{ \"place\": \"gogol\", \"fates\": null }")]
    [InlineData("{ \"witnessed\": [null] }")]
    [InlineData("{ \"fates\": { \"gogol\": null } }")]
    public void Испорченные_отношения_объясняют_себя(string travels) =>
        Assert.Throws<InvalidDataException>(
            () => SaveData.Parse($"{{ \"version\": 4, \"hero\": \"gogol\", \"travels\": {travels} }}"));

    [Fact]
    public void Виденные_финалы_копятся_и_читаются_обратно()
    {
        var gallery = new Gallery().With("gogol", Ending.Triumph).With("gogol", Ending.Compromise)
            .With("gogol", Ending.Triumph);
        Assert.Equal([Ending.Compromise, Ending.Triumph], Gallery.Parse(gallery.ToJson()).Of("gogol"));
        Assert.Empty(gallery.Of("chekhov"));
        Assert.Throws<InvalidDataException>(() => Gallery.Parse("{"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("unknown")]
    public void Сохранение_ненаписанного_рута_объясняет_себя(string hero) =>
        Assert.Throws<InvalidDataException>(
            () => RouteProgress.From(new SaveData { Hero = hero }, TestData.Game));
}

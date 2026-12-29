using DoomedMasters.Core.Battle;
using DoomedMasters.Core.State;
using DoomedMasters.Core.Story;

namespace DoomedMasters.Core.Tests;

/// <summary>Настоящие данные игры: тесты проверяют то, что увидит игрок.</summary>
internal static class TestData
{
    /// <summary>Библиотека ink не выдерживает работы в нескольких потоках.</summary>
    public const string Ink = "ink";

    public const string MainInk = "story/main.ink";

    public static GameData Game { get; } = GameData.Load(Read);

    public static string Read(string path) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", path));

    // Компиляция сюжета долгая, а проходов в тестах сотни
    private static readonly StoryRunner Compiled =
        new(Read, MainInk, Game.Characters.Select(c => c.Name));

    public static StoryRunner Story() => Compiled.Fresh();

    public static Duel Fight(string enemy, string[] skills, int seed = 1, int resource = 0) =>
        Fight(Game.Fighters[enemy], skills, seed, resource);

    public static Duel Fight(FighterProfile enemy, string[] skills, int seed, int resource,
        string? hero = null) =>
        new(Game.Fighters[hero ?? HeroOf(enemy)] with { Skills = skills },
            enemy.Facing(skills.Length), Game.Skills, new Random(seed), resource);

    /// <summary>Чьими глазами смотрят на этого противника, если не сказано иначе: хозяина книги.</summary>
    private static string HeroOf(FighterProfile enemy) => Game.Quests.First(q =>
        q.Enemy == enemy.Id
        || Game.Fighters[enemy.Id].Skills.Any(s => Game.Skills[s].Book == q.Name)).Author;
}

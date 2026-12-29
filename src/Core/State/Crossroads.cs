namespace DoomedMasters.Core.State;

/// <summary>Разговор, которого не избежать: он начнётся сам, как только игрок выйдет на карту.</summary>
/// <param name="Knot">Узел сцены.</param>
/// <param name="Id">По этому имени запоминают, что разговор состоялся; пусто у финала.</param>
/// <param name="Ending">Какой это финал; null, если рут ещё не кончается.</param>
public sealed record CrossroadsTalk(string Knot, string Id, Ending? Ending = null);

/// <summary>Правила встреч: когда возможен союз, кто потребует ответа и когда рут кончается.</summary>
public static class Crossroads
{
    /// <summary>Сколько книг писателя гость прошёл на светлый исход.</summary>
    public static int LightBooks(GameData game, RouteProgress progress, string author) =>
        game.QuestsOf(author).Count(q => progress.OutcomeOf(q) == QuestOutcome.Light);

    /// <summary>Можно ли договориться: все его книги пройдены светло, и он ещё не уходил.</summary>
    public static bool CanUnite(GameData game, RouteProgress progress, string author) =>
        progress.Travels.FateOf(author) == Fate.Open
        && LightBooks(game, progress, author) == game.QuestsOf(author).Count();

    /// <summary>Все союзники в порядке экрана выбора.</summary>
    public static IEnumerable<string> Allies(GameData game, RouteProgress progress) =>
        Others(game, progress).Where(id => progress.Travels.FateOf(id) == Fate.Ally);

    /// <summary>Ближайший разговор, который уже нельзя отложить, или null.</summary>
    public static CrossroadsTalk? NextTalk(GameData game, RouteProgress progress) =>
        Demand(game, progress) ?? Quarrel(game, progress) ?? Finale(game, progress);

    /// <summary>Союзник требует ответа за того, кто был ему дорог.</summary>
    private static CrossroadsTalk? Demand(GameData game, RouteProgress progress) => (
        from ally in Allies(game, progress)
        from bond in game.Relations.Bonds
        let lost = bond.Other(ally)
        where lost is not null && progress.Travels.FateOf(lost) == Fate.Destroyed
        select Unheard(progress, $"wr_demand_{ally}_{lost}")).FirstOrDefault(t => t is not null);

    /// <summary>Двое союзников не могут сидеть за одним столом.</summary>
    private static CrossroadsTalk? Quarrel(GameData game, RouteProgress progress) => game.Relations.Quarrels
        .Where(q => progress.Travels.FateOf(q.First) == Fate.Ally
            && progress.Travels.FateOf(q.Second) == Fate.Ally)
        .Select(q => Unheard(progress, $"wr_quarrel_{q.First}_{q.Second}"))
        .FirstOrDefault(t => t is not null);

    private static CrossroadsTalk? Unheard(RouteProgress progress, string knot) =>
        progress.Travels.HasAnswered(knot) ? null : new CrossroadsTalk(knot, knot);

    private static CrossroadsTalk? Finale(GameData game, RouteProgress progress)
    {
        var fates = Others(game, progress).Select(progress.Travels.FateOf).ToArray();
        if (progress.Travels.Ending is not null || fates.Any(f => f is Fate.Open or Fate.Broken))
        {
            return null;
        }

        var ending = fates.All(f => f == Fate.Ally) ? Ending.Compromise
            : fates.All(f => f == Fate.Destroyed) ? Ending.Triumph
            : Ending.Tragedy;
        return new CrossroadsTalk(
            $"fi_{progress.Hero}_{ending.ToString().ToLowerInvariant()}", "", ending);
    }

    private static IEnumerable<string> Others(GameData game, RouteProgress progress) =>
        game.Authors.Where(a => a.Open && a.Id != progress.Hero).Select(a => a.Id);
}

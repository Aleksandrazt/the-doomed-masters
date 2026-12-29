namespace DoomedMasters.Core.State;

/// <summary>Двое, которых что-то связывает.</summary>
public sealed record Pair(string First, string Second)
{
    /// <summary>Второй из пары; null, если этого писателя в ней нет.</summary>
    public string? Other(string author) =>
        author == First ? Second : author == Second ? First : null;
}

/// <summary>Общий приём двоих: он выходит, когда один из них зовёт на помощь другого.</summary>
/// <param name="Words">Что говорит тот, кого позвали: у каждого из двоих своя реплика.</param>
public sealed record Duo(string First, string Second, IReadOnlyDictionary<string, string> Words)
{
    public string Skill => $"duo_{First}_{Second}";
}

/// <summary>Кто кому дорог и кто с кем в ссоре.</summary>
/// <param name="Bonds">Если уничтожить одного, второй потребует ответа.</param>
/// <param name="Quarrels">Если в союзе оба, их придётся мирить.</param>
/// <param name="Duos">У кого есть общий приём: у друзей, у спорщиков и у тех, кого связали книги.</param>
public sealed record Relations(
    IReadOnlyList<Pair> Bonds, IReadOnlyList<Pair> Quarrels, IReadOnlyList<Duo> Duos)
{
    /// <summary>Общий приём этих двоих; null, если их ничего не связывает.</summary>
    public Duo? DuoOf(string one, string other) => Duos.FirstOrDefault(
        d => (d.First == one && d.Second == other) || (d.First == other && d.Second == one));
}

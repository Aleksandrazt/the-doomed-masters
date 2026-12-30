namespace DoomedMasters.Core.State;

/// <summary>Отношения с другими писателями в файле сохранения. До четвёртой версии их не было.</summary>
public sealed record TravelsData
{
    /// <summary>В чьём мире игрок; пусто — в своём.</summary>
    public string Place { get; init; } = "";

    public IReadOnlyList<string> Met { get; init; } = [];
    public IReadOnlyDictionary<string, string> Fates { get; init; } = new Dictionary<string, string>();
    public IReadOnlyList<string> BeatenBy { get; init; } = [];
    public IReadOnlyList<string> Answered { get; init; } = [];

    /// <summary>Приёмы, которые дали бы хозяину пройденные гостем книги: по ним виден исход.</summary>
    public IReadOnlyList<string> Witnessed { get; init; } = [];

    /// <summary>Каким финалом кончился рут; пусто, если он ещё идёт.</summary>
    public string Ending { get; init; } = "";

    /// <summary>Явное null в файле обходит значения по умолчанию.</summary>
    internal bool IsComplete => Place is not null && Met is not null && Fates is not null
        && BeatenBy is not null && Answered is not null && Witnessed is not null && Ending is not null
        && Met.Concat(BeatenBy).Concat(Answered).Concat(Witnessed).Concat(Fates.Values)
            .All(name => name is not null);
}

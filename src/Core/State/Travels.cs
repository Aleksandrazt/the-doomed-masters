namespace DoomedMasters.Core.State;

/// <summary>Где игрок и чем кончились его истории с другими писателями.</summary>
/// <param name="home">За кого играем: его мир и есть дом.</param>
public sealed class Travels(string home)
{
    private readonly string _home = home;
    private readonly HashSet<string> _met = [];
    private readonly Dictionary<string, Fate> _fates = [];
    private readonly HashSet<string> _beatenBy = [];
    private readonly HashSet<string> _answered = [];
    private readonly HashSet<string> _witnessed = [];

    // Увидено после последней отметки: если уйти сейчас, эту часть книги придётся пройти заново
    private readonly HashSet<string> _fresh = [];

    /// <summary>В чьём мире игрок сейчас.</summary>
    public string Place { get; private set; } = home;

    public bool IsGuest => Place != _home;

    /// <summary>Гость ещё не познакомился с хозяином: пока он этого не сделает, в мир не войти.</summary>
    public bool IsStranger => IsGuest && !HasMet(Place) && FateOf(Place) == Fate.Open;

    /// <summary>Каким финалом кончился рут; null, если он ещё идёт.</summary>
    public Ending? Ending { get; private set; }

    public Fate FateOf(string author) => _fates.GetValueOrDefault(author);

    public bool HasMet(string author) => _met.Contains(author);

    /// <summary>Проигрывал ли игрок этому писателю: тот об этом помнит.</summary>
    public bool WasBeatenBy(string author) => _beatenBy.Contains(author);

    /// <summary>Состоялся ли уже этот разговор.</summary>
    public bool HasAnswered(string talk) => _answered.Contains(talk);

    internal bool HasWitnessed(string skill) => _witnessed.Contains(skill);

    public void Visit(string author) => Place = author;

    public void GoHome() => Place = _home;

    public void Meet(string author) => _met.Add(author);

    public void Unite(string author) => Settle(author, Fate.Ally);

    /// <summary>Союзник уходит. Уйти может только союзник.</summary>
    public void Part(string author)
    {
        if (FateOf(author) == Fate.Ally)
        {
            _fates[author] = Fate.Broken;
        }
    }

    public void Destroy(string author) => Settle(author, Fate.Destroyed);

    public void LoseTo(string author) => _beatenBy.Add(author);

    public void Answer(string talk) => _answered.Add(talk);

    /// <summary>Гость увидел исход. Он останется, только когда книга дойдёт до отметки или до конца.</summary>
    public void Witness(string skill) => _fresh.Add(skill);

    internal void KeepWitnessed()
    {
        _witnessed.UnionWith(_fresh);
        _fresh.Clear();
    }

    internal void Forget(string skill) => _witnessed.Remove(skill);

    internal void ForgetFresh() => _fresh.Clear();

    /// <summary>Финал бывает один: второй раз рут не кончается.</summary>
    public void Finish(Ending ending) => Ending ??= ending;

    private void Settle(string author, Fate fate)
    {
        if (author == _home)
        {
            throw new InvalidOperationException("Свою судьбу писатель решает не так");
        }

        // Уничтоженного не вернуть, а с ушедшим не помириться
        if (FateOf(author) == Fate.Destroyed || (fate == Fate.Ally && FateOf(author) == Fate.Broken))
        {
            return;
        }

        _fates[author] = fate;
    }

    internal TravelsData ToSave() => new()
    {
        Place = IsGuest ? Place : "",
        Met = [.. _met],
        Fates = _fates.ToDictionary(f => f.Key, f => f.Value.ToString().ToLowerInvariant()),
        BeatenBy = [.. _beatenBy],
        Answered = [.. _answered],
        Witnessed = [.. _witnessed],
        Ending = Ending?.ToString().ToLowerInvariant() ?? "",
    };

    /// <summary>Читает отношения из файла. Писателей и приёмы, которых в игре нет, пропускает.</summary>
    internal static Travels From(TravelsData save, string home, GameData game)
    {
        var others = game.Authors.Where(a => a.Open && a.Id != home).Select(a => a.Id).ToHashSet();
        var travels = new Travels(home) { Place = others.Contains(save.Place) ? save.Place : home };
        travels._met.UnionWith(save.Met.Where(others.Contains));
        travels._beatenBy.UnionWith(save.BeatenBy.Where(others.Contains));
        travels._answered.UnionWith(save.Answered);
        travels._witnessed.UnionWith(save.Witnessed.Where(game.Skills.ContainsKey));
        foreach (var (author, name) in save.Fates.Where(f => others.Contains(f.Key)))
        {
            // TryParse принимает и любое число, даже если такой судьбы нет
            if (Enum.TryParse<Fate>(name, ignoreCase: true, out var fate) && Enum.IsDefined(fate))
            {
                travels._fates[author] = fate;
            }
        }

        travels.Ending = Enum.TryParse<Ending>(save.Ending, ignoreCase: true, out var ending)
            && Enum.IsDefined(ending) ? ending : null;
        return travels;
    }
}

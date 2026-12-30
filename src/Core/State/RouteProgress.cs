namespace DoomedMasters.Core.State;

/// <summary>Прогресс рута: приёмы, начатые и законченные квесты, выборы в сценах.</summary>
/// <param name="hero">За какого писателя играем.</param>
public sealed class RouteProgress(string hero)
{
    /// <summary>Вступление: стоит вне книг, но сохраняется наравне с ними.</summary>
    public const string Prologue = "prologue";

    private readonly List<string> _skills = [];
    private readonly Dictionary<string, string> _checkpoints = [];
    private readonly HashSet<string> _heroShown = [];
    private readonly HashSet<string> _finished = [];

    /// <summary>За какого писателя играем.</summary>
    public string Hero { get; } = hero;

    /// <summary>Другие писатели: где игрок и чем с ними кончилось.</summary>
    public Travels Travels { get; private init; } = new(hero);

    /// <summary>Открытые приёмы в порядке получения.</summary>
    public IReadOnlyList<string> Skills => _skills;

    /// <summary>Где игрок сейчас: идентификатор квеста или пусто, если во дворе.</summary>
    public string Current { get; private set; } = "";

    /// <summary>Переменные сцен на последней отметке.</summary>
    public IReadOnlyDictionary<string, object> Variables { get; private set; } =
        new Dictionary<string, object>();

    /// <summary>Открывает приём. Возвращает false, если он уже был: награда выдаётся один раз.</summary>
    public bool Unlock(string skillId)
    {
        if (_skills.Contains(skillId))
        {
            return false;
        }

        _skills.Add(skillId);
        return true;
    }

    /// <summary>Запоминает начало сцены: отсюда игра продолжится.</summary>
    /// <param name="quest">Квест, в котором идёт сцена.</param>
    /// <param name="knot">Узел сцены.</param>
    /// <param name="variables">Переменные сцен.</param>
    /// <param name="isHeroShown">Стоит ли уже герой на экране.</param>
    public void Reach(
        string quest, string knot, IReadOnlyDictionary<string, object> variables, bool isHeroShown = false)
    {
        Current = quest;
        Travels.KeepWitnessed();
        _checkpoints[quest] = knot;
        if (isHeroShown)
        {
            _heroShown.Add(quest);
        }
        else
        {
            _heroShown.Remove(quest);
        }

        Variables = variables;
    }

    /// <summary>Сцена, на которой брошен квест, или null.</summary>
    public string? CheckpointOf(string quest) => _checkpoints.GetValueOrDefault(quest);

    /// <summary>Стоял ли герой на экране там, где брошен квест.</summary>
    public bool IsHeroShownIn(string quest) => _heroShown.Contains(quest);

    /// <summary>Игрок вышел во двор, не закончив квест.</summary>
    public void LeaveToYard()
    {
        Travels.ForgetFresh();
        Current = "";
    }

    /// <summary>Квест пройден до конца.</summary>
    public void Finish(string quest)
    {
        _checkpoints.Remove(quest);
        _heroShown.Remove(quest);
        _finished.Add(quest);
        Travels.KeepWitnessed();
        Current = "";
    }

    /// <summary>
    /// Книгу проходят заново, потому что сцены с отметкой больше нет. Прежний исход забывают:
    /// иначе с новым их стало бы два.
    /// </summary>
    public void StartOver(Quest quest)
    {
        _checkpoints.Remove(quest.Id);
        _heroShown.Remove(quest.Id);
        foreach (var ultimate in new[] { quest.Light, quest.Dark, quest.OtherDark }.OfType<string>())
        {
            _skills.Remove(ultimate);
            Travels.Forget(ultimate);
        }
    }

    /// <summary>Пройден ли квест до конца.</summary>
    public bool IsFinished(string quest) => _finished.Contains(quest);

    /// <summary>Пройдена ли часть книги, за которую дают этот приём. Гость её проходит, а приёма не получает.</summary>
    public bool HasReached(string skill) => _skills.Contains(skill) || Travels.HasWitnessed(skill);

    /// <summary>Чем кончился квест; незаконченный исхода не имеет.</summary>
    public QuestOutcome OutcomeOf(Quest quest) =>
        !IsFinished(quest.Id) ? QuestOutcome.None
        : quest.Dark is { } dark && HasReached(dark) ? QuestOutcome.Dark
        : quest.OtherDark is { } other && HasReached(other) ? QuestOutcome.OtherDark
        : QuestOutcome.Light;

    /// <summary>Данные для файла сохранения.</summary>
    public SaveData ToSave(DateTime now) => new()
    {
        SavedAt = now,
        Hero = Hero,
        Current = Current,
        Skills = [.. _skills],
        Checkpoints = new Dictionary<string, string>(_checkpoints),
        HeroShown = [.. _heroShown],
        Finished = [.. _finished],
        Variables = new Dictionary<string, object>(Variables),
        Travels = Travels.ToSave(),
    };

    /// <summary>
    /// Восстанавливает прогресс из файла. Книги и приёмы, которых в игре больше нет, пропускает:
    /// если игрок остановился в такой книге, он окажется во дворе.
    /// </summary>
    /// <exception cref="InvalidDataException">Рута этого писателя в игре нет.</exception>
    public static RouteProgress From(SaveData save, GameData game)
    {
        if (!game.Authors.Any(a => a.Id == save.Hero && a.Open))
        {
            throw new InvalidDataException("В сохранении рут, которого в этой версии игры нет");
        }

        var places = game.Quests.Select(q => q.Id).Append(Prologue).ToHashSet();
        var progress = new RouteProgress(save.Hero)
        {
            Current = places.Contains(save.Current) ? save.Current : "",
            Variables = save.Variables,
            Travels = Travels.From(save.Travels, save.Hero, game),
        };
        if (progress.Current == Prologue)
        {
            // Пролог бывает только у себя: в чужом мире такой сцены нет
            progress.Travels.GoHome();
        }

        progress._skills.AddRange(save.Skills.Where(game.Skills.ContainsKey));
        progress._finished.UnionWith(save.Finished.Where(places.Contains));
        progress._heroShown.UnionWith(save.HeroShown.Where(places.Contains));
        foreach (var (quest, knot) in save.Checkpoints.Where(c => places.Contains(c.Key)))
        {
            progress._checkpoints[quest] = knot;
        }

        return progress;
    }
}

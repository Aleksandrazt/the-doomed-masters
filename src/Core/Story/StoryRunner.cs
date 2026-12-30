using Ink;
using Ink.Runtime;
using InkStory = Ink.Runtime.Story;

namespace DoomedMasters.Core.Story;

/// <summary>Ведёт сцены, написанные на ink, и отдаёт их по шагам.</summary>
public sealed class StoryRunner
{
    private const string CommandMark = ">>>";
    private const string CheckpointCommand = "checkpoint";

    private readonly HashSet<string> _speakers;
    private InkStory _story;
    private string? _compiled;
    private StoryStep? _held;
    private string? _checkpoint;
    private Dictionary<string, object> _checkpointVariables = [];

    /// <param name="read">Читает файл сцен по имени.</param>
    /// <param name="mainFile">Файл, который подключает остальные.</param>
    /// <param name="speakers">Имена персонажей: только они считаются говорящими.</param>
    public StoryRunner(Func<string, string> read, string mainFile, IEnumerable<string> speakers)
    {
        _speakers = [.. speakers];
        _story = Compile(read, mainFile);
    }

    private StoryRunner(InkStory story, HashSet<string> speakers) =>
        (_story, _speakers) = (story, speakers);

    /// <summary>Чистое прохождение тех же текстов без повторной компиляции.</summary>
    internal StoryRunner Fresh()
    {
        _compiled ??= _story.ToJson();
        return new StoryRunner(new InkStory(_compiled), _speakers);
    }

    /// <summary>Возвращает тексты к началу: это быстрее, чем разбирать их заново.</summary>
    public StoryRunner Rewind()
    {
        _story.ResetState();
        (_held, _checkpoint, _checkpointVariables) = (null, null, []);
        (Guest, CheckpointReached) = (null, null);
        return this;
    }

    /// <summary>Гость, который вставляет в сцены свои слова; null, если герой у себя дома.</summary>
    public GuestVoice? Guest { get; set; }

    /// <summary>Сцена дошла до отметки, с которой её можно продолжить.</summary>
    public event Action<string, IReadOnlyDictionary<string, object>>? CheckpointReached;

    /// <summary>Возвращает переменные сцен из сохранения; исчезнувшие из текста пропускает.</summary>
    public void Restore(IReadOnlyDictionary<string, object> variables) =>
        Apply(_story, variables);

    /// <summary>Есть ли в текстах такая сцена: старое сохранение может помнить убранную.</summary>
    public bool Has(string knot) => _story.KnotContainerWithName(knot) is not null;

    /// <summary>Переходит к сцене по имени узла.</summary>
    public void Start(string knot)
    {
        _story.ChoosePathString(knot);
        Remember(knot);
    }

    /// <summary>Записывает переменную сцен, например итог боя.</summary>
    public void Set(string variable, object value) => _story.variablesState[variable] = value;

    /// <summary>Читает переменную сцен.</summary>
    public T Get<T>(string variable) => (T)_story.variablesState[variable];

    /// <summary>Выбирает вариант ответа.</summary>
    public void Choose(int index) => _story.ChooseChoiceIndex(index);

    /// <summary>Отдаёт следующий шаг сцены.</summary>
    public StoryStep Next()
    {
        if (_held is { } held)
        {
            _held = null;
            return held;
        }

        var step = Read();
        if (Guest?.Before(step) is not { } words)
        {
            return step;
        }

        _held = step;
        return words;
    }

    private StoryStep Read()
    {
        while (_story.canContinue)
        {
            var text = _story.Continue().Trim();
            if (text.Length == 0)
            {
                continue;
            }

            var step = Parse(text);
            if (step is StoryCommand { Name: CheckpointCommand } checkpoint)
            {
                Remember(checkpoint.Argument);
                CheckpointReached?.Invoke(checkpoint.Argument, _checkpointVariables);
                continue;
            }

            return step;
        }

        return _story.currentChoices.Count > 0
            ? new StoryChoices([.. _story.currentChoices.Select(c => c.text)])
            : new StoryEnd();
    }

    /// <summary>
    /// Перечитывает тексты с диска и возвращается к началу текущей сцены с прежними выборами.
    /// Если в файле ошибка, сцена остаётся прежней, а исключение объясняет, где она.
    /// </summary>
    public void Reload(Func<string, string> read, string mainFile)
    {
        if (_checkpoint is null)
        {
            return;
        }

        var story = Compile(read, mainFile);
        Apply(story, _checkpointVariables);

        try
        {
            story.ChoosePathString(_checkpoint);
        }
        catch (StoryException error)
        {
            throw new InvalidDataException($"Нет сцены «{_checkpoint}»", error);
        }

        _story = story;
        _held = null;
    }

    private void Remember(string knot)
    {
        _checkpoint = knot;
        _checkpointVariables = _story.variablesState.ToDictionary(
            name => name, name => _story.variablesState[name]);
    }

    private static void Apply(InkStory story, IReadOnlyDictionary<string, object> variables)
    {
        foreach (var (name, value) in variables)
        {
            if (story.variablesState.GlobalVariableExistsWithName(name))
            {
                story.variablesState[name] = value;
            }
        }
    }

    private StoryStep Parse(string text)
    {
        if (text.StartsWith(CommandMark, StringComparison.Ordinal))
        {
            var parts = text[CommandMark.Length..].Trim().Split(' ', 2);
            return new StoryCommand(parts[0], parts.Length > 1 ? parts[1].Trim() : "");
        }

        var colon = text.IndexOf(':');
        return colon > 0 && _speakers.Contains(text[..colon])
            ? new StoryLine(text[..colon], text[(colon + 1)..].Trim())
            : new StoryLine(null, text);
    }

    private static InkStory Compile(Func<string, string> read, string mainFile)
    {
        var errors = new List<string>();
        var compiler = new Compiler(read(mainFile), new Compiler.Options
        {
            sourceFilename = mainFile,
            fileHandler = new Includes(read),
            errorHandler = (message, type) =>
            {
                if (type != ErrorType.Author)
                {
                    errors.Add(message);
                }
            },
        });
        var story = compiler.Compile();
        return errors.Count == 0 && story is not null
            ? story
            : throw new InvalidDataException(string.Join('\n', errors));
    }

    private sealed class Includes(Func<string, string> read) : IFileHandler
    {
        public string ResolveInkFilename(string includeName) => includeName;

        public string LoadInkFileContents(string fullFilename) => read(fullFilename);
    }
}

using System.Text.Json;
using System.Text.Json.Serialization;
using DoomedMasters.Core.Battle;

namespace DoomedMasters.Core.State;

/// <summary>Персонаж новеллы: имя в тексте сцен и картинка.</summary>
public sealed record Character(string Id, string Name);

/// <summary>Писатель на экране выбора.</summary>
/// <param name="Id">Идентификатор, он же боец и портрет.</param>
/// <param name="Name">Имя на экране.</param>
/// <param name="Idea">Его идея в двух словах.</param>
/// <param name="Description">Чем он живёт.</param>
/// <param name="Route">Собственный рут; null, если он ещё не написан.</param>
public sealed record Author(
    string Id, string Name, string Idea, string Description, AuthorRoute? Route = null)
{
    /// <summary>Можно ли за него играть.</summary>
    public bool Open => Route is not null;
}

/// <summary>Места рута, которые не относятся ни к одной книге.</summary>
/// <param name="Prologue">Сцена вступления.</param>
/// <param name="FarDoor">Сцена выхода к другим писателям.</param>
/// <param name="Yard">Картинка места, где стоят двери в книги.</param>
/// <param name="AutoSave">Файл автосохранения: у каждого рута свой.</param>
public sealed record AuthorRoute(string Prologue, string FarDoor, string Yard, string AutoSave);

/// <summary>Сцена, к которой можно перейти сразу, чтобы проверить её.</summary>
public sealed record SceneJump(
    string Group, string Name, string Knot, IReadOnlyList<string> Skills);

/// <summary>Все данные игры из папки data.</summary>
public sealed record GameData(
    IReadOnlyDictionary<string, Skill> Skills,
    IReadOnlyDictionary<string, FighterProfile> Fighters,
    IReadOnlyDictionary<string, SkillShow> Shows,
    IReadOnlyList<Character> Characters,
    IReadOnlyList<Author> Authors,
    IReadOnlyList<Quest> Quests,
    IReadOnlyList<SceneJump> Jumps,
    IReadOnlyDictionary<string, string> Texts)
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    /// <summary>Загружает данные; <paramref name="read"/> читает файл по пути внутри data.</summary>
    /// <exception cref="InvalidDataException">В файле ошибка, сообщение называет файл и строку.</exception>
    public static GameData Load(Func<string, string> read)
    {
        T Parse<T>(string path)
        {
            try
            {
                return JsonSerializer.Deserialize<T>(read(path), Options)
                    ?? throw new InvalidDataException($"Пустой файл данных: {path}");
            }
            catch (JsonException error)
            {
                // Строки в файле считают с единицы, а в ошибке с нуля
                throw new InvalidDataException(
                    $"{path}, строка {error.LineNumber + 1}: {error.Message}", error);
            }
        }

        return new GameData(
            Parse<Skill[]>("battle/skills.json").ToDictionary(s => s.Id),
            Parse<FighterProfile[]>("battle/fighters.json").ToDictionary(f => f.Id),
            Parse<Dictionary<string, SkillShow>>("battle/shows.json"),
            Parse<Character[]>("characters.json"),
            Parse<Author[]>("authors.json"),
            Parse<Quest[]>("quests.json"),
            Parse<SceneJump[]>("jumps.json"),
            Parse<Dictionary<string, string>>("texts.json"));
    }

    /// <summary>Книги одного писателя.</summary>
    public IEnumerable<Quest> QuestsOf(string author) => Quests.Where(q => q.Author == author);

    /// <summary>Писатель по идентификатору.</summary>
    public Author Author(string id) => Authors.Single(a => a.Id == id);

    /// <summary>Чей рут проверяет переход: группы переходов называются по книгам.</summary>
    public string AuthorOf(SceneJump jump) => Quests.Single(q => q.Name == jump.Group).Author;

    /// <summary>Текст интерфейса в мире писателя: свой, если он есть, иначе общий.</summary>
    public string Text(string key, string author) =>
        Texts.TryGetValue($"{key}.{author}", out var text) ? text : Text(key);

    /// <summary>Текст интерфейса; отсутствующий ключ — ошибка, а не пустая строка.</summary>
    public string Text(string key) => Texts.TryGetValue(key, out var text)
        ? text
        : throw new KeyNotFoundException($"Нет текста «{key}» в texts.json");
}

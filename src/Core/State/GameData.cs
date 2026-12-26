using System.Text.Json;
using System.Text.Json.Serialization;
using DoomedMasters.Core.Battle;

namespace DoomedMasters.Core.State;

/// <summary>Персонаж новеллы: имя в тексте сцен и картинка.</summary>
public sealed record Character(string Id, string Name);

/// <summary>Писатель на экране выбора.</summary>
public sealed record Author(string Id, string Name, string Idea, string Description, bool Open);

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

    /// <summary>Текст интерфейса; отсутствующий ключ — ошибка, а не пустая строка.</summary>
    public string Text(string key) => Texts.TryGetValue(key, out var text)
        ? text
        : throw new KeyNotFoundException($"Нет текста «{key}» в texts.json");
}

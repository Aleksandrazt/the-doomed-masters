using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;

namespace DoomedMasters.Core.State;

/// <summary>Содержимое файла сохранения. При смене формата повышай версию и добавляй перенос.</summary>
public sealed record SaveData
{
    public const int CurrentVersion = 4;

    // В первой версии рут был один, и имени героя в файле нет
    private const string FirstHero = "dostoevsky";

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
        Converters = { new PlainValue() },
    };

    public int Version { get; init; } = CurrentVersion;
    public DateTime SavedAt { get; init; }
    public string Hero { get; init; } = "";
    public string Current { get; init; } = "";
    public IReadOnlyList<string> Skills { get; init; } = [];
    public IReadOnlyList<string> Finished { get; init; } = [];

    public IReadOnlyDictionary<string, string> Checkpoints { get; init; } =
        new Dictionary<string, string>();

    /// <summary>Квесты, где на отметке герой уже стоял на экране. До третьей версии этого не помнили.</summary>
    public IReadOnlyList<string> HeroShown { get; init; } = [];

    public IReadOnlyDictionary<string, object> Variables { get; init; } =
        new Dictionary<string, object>();

    /// <summary>Отношения с другими писателями. До четвёртой версии к ним было не дойти.</summary>
    public TravelsData Travels { get; init; } = new();

    public string ToJson() => JsonSerializer.Serialize(this, Options);

    /// <summary>Читает сохранение; испорченное или слишком новое объясняет исключением.</summary>
    public static SaveData Parse(string json)
    {
        SaveData? save;
        try
        {
            save = JsonSerializer.Deserialize<SaveData>(json, Options);
        }
        catch (JsonException error)
        {
            throw new InvalidDataException("Файл сохранения испорчен", error);
        }

        return save?.Version switch
        {
            CurrentVersion when save.IsComplete => save,
            2 or 3 when save.IsComplete => save with { Version = CurrentVersion },
            1 when save.IsComplete => save with { Version = CurrentVersion, Hero = FirstHero },
            > CurrentVersion => throw new InvalidDataException(
                "Сохранение сделано в более новой версии игры"),
            _ => throw new InvalidDataException("Файл сохранения испорчен"),
        };
    }

    /// <summary>Файл цел, но сделан в более новой версии игры: чинить его не нужно.</summary>
    public static bool IsNewer(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<SaveData>(json, Options)?.Version > CurrentVersion;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>Явное null в файле обходит значения по умолчанию.</summary>
    private bool IsComplete => Hero is not null && Current is not null && Skills is not null
        && Finished is not null && Checkpoints is not null && HeroShown is not null && Variables is not null
        && Skills.Concat(Finished).Concat(HeroShown).Concat(Checkpoints.Values).All(name => name is not null)
        && Variables.Values.All(value => value is not null)
        && Travels is { IsComplete: true };

    /// <summary>Переменные сцен бывают числом, строкой и «да/нет», тип нужно сохранить.</summary>
    private sealed class PlainValue : JsonConverter<object>
    {
        public override object Read(
            ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            reader.TokenType switch
            {
                JsonTokenType.True => true,
                JsonTokenType.False => false,
                JsonTokenType.String => reader.GetString()!,
                // Без приведения C# превратил бы целое в дробное
                JsonTokenType.Number => reader.TryGetInt32(out var whole)
                    ? (object)whole
                    : ReadFraction(ref reader),
                _ => throw new JsonException("Неизвестный вид переменной"),
            };

        private static float ReadFraction(ref Utf8JsonReader reader)
        {
            // Бесконечность прочлась бы, но записать её обратно нельзя, и прогресс перестал бы сохраняться
            return reader.TryGetSingle(out var number) && float.IsFinite(number)
                ? number
                : throw new JsonException("Число не помещается в переменную сцены");
        }

        public override void Write(
            Utf8JsonWriter writer, object value, JsonSerializerOptions options)
        {
            switch (value)
            {
                case bool flag:
                    writer.WriteBooleanValue(flag);
                    break;
                case int whole:
                    writer.WriteNumberValue(whole);
                    break;
                case float number:
                    writer.WriteNumberValue(number);
                    break;
                default:
                    writer.WriteStringValue(value.ToString());
                    break;
            }
        }
    }
}

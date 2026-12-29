using System.Text.Json;

namespace DoomedMasters.Core.State;

/// <summary>Какие финалы игрок уже видел за каждого писателя. Живёт отдельно от прохождений.</summary>
public sealed record Gallery
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    public int Version { get; init; } = 1;

    public IReadOnlyDictionary<string, IReadOnlyList<string>> Endings { get; init; } =
        new Dictionary<string, IReadOnlyList<string>>();

    /// <summary>Виденные финалы этого писателя, от лучшего к худшему.</summary>
    public IReadOnlyList<Ending> Of(string hero) =>
        [.. Endings.GetValueOrDefault(hero, [])
            .Select(name => Enum.TryParse<Ending>(name, ignoreCase: true, out var ending) ? ending : (Ending?)null)
            .OfType<Ending>().Distinct().Order()];

    /// <summary>Добавляет финал; повторный ничего не меняет.</summary>
    public Gallery With(string hero, Ending ending)
    {
        var name = ending.ToString().ToLowerInvariant();
        var seen = Endings.GetValueOrDefault(hero, []);
        return seen.Contains(name)
            ? this
            : this with { Endings = new Dictionary<string, IReadOnlyList<string>>(Endings) { [hero] = [.. seen, name] } };
    }

    public string ToJson() => JsonSerializer.Serialize(this, Options);

    /// <summary>Читает файл финалов.</summary>
    /// <exception cref="InvalidDataException">Файл испорчен.</exception>
    public static Gallery Parse(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<Gallery>(json, Options) is { Endings: { } endings } gallery
                && endings.Values.All(seen => seen is not null)
                ? gallery
                : throw new InvalidDataException("Файл финалов испорчен");
        }
        catch (JsonException error)
        {
            throw new InvalidDataException("Файл финалов испорчен", error);
        }
    }
}

namespace DoomedMasters.Core.Battle;

/// <summary>Опечатка: в слове неверна ровно одна буква.</summary>
public static class Misprint
{
    private static readonly Dictionary<char, char> Wrong = new()
    {
        ['а'] = 'о',
        ['о'] = 'а',
        ['е'] = 'и',
        ['и'] = 'е',
        ['у'] = 'о',
        ['ё'] = 'о',
        ['ы'] = 'и',
        ['э'] = 'е',
        ['ю'] = 'у',
        ['я'] = 'и',
    };

    /// <summary>Портит первую гласную после начальной буквы: заглавную ошибку глаз принимает за стиль.</summary>
    public static string Of(string word)
    {
        for (var i = 1; i < word.Length; i++)
        {
            if (Wrong.TryGetValue(word[i], out var wrong))
            {
                return $"{word[..i]}{wrong}{word[(i + 1)..]}";
            }
        }

        // Гласная только в начале, как в «Яде»: портить больше нечего
        return Wrong.TryGetValue(char.ToLowerInvariant(word[0]), out var first)
            ? char.ToUpperInvariant(first) + word[1..]
            : word;
    }
}

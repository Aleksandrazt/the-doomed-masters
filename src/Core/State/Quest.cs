namespace DoomedMasters.Core.State;

/// <summary>Чем кончился квест.</summary>
public enum QuestOutcome
{
    None,
    Light,
    Dark,

    /// <summary>Второй тёмный исход: есть у книг, где ошибиться можно в обе стороны.</summary>
    OtherDark,
}

/// <summary>Квест одной книги: дверь в мире писателя, приёмы и противник.</summary>
/// <param name="Id">Идентификатор.</param>
/// <param name="Author">Чья это книга.</param>
/// <param name="Name">Название книги.</param>
/// <param name="Start">Узел, с которого начинается сюжет.</param>
/// <param name="Phases">Первые две фазы приёма по порядку.</param>
/// <param name="Light">Ульта за светлый исход.</param>
/// <param name="Dark">Ульта за тёмный исход.</param>
/// <param name="Enemy">Противник, бой с которым можно повторить в памяти.</param>
/// <param name="Scene">Место этого боя.</param>
/// <param name="OtherDark">Ульта за второй тёмный исход; null, если он один.</param>
public sealed record Quest(
    string Id,
    string Author,
    string Name,
    string Start,
    IReadOnlyList<string> Phases,
    string? Light,
    string? Dark,
    string? Enemy,
    string Scene,
    string? OtherDark = null)
{
    /// <summary>Все приёмы книги.</summary>
    public IEnumerable<string> Skills =>
        Phases.Concat(new[] { Light, Dark, OtherDark }.OfType<string>());
}

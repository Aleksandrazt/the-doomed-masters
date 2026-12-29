namespace DoomedMasters.Core.Story;

/// <summary>Что гость говорит в чужих книгах.</summary>
/// <param name="Books">Реплика в начале каждой книги.</param>
/// <param name="Fight">Перед первым боем.</param>
/// <param name="Phase">На передышке между частями.</param>
/// <param name="Light">После светлого исхода.</param>
/// <param name="Dark">После тёмного.</param>
public sealed record GuestLines(
    IReadOnlyDictionary<string, string> Books, string Fight, string Phase, string Light, string Dark);

/// <summary>Вставляет реплики гостя в готовые сцены: сами сцены о нём ничего не знают.</summary>
/// <param name="name">Имя гостя.</param>
/// <param name="lines">Его реплики.</param>
/// <param name="book">Какую книгу он проходит.</param>
/// <param name="light">Приём, который дают за светлый исход: по нему виден итог.</param>
/// <param name="isStart">Книга начинается, а не продолжается с отметки.</param>
public sealed class GuestVoice(string name, GuestLines lines, string book, string? light, bool isStart)
{
    // Сначала рассказчик показывает место, и только потом гость о нём говорит
    private const int LinesBeforeGreeting = 2;

    private bool _hasGreeted = !isStart;
    private bool _hasFought;
    private bool _isHushed;
    private int _said;
    private string? _reward;

    /// <summary>Что гость скажет перед этим шагом; null, если промолчит.</summary>
    public StoryLine? Before(StoryStep step)
    {
        switch (step)
        {
            case StoryLine or StoryChoices when !_hasGreeted && _said >= LinesBeforeGreeting:
                _hasGreeted = true;
                return Say(lines.Books[book]);
            case StoryLine:
                _said++;
                return null;
            case StoryCommand { Name: "scene" }:
                _isHushed = false;
                return null;
            // Там, где сцена сама просит тишины, гость не говорит
            case StoryCommand { Name: "black" or "quiet" }:
                _isHushed = true;
                return null;
            case StoryCommand { Name: "battle" } when !_hasFought:
                _hasFought = true;
                return Say(lines.Fight);
            case StoryCommand { Name: "unlock" } unlock:
                _reward = unlock.Argument;
                return null;
            // После загрузки сцена начинается с передышки, и повторять реплику незачем
            case StoryCommand { Name: "phase" } when _said > 0:
                return Say(lines.Phase);
            case StoryCommand { Name: "ending" } when !_isHushed:
                return Say(_reward == light ? lines.Light : lines.Dark);
            default:
                return null;
        }
    }

    private StoryLine Say(string text) => new(name, text);
}

namespace DoomedMasters.Core.Story;

/// <summary>Что гость говорит в чужих книгах.</summary>
/// <param name="Books">Реплика в начале каждой книги.</param>
/// <param name="Fight">Перед первым боем.</param>
/// <param name="Phase">На первой передышке между частями.</param>
/// <param name="Light">После светлого исхода.</param>
/// <param name="Dark">После тёмного.</param>
public sealed record GuestLines(
    IReadOnlyDictionary<string, string> Books,
    IReadOnlyList<string> Fight,
    IReadOnlyList<string> Phase,
    IReadOnlyList<string> Light,
    IReadOnlyList<string> Dark);

/// <summary>
/// Вставляет реплики гостя в готовые сцены. Обычно он заговаривает сам, а если для этого нужно особое место,
/// сцена в начале просит подождать («guest wait») и потом даёт слово («guest»).
/// </summary>
/// <param name="name">Имя гостя.</param>
/// <param name="lines">Его реплики.</param>
/// <param name="book">Какую книгу он проходит.</param>
/// <param name="light">Приём, который дают за светлый исход: по нему виден итог.</param>
/// <param name="isStart">Книга начинается, а не продолжается с отметки.</param>
/// <param name="turn">Какая это по счёту чужая книга: от неё зависит, что он скажет на этот раз.</param>
public sealed class GuestVoice(
    string name, GuestLines lines, string book, string? light, bool isStart, int turn = 0)
{
    // Сначала рассказчик показывает место, и только потом гость о нём говорит
    private const int LinesBeforeGreeting = 2;

    private const string Wait = "wait";

    private bool _hasGreeted = !isStart;
    private bool _isWaiting;
    private bool _hasRested;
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
            case StoryCommand { Name: "guest", Argument: Wait }:
                _hasGreeted = true;
                _isWaiting = true;
                return null;
            // Продолжая с отметки, до этого места доходят впервые, поэтому прошлое не важно
            case StoryCommand { Name: "guest" }:
                _hasGreeted = true;
                _isWaiting = false;
                return Say(lines.Books[book]);
            case StoryCommand { Name: "scene" }:
                _isHushed = false;
                return null;
            // Там, где сцена сама просит тишины, гость не говорит
            case StoryCommand { Name: "black" or "quiet" }:
                _isHushed = true;
                return null;
            case StoryCommand { Name: "battle" } when !_hasFought:
                _hasFought = true;
                return Say(Pick(lines.Fight));
            case StoryCommand { Name: "unlock" } unlock:
                _reward = unlock.Argument;
                return null;
            // После загрузки сцена начинается с передышки, и повторять реплику незачем.
            // А пока гость не поздоровался, рассуждать ему рано
            case StoryCommand { Name: "phase" } when _said > 0 && !_hasRested && !_isWaiting:
                _hasRested = true;
                return Say(Pick(lines.Phase));
            case StoryCommand { Name: "ending" } when !_isHushed:
                return Say(Pick(_reward == light ? lines.Light : lines.Dark));
            default:
                return null;
        }
    }

    private string Pick(IReadOnlyList<string> words) => words[turn % words.Count];

    private StoryLine Say(string text) => new(name, text);
}

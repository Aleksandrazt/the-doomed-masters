using System.Collections.Generic;
using System.Threading.Tasks;
using DoomedMasters.Core.Story;
using DoomedMasters.Game.Ui;

namespace DoomedMasters.Game.Story;

/// <summary>Держит разобранные тексты сцен: разбор занимает полсекунды, и повторять его при каждом входе незачем.</summary>
public sealed class StoryShelf
{
    private readonly IEnumerable<string> _speakers;
    private readonly Task<StoryRunner> _first;
    private StoryRunner? _story;
    private ulong _stamp;

    /// <param name="speakers">Имена персонажей.</param>
    public StoryShelf(IEnumerable<string> speakers)
    {
        _speakers = speakers;
        _stamp = GameFiles.StoryStamp();
        // Пока игрок смотрит на титул, тексты уже разбираются
        _first = Task.Run(Read);
    }

    /// <summary>Отдаёт тексты с самого начала. Если файлы с прошлого раза менялись, перечитывает их.</summary>
    /// <exception cref="System.IO.InvalidDataException">В текстах ошибка.</exception>
    public StoryRunner Take()
    {
        var stamp = GameFiles.StoryStamp();
        if (stamp != _stamp)
        {
            _story = null;
            _story = Read();
            _stamp = stamp;
        }

        _story ??= _first.GetAwaiter().GetResult();
        return _story.Rewind();
    }

    private StoryRunner Read() => new(GameFiles.ReadData, GameFiles.MainStory, _speakers);
}

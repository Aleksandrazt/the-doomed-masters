namespace DoomedMasters.Core.State;

/// <summary>Какие встречи с писателями показать сразу, без многочасового прохождения.</summary>
public enum Rehearsal
{
    /// <summary>Свои книги пройдены светло, другие писатели ещё не знакомы.</summary>
    Guest,

    /// <summary>Все чужие книги пройдены светло: договориться можно с каждым.</summary>
    Alliance,

    Compromise,
    Tragedy,
    Triumph,
}

/// <summary>Готовит прохождение для проверки встреч и финалов.</summary>
public static class Rehearsals
{
    public static RouteProgress Prepare(GameData game, string hero, Rehearsal kind)
    {
        var progress = new RouteProgress(hero);
        foreach (var quest in game.QuestsOf(hero))
        {
            foreach (var skill in quest.Phases.Append(quest.Light).OfType<string>())
            {
                progress.Unlock(skill);
            }

            progress.Finish(quest.Id);
        }

        var others = game.Authors.Where(a => a.Open && a.Id != hero).Select(a => a.Id).ToArray();
        if (kind != Rehearsal.Guest)
        {
            foreach (var quest in others.SelectMany(game.QuestsOf))
            {
                progress.Travels.Witness(quest.Light!);
                progress.Finish(quest.Id);
            }
        }

        foreach (var (index, author) in others.Index())
        {
            switch (kind)
            {
                case Rehearsal.Compromise:
                case Rehearsal.Tragedy when index % 2 == 0:
                    progress.Travels.Unite(author);
                    break;
                case Rehearsal.Tragedy or Rehearsal.Triumph:
                    progress.Travels.Destroy(author);
                    break;
            }
        }

        // Здесь проверяют финал, поэтому союзники уже обо всём поговорили
        while (kind > Rehearsal.Alliance
            && Crossroads.NextTalk(game, progress) is { Ending: null } talk)
        {
            progress.Travels.Answer(talk.Id);
        }

        return progress;
    }
}

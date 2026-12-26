namespace DoomedMasters.Core.Story;

/// <summary>Очередной шаг сцены.</summary>
public abstract record StoryStep;

/// <summary>Реплика; у слов рассказчика говорящего нет.</summary>
public sealed record StoryLine(string? Speaker, string Text) : StoryStep;

/// <summary>Игрок должен выбрать ответ.</summary>
public sealed record StoryChoices(IReadOnlyList<string> Options) : StoryStep;

/// <summary>Указание экрану: сменить место, начать бой, выдать приём.</summary>
public sealed record StoryCommand(string Name, string Argument) : StoryStep;

/// <summary>Сцена закончилась.</summary>
public sealed record StoryEnd : StoryStep;

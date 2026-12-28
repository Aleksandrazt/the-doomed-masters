using DoomedMasters.Core.State;
using Godot;

namespace DoomedMasters.Game.Ui;

/// <summary>След пройденной книги у её двери.</summary>
/// <param name="Book">Какая это книга.</param>
/// <param name="Place">Где след на фоне.</param>
/// <param name="Outcome">Чем книга кончилась.</param>
public readonly record struct BookMark(string Book, Vector2 Place, QuestOutcome Outcome)
{
    public bool IsLight => Outcome == QuestOutcome.Light;
}

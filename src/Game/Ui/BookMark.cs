using Godot;

namespace DoomedMasters.Game.Ui;

/// <summary>След пройденной книги у её двери.</summary>
/// <param name="Book">Какая это книга.</param>
/// <param name="Place">Где след на фоне.</param>
/// <param name="IsLight">Светлым ли был исход.</param>
public readonly record struct BookMark(string Book, Vector2 Place, bool IsLight);

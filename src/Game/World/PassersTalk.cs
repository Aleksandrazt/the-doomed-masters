using System.Collections.Generic;
using System.Linq;
using DoomedMasters.Core.State;
using DoomedMasters.Game.Ui;
using Godot;

namespace DoomedMasters.Game.World;

/// <summary>Прохожие говорят по очереди. Что и как, зависит от того, чем кончились книги.</summary>
public partial class PassersTalk : Control
{
    private const double SpeechSeconds = 7;
    private const float Wide = 430;

    // Со второго тёмного исхода рифмовать начинают и те, чьих книг ещё не открывали
    private const int RhymeSpreads = 2;

    private readonly (string Text, Vector2 Place)[] _speeches;
    private Label _words = null!;
    private Control _plate = null!;
    private double _left;
    private int _turn;

    public PassersTalk(GameData data, IReadOnlyList<BookMark> marks)
    {
        var rhymes = marks.Count(m => m.Outcome == QuestOutcome.Dark) >= RhymeSpreads;
        _speeches = [.. marks.Select(m => (data.Text($"passer.{m.Book}.{Mood(m, rhymes)}"), m.Place))];
    }

    private static string Mood(BookMark mark, bool rhymes) => mark.Outcome switch
    {
        QuestOutcome.Light => "light",
        QuestOutcome.Dark => "dark",
        _ => rhymes ? "rhyme" : "new",
    };

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        _plate = Kit.Plate(0.82f, new Color(Kit.Paper, 0.6f)).In(this);
        _plate.MouseFilter = MouseFilterEnum.Ignore;
        _words = Kit.Text("", 23, null, Kit.Italic, HorizontalAlignment.Center).In(this);
        _words.VerticalAlignment = VerticalAlignment.Center;
    }

    public override void _Process(double delta)
    {
        if ((_left -= delta) > 0)
        {
            return;
        }

        _left = SpeechSeconds;
        var (text, place) = _speeches[_turn++ % _speeches.Length];
        var x = Mathf.Clamp(place.X - Wide / 2, 20, Kit.Screen.X - Wide - 20);
        _plate.At(x, 400, Wide, 170);
        _words.At(x + 16, 406, Wide - 32, 158);
        _words.Text = text;
        Modulate = Colors.Transparent;
        CreateTween().TweenProperty(this, "modulate", Colors.White, 0.5);
    }
}

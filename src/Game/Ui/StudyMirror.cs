using System;
using System.Collections.Generic;
using System.Linq;
using DoomedMasters.Core.State;
using Godot;

namespace DoomedMasters.Game.Ui;

/// <summary>
/// Зеркало в кабинете Андреева, треснувшее на четыре части. Пока книга не пройдена, отражение обычное,
/// только взгляд запаздывает. После книги в осколке остаётся то, чем она кончилась.
/// </summary>
public partial class StudyMirror : Control
{
    private const float Wide = 150;
    private const float Tall = 190;
    private const float Lag = 1.1f;

    private static readonly Color Skin = new("b9b0c0");
    private static readonly Color Shade = new("7d7390");
    private static readonly Color Hair = new("1c1826");
    private static readonly Color Glass = new("3a3a50");

    // Порядок книг и в каком углу зеркала их осколок
    private static readonly (string Book, int X, int Y)[] Shards =
    [
        ("red_laugh_book", -1, -1), ("black_masks", 1, -1), ("thought_book", -1, 1), ("eleazar_book", 1, 1),
    ];

    private readonly Dictionary<string, QuestOutcome> _outcomes;
    private Vector2 _look;

    public StudyMirror(IEnumerable<BookMark> marks) =>
        _outcomes = marks.ToDictionary(m => m.Book, m => m.Outcome);

    public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;

    public override void _Process(double delta)
    {
        var aim = (GetLocalMousePosition() / 700).LimitLength(1);
        _look = _look.Lerp(aim, 1 - Mathf.Exp(-(float)delta * Lag));
        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(-Wide - 22, -Tall - 22, (Wide + 22) * 2, (Tall + 22) * 2), new Color("4a3622"));
        DrawRect(new Rect2(-Wide - 12, -Tall - 12, (Wide + 12) * 2, (Tall + 12) * 2), new Color("8a6a3c"));
        DrawRect(new Rect2(-Wide, -Tall, Wide * 2, Tall * 2), Kit.Ink);
        foreach (var (book, x, y) in Shards)
        {
            // Осколок чуть сдвинут и повёрнут, поэтому лица в них не сходятся
            var center = new Vector2(x * Wide / 2, y * Tall / 2);
            DrawSetTransform(center, x * y * 0.012f, Vector2.One);
            DrawRect(new Rect2(-Wide / 2 + 3, -Tall / 2 + 3, Wide - 6, Tall - 6), Glass);
            DrawFace(_outcomes.GetValueOrDefault(book), book);
            DrawColoredPolygon(
                [new(-Wide / 2 + 3, 20), new(-Wide / 2 + 3, -14), new(20, -Tall / 2 + 3), new(48, -Tall / 2 + 3)],
                new Color(1, 1, 1, 0.07f));
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    private void DrawFace(QuestOutcome outcome, string book)
    {
        if (book == "black_masks" && outcome == QuestOutcome.Light)
        {
            // Тень за плечом смотрит туда же, куда и он
            Head(new Vector2(24, -14), new Color(Kit.Ink, 0.85f), null);
            Eyes(new Vector2(24, -14), Kit.Gold, 2.4f, _look);
        }

        if (book == "thought_book" && outcome == QuestOutcome.Light)
        {
            DrawOpenDoor();
        }

        DrawColoredPolygon([new(-52, 92), new(-40, 58), new(40, 58), new(52, 92)], Hair);
        Head(Vector2.Zero, Skin, Shade);
        var (eyes, mouth) = (true, true);
        switch (book, outcome)
        {
            case ("red_laugh_book", QuestOutcome.Light):
                DrawRect(new Rect2(-72, -92, 9, 184), new Color(Kit.Blood, 0.8f));
                DrawRect(new Rect2(63, -92, 9, 184), Kit.Ink);
                break;
            case ("red_laugh_book", QuestOutcome.Dark):
                Laugh();
                mouth = false;
                break;
            case ("red_laugh_book", QuestOutcome.OtherDark):
                mouth = false;
                break;
            case ("black_masks", QuestOutcome.Dark):
                DrawMask();
                (eyes, mouth) = (false, false);
                break;
            case ("thought_book", QuestOutcome.Dark):
                Squares();
                break;
            case ("eleazar_book", QuestOutcome.Light):
                DrawBox();
                break;
            case ("eleazar_book", QuestOutcome.Dark):
                Eyes(Vector2.Zero, new Color("d8dce4"), 5.5f, Vector2.Zero);
                eyes = false;
                break;
        }

        if (eyes)
        {
            // Кто перестал объясняться, тот смотрит прямо и ни за кем не следит
            var straight = book == "thought_book" && outcome == QuestOutcome.Light;
            Eyes(Vector2.Zero, Hair, 4, straight ? Vector2.Zero : _look);
        }

        if (mouth)
        {
            DrawLine(new(-12, 36), new(12, 36), new Color("6e4a5a"), 3, true);
        }
    }

    private void Head(Vector2 at, Color skin, Color? shade)
    {
        DrawColoredPolygon(
            [
                at + new Vector2(-34, -44), at + new Vector2(34, -44), at + new Vector2(36, 8),
                at + new Vector2(18, 50), at + new Vector2(0, 62), at + new Vector2(-18, 50), at + new Vector2(-36, 8),
            ],
            skin);
        if (shade is { } dark)
        {
            DrawColoredPolygon(
                [new(6, -44), new(34, -44), new(36, 8), new(18, 50), new(0, 62), new(8, 10)], dark);
            DrawColoredPolygon(
                [new(-42, -6), new(-40, -58), new(-8, -76), new(38, -62), new(42, -6), new(30, -40), new(-18, -44)],
                Hair);
        }
    }

    private void Eyes(Vector2 at, Color color, float size, Vector2 look)
    {
        foreach (var side in new[] { -1, 1 })
        {
            DrawCircle(at + new Vector2(side * 15, -8) + look * new Vector2(5, 3), size, color);
        }
    }

    /// <summary>Рот смеётся без звука и не закрывается.</summary>
    private void Laugh()
    {
        var open = 9 + 3 * Mathf.Sin(Time.GetTicksMsec() / 1000f * 2.2f);
        DrawColoredPolygon(
            [new(-24, 26), new(0, 33), new(24, 26), new(14, 34 + open), new(0, 38 + open), new(-14, 34 + open)],
            new Color("7a1822"));
        DrawColoredPolygon([new(-20, 28), new(0, 34), new(20, 28), new(0, 39)], Kit.Paper);
    }

    private void DrawMask()
    {
        DrawColoredPolygon(
            [new(-38, -40), new(38, -40), new(40, 6), new(20, 48), new(0, 62), new(-20, 48), new(-40, 6)],
            new Color("f2ead8"));
        DrawPolyline([new(-38, -40), new(0, -30), new(38, -40)], Kit.Gold, 4, true);
        DrawColoredPolygon([new(-26, -10), new(-14, -17), new(-5, -7), new(-15, -3)], Kit.Ink);
        DrawColoredPolygon([new(26, -10), new(14, -17), new(5, -7), new(15, -3)], Kit.Ink);
        DrawColoredPolygon([new(-10, 34), new(0, 29), new(10, 34), new(0, 40)], Kit.Blood);
    }

    private void Squares()
    {
        for (var line = -1; line <= 1; line++)
        {
            DrawRect(new Rect2(line * 36 - 2.5f, -92, 5, 184), Kit.Ink);
            DrawRect(new Rect2(-72, line * 46 - 2.5f, 144, 5), Kit.Ink);
        }
    }

    /// <summary>За спиной приоткрыта дверь: из камеры вышли без доказательств.</summary>
    private void DrawOpenDoor()
    {
        DrawRect(new Rect2(28, -72, 40, 164), Kit.Ink);
        DrawRect(new Rect2(32, -68, 32, 160), new Color("e0b870"));
        DrawColoredPolygon([new(50, -68), new(66, -80), new(66, 92), new(50, 92)], new Color("5a3e30"));
        DrawCircle(new Vector2(54, 14), 2.5f, Kit.Gold);
    }

    private void DrawBox()
    {
        DrawColoredPolygon([new(-22, 66), new(20, 62), new(23, 90), new(-20, 92)], new Color("b08a58"));
        DrawColoredPolygon([new(-26, 60), new(22, 55), new(24, 65), new(-25, 70)], new Color("d0aa74"));
    }
}

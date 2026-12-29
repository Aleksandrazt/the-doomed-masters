using System;
using System.Collections.Generic;
using System.Linq;
using DoomedMasters.Core.State;
using Godot;

namespace DoomedMasters.Game.Ui;

/// <summary>
/// Афиша на тумбе Булгакова: внизу напечатано, что обещают, а выше видно, что там на самом деле.
/// Напечатанное после книги не меняется, меняется только то, что за бумагой.
/// </summary>
public partial class PosterView : Control
{
    private const float Stage = 224;

    private static readonly Vector2 View = new(250, 340);
    private static readonly Color Paper = new("e8dcc0");
    private static readonly Color Skin = new("dcb89c");
    private static readonly Color Lamp = new("ffcf7a");

    private static readonly Dictionary<string, (string Title, string Small, Action<PosterView> Draw)> Bills = new()
    {
        ["young_doctor"] = ("ПРИЁМ БОЛЬНЫХ", "без антракта", p => p.DrawHospital()),
        ["white_guard"] = ("ВЕЧЕР У ТУРБИНЫХ", "билеты проданы", p => p.DrawHouse()),
        ["fatal_eggs"] = ("КУРЫ", "научная лекция", p => p.DrawLecture()),
        ["master_and_margarita"] = ("СУД", "вход свободный", p => p.DrawTrial()),
    };

    private readonly string _book;
    private readonly QuestOutcome _outcome;

    public PosterView(string book, QuestOutcome outcome) => (_book, _outcome) = (book, outcome);

    private static float Now => Time.GetTicksMsec() / 1000f;

    private bool IsLight => _outcome == QuestOutcome.Light;

    private bool IsShow => _outcome is QuestOutcome.Dark or QuestOutcome.OtherDark;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ClipContents = true;
        Size = View;
        Position -= View / 2;
    }

    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        var (title, small, draw) = Bills[_book];
        draw(this);
        if (IsShow)
        {
            DrawSpotlights();
        }

        DrawRect(new Rect2(0, Stage, View.X, View.Y - Stage), Paper);
        DrawLine(new Vector2(16, Stage + 14), new Vector2(View.X - 16, Stage + 14), Kit.Blood, 4);
        DrawString(Kit.Bold, new Vector2(0, Stage + 58), title, HorizontalAlignment.Center, View.X, title.Length > 14 ? 21 : title.Length > 10 ? 25 : 28, Kit.Ink);
        DrawString(Kit.Italic, new Vector2(0, Stage + 90), small, HorizontalAlignment.Center, View.X, 22, Kit.Ink);
        DrawRect(new Rect2(Vector2.Zero, View), Paper, false, 14);
    }

    private void Fill(string top, string bottom)
    {
        var (upper, lower) = (new Color(top), new Color(bottom));
        DrawPolygon([Vector2.Zero, new(View.X, 0), new(View.X, Stage), new(0, Stage)], [upper, upper, lower, lower]);
    }

    private void Person(Vector2 foot, float height, Color coat)
    {
        var wide = height * 0.2f;
        DrawColoredPolygon(
            [
                foot - new Vector2(wide, 0), foot + new Vector2(-wide * 0.6f, -height * 0.76f),
                foot + new Vector2(wide * 0.6f, -height * 0.76f), foot + new Vector2(wide, 0),
            ],
            coat);
        DrawCircle(foot - new Vector2(0, height * 0.87f), height * 0.13f, Skin);
    }

    /// <summary>Двое говорят по очереди: над тем, кто говорит, шевелятся чёрточки.</summary>
    private void Talk(Vector2 one, Vector2 other)
    {
        var turn = Mathf.PosMod(Now * 0.5f, 2);
        var place = turn < 1 ? one : other;
        for (var i = 0; i < 3; i++)
        {
            var wide = 10 + 7 * Mathf.Abs(Mathf.Sin(Now * 5 + i * 1.7f));
            DrawLine(place + new Vector2(-wide, -i * 8), place + new Vector2(wide, -i * 8), new Color("fff2d8", 0.85f), 3);
        }
    }

    private void Glow(Vector2 place, float radius)
    {
        var breath = 0.9f + 0.1f * Mathf.Sin(Now * 3 + place.X);
        for (var i = 4; i > 0; i--)
        {
            DrawCircle(place, radius * breath * i / 4, new Color(Lamp, 0.13f));
        }

        DrawCircle(place, 7, Lamp.Lightened(0.5f));
    }

    private void Fire(Vector2 foot, float height)
    {
        for (var i = -1; i <= 1; i++)
        {
            var lick = height * (0.7f + 0.3f * Mathf.Sin(Now * 7 + i * 2));
            DrawColoredPolygon(
                [foot + new Vector2(i * 13 - 11, 0), foot + new Vector2(i * 13, -lick), foot + new Vector2(i * 13 + 11, 0)],
                i == 0 ? Lamp : new Color("e07a34"));
        }
    }

    /// <summary>Ровный театральный свет и ладони, которые хлопают в такт.</summary>
    private void DrawSpotlights()
    {
        foreach (var x in new[] { 40f, 210f })
        {
            DrawColoredPolygon([new(x - 10, 0), new(x + 10, 0), new(125 + (x - 125) * 0.2f + 70, Stage), new(125 + (x - 125) * 0.2f - 70, Stage)], new Color("fff6d8", 0.22f));
        }

        var clap = 5 * Mathf.Abs(Mathf.Sin(Now * 6));
        for (var x = 25; x < 250; x += 40)
        {
            DrawLine(new Vector2(x - 3 - clap, Stage), new Vector2(x - 2 - clap * 0.4f, Stage - 28), Skin, 8, true);
            DrawLine(new Vector2(x + 3 + clap, Stage), new Vector2(x + 2 + clap * 0.4f, Stage - 28), Skin, 8, true);
        }
    }

    /// <summary>До книги метель и фонарь. Потом лампа у кровати или белый свет и ровная очередь.</summary>
    private void DrawHospital()
    {
        if (IsLight)
        {
            Fill("4a4456", "2e2838");
            DrawRect(new Rect2(70, 156, 170, 30), new Color("e4e0dc"));
            DrawColoredPolygon([new(110, 158), new(136, 130), new(210, 128), new(236, 158)], new Color("86685a"));
            DrawCircle(new Vector2(92, 142), 14, Skin);
            Glow(new Vector2(42, 110), 90);
            Person(new Vector2(28, 222), 90, new Color("c4c6cc"));
            Person(new Vector2(222, 224), 84, new Color("bcbcba"));
            Talk(new Vector2(30, 122), new Vector2(222, 128));
            return;
        }

        if (IsShow)
        {
            Fill("fafcfc", "d4dee4");
            for (var i = 0; i < 6; i++)
            {
                Person(new Vector2(Mathf.PosMod(i * 50 + Now * 26, 300) - 25, 196), 104, new Color("9cacb8"));
            }

            return;
        }

        Fill("2a3458", "707ea4");
        var swing = 0.35f * Mathf.Sin(Now * 1.6f);
        var lantern = new Vector2(125 + 70 * Mathf.Sin(swing), 20 + 70 * Mathf.Cos(swing));
        DrawLine(new Vector2(125, 14), lantern, Kit.Ink, 4);
        Glow(lantern, 70);
        DrawRect(new Rect2(0, 190, View.X, 40), new Color("c8d2e4"));
        for (var i = 0; i < 40; i++)
        {
            var x = Mathf.PosMod(i * 47 - Now * (70 + i % 5 * 16), 260);
            DrawLine(new Vector2(x, 12 + i * 31 % 200), new Vector2(x + 14, 8 + i * 31 % 200), new Color("eef2fa", 0.8f), 3);
        }
    }

    private void Stove(Color color)
    {
        DrawRect(new Rect2(150, 36, 80, 188), color);
        for (var y = 58; y < 224; y += 27)
        {
            DrawLine(new Vector2(150, y), new Vector2(230, y), color.Darkened(0.18f), 3);
        }

        DrawRect(new Rect2(168, 172, 44, 40), new Color("2a2028"));
    }

    /// <summary>До книги холодная печь. Потом её топят, и ребёнок пишет на изразцах, или все сидят ровно под софитами.</summary>
    private void DrawHouse()
    {
        if (IsShow)
        {
            Fill("d0b48c", "a8806a");
            for (var i = 0; i < 5; i++)
            {
                Person(new Vector2(35 + i * 45, 170), 96, i % 2 == 0 ? new Color("4c5470") : new Color("6c4c64"));
            }

            DrawRect(new Rect2(14, 140, 222, 50), new Color("faf6ec"));
            return;
        }

        Fill(IsLight ? "dcbc8c" : "50567a", IsLight ? "b08458" : "3a3c5a");
        Stove(IsLight ? new Color("faf8f2") : new Color("b4bccc"));
        DrawRect(new Rect2(24, 40, 80, 100), IsLight ? new Color("f0f6fa") : new Color("1e2444"));
        if (!IsLight)
        {
            return;
        }

        Fire(new Vector2(190, 211), 32);
        var hop = 4 * Mathf.Abs(Mathf.Sin(Now * 3));
        Person(new Vector2(126, 222 - hop), 82, new Color("c45c4a"));
        DrawLine(new Vector2(132, 170 - hop), new Vector2(158 + 6 * Mathf.Sin(Now * 6), 130), new Color("c45c4a"), 8, true);
        DrawPolyline([.. Enumerable.Range(0, 7).Select(i => new Vector2(158 + i * 9, 124 + (i % 2 * 8)))], new Color("3c4074"), 4, true);
        Person(new Vector2(40, 224), 116, new Color("5c5478"));
        Talk(new Vector2(40, 98), new Vector2(126, 130 - hop));
    }

    /// <summary>До книги в ящике стучат. Потом двое спорят над бумагой, или горит красный луч.</summary>
    private void DrawLecture()
    {
        if (IsLight)
        {
            Fill("6c7a74", "42484c");
            Glow(new Vector2(125, 116), 92);
            Person(new Vector2(52, 216), 130, new Color("d0d0cc"));
            Person(new Vector2(198, 216), 130, new Color("34363e"));
            DrawRect(new Rect2(24, 168, 202, 56), new Color("7c563e"));
            DrawColoredPolygon([new(92, 158), new(158, 156), new(164, 170), new(88, 172)], new Color("fbf9f0"));
            Talk(new Vector2(54, 74), new Vector2(196, 74));
            return;
        }

        if (IsShow)
        {
            Fill("4a1a22", "2a0e18");
            var beat = 0.75f + 0.25f * Mathf.Sin(Now * 4);
            DrawColoredPolygon([new(118, 40), new(132, 40), new(210, 224), new(40, 224)], new Color("e8402c", 0.75f * beat));
            DrawCircle(new Vector2(125, 40), 16, Kit.Gold);
            var points = Enumerable.Range(0, 14)
                .Select(i => new Vector2(Mathf.PosMod(Now * 34, 340) - 90 + i * 8, 186 + 7 * Mathf.Sin(i * 0.9f + Now * 6))).ToArray();
            DrawPolyline(points, new Color("7e9654"), 13, true);
            DrawCircle(points[^1], 11, new Color("8ca45e"));
            return;
        }

        Fill("9cb4ac", "6e827c");
        var knock = Mathf.Sin(Now * 1.3f) > 0.6f ? 4 * Mathf.Sin(Now * 46) : 0;
        var crate = new Vector2(56 + knock, 86);
        DrawRect(new Rect2(crate, new Vector2(138, 122)), new Color("b48450"));
        for (var i = 1; i < 4; i++)
        {
            DrawLine(crate + new Vector2(0, i * 31), crate + new Vector2(138, i * 31), new Color("80583a"), 5);
        }

        DrawString(Kit.Bold, crate + new Vector2(0, 56), "КУРЫ", HorizontalAlignment.Center, 138, 30, Paper);
    }

    /// <summary>До книги свечи и пустое кресло. Потом луна и двое уходят, споря, или люстра в полную силу.</summary>
    private void DrawTrial()
    {
        if (IsLight)
        {
            Fill("1c2450", "545a90");
            DrawColoredPolygon([new(118, 60), new(132, 60), new(220, 224), new(30, 224)], new Color("c8d0ec", 0.9f));
            DrawCircle(new Vector2(125, 44), 28, new Color("f8f2d8"));
            // Уходят и всё никак не уйдут: спор ещё не кончен
            var away = Mathf.PosMod(Now * 0.05f, 1);
            var size = Mathf.Lerp(96, 40, away);
            var foot = new Vector2(125, Mathf.Lerp(216, 118, away));
            Person(foot - new Vector2(size * 0.3f, 0), size, new Color("96425a"));
            Person(foot + new Vector2(size * 0.3f, 0), size, new Color("4c548c"));
            Talk(foot + new Vector2(-size * 0.3f, -size - 6), foot + new Vector2(size * 0.3f, -size - 6));
            return;
        }

        Fill(IsShow ? "fff0c4" : "42243a", IsShow ? "f0cc84" : "28162a");
        DrawColoredPolygon([new(82, 224), new(82, 92), new(125, 56), new(168, 92), new(168, 224)], new Color("9c2c40"));
        DrawRect(new Rect2(76, 160, 98, 22), new Color("c04c58"));
        if (IsShow)
        {
            Person(new Vector2(125, 176), 100, new Color("2a2c38"));
            DrawLine(new Vector2(36, 34), new Vector2(214, 34), Kit.Gold, 7);
        }

        for (var i = 0; i < 6; i++)
        {
            var place = IsShow ? new Vector2(42 + i * 33, 32) : new Vector2(i < 3 ? 22 + i * 22 : 118 + i * 22, 206);
            DrawRect(new Rect2(place - new Vector2(4, 0), new Vector2(8, 18)), Paper);
            Fire(place, IsShow ? 26 : 16);
        }
    }
}

/// <summary>Кто собрался у тумбы, когда все книги закрыты: живые люди спорят или хлопают невидимые.</summary>
public partial class PosterCrowd : Control
{
    private static readonly Color[] Coats = [new("5a4a5c"), new("44506e"), new("6e5648"), new("4a5c54"), new("704a58")];

    private readonly bool _isAlive;

    public PosterCrowd(bool isAlive) => _isAlive = isAlive;

    public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;

    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        var now = Time.GetTicksMsec() / 1000f;
        for (var i = 0; i < 12; i++)
        {
            var foot = new Vector2((i - 5.5f) * 112, 0);
            if (_isAlive)
            {
                DrawBystander(foot, i, now);
            }
            else
            {
                DrawPalms(foot, now + (i % 2 * 0.05f));
            }
        }

        if (!_isAlive)
        {
            DrawBow(new Vector2(-800, 60), now);
        }
    }

    /// <summary>Стоят спиной к нам, поворачиваются друг к другу и перебивают.</summary>
    private void DrawBystander(Vector2 foot, int index, float now)
    {
        var lean = 7 * Mathf.Sin(now * 0.9f + index * 2.1f);
        var head = foot + new Vector2(lean, -78);
        DrawColoredPolygon([foot + new Vector2(-46, 70), foot + new Vector2(-34, -40), foot + new Vector2(34, -40), foot + new Vector2(46, 70)], Coats[index % Coats.Length]);
        DrawCircle(head, 25, new Color("4a3a38").Lightened(index % 4 * 0.12f));
        if (Mathf.Sin(now * 1.4f + index * 2.6f) < 0.3f)
        {
            return;
        }

        for (var i = 0; i < 3; i++)
        {
            var wide = 12 + 8 * Mathf.Abs(Mathf.Sin(now * 6 + i + index));
            DrawLine(head + new Vector2(-wide, -36 - i * 9), head + new Vector2(wide, -36 - i * 9), new Color("fff2d8", 0.8f), 4);
        }
    }

    private void DrawPalms(Vector2 foot, float now)
    {
        var apart = 6 + 20 * Mathf.Abs(Mathf.Sin(now * 5));
        foreach (var side in new[] { -1, 1 })
        {
            var palm = foot + new Vector2(side * apart, -70);
            DrawLine(foot + new Vector2(side * 30, 50), palm, new Color("fff4d8", 0.55f), 22, true);
            DrawCircle(palm - new Vector2(0, 12), 19, new Color("fff4d8", 0.7f));
        }
    }

    /// <summary>Булгаков кланяется один в круге света и никак не может закончить.</summary>
    private void DrawBow(Vector2 foot, float now)
    {
        var bend = 0.5f + 0.5f * Mathf.Sin(now * 1.2f);
        DrawColoredPolygon([foot + new Vector2(-40, -760), foot + new Vector2(40, -760), foot + new Vector2(130, 10), foot + new Vector2(-130, 10)], new Color("fff6d8", 0.2f));
        var waist = foot + new Vector2(0, -130);
        var head = waist + Vector2.FromAngle(Mathf.Lerp(-1.5f, -0.2f, bend)) * 130;
        DrawLine(foot + new Vector2(-14, 0), waist, new Color("24262e"), 26, true);
        DrawLine(foot + new Vector2(14, 0), waist, new Color("24262e"), 26, true);
        DrawLine(waist, head, new Color("24262e"), 56, true);
        DrawCircle(head + (head - waist) * 0.2f, 25, new Color("dcb89c"));
    }
}

/// <summary>Следы на лунной дорожке: двое шли рядом, и с ними собака.</summary>
public partial class MoonTracks : Control
{
    public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;

    public override void _Draw()
    {
        for (var i = 0; i < 8; i++)
        {
            // Чем дальше, тем мельче и ближе друг к другу
            var near = 1 - (i * 0.1f);
            var y = -i * 30 * near;
            var step = i % 2 == 0 ? 6 : -6;
            foreach (var side in new[] { -26, 26 })
            {
                DrawSetTransform(new Vector2((side + step) * near, y), 0, new Vector2(1, 1.8f));
                DrawCircle(Vector2.Zero, 6 * near, new Color("4a4e7c"));
            }

            DrawSetTransform(Vector2.Zero, 0, Vector2.One);
            DrawCircle(new Vector2(step * near, y - 12), 4 * near, new Color("4a4e7c"));
        }
    }
}

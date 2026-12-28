using System;
using System.Collections.Generic;
using DoomedMasters.Core.State;
using Godot;

namespace DoomedMasters.Game.Ui;

/// <summary>
/// Декорация одной пьесы на сцене Чехова. Холст и рейки нарисованы на фоне, а здесь то, что меняется:
/// до книги одно, после светлого исхода другое, после тёмного третье.
/// </summary>
public partial class StageSet : Control
{
    private static readonly Color Wood = new("8a6242");
    private static readonly Color Dark = new("4a3428");
    private static readonly Color Brown = new("5a4030");
    private static readonly Color White = new("f0eae4");

    private static readonly Dictionary<string, Action<StageSet>> Sets = new()
    {
        ["seagull"] = s => s.DrawPlatform(),
        ["uncle_vanya"] = s => s.DrawOffice(),
        ["three_sisters"] = s => s.DrawParlour(),
        ["cherry_orchard"] = s => s.DrawOrchard(),
    };

    private readonly string _book;
    private readonly QuestOutcome _outcome;

    public StageSet(string book, QuestOutcome outcome) => (_book, _outcome) = (book, outcome);

    private static float Now => Time.GetTicksMsec() / 1000f;

    public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;

    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw() => Sets[_book](this);

    /// <summary>Занавеска хлопает сама, раздвинута для стульев или висит над чучелом.</summary>
    private void DrawPlatform()
    {
        var open = _outcome != QuestOutcome.None;
        var flap = open ? 0 : Mathf.Sin(Now * 3.1f) * 16 + Mathf.Sin(Now * 7.3f) * 6;
        var cloth = new Color("d8d0c4");
        if (open)
        {
            DrawColoredPolygon([new(-130, -190), new(-96, -190), new(-104, -20), new(-130, -10)], cloth);
            DrawColoredPolygon([new(130, -190), new(96, -190), new(104, -20), new(130, -10)], cloth);
        }
        else
        {
            DrawColoredPolygon(
                [new(-126, -190), new(60, -190), new(66 + flap, -90), new(48 + flap * 1.8f, -8), new(-120 + flap, -14)], cloth);
            foreach (var x in new[] { -90, -46, 0 })
            {
                DrawLine(new(x, -188), new(x + flap, -14), new Color("a8a098"), 4, true);
            }
        }

        if (_outcome == QuestOutcome.Light)
        {
            foreach (var x in new[] { -100, -36, 28, 92 })
            {
                Chair(new Vector2(x, 74), 0);
            }

            // Забытый платок
            DrawColoredPolygon([new(16, 44), new(40, 40), new(46, 62), new(26, 68)], Kit.Paper);
        }
        else if (_outcome == QuestOutcome.Dark)
        {
            Gull(new Vector2(0, -22));
            DrawRect(new Rect2(-110, 26, 220, 12), Wood);
            DrawLine(new(-90, 38), new(-90, 84), Dark, 9);
            DrawLine(new(90, 38), new(90, 84), Dark, 9);
            foreach (var x in new[] { -66, 0, 66 })
            {
                Chair(new Vector2(x, -20), Mathf.Pi);
            }
        }
    }

    /// <summary>Счета щёлкают сами, на карту повесили шляпу, а в стене дырка со светом.</summary>
    private void DrawOffice()
    {
        DrawAfrica(new Vector2(-62, -170));
        if (_outcome == QuestOutcome.Light)
        {
            DrawColoredPolygon([new(-100, -208), new(-20, -214), new(-12, -200), new(-108, -192)], Brown);
            DrawColoredPolygon([new(-84, -206), new(-78, -240), new(-40, -243), new(-34, -210)], Brown);
        }

        if (_outcome == QuestOutcome.Dark)
        {
            var hole = new Vector2(74, -168);
            for (var ring = 4; ring > 0; ring--)
            {
                DrawCircle(hole, ring * 20, new Color(1, 0.94f, 0.72f, 0.16f));
            }

            DrawColoredPolygon(
                [hole + new Vector2(-4, 5), hole + new Vector2(5, 3), new(16, 60), new(-60, 66)], new Color(0.95f, 0.85f, 0.6f, 0.22f));
            DrawCircle(hole, 12, new Color("fffbe8"));
            DrawArc(hole, 13, 0, Mathf.Tau, 20, Dark, 3, true);
        }

        DrawRect(new Rect2(-120, -10, 240, 14), Wood);
        DrawLine(new(-104, 4), new(-104, 76), Dark, 11);
        DrawLine(new(104, 4), new(104, 76), Dark, 11);
        if (_outcome != QuestOutcome.Light)
        {
            Abacus(new Vector2(0, -52));
        }

        if (_outcome == QuestOutcome.OtherDark)
        {
            Chair(new Vector2(-34, 74), 0);
            Chair(new Vector2(40, 74), 0);
        }
        else if (_outcome == QuestOutcome.None)
        {
            Chair(new Vector2(-34, 74), 0);
        }
    }

    /// <summary>Осколки на полу, стол, накрытый на всех, или цветочки, среди которых стоят часы.</summary>
    private void DrawParlour()
    {
        switch (_outcome)
        {
            case QuestOutcome.None:
                foreach (var (x, y, turn) in new[] { (-70, 50, 0.3f), (-34, 66, 1.2f), (6, 48, 2.1f), (38, 70, 0.8f), (76, 54, 2.7f) })
                {
                    DrawSetTransform(new Vector2(x, y), turn, Vector2.One);
                    DrawColoredPolygon([new(-15, 4), new(2, -13), new(16, 1), new(4, 11)], White);
                    DrawLine(new(-6, 2), new(8, -2), new Color("d88a94"), 3);
                }

                DrawSetTransform(Vector2.Zero, 0, Vector2.One);
                break;
            case QuestOutcome.Light:
                foreach (var x in new[] { -92, -30, 32, 94 })
                {
                    Chair(new Vector2(x, 26), 0);
                }

                DrawColoredPolygon([new(-126, 0), new(126, 0), new(140, 30), new(-140, 30)], White);
                DrawColoredPolygon([new(-140, 30), new(140, 30), new(134, 66), new(-134, 66)], new Color("cfc8c2"));
                foreach (var x in new[] { -92, -46, 0, 46, 92 })
                {
                    DrawSetTransform(new Vector2(x, 14), 0, new Vector2(1, 0.45f));
                    DrawCircle(Vector2.Zero, 16, new Color("9aa4b8"));
                }

                DrawSetTransform(Vector2.Zero, 0, Vector2.One);
                SmallClock(new Vector2(0, -130), Now * 0.4f - Mathf.PosMod(Now, 3) * 0.08f);
                break;
            default:
                for (var i = 0; i < 34; i++)
                {
                    Flower(new Vector2(-132 + (i * 0.618f % 1) * 264, -200 + i * 8.4f), i);
                }

                SmallClock(new Vector2(0, -96), 0);
                break;
        }
    }

    /// <summary>Дверь среди сада: заколочена, открыта, и у порога доска, или закрашена вместе со стеной.</summary>
    private void DrawOrchard()
    {
        var door = new Rect2(-44, -120, 88, 180);
        if (_outcome == QuestOutcome.Dark)
        {
            // Двери больше нет, только холст здесь чуть новее
            DrawRect(door, new Color("dde6e0"));
            for (var i = 0; i < 26; i++)
            {
                DrawCircle(new Vector2(-40 + i * 37 % 80, -112 + i * 53 % 160), 12, i % 3 == 0 ? new Color("f6d8e0") : White);
            }

            return;
        }

        DrawRect(door.Grow(8), Dark);
        if (_outcome == QuestOutcome.None)
        {
            DrawRect(door, Wood);
            DrawLine(new(-66, -84), new(66, -44), new Color("a88a68"), 22);
            DrawLine(new(-66, -4), new(66, -40), new Color("9a7c5c"), 22);
            return;
        }

        DrawRect(door, new Color("f0d49a"));
        DrawColoredPolygon([new(-44, -120), new(-92, -134), new(-92, 78), new(-44, 60)], Wood);
        DrawRect(new Rect2(18, 28, 104, 46), White);
        DrawLine(new(70, 74), new(70, 94), Dark, 8);
        DrawString(Kit.Bold, new Vector2(28, 62), "Фирс", HorizontalAlignment.Center, 84, 30, Kit.Ink);
    }

    private void Chair(Vector2 foot, float turn)
    {
        DrawSetTransform(foot, turn, Vector2.One);
        DrawRect(new Rect2(-20, -78, 7, 78), Dark);
        DrawRect(new Rect2(14, -78, 7, 78), Dark);
        DrawRect(new Rect2(-20, -76, 41, 11), Wood);
        DrawRect(new Rect2(-20, -56, 41, 8), Wood);
        DrawRect(new Rect2(-24, -36, 49, 10), Wood);
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    private void Gull(Vector2 foot)
    {
        DrawRect(new Rect2(foot + new Vector2(-34, -8), new Vector2(68, 10)), Dark);
        DrawColoredPolygon(
            [foot + new Vector2(-26, -10), foot + new Vector2(-44, -40), foot + new Vector2(-8, -72), foot + new Vector2(16, -74), foot + new Vector2(30, -44), foot + new Vector2(20, -10)],
            White);
        DrawColoredPolygon([foot + new Vector2(14, -68), foot + new Vector2(38, -60), foot + new Vector2(14, -54)], Kit.Gold);
        DrawCircle(foot + new Vector2(8, -62), 4, Kit.Ink);
    }

    private void Abacus(Vector2 at)
    {
        DrawRect(new Rect2(at + new Vector2(-54, -36), new Vector2(108, 76)), Dark);
        DrawRect(new Rect2(at + new Vector2(-46, -28), new Vector2(92, 60)), new Color("c8b490"));
        for (var row = 0; row < 3; row++)
        {
            var y = at.Y - 16 + row * 20;
            DrawLine(new(at.X - 46, y), new(at.X + 46, y), Dark, 2);
            // Сами собой щёлкают только нетронутые счета
            var moved = _outcome == QuestOutcome.None && (int)(Now * 1.5f + row) % 3 == 0;
            for (var i = 0; i < 4; i++)
            {
                DrawCircle(new Vector2(at.X - 36 + i * 13 + (i > 1 && !moved ? 28 : 0), y), 7, i == 1 ? Dark : Kit.Blood);
            }
        }
    }

    private void DrawAfrica(Vector2 at)
    {
        DrawRect(new Rect2(at + new Vector2(-56, -52), new Vector2(112, 118)), new Color("d8c8a0"));
        DrawColoredPolygon(
            [
                at + new Vector2(-34, -34), at + new Vector2(20, -38), at + new Vector2(28, -8), at + new Vector2(42, -4),
                at + new Vector2(20, 24), at + new Vector2(10, 52), at + new Vector2(-6, 54), at + new Vector2(-14, 6), at + new Vector2(-40, 0),
            ],
            new Color("8a9a5c"));
    }

    private void SmallClock(Vector2 at, float turn)
    {
        DrawCircle(at, 36, Kit.Gold);
        DrawCircle(at, 29, White);
        DrawLine(at, at + Vector2.FromAngle(turn - Mathf.Pi / 2) * 23, Kit.Ink, 4, true);
        DrawLine(at, at + Vector2.FromAngle(turn / 12 - Mathf.Pi / 2) * 15, Kit.Ink, 5, true);
    }

    private void Flower(Vector2 at, int kind)
    {
        var color = (kind % 3) switch
        {
            0 => new Color("e08aa8"),
            1 => new Color("e8c0d0"),
            _ => new Color("c87898"),
        };
        for (var petal = 0; petal < 5; petal++)
        {
            DrawCircle(at + Vector2.FromAngle(Mathf.Tau * petal / 5) * 9, 7.5f, color);
        }

        DrawCircle(at, 6, Kit.Gold);
    }
}

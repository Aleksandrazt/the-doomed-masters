using System;
using System.Collections.Generic;
using Godot;

namespace DoomedMasters.Game.Ui;

/// <summary>Вещь в белом зале Толстого: та, что вернулась после книги, или та, что не вынесли.</summary>
public partial class HallThing : Control
{
    private static readonly Color Wood = new("8a6242");
    private static readonly Color Dark = new("4a3428");

    private static readonly Dictionary<string, Action<HallThing>> Things = new()
    {
        ["anna"] = t => t.DrawHorse(),
        ["war_peace"] = t => t.DrawBoard(),
        ["ivan_ilyich"] = t => t.DrawStool(),
        ["resurrection_book"] = t => t.DrawPail(),
        ["to_mirror"] = t => t.DrawMirror(),
        ["to_drawing"] = t => t.DrawDrawing(),
        ["to_chair"] = t => t.DrawArmchair(),
        [Emptiness] = t => t.DrawEmptiness(),
    };

    /// <summary>Место, где очень чисто и ничего нет.</summary>
    public const string Emptiness = "";

    private readonly string _thing;

    public HallThing(string thing) => _thing = thing;

    public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;

    public override void _Draw() => Things[_thing](this);

    private void DrawHorse()
    {
        Shade(62);
        DrawColoredPolygon(
            [
                new(-46, -46), new(18, -48), new(32, -84), new(50, -92), new(68, -72), new(62, -64),
                new(48, -68), new(38, -22), new(-40, -22),
            ],
            new Color("dcb070"));
        foreach (var x in new[] { -34, -20, 18, 30 })
        {
            DrawLine(new(x, -24), new(x, -8), Dark, 7);
        }

        DrawLine(new(-52, -8), new(48, -8), Dark, 7);
        DrawCircle(new Vector2(-36, 0), 11, Kit.Blood);
        DrawCircle(new Vector2(32, 0), 11, Kit.Blood);
    }

    private void DrawBoard()
    {
        Shade(40);
        DrawColoredPolygon([new(-22, 4), new(8, 4), new(46, -182), new(18, -186)], new Color("b08a5c"));
        DrawLine(new(-4, 0), new(32, -180), Wood, 3);
        DrawColoredPolygon([new(8, -96), new(34, -122), new(58, -112), new(36, -88)], new Color("6f9a44"));
        DrawLine(new(8, -96), new(48, -110), new Color("3f5a2a"), 3);
    }

    private void DrawStool()
    {
        Shade(48);
        foreach (var x in new[] { -34, -16, 18, 36 })
        {
            DrawLine(new(x, -62), new(x, x is -34 or 36 ? 4 : -10), Dark, 9);
        }

        DrawColoredPolygon([new(-42, -70), new(44, -70), new(36, -88), new(-34, -88)], Wood);
        DrawRect(new Rect2(-34, -166, 9, 84), Dark);
        DrawRect(new Rect2(27, -166, 9, 84), Dark);
        DrawRect(new Rect2(-34, -160, 70, 14), Wood);
        DrawRect(new Rect2(-34, -126, 70, 11), Wood);
    }

    private void DrawPail()
    {
        Shade(50);
        DrawArc(new Vector2(0, -74), 40, Mathf.Pi, Mathf.Tau, 18, new Color("6a6a70"), 5);
        DrawColoredPolygon([new(-44, -76), new(44, -76), new(32, 4), new(-32, 4)], new Color("8d9298"));
        DrawColoredPolygon([new(8, -76), new(44, -76), new(32, 4), new(10, 4)], new Color("6c727c"));
        DrawColoredPolygon([new(-44, -76), new(0, -86), new(44, -76), new(0, -66)], new Color("bcd4e4"));
    }

    private void DrawMirror()
    {
        DrawRect(new Rect2(-52, -240, 104, 240), new Color("9a7a44"));
        DrawRect(new Rect2(-41, -229, 82, 218), new Color("a8b4bc"));
        DrawColoredPolygon([new(-41, -110), new(41, -200), new(41, -160), new(-41, -70)], new Color("ccd6da"));
    }

    private void DrawDrawing()
    {
        DrawRect(new Rect2(-34, -50, 68, 50), new Color("f4ecd8"));
        DrawPolyline([new(-20, -28), new(10, -28), new(22, -40)], Kit.Blood, 4);
        foreach (var x in new[] { -20, -12, -4, 4, 10 })
        {
            DrawLine(new(x, -28), new(x - 3, -10), Kit.Blood, 3);
        }

        DrawCircle(new Vector2(0, -46), 3, Kit.Ink);
    }

    private void DrawArmchair()
    {
        Shade(70);
        DrawRect(new Rect2(-50, -130, 100, 90), new Color("7a4a44"));
        DrawRect(new Rect2(-62, -72, 124, 50), new Color("8c5850"));
        foreach (var side in new[] { -1, 1 })
        {
            DrawRect(new Rect2(side * 56 - 13, -92, 26, 70), new Color("6a3e3a"));
            // Здесь протёрли чьи-то руки
            DrawRect(new Rect2(side * 56 - 9, -92, 18, 12), new Color("b09078"));
            DrawLine(new(side * 50, -22), new(side * 52, 2), Dark, 9);
        }
    }

    private void DrawEmptiness()
    {
        DrawColoredPolygon(
            [new(-78, 6), new(78, 6), new(58, -34), new(-58, -34)], new Color(1, 1, 1, 0.5f));
        DrawColoredPolygon(
            [new(-60, -46), new(60, -46), new(60, -190), new(-60, -190)], new Color(1, 1, 1, 0.42f));
    }

    private void Shade(float width) => DrawColoredPolygon(
        [new(-width, 4), new(0, -8), new(width, 4), new(0, 16)], new Color(Kit.Ink, 0.4f));
}

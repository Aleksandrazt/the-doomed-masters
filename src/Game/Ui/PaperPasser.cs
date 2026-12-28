using System;
using System.Collections.Generic;
using DoomedMasters.Core.State;
using Godot;

namespace DoomedMasters.Game.Ui;

/// <summary>
/// Прохожий на бумажной набережной. Вырезан из листа: когда поворачивается, от него на миг остаётся линия.
/// После светлого исхода стоит неровно, и рядом пятно. После тёмного качается в такт со всеми.
/// </summary>
public partial class PaperPasser : Control
{
    private const float Lap = 9;
    private const float Turning = 1.2f;

    private static readonly Color Edge = new("fbf8f0");
    private static readonly Color Skin = new("e6c4ae");

    private static readonly Dictionary<string, Action<PaperPasser>> Passers = new()
    {
        ["little_tragedies"] = p => p.DrawViolinist(),
        ["captains_daughter"] = p => p.DrawLady(),
        ["eugene_onegin"] = p => p.DrawDandy(),
        ["fairy_tales"] = p => p.DrawNurse(),
    };

    private readonly string _book;
    private readonly QuestOutcome _outcome;

    public PaperPasser(string book, QuestOutcome outcome) => (_book, _outcome) = (book, outcome);

    private static float Now => Time.GetTicksMsec() / 1000f;

    public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;

    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        // Кто говорит в рифму, поворачивается вместе с остальными
        var own = _outcome == QuestOutcome.Dark ? 0 : _book.Length * 1.7f;
        var turn = Mathf.PosMod(Now + own, Lap);
        var width = turn < Turning ? Mathf.Max(0.04f, Mathf.Abs(Mathf.Cos(turn / Turning * Mathf.Pi))) : 1;
        var lean = _outcome switch
        {
            QuestOutcome.Light => 0.07f + Mathf.Sin(Now * 0.7f + own) * 0.05f,
            QuestOutcome.Dark => Mathf.Sin(Now * Mathf.Pi) * 0.09f,
            _ => Mathf.Sin(Now * 0.9f + own) * 0.02f,
        };
        if (_outcome == QuestOutcome.Light)
        {
            DrawCircle(new Vector2(54, 6), 17, Kit.Ink);
            DrawCircle(new Vector2(74, 10), 8, Kit.Ink);
            DrawCircle(new Vector2(40, 14), 6, Kit.Ink);
        }

        DrawSetTransform(Vector2.Zero, lean, new Vector2(width, 1));
        Passers[_book](this);
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Вырезанный кусок: заливка и белый обрез.</summary>
    private void Piece(Color color, params Vector2[] points)
    {
        DrawColoredPolygon(points, color);
        DrawPolyline([.. points, points[0]], Edge, 5, true);
    }

    private void Head(Vector2 at, float radius = 19)
    {
        DrawCircle(at, radius + 4, Edge);
        DrawCircle(at, radius, Skin);
    }

    private void DrawViolinist()
    {
        Piece(new Color("4a5468"), new(-34, 0), new(-26, -118), new(26, -118), new(34, 0));
        Head(new Vector2(0, -138));
        Piece(new Color("aaa6a2"), new(-22, -140), new(-18, -164), new(18, -164), new(22, -140), new(0, -152));
        Piece(new Color("96603a"), new(8, -122), new(50, -112), new(48, -88), new(6, -100));
        DrawLine(new Vector2(48, -100), new Vector2(82, -96), new Color("4a3428"), 5);
        DrawLine(new Vector2(4, -84 + Mathf.Sin(Now * 3) * 8), new Vector2(66, -126), new Color("4a3428"), 4, true);
    }

    private void DrawLady()
    {
        Piece(new Color("76a8ce"), new(-56, 0), new(-18, -84), new(-22, -118), new(22, -118), new(18, -84), new(56, 0));
        Head(new Vector2(0, -138));
        Piece(new Color("96683f"), new(-22, -136), new(-18, -164), new(18, -164), new(22, -136), new(0, -150));
        DrawCircle(new Vector2(0, -168), 10, new Color("96683f"));
        Piece(new Color("c84a5a"), new(14, -100), new(50, -106), new(54, -70), new(18, -64));
    }

    private void DrawDandy()
    {
        Piece(new Color("345684"), new(-30, 0), new(-30, -60), new(-24, -118), new(24, -118), new(30, -60), new(30, 0), new(4, 0), new(0, -50), new(-4, 0));
        Head(new Vector2(0, -138));
        Piece(new Color("2a2c3c"), new(-30, -150), new(-18, -154), new(-20, -196), new(20, -196), new(18, -154), new(30, -150));
        DrawLine(new Vector2(22, -92), new Vector2(34, -132), new Color(Kit.Gold), 4, true);
        DrawArc(new Vector2(28, -140), 9, 0, Mathf.Tau, 20, Kit.Gold, 4, true);
    }

    private void DrawNurse()
    {
        Piece(new Color("708cb0"), new(-46, 0), new(-26, -112), new(22, -112), new(38, 0));
        Head(new Vector2(-2, -132));
        Piece(new Color("e0d6be"), new(-30, -112), new(-26, -148), new(-2, -160), new(22, -148), new(26, -112), new(14, -140), new(-18, -140));
        Piece(new Color("d89a50"), new(42, 0), new(48, -56), new(72, -56), new(78, 0));
        Head(new Vector2(60, -70), 13);
    }
}

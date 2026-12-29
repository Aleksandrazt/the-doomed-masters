using System;
using System.Collections.Generic;
using DoomedMasters.Core.State;
using Godot;

namespace DoomedMasters.Game.Ui;

/// <summary>
/// Мост к вершине на перевале. До книги это верёвка над пропастью. После светлого исхода мост крепкий,
/// и по нему кто-то ходит. После тёмного висят обрывки, а вершина за ними выросла и сияет.
/// </summary>
public partial class PassBridge : Control
{
    private const float Half = 104;

    private static readonly Color Rope = new("8a7a68");
    private static readonly Color Wood = new("9a7450");
    private static readonly Color Skin = new("d8b49c");

    // Картинка вершины вырезана из фона хаба, поэтому растянута так же, как он
    private static readonly Rect2 PeakPlace = new(At(-230, -496), At(460, 504));

    // Кто ходит по мосту и что живёт на вершине, у каждой книги своё
    private static readonly Dictionary<string, (Color Coat, Action<PassBridge>? Peak)> Sights = new()
    {
        ["mtsyri"] = (new Color("3c3a44"), null),
        ["hero_of_our_time"] = (new Color("5a6a4a"), b => b.DrawWindows()),
        ["demon"] = (new Color("a8643c"), b => b.DrawHalo()),
        ["poems"] = (new Color("4a5a86"), b => b.DrawBolts()),
    };

    private readonly string _book;
    private readonly QuestOutcome _outcome;
    private readonly Texture2D? _peak;

    public PassBridge(string book, QuestOutcome outcome)
    {
        (_book, _outcome) = (book, outcome);
        _peak = outcome == QuestOutcome.Dark ? GameFiles.Art($"peak_{book}") : null;
    }

    private static float Now => Time.GetTicksMsec() / 1000f;

    public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;

    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        switch (_outcome)
        {
            case QuestOutcome.Light:
                DrawBridge();
                break;
            case QuestOutcome.Dark:
                DrawTextureRect(_peak!, PeakPlace, false);
                Sights[_book].Peak?.Invoke(this);
                DrawRuin();
                break;
            default:
                DrawRope();
                break;
        }
    }

    private static Vector2 Sag(float part, float depth) =>
        new(Mathf.Lerp(-Half, Half, part), Mathf.Sin(part * Mathf.Pi) * depth);

    private void DrawRope()
    {
        var sway = 24 + Mathf.Sin(Now * 1.3f + _book.Length) * 5;
        var points = new Vector2[13];
        for (var i = 0; i < points.Length; i++)
        {
            points[i] = Sag(i / 12f, sway);
        }

        DrawPolyline(points, Rope, 4, true);
        for (var i = 1; i < points.Length - 1; i += 2)
        {
            DrawLine(points[i] + new Vector2(-7, 2), points[i] + new Vector2(7, 2), Wood, 5);
        }
    }

    private void DrawBridge()
    {
        for (var i = 0; i < 14; i++)
        {
            var place = Sag(i / 13f, 9);
            DrawLine(place + new Vector2(-7, 0), place + new Vector2(6, 0), Wood.Darkened(i % 2 * 0.15f), 13);
        }

        foreach (var x in new[] { -Half, 0, Half })
        {
            var foot = Sag((x + Half) / (2 * Half), 9);
            DrawLine(foot, foot - new Vector2(0, 32), Wood.Darkened(0.3f), 6);
        }

        DrawPolyline([new(-Half, -30), new(0, -21), new(Half, -30)], Wood.Lightened(0.1f), 5, true);
        // Идёт туда и обратно и посередине останавливается передохнуть
        var way = Mathf.Sin(Now * 0.28f + _book.Length);
        var walker = Sag(0.5f + way * way * way * 0.44f, 9);
        var step = Mathf.Abs(Mathf.Sin(Now * 4)) * 2 * Mathf.Abs(way);
        DrawColoredPolygon(
            [walker + new Vector2(-9, -6), walker + new Vector2(-6, -38 - step), walker + new Vector2(6, -38 - step), walker + new Vector2(9, -6)],
            Sights[_book].Coat);
        DrawCircle(walker - new Vector2(0, 45 + step), 7, Skin);
    }

    private void DrawRuin()
    {
        foreach (var side in new[] { -1, 1 })
        {
            var swing = Mathf.Sin(Now * 0.9f + side) * 4;
            DrawPolyline(
                [new(side * Half, 0), new(side * (Half - 14) + swing * 0.5f, 36), new(side * (Half - 18) + swing, 78)], Rope, 4, true);
            for (var i = 1; i < 4; i++)
            {
                var place = new Vector2(side * (Half - 5 * i) + swing * i * 0.3f, i * 22);
                DrawLine(place - new Vector2(8, 2), place + new Vector2(8, 2), Wood.Darkened(0.35f), 5);
            }
        }
    }

    /// <summary>Точка на фоне хаба, отсчитанная от моста.</summary>
    private static Vector2 At(float x, float y) => new Vector2(x, y) * Backdrop.DriftScale;

    private void DrawWindows()
    {
        for (var i = 0; i < 3; i++)
        {
            var light = 0.45f + 0.35f * Mathf.Sin(Now * 2 + i * 1.9f);
            DrawCircle(At(-44 + i * 38, -244), 20, new Color(Kit.Gold.Lightened(0.3f), light * 0.35f));
            DrawRect(new Rect2(At(-54 + i * 38, -256), At(20, 24)), new Color(Kit.Gold.Lightened(0.4f), light));
        }
    }

    private void DrawHalo()
    {
        var heart = At(0, -470);
        for (var i = 0; i < 12; i++)
        {
            // Луч тает к концу, поэтому это клин с прозрачным остриём, а не линия
            var ray = Vector2.FromAngle(Mathf.Tau * i / 12 + Now * 0.08f);
            var side = ray.Orthogonal() * 7;
            DrawPolygon(
                [heart - side, heart + side, heart + ray * (96 + i % 2 * 34)],
                [new Color("e4ccff", 0.7f), new Color("e4ccff", 0.7f), new Color("d8b4ff", 0)]);
        }
    }

    private void DrawBolts()
    {
        var seen = Mathf.Max(0, Mathf.Sin(Now * 1.3f));
        Vector2[] bolt = [At(4, -330), At(-16, -276), At(10, -258), At(-12, -196), At(4, -180), At(-10, -130)];
        DrawPolyline(bolt, new Color("aab4ff", seen * 0.35f), 16, true);
        DrawPolyline(bolt, new Color("f2f4ff", seen), 5, true);
    }
}

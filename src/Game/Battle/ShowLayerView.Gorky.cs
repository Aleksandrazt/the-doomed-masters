using System;
using System.Linq;
using DoomedMasters.Game.Ui;
using Godot;

namespace DoomedMasters.Game.Battle;

/// <summary>Огонь, подвал, гавань и птицы: слои приёмов из книг Горького.</summary>
public partial class ShowLayerView
{
    /// <summary>Горящее сердце поднимается над головой и бьётся.</summary>
    private void DrawHeart()
    {
        var lift = Mathf.Lerp(160, -170, EaseOut(Math.Min(1, _done * 1.8f)));
        var beat = 1 + 0.14f * Mathf.Abs(Mathf.Sin(_done * 20));
        var place = _center + new Vector2(0, lift);
        for (var ring = 4; ring > 0; ring--)
        {
            DrawCircle(place, ring * 62 * beat, new Color(_color, 0.12f * _seen));
        }

        Shape(1.5f * beat, _color);
        Shape(0.8f * beat, Kit.Gold.Lightened(0.5f));

        void Shape(float size, Color color) => DrawColoredPolygon(
            [.. new Vector2[]
            {
                new(0, 62), new(-54, 8), new(-62, -28), new(-40, -54), new(-14, -48), new(0, -26),
                new(14, -48), new(40, -54), new(62, -28), new(54, 8),
            }.Select(p => place + p * size)],
            new Color(color, _seen));
    }

    /// <summary>Огонь выше человека. Поглядеть на него некому.</summary>
    private void DrawBlaze()
    {
        var grown = EaseOut(Math.Min(1, _done * 1.8f));
        foreach (var (share, color) in new[] { (1f, Kit.Blood), (0.7f, _color), (0.4f, _color.Lightened(0.7f)) })
        {
            var tall = 860 * grown * share * (1 + 0.05f * Mathf.Sin(_done * 40 + share * 5));
            var wide = 260 * share;
            var foot = _center + new Vector2(0, 330);
            DrawColoredPolygon(
                [
                    foot + new Vector2(-wide * 0.7f, 0), foot + new Vector2(-wide, -tall * 0.3f),
                    foot + new Vector2(Mathf.Sin(_done * 16) * 50, -tall - 1),
                    foot + new Vector2(wide, -tall * 0.34f), foot + new Vector2(wide * 0.7f, 0),
                ],
                new Color(color, 0.5f * _seen));
        }
    }

    /// <summary>Ступени загораются снизу вверх.</summary>
    private void DrawStairs()
    {
        for (var i = 0; i < _layer.Count; i++)
        {
            var seen = Math.Clamp(_done * (_layer.Count + 4) - i, 0, 1) * _seen;
            var place = _center + new Vector2(-300 + i * 46, 290 - i * 78);
            DrawRect(new Rect2(place, new Vector2(330, 30)), new Color(_color, 0.92f * seen));
            DrawRect(new Rect2(place + new Vector2(0, 30), new Vector2(330, 48)),
                new Color(_color.Darkened(0.55f), 0.8f * seen));
        }
    }

    /// <summary>Ноты поднимаются и гаснут одна за другой.</summary>
    private void DrawNotes()
    {
        foreach (var (i, piece) in _pieces.Index())
        {
            var left = Math.Clamp((_layer.Count - i) / (float)_layer.Count * 1.1f - _done, 0, 0.2f) * 5 * _seen;
            var place = _center + new Vector2(
                Mathf.Cos(piece.Angle) * 300, Mathf.Sin(piece.Angle) * 230 - _done * 90);
            var ink = new Color(_color, left);
            DrawCircle(place, 20, ink);
            DrawLine(place + new Vector2(17, 0), place + new Vector2(17, -84), ink, 7, true);
            DrawLine(place + new Vector2(17, -84), place + new Vector2(52, -58), ink, 9, true);
        }
    }

    private void DrawOar()
    {
        var way = Math.Sign(_to.X - _from.X);
        var turn = way * Mathf.Lerp(-1.9f, 1.1f, EaseInOut(Math.Min(1, _done * 1.5f)));
        DrawSetTransform(_center + new Vector2(-way * 60, 260), turn, Vector2.One);
        var wood = new Color(_color, _seen);
        DrawLine(Vector2.Zero, new Vector2(0, -400), wood, 24, true);
        DrawColoredPolygon(
            [new(-14, -380), new(-46, -440), new(-42, -620), new(0, -652), new(42, -620), new(46, -440), new(14, -380)],
            wood);
        DrawLine(new Vector2(0, -420), new Vector2(0, -620), new Color(_color.Darkened(0.4f), _seen), 7, true);
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Монеты взлетают, вертятся и падают.</summary>
    private void DrawCoins()
    {
        foreach (var piece in _pieces)
        {
            var place = _center + new Vector2(
                Mathf.Cos(piece.Angle) * 330 * piece.Reach * _done,
                (-900 * piece.Reach * _done) + (1150 * _done * _done));
            var spin = Mathf.Abs(Mathf.Cos(_done * 16 + piece.Angle));
            DrawSetTransform(place, 0, new Vector2(0.2f + 0.8f * spin, 1));
            DrawCircle(Vector2.Zero, 30, new Color(_color.Darkened(0.35f), _seen));
            DrawCircle(Vector2.Zero, 23, new Color(_color, _seen));
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Рядом встаёт второй, лица не видно, видно плечо.</summary>
    private void DrawAlly()
    {
        var way = Math.Sign(_to.X - _from.X);
        var come = 420 * (1 - EaseOut(Math.Min(1, _done * 2.4f)));
        DrawSetTransform(_center + new Vector2(way * (290 - come), 240), 0, new Vector2(way, 1));
        var dark = new Color(_color, 0.96f * _seen);
        DrawColoredPolygon(
            [
                new(-190, 160), new(-170, -110), new(-90, -190), new(80, -190), new(160, -110), new(190, 160),
            ],
            dark);
        DrawCircle(new Vector2(0, -290), 86, dark);
        DrawLine(new(130, -110), new(270, -10), dark, 58, true);
        DrawCircle(new Vector2(280, -4), 38, new Color(_color.Lightened(0.3f), _seen));
        DrawPolyline([new(-168, -108), new(-88, -188), new(80, -188)], new Color(Kit.Gold, 0.7f * _seen), 7, true);
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    private void DrawBoat()
    {
        const float water = 640;
        var way = Math.Sign(_to.X - _from.X);
        var x = Mathf.Lerp(_from.X - way * 400, _from.X + way * 900, EaseInOut(_done));
        DrawRect(new Rect2(0, water, Kit.Screen.X, 60), new Color(_color.Darkened(0.2f), 0.7f * _seen));
        DrawSetTransform(new Vector2(x, water + Mathf.Sin(_done * 14) * 7), 0, new Vector2(way, 1));
        var dark = new Color(Kit.Ink, _seen);
        DrawColoredPolygon([new(-220, -46), new(230, -60), new(150, 40), new(-160, 40)], dark);
        foreach (var rider in new[] { -70, 50 })
        {
            DrawCircle(new Vector2(rider, -152), 26, dark);
            DrawColoredPolygon(
                [new(rider - 36, -46), new(rider - 26, -128), new(rider + 26, -128), new(rider + 36, -46)], dark);
        }

        var stroke = Mathf.Sin(_done * 14) * 60;
        DrawLine(new(60, -90), new(-30 + stroke, 50), new Color(_color.Lightened(0.4f), _seen), 11, true);
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Уж ложится кольцами и закрывает собой того, кто внутри.</summary>
    private void DrawSnake()
    {
        const int parts = 90;
        var shown = (int)(parts * EaseOut(Math.Min(1, _done * 1.9f)));
        for (var i = 0; i < shown; i++)
        {
            var place = Coil(i);
            DrawCircle(place, 40, new Color(i % 6 < 3 ? _color : _color.Darkened(0.22f), _seen));
        }

        if (shown == 0)
        {
            return;
        }

        var head = Coil(shown);
        DrawCircle(head, 54, new Color(_color.Lightened(0.12f), _seen));
        foreach (var side in new[] { -1, 1 })
        {
            DrawCircle(head + new Vector2(side * 40, 8), 15, new Color(Kit.Gold, _seen));
            DrawCircle(head + new Vector2(side * 19, -14), 8, new Color(Kit.Ink, _seen));
        }

        Vector2 Coil(int i)
        {
            var angle = i / (float)parts * Mathf.Tau * 2.5f;
            return _center + new Vector2(
                Mathf.Cos(angle) * (330 - i * 1.1f), 330 - i * 5.2f + Mathf.Sin(angle) * 74);
        }
    }

    /// <summary>Крылья раскрываются во весь размах и бьют.</summary>
    private void DrawWings()
    {
        var spread = EaseOut(Math.Min(1, _done * 2.4f));
        var beat = Mathf.Sin(_done * 13) * 0.24f;
        foreach (var side in new[] { -1, 1 })
        {
            DrawSetTransform(_center + new Vector2(side * 30, -20), side * beat, new Vector2(side * spread, 1));
            for (var i = 0; i < 7; i++)
            {
                var angle = -1.15f + i * 0.27f;
                var tip = Vector2.FromAngle(angle) * (470 - i * 34);
                var width = Vector2.FromAngle(angle + Mathf.Pi / 2) * 40;
                DrawColoredPolygon(
                    [Vector2.Zero, tip * 0.6f - width, tip, tip * 0.6f + width],
                    new Color(i % 2 == 0 ? _color : _color.Lightened(0.14f), 0.92f * _seen));
            }
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}

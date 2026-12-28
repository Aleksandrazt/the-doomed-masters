using System;
using System.Linq;
using DoomedMasters.Game.Ui;
using Godot;

namespace DoomedMasters.Game.Battle;

/// <summary>Смех, тишина, маски и прутья: слои приёмов из книг Андреева.</summary>
public partial class ShowLayerView
{
    /// <summary>Рты без лиц раскрываются и смеются. Кто смеётся, не видно.</summary>
    private void DrawGrins()
    {
        foreach (var (i, piece) in _pieces.Index())
        {
            var born = Math.Clamp(_done * 4 - piece.Phase * 1.5f, 0, 1);
            var place = _center + Vector2.FromAngle(piece.Angle) * new Vector2(360, 300) * piece.Reach;
            var size = (0.7f + piece.Size) * born;
            if (size < 0.05f)
            {
                continue;
            }

            var open = 20 + 12 * Mathf.Sin(_done * 14 + i);
            DrawSetTransform(place, Mathf.Sin(piece.Angle * 3) * 0.3f, new Vector2(size, size));
            DrawColoredPolygon(
                [new(-62, -14), new(-24, 0), new(24, 0), new(62, -14), new(36, 6 + open), new(0, 14 + open), new(-36, 6 + open)],
                new Color(_color, 0.95f * _seen));
            DrawColoredPolygon(
                [new(-52, -9), new(-22, 2), new(22, 2), new(52, -9), new(24, 15), new(-24, 15)],
                new Color(Kit.Paper, _seen));
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Тьма сходится к середине, и звук в ней кончается: волна выпрямляется в линию.</summary>
    private void DrawHush()
    {
        var closed = EaseInOut(Math.Min(1, _done * 1.6f));
        for (var ring = 0; ring < 7; ring++)
        {
            DrawArc(_center, Mathf.Lerp(760, 210, closed) + ring * 74, 0, Mathf.Tau, 48,
                new Color(_color, 0.5f * _seen), 78, true);
        }

        var wave = new Vector2[61];
        for (var i = 0; i < wave.Length; i++)
        {
            var x = (i / 60f - 0.5f) * 420;
            wave[i] = _center + new Vector2(x, Mathf.Sin(i * 0.9f + _done * 20) * 74 * (1 - closed));
        }

        DrawPolyline(wave, new Color(Kit.Paper, 0.8f * _seen), 4, true);
    }

    /// <summary>Узкая светлая полоса: слева красное, справа чёрное.</summary>
    private void DrawEdge()
    {
        var gap = Mathf.Lerp(420, 34, EaseInOut(Math.Min(1, _done * 2)));
        DrawRect(new Rect2(_center.X - gap - 460, 0, 460, Kit.Screen.Y), new Color(Kit.Blood, 0.62f * _seen));
        DrawRect(new Rect2(_center.X + gap, 0, 460, Kit.Screen.Y), new Color(Kit.Ink, 0.85f * _seen));
        foreach (var side in new[] { -1, 1 })
        {
            var x = _center.X + side * gap;
            DrawLine(new(x, 0), new(x, Kit.Screen.Y), new Color(_color, _seen), 5, true);
        }
    }

    /// <summary>Чёрные маски поднимаются одна за другой и обступают.</summary>
    private void DrawMasks()
    {
        for (var i = 0; i < _layer.Count; i++)
        {
            var share = _layer.Count == 1 ? 0.5f : i / (float)(_layer.Count - 1);
            var come = EaseOut(Math.Clamp(_done * 3 - i * 0.25f, 0, 1));
            var place = _center + new Vector2((share - 0.5f) * 620, 60 - Mathf.Sin(share * Mathf.Pi) * 190 + 420 * (1 - come));
            DrawSetTransform(place, (share - 0.5f) * 0.4f, Vector2.One);
            DrawColoredPolygon(
                [new(-120, 420), new(-92, 90), new(-60, -70), new(0, -122), new(60, -70), new(92, 90), new(120, 420)],
                new Color(Kit.Ink, 0.95f * _seen));
            DrawColoredPolygon(
                [new(-44, -52), new(0, -70), new(44, -52), new(36, 22), new(0, 60), new(-36, 22)],
                new Color(_color, _seen));
            foreach (var side in new[] { -1, 1 })
            {
                DrawColoredPolygon(
                    [new(side * 30, -26), new(side * 18, -36), new(side * 8, -22), new(side * 19, -15)],
                    new Color(Kit.Gold, _seen));
            }
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Из человека выходит второй такой же и встаёт напротив.</summary>
    private void DrawDouble()
    {
        var apart = 210 * EaseInOut(Math.Min(1, _done * 1.7f));
        foreach (var side in new[] { -1, 1 })
        {
            DrawSetTransform(_center + new Vector2(side * apart, 0), 0, new Vector2(side, 1));
            var color = new Color(side < 0 ? _color : Kit.Ink, 0.85f * _seen);
            DrawCircle(new Vector2(0, -190), 74, color);
            DrawColoredPolygon(
                [new(-120, 330), new(-134, -30), new(-70, -104), new(70, -104), new(134, -30), new(120, 330)], color);
            // Шпаги скрещены: каждый держит другого
            DrawLine(new(-110, 20), new(-330, -170), new Color(Kit.Paper, _seen), 7, true);
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Прутья падают сверху и встают вокруг.</summary>
    private void DrawBars()
    {
        for (var i = 0; i < _layer.Count; i++)
        {
            var down = EaseOut(Math.Clamp(_done * 4 - i * 0.18f, 0, 1));
            var x = _center.X + (i - (_layer.Count - 1) / 2f) * 92;
            DrawRect(new Rect2(x - 12, 120, 24, 740 * down), new Color(Kit.Ink, _seen));
            DrawRect(new Rect2(x - 7, 120, 5, 740 * down), new Color(_color, 0.7f * _seen));
        }

        DrawRect(new Rect2(_center.X - _layer.Count * 46 - 20, 104, _layer.Count * 92 + 40, 30), new Color(Kit.Ink, _seen));
    }

    /// <summary>Перо спешит, а на бумаге одни кривые линии.</summary>
    private void DrawScrawl()
    {
        foreach (var (i, piece) in _pieces.Index())
        {
            var y = _center.Y - 290 + i * 580f / Math.Max(1, _layer.Count);
            var written = (int)(48 * Math.Clamp(_done * (_layer.Count + 2) * 0.9f - i * 0.8f, 0, 1));
            if (written < 2)
            {
                continue;
            }

            var line = Enumerable.Range(0, written).Select(n => new Vector2(
                _center.X - 330 + n * 14,
                y + Mathf.Sin(n * (0.7f + piece.Size) + piece.Angle) * 20 + Mathf.Sin(n * 2.9f + piece.Angle) * 9));
            DrawPolyline([.. line], new Color(_color, _seen), 5, true);
        }
    }

    /// <summary>Тень ложится от хозяина через весь экран. Она длиннее, чем бывает.</summary>
    private void DrawLongShadow()
    {
        var way = Math.Sign(_to.X - _from.X);
        var length = 1500 * EaseOut(Math.Min(1, _done * 1.8f));
        var foot = _from + new Vector2(0, 270);
        var dark = new Color(_color, 0.9f * _seen);
        if (length < 60)
        {
            return;
        }

        DrawColoredPolygon(
            [
                foot + new Vector2(-way * 90, 0), foot + new Vector2(way * length * 0.6f, -190),
                foot + new Vector2(way * length * 0.8f, -330), foot + new Vector2(way * length * 0.86f, -170),
                foot + new Vector2(way * length * 0.7f, -40), foot + new Vector2(way * 90, 40),
            ],
            dark);
        var head = foot + new Vector2(way * length * 0.92f, -310);
        DrawCircle(head, 96 * Math.Min(1, length / 900), dark);
        foreach (var side in new[] { -1, 1 })
        {
            DrawCircle(head + new Vector2(side * 30, -8), 8, new Color(Kit.Gold, _seen));
        }
    }

    /// <summary>Живая бабочка садится там, где ей нечего делать.</summary>
    private void DrawButterfly()
    {
        var come = EaseInOut(Math.Min(1, _done * 1.5f));
        var place = _center + new Vector2(Mathf.Sin(_done * 9) * 130 * (1 - come), Mathf.Lerp(-430, -40, come));
        var fold = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(_done * (come < 1 ? 22 : 7)));
        foreach (var side in new[] { -1, 1 })
        {
            DrawSetTransform(place, side * 0.12f, new Vector2(side * fold, 1));
            DrawColoredPolygon([new(0, -8), new(66, -92), new(122, -80), new(104, -14), new(0, 10)], new Color(_color, _seen));
            DrawColoredPolygon([new(0, 6), new(84, 8), new(70, 66), new(26, 58)], new Color(_color.Darkened(0.14f), _seen));
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        DrawLine(place + new Vector2(0, -30), place + new Vector2(0, 40), new Color(Kit.Ink, _seen), 9, true);
    }

    /// <summary>Кривая коробочка открывается, и в ней свет, которого никто не просил.</summary>
    private void DrawBox()
    {
        var open = EaseOut(Math.Clamp(_done * 2 - 0.4f, 0, 1));
        for (var ring = 4; ring > 0; ring--)
        {
            DrawCircle(_center + new Vector2(0, 30), ring * 80 * open, new Color(Kit.Gold, 0.11f * _seen));
        }

        DrawColoredPolygon(
            [
                _center + new Vector2(-118, 40), _center + new Vector2(112, 30),
                _center + new Vector2(122, 176), _center + new Vector2(-108, 184),
            ],
            new Color(_color, _seen));
        DrawLine(_center + new Vector2(-30, 38), _center + new Vector2(-24, 180), new Color(_color.Darkened(0.4f), _seen), 5);
        DrawSetTransform(_center + new Vector2(-126, 34), -1.2f * open, Vector2.One);
        DrawColoredPolygon([new(0, -34), new(246, -44), new(248, 0), new(0, 6)], new Color(_color.Lightened(0.2f), _seen));
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Крышка гроба сдвигается, и кто-то садится.</summary>
    private void DrawCoffin()
    {
        var open = EaseInOut(Math.Clamp(_done * 1.7f, 0, 1));
        var foot = _center + new Vector2(0, 250);
        var dead = new Color(_color, _seen);
        var rise = 300 * open;
        DrawCircle(foot + new Vector2(0, -rise - 60), 66, dead);
        DrawColoredPolygon(
            [
                foot + new Vector2(-96, 0), foot + new Vector2(-84, -rise * 0.8f), foot + new Vector2(0, -rise - 14),
                foot + new Vector2(84, -rise * 0.8f), foot + new Vector2(96, 0),
            ],
            dead);
        foreach (var side in new[] { -1, 1 })
        {
            DrawCircle(foot + new Vector2(side * 24, -rise - 66), 9, new Color(Kit.Ink, _seen));
        }

        DrawColoredPolygon(
            [
                foot + new Vector2(-300, -20), foot + new Vector2(300, -20),
                foot + new Vector2(250, 96), foot + new Vector2(-250, 96),
            ],
            new Color(Kit.Ink.Lightened(0.12f), _seen));
        DrawSetTransform(foot + new Vector2(300 * open, -30), 0.5f * open, Vector2.One);
        DrawColoredPolygon([new(-310, 0), new(310, 0), new(280, -46), new(-280, -46)], new Color(Kit.Ink.Lightened(0.2f), _seen));
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}

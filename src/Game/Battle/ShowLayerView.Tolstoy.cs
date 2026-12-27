using System;
using DoomedMasters.Game.Ui;
using Godot;

namespace DoomedMasters.Game.Battle;

/// <summary>Простые вещи, которые остались в доме: слои приёмов из книг Толстого.</summary>
public partial class ShowLayerView
{
    /// <summary>Лошадка на колёсах, которую купили мальчику и не отдали.</summary>
    private void DrawToy()
    {
        var wood = new Color(_color, _seen);
        var dark = new Color(_color.Darkened(0.45f), _seen);
        DrawSetTransform(
            _center + new Vector2(0, 90), Mathf.Sin(_done * 18) * 0.12f * (1 - _done), Vector2.One * 1.7f);
        DrawColoredPolygon(
            [
                new(-80, -40), new(30, -44), new(56, -104), new(86, -116), new(116, -84), new(108, -70),
                new(82, -76), new(64, 0), new(-70, 0),
            ],
            wood);
        foreach (var x in new[] { -62, -40, 28, 50 })
        {
            DrawLine(new(x, -4), new(x, 48), dark, 13, true);
        }

        DrawPolyline([new(-78, -36), new(-104, -20), new(-100, 16)], dark, 11, true);
        DrawLine(new(-90, 52), new(84, 52), dark, 12, true);
        foreach (var x in new[] { -66, 60 })
        {
            DrawCircle(new Vector2(x, 70), 21, new Color(Kit.Blood, _seen));
            var spoke = Vector2.FromAngle(_done * 14) * 19;
            DrawLine(new Vector2(x, 70) - spoke, new Vector2(x, 70) + spoke, dark, 5, true);
        }

        DrawCircle(new Vector2(88, -94), 5, new Color(Kit.Ink, _seen));
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Трава стоит, коса проходит, и трава ложится слева направо.</summary>
    private void DrawGrass()
    {
        const float half = 330;
        var scythe = Mathf.Lerp(-half, half, EaseInOut(_done));
        foreach (var (i, piece) in _pieces.Index())
        {
            var x = Mathf.Lerp(-half, half, (i + 0.5f) / _pieces.Length);
            var fallen = Math.Clamp((scythe - x) / 90, 0, 1);
            var root = _center + new Vector2(x, 300);
            var stem = new Vector2(Mathf.Sin(_done * 6 + piece.Angle) * 14, -150 - 130 * piece.Size);
            var tip = root + stem.Rotated(fallen * 1.45f);
            var shade = new Color(i % 3 == 0 ? _color.Lightened(0.3f) : _color, _seen);
            DrawLine(root, tip, shade, 8, true);
            DrawCircle(tip, 8, shade);
        }
    }

    private void DrawCandle()
    {
        var foot = _center + new Vector2(0, 200);
        DrawRect(new Rect2(foot.X - 26, foot.Y - 210, 52, 210), new Color(Kit.Paper, _seen));
        // Ветер кладёт огонёк набок, но не гасит
        var wind = 0.5f + 0.35f * Mathf.Sin(_done * 15);
        var wick = foot + new Vector2(0, -214);
        DrawCircle(wick + new Vector2(20 * wind, -50), 150, new Color(_color, 0.13f * _seen));
        Flame(38, 130, new Color(_color, 0.9f * _seen));
        Flame(18, 74, new Color(1, 1, 0.92f, _seen));

        void Flame(float width, float height, Color color) => DrawColoredPolygon(
            [
                wick, wick + new Vector2(-width, -height * 0.35f),
                wick + new Vector2(height * 0.5f * wind, -height),
                wick + new Vector2(width, -height * 0.35f),
            ],
            color);
    }

    /// <summary>Портрет сняли: остался ровный светлый прямоугольник и гвоздь.</summary>
    private void DrawBlank()
    {
        var grown = EaseOut(Math.Min(1, _done * 1.8f));
        var half = new Vector2(220, 280);
        DrawRect(
            new Rect2(_center - half, new Vector2(half.X * 2, half.Y * 2 * grown)), new Color(_color, 0.94f * _seen));
        DrawRect(new Rect2(_center - half, half * 2), new Color(_color.Darkened(0.4f), 0.7f * _seen), false, 5);
        DrawCircle(_center + new Vector2(0, -half.Y - 22), 8, new Color(Kit.Ink, _seen));
    }

    private void DrawSmoke()
    {
        foreach (var piece in _pieces)
        {
            var drift = new Vector2((_done - 0.4f) * 220 * piece.Reach, -90 * _done);
            var place = _center + new Vector2(
                Mathf.Cos(piece.Angle) * 330, 150 + Mathf.Sin(piece.Angle) * 150) + drift;
            var size = (90 + 110 * piece.Size) * (0.6f + _done * 0.7f);
            DrawCircle(place, size, new Color(_color.Darkened(piece.Phase * 0.35f), 0.3f * _seen));
        }
    }

    /// <summary>Дуб вырастает голым, а листья появляются в самом конце.</summary>
    private void DrawOak()
    {
        var grown = EaseOut(Math.Min(1, _done * 1.8f));
        var root = _center + new Vector2(0, 420);
        Branch(root, -Mathf.Pi / 2, 330 * grown, 86, 5);

        void Branch(Vector2 from, float angle, float length, float width, int left)
        {
            var end = from + Vector2.FromAngle(angle) * length;
            DrawLine(from, end, new Color(_color.Lightened((5 - left) * 0.04f), _seen), width, true);
            if (left == 0)
            {
                var leaf = 13 * Math.Clamp((_done - 0.45f) * 4, 0, 1);
                DrawCircle(end, leaf, new Color(Kit.Gold.Lerp(new Color("6f8f3c"), 0.8f), _seen));
                return;
            }

            // Корявые ветви: каждая ломается в свою сторону
            var bend = left % 2 == 0 ? 0.12f : -0.1f;
            Branch(end, angle - 0.5f + bend, length * 0.66f, width * 0.58f, left - 1);
            Branch(end, angle + 0.52f + bend, length * 0.7f, width * 0.6f, left - 1);
        }
    }

    /// <summary>Крыша течёт, под каплями стоят вёдра.</summary>
    private void DrawDrops()
    {
        foreach (var x in new[] { 620, 960, 1300 })
        {
            Vector2[] pail = [new(x - 74, 640), new(x + 74, 640), new(x + 52, 760), new(x - 52, 760)];
            DrawColoredPolygon(pail, new Color(Kit.Faded.Darkened(0.3f), _seen));
            DrawLine(pail[0], pail[1], new Color(Kit.Paper, _seen), 8, true);
        }

        foreach (var (i, piece) in _pieces.Index())
        {
            var fall = (_done * 2.4f + piece.Phase) % 1;
            var place = new Vector2(620 + i % 3 * 340 + piece.Size * 40 - 20, 640 * fall * fall);
            DrawColoredPolygon(
                [place + new Vector2(0, -34), place + new Vector2(10, 0), place + new Vector2(0, 12),
                    place + new Vector2(-10, 0)],
                new Color(_color, _seen));
        }
    }

    /// <summary>Небо раздвигает стены и занимает весь экран.</summary>
    private void DrawSky()
    {
        var open = EaseInOut(Math.Min(1, _done * 1.7f));
        const int bands = 9;
        var height = Kit.Screen.Y * open / bands;
        for (var i = 0; i < bands; i++)
        {
            DrawRect(
                new Rect2(0, i * height, Kit.Screen.X, height + 1),
                new Color(_color.Lightened(i / (float)bands * 0.6f), 0.92f * _seen));
        }

        for (var i = 0; i < 6; i++)
        {
            var place = new Vector2(
                (i * 390 + _done * 120) % 2100 - 60, (120 + i * 211 % 560) * open);
            for (var puff = 0; puff < 4; puff++)
            {
                DrawCircle(
                    place + new Vector2(puff * 62, Mathf.Sin(puff * 2 + i) * 16), 46 - puff * 5,
                    new Color(1, 1, 1, 0.34f * _seen * open));
            }
        }
    }

    private void DrawSleigh()
    {
        var way = Math.Sign(_to.X - _from.X);
        var x = Mathf.Lerp(_from.X - way * 500, _to.X + way * 700, _done);
        var bump = Mathf.Abs(Mathf.Sin(_done * 26)) * 9;
        var dark = new Color(_color, _seen);
        DrawSetTransform(new Vector2(x, 650 - bump), 0, new Vector2(way * 1.6f, 1.6f));
        DrawPolyline([new(-150, 74), new(110, 74), new(150, 52), new(158, 20)], dark, 11, true);
        DrawColoredPolygon(
            [new(-130, -34), new(-104, -44), new(-86, 10), new(92, 10), new(116, -18), new(122, 48), new(-126, 48)],
            dark);
        foreach (var rider in new[] { -44, 40 })
        {
            DrawCircle(new Vector2(rider, -58), 24, dark);
            DrawColoredPolygon(
                [new(rider - 34, 12), new(rider - 26, -38), new(rider + 26, -38), new(rider + 34, 12)], dark);
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        DrawLine(new Vector2(0, 772), new Vector2(Kit.Screen.X, 772), new Color(1, 1, 1, 0.5f * _seen), 5);
    }

    /// <summary>Следы появляются один за другим и ни разу не обгоняют того, за кем идут.</summary>
    private void DrawSteps()
    {
        for (var i = 0; i < _layer.Count; i++)
        {
            var seen = Math.Clamp(_done * (_layer.Count + 3) - i, 0, 1) * _seen;
            var place = _from.Lerp(_to, (i + 0.5f) / _layer.Count)
                + new Vector2(0, 210 + (i % 2 == 0 ? -34 : 34));
            var way = Math.Sign(_to.X - _from.X);
            DrawSetTransform(place, 0, new Vector2(way * 1.5f, 1));
            DrawCircle(new Vector2(16, 0), 23, new Color(_color, 0.85f * seen));
            DrawCircle(new Vector2(-26, 0), 15, new Color(_color, 0.85f * seen));
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    private void DrawScreen()
    {
        var folds = 2 + _layer.Count;
        var opened = EaseOut(Math.Min(1, _done * 2.6f));
        var width = 118 * opened;
        for (var i = 0; i < folds; i++)
        {
            var left = _center.X + (i - folds / 2f) * width;
            var lift = i % 2 == 0 ? 0 : 34;
            Vector2[] leaf =
            [
                new(left, _center.Y - 200 + lift), new(left + width, _center.Y - 166 - lift),
                new(left + width, _center.Y + 334 - lift), new(left, _center.Y + 300 + lift),
            ];
            if (width > 2)
            {
                DrawColoredPolygon(leaf, new Color(i % 2 == 0 ? _color : _color.Darkened(0.2f), 0.93f * _seen));
                DrawPolyline([.. leaf, leaf[0]], new Color(Kit.Gold.Darkened(0.3f), _seen), 7, true);
                DrawLine(
                    leaf[3] + new Vector2(width * 0.3f, -40), leaf[0] + new Vector2(width * 0.65f, 130),
                    new Color(Kit.Ink, 0.45f * _seen), 6, true);
            }
        }
    }

    /// <summary>Широкие плечи поднимаются снизу и держат.</summary>
    private void DrawShoulders()
    {
        var risen = 260 * (1 - EaseOut(Math.Min(1, _done * 2.2f)));
        DrawSetTransform(_center + new Vector2(0, 210 + risen), 0, Vector2.One);
        var shirt = new Color(_color, _seen);
        DrawColoredPolygon(
            [
                new(-330, 40), new(-250, -48), new(-96, -84), new(96, -84), new(250, -48), new(330, 40),
                new(300, 300), new(-300, 300),
            ],
            shirt);
        // Виден только затылок: Герасим сидит на полу спиной и на нас не смотрит
        var hair = new Color(new Color("a8763f"), _seen);
        DrawCircle(new Vector2(0, -92), 66, hair);
        DrawColoredPolygon([new(-66, -92), new(66, -92), new(56, -28), new(-56, -28)], hair);
        foreach (var side in new[] { -1, 1 })
        {
            // Ладони придерживают то, что лежит на плечах
            DrawLine(new(side * 306, 60), new(side * 190, -96), shirt, 58, true);
            DrawCircle(new Vector2(side * 186, -104), 36, new Color(_color.Lightened(0.25f), _seen));
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Дверь приоткрывается, и полоса света становится всё шире.</summary>
    private void DrawDoor()
    {
        var open = EaseInOut(Math.Min(1, _done * 1.5f));
        var top = _center.Y - 420;
        const float height = 900;
        DrawRect(new Rect2(_center.X - 230, top, 460, height), new Color(Kit.Ink, 0.85f * _seen));
        DrawRect(new Rect2(_center.X - 230, top, 460 * open, height), new Color(_color, _seen));
        DrawColoredPolygon(
            [
                new(_center.X - 230, top + height), new(_center.X - 230 + 460 * open, top + height),
                new(_center.X + 900 * open, Kit.Screen.Y), new(_center.X - 700 * open - 230, Kit.Screen.Y),
            ],
            new Color(_color, 0.35f * _seen));
    }

    /// <summary>Рты без лиц: каждый говорит негромко, а все вместе не замолкают.</summary>
    private void DrawWhisper()
    {
        foreach (var piece in _pieces)
        {
            var place = _center + Vector2.FromAngle(piece.Angle) * new Vector2(330, 290) * piece.Reach;
            var said = 6 + 24 * Mathf.Abs(Mathf.Sin(_done * 24 + piece.Phase * 9));
            var wide = 46 + 26 * piece.Size;
            Vector2[] lips =
            [
                place + new Vector2(-wide, 0), place + new Vector2(-wide * 0.35f, -said),
                place + new Vector2(0, -said * 0.7f), place + new Vector2(wide * 0.35f, -said),
                place + new Vector2(wide, 0), place + new Vector2(0, said * 1.2f),
            ];
            DrawColoredPolygon(lips, new Color(_color, 0.9f * _seen));
            DrawLine(
                place + new Vector2(-wide * 0.7f, 0), place + new Vector2(wide * 0.7f, 0),
                new Color(Kit.Ink, _seen), said * 0.5f, true);
        }
    }
}

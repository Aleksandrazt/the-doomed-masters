using System;
using System.Linq;
using DoomedMasters.Game.Ui;
using Godot;

namespace DoomedMasters.Game.Battle;

/// <summary>Вещи, которые гуляют сами: слои приёмов из книг Гоголя.</summary>
public partial class ShowLayerView
{
    /// <summary>Огромный глаз посреди экрана: веки поднимаются почти до самого конца.</summary>
    private void DrawGaze()
    {
        var center = new Vector2(Kit.Screen.X / 2, 420);
        const float half = 520;
        var open = 230 * EaseInOut(Math.Min(1, _done * 1.5f));
        var lid = new Color("2b2a22");
        Vector2[] eye = [.. Lid(center, half, -open), .. Lid(center, half, open * 0.7f).Reverse().Skip(1).SkipLast(1)];
        if (open > 4)
        {
            DrawColoredPolygon(eye, new Color(_color.Lightened(0.5f), 0.9f * _seen));
            var iris = Math.Min(open * 0.72f, 150);
            DrawCircle(center, iris, new Color(_color, _seen));
            DrawCircle(center, iris * 0.5f, new Color(Kit.Ink, _seen));
            DrawCircle(center + new Vector2(-iris * 0.3f, -iris * 0.3f), iris * 0.12f, new Color(1, 1, 1, _seen));
        }

        DrawPolyline(Lid(center, half, -open), new Color(lid, _seen), 46, true);
        DrawPolyline(Lid(center, half, open * 0.7f), new Color(lid, _seen), 26, true);
        for (var i = 1; i < 12; i++)
        {
            // Ресницы свисают до земли, как корни
            var root = Lid(center, half, -open)[i * 2];
            var sway = Mathf.Sin(_done * 7 + i) * 14;
            DrawLine(root, root + new Vector2(sway, 150 - open * 0.8f), new Color(lid, 0.9f * _seen), 7, true);
        }
    }

    private static Vector2[] Lid(Vector2 center, float half, float height) =>
        [.. Enumerable.Range(0, 25).Select(i => i / 24f).Select(t => center + new Vector2(
            (t * 2 - 1) * half, height * Mathf.Sin(t * Mathf.Pi)))];

    /// <summary>Месяц висел посреди неба, и вот его уносят за край.</summary>
    private void DrawMoon()
    {
        var away = EaseInOut(Math.Clamp((_done - 0.35f) / 0.65f, 0, 1));
        var place = new Vector2(Kit.Screen.X / 2, 330) + new Vector2(520 * away, -480 * away);
        const int parts = 18;
        const float radius = 130;
        var turn = away * 2.4f;
        Vector2[] crescent =
        [
            .. Enumerable.Range(0, parts + 1).Select(i => Rim(i, radius, 0)),
            .. Enumerable.Range(1, parts - 1).Select(i => Rim(parts - i, radius * 0.8f, radius * 0.2f)),
        ];
        DrawCircle(place, radius * 1.7f, new Color(_color, 0.08f * _seen));
        DrawColoredPolygon(crescent, new Color(_color, _seen));

        Vector2 Rim(int step, float size, float shift)
        {
            // Внутренний край сходится с внешним на рогах месяца
            var angle = Mathf.Pi * 0.5f + Mathf.Pi * step / parts;
            var bend = shift * Mathf.Sin(Mathf.Pi * step / parts);
            var rim = Vector2.FromAngle(angle) * (shift > 0 ? radius : size) + new Vector2(bend * 2, 0);
            return place + rim.Rotated(turn);
        }
    }

    /// <summary>Нос в мундире делает круг по экрану и возвращается к хозяину.</summary>
    private void DrawNose()
    {
        var angle = _done * Mathf.Tau;
        var side = _center.X < Kit.Screen.X / 2 ? 1 : -1;
        var place = _center + new Vector2(side * 330 * (1 - Mathf.Cos(angle)), -80 * Mathf.Abs(Mathf.Sin(angle * 4)));
        var facing = side * (_done < 0.5f ? 1 : -1);
        var step = Mathf.Sin(_done * 50) * 22;
        var dark = new Color(Kit.Ink, _seen);
        DrawSetTransform(place, step * 0.003f, Vector2.One * 1.3f);
        DrawLine(new(-12, 88), new(-12 - step, 138), dark, 12, true);
        DrawLine(new(12, 88), new(12 + step, 138), dark, 12, true);
        DrawColoredPolygon([new(-34, 18), new(34, 18), new(46, 100), new(-46, 100)], new Color("24304a", _seen));
        DrawLine(new(0, 24), new(0, 98), new Color(Kit.Gold, _seen), 4);
        DrawColoredPolygon(
            [
                new(-14 * facing, -92), new(14 * facing, -92), new(30 * facing, -30), new(66 * facing, 4),
                new(52 * facing, 26), new(0, 30), new(-34 * facing, 22), new(-30 * facing, -8),
            ],
            new Color(_color, _seen));
        DrawCircle(new Vector2(28 * facing, 16), 8, new Color(_color.Darkened(0.55f), _seen));
        DrawColoredPolygon(
            [new(-44, -86), new(0, -128), new(44, -86), new(30, -80), new(-30, -80)], dark);
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Пустые шинели встают вокруг и машут рукавами.</summary>
    private void DrawCoats()
    {
        for (var i = 0; i < _layer.Count; i++)
        {
            var offset = _layer.Count == 1 ? 0 : (i - (_layer.Count - 1) / 2f) * 270;
            var risen = 140 * (1 - EaseOut(Math.Min(1, _done * 3)));
            var wave = Mathf.Sin(_done * 16 + i * 2) * 34;
            DrawSetTransform(
                _center + new Vector2(offset, 20 + risen), Mathf.Sin(_done * 6 + i) * 0.05f, Vector2.One * 1.25f);
            var cloth = new Color(_color.Darkened(i * 0.12f), 0.92f * _seen);
            DrawColoredPolygon(
                [
                    new(-56, -130), new(56, -130), new(88, -96), new(78, 40), new(108, 220),
                    new(-108, 220), new(-78, 40), new(-88, -96),
                ],
                cloth);
            foreach (var side in new[] { -1, 1 })
            {
                DrawPolyline(
                    [new(side * 78, -96), new(side * 128, 10), new(side * 150, 60 - wave * side)], cloth, 42, true);
            }

            DrawPolyline(
                [new(-50, -134), new(0, -92), new(50, -134)], new Color(_color.Lightened(0.35f), _seen), 30, true);
            DrawLine(new(0, -90), new(0, 214), new Color(Kit.Ink, 0.6f * _seen), 4);
            for (var button = 0; button < 4; button++)
            {
                DrawCircle(new Vector2(14, -60 + button * 56), 6, new Color(Kit.Gold, _seen));
            }
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    private void DrawPapers()
    {
        foreach (var piece in _pieces)
        {
            var way = Math.Clamp(_done * 1.8f - piece.Phase * 0.6f, 0, 1);
            var spread = Vector2.FromAngle(piece.Angle) * 200 * piece.Reach * way;
            DrawSetTransform(
                Arc(_from, _to, EaseInOut(way), -260 * piece.Reach) + spread, piece.Angle + way * 7, Vector2.One);
            DrawRect(new Rect2(-34, -46, 68, 92), new Color(_color, _seen));
            for (var line = 0; line < 5; line++)
            {
                var y = -32 + line * 15;
                DrawLine(new(-24, y), new(line == 4 ? 4 : 24, y), new Color(Kit.Ink, 0.6f * _seen), 3);
            }
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Лошади проносятся от хозяина приёма сквозь противника.</summary>
    private void DrawHorses()
    {
        var way = Math.Sign(_to.X - _from.X);
        for (var i = 0; i < _layer.Count; i++)
        {
            var x = Mathf.Lerp(_from.X - way * 700, _to.X + way * 900, _done) - way * i * 60;
            var phase = _done * 34 + i * 1.7f;
            var place = new Vector2(x, 690 - i * 46 - 26 * Mathf.Abs(Mathf.Sin(phase)));
            var dark = new Color(_color.Lightened(i * 0.12f), _seen);
            DrawSetTransform(place, -0.04f * way, new Vector2(way * 1.5f, 1.5f));
            DrawColoredPolygon(
                [
                    new(-120, -34), new(-60, -52), new(40, -46), new(88, -104), new(116, -128), new(126, -112),
                    new(168, -84), new(160, -66), new(122, -72), new(96, -8), new(60, 22), new(-90, 22),
                    new(-126, 0),
                ],
                dark);
            for (var leg = 0; leg < 4; leg++)
            {
                var root = new Vector2(leg < 2 ? -100 + leg * 26 : 40 + (leg - 2) * 26, 14);
                var swing = Mathf.Sin(phase + leg * 1.5f) * 54;
                DrawPolyline(
                    [root, root + new Vector2(swing, 46), root + new Vector2(swing * 1.5f - 14, 92)],
                    dark, 12, true);
            }

            DrawPolyline([new(-120, -26), new(-172, -44), new(-216, -10)], dark, 14, true);
            DrawPolyline([new(96, -118), new(60, -92), new(34, -58)], dark, 16, true);
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Золочёная рама смыкается вокруг лица.</summary>
    private void DrawFrame()
    {
        var grow = Mathf.Lerp(1.7f, 1, EaseOut(Math.Min(1, _done * 2.4f)));
        var half = new Vector2(230, 290) * grow;
        (float Wide, Color Shade)[] layers =
            [(46, _color.Darkened(0.35f)), (30, _color), (8, _color.Lightened(0.4f))];
        foreach (var (wide, shade) in layers)
        {
            DrawRect(new Rect2(_center - half, half * 2), new Color(shade, _seen), false, wide);
        }

        foreach (var corner in new[] { new Vector2(-1, -1), new(1, -1), new(1, 1), new(-1, 1) })
        {
            DrawShard(_center + corner * half, 52, corner.Angle(), _seen);
        }
    }
}

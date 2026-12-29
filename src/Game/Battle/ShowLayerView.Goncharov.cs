using System;
using DoomedMasters.Game.Ui;
using Godot;

namespace DoomedMasters.Game.Battle;

/// <summary>Халат, календарь, печь и море: слои приёмов из книг Гончарова.</summary>
public partial class ShowLayerView
{
    /// <summary>Полы халата сходятся с двух сторон, потом завязывается пояс.</summary>
    private void DrawRobe()
    {
        var close = EaseInOut(Math.Min(1, _done * 2));
        foreach (var side in new[] { -1, 1 })
        {
            var edge = _center + new Vector2(side * Mathf.Lerp(330, -26, close), 0);
            Vector2[] flap =
            [
                edge + new Vector2(side * 40, -210), edge + new Vector2(side * 210, -150), edge + new Vector2(side * 270, 330),
                edge + new Vector2(0, 350), edge + new Vector2(0, -60),
            ];
            DrawColoredPolygon(flap, new Color(side < 0 ? _color : _color.Darkened(0.14f), 0.72f * _seen));
            DrawPolyline([flap[0], flap[4], flap[3]], new Color(_color.Lightened(0.35f), _seen), 13, true);
            for (var i = 0; i < 4; i++)
            {
                DrawCircle(edge + new Vector2(side * 120, -70 + i * 105), 17, new Color(Kit.Gold, 0.55f * _seen));
            }
        }

        if (_done > 0.45f)
        {
            var tie = Math.Min(1, (_done - 0.45f) * 5) * 230;
            DrawLine(_center + new Vector2(-tie, 90), _center + new Vector2(tie, 90), new Color(Kit.Gold, _seen), 20, true);
        }
    }

    /// <summary>Листок календаря переворачивается, а под ним опять «завтра».</summary>
    private void DrawCalendar()
    {
        var place = _center + new Vector2(0, -40);
        var turn = Math.Clamp(_done * 2.2f - 0.4f, 0, 1);
        DrawRect(new Rect2(place + new Vector2(-130, -160), new Vector2(260, 320)), new Color(_color, _seen));
        DrawRect(new Rect2(place + new Vector2(-130, -160), new Vector2(260, 58)), new Color("a84848", _seen));
        DrawString(Kit.Bold, place + new Vector2(-130, 50), "завтра", HorizontalAlignment.Center, 260, 54, new Color(Kit.Ink, _seen));
        var lift = Mathf.Cos(turn * Mathf.Pi);
        Vector2[] leaf =
        [
            place + new Vector2(-130, -102), place + new Vector2(130, -102),
            place + new Vector2(130 + turn * 30, -102 + 262 * lift), place + new Vector2(-130 + turn * 30, -102 + 262 * lift),
        ];
        if (Mathf.Abs(lift) > 0.05f && turn < 1)
        {
            DrawColoredPolygon(leaf, new Color(_color.Darkened(0.1f), _seen));
        }

        if (turn < 0.2f)
        {
            DrawString(Kit.Bold, place + new Vector2(-130, 50), "сегодня", HorizontalAlignment.Center, 260, 54, new Color(Kit.Ink, _seen));
        }
    }

    /// <summary>Белёная печь: за заслонкой ровно горит огонь.</summary>
    private void DrawStove()
    {
        var foot = _center + new Vector2(0, 300);
        DrawRect(new Rect2(foot + new Vector2(-240, -520), new Vector2(480, 520)), new Color("efe6da", 0.8f * _seen));
        DrawRect(new Rect2(foot + new Vector2(-270, -550), new Vector2(540, 44)), new Color("d2c4b4", 0.85f * _seen));
        DrawRect(new Rect2(foot + new Vector2(-120, -250), new Vector2(240, 210)), new Color("2a1c20", _seen));
        for (var i = 0; i < 5; i++)
        {
            var x = (i - 2) * 38;
            var height = 90 + 40 * Mathf.Sin(_done * 22 + i * 1.9f);
            DrawColoredPolygon([foot + new Vector2(x - 28, -44), foot + new Vector2(x, -54 - height), foot + new Vector2(x + 28, -44)], new Color(_color, _seen));
        }

        for (var i = 4; i > 0; i--)
        {
            DrawCircle(foot + new Vector2(0, -130), 90 * i, new Color(_color, 0.07f * _seen));
        }
    }

    /// <summary>Диван, на нём спят: одеяло поднимается и опускается.</summary>
    private void DrawDivan()
    {
        var place = _center + new Vector2(0, 170);
        var wood = new Color(_color.Darkened(0.25f), 0.9f * _seen);
        var breath = Mathf.Sin(_done * 13) * 11;
        DrawColoredPolygon(CurveOf(place, [new(-300, 60), new(-310, -140), new(-180, -190), new(180, -190), new(310, -140), new(300, 60)]), wood);
        DrawRect(new Rect2(place + new Vector2(-330, 40), new Vector2(660, 80)), new Color(_color, 0.95f * _seen));
        DrawCircle(place + new Vector2(-196, -2), 46, new Color("e2bb9c", _seen));
        DrawColoredPolygon(CurveOf(place, [new(-160, 46), new(-130, -52 - breath), new(20, -84 - breath), new(180, -46 - breath), new(270, 46)]), new Color(_color.Lightened(0.3f), _seen));
        for (var i = 0; i < 3; i++)
        {
            var rise = Mathf.PosMod(_done * 1.6f + i / 3f, 1);
            DrawString(Kit.Italic, place + new Vector2(-150 + rise * 90, -90 - rise * 220), "з", HorizontalAlignment.Left, -1, 34 + (int)(rise * 34), new Color(Kit.Paper, (1 - rise) * _seen));
        }
    }

    /// <summary>Лист с делами: строки вычёркиваются одна за другой.</summary>
    private void DrawSchedule()
    {
        var place = _center + new Vector2(0, -20);
        DrawRect(new Rect2(place + new Vector2(-170, -220), new Vector2(340, 440)), new Color(_color, 0.94f * _seen));
        for (var i = 0; i < 6; i++)
        {
            var y = -160 + i * 64;
            DrawRect(new Rect2(place + new Vector2(-140, y - 11), new Vector2(26, 22)), new Color(Kit.Ink, 0.6f * _seen), false, 4);
            DrawLine(place + new Vector2(-96, y), place + new Vector2(120 - i % 3 * 44, y), new Color(Kit.Ink, 0.55f * _seen), 8);
            var crossed = Math.Clamp(_done * 9 - i - 0.6f, 0, 1);
            if (crossed > 0)
            {
                DrawLine(place + new Vector2(-150, y + 8), place + new Vector2(-150 + 290 * crossed, y + 8 - 18 * crossed), new Color(Kit.Blood, _seen), 9, true);
            }
        }
    }

    /// <summary>Земля расходится, и под ногами открывается глубина.</summary>
    private void DrawAbyss()
    {
        var open = 20 + EaseOut(Math.Min(1, _done * 1.7f)) * 230;
        var foot = _center + new Vector2(0, 190);
        for (var i = 0; i < 5; i++)
        {
            var part = 1 - i / 5f;
            DrawColoredPolygon(
                [foot + new Vector2(-open * part, 0), foot + new Vector2(-open * 0.4f * part, -26 * part), foot + new Vector2(open * 0.5f * part, -20 * part), foot + new Vector2(open * part, 0), foot + new Vector2(open * 0.3f * part, 210 * part), foot + new Vector2(-open * 0.35f * part, 190 * part)],
                new Color(_color.Darkened(i * 0.2f), 0.92f * _seen));
        }

        foreach (var side in new[] { -1, 1 })
        {
            for (var i = 0; i < 4; i++)
            {
                var root = foot + new Vector2(side * open * (0.96f - i * 0.12f), 6 + i * 24);
                DrawLine(root, root + new Vector2(-side * 34, 40), new Color("8a6a4c", _seen), 6, true);
            }
        }
    }

    /// <summary>Чаши весов качаются и сходятся на одной высоте.</summary>
    private void DrawScales()
    {
        var middle = (_from + _to) / 2 + new Vector2(0, -190);
        var swing = Mathf.Cos(_done * 11) * (1 - EaseOut(Math.Min(1, _done * 1.5f))) * 120;
        var gold = new Color(_color, _seen);
        DrawLine(middle, middle + new Vector2(0, 460), gold, 16, true);
        DrawLine(middle + new Vector2(-380, swing), middle + new Vector2(380, -swing), gold, 14, true);
        DrawCircle(middle, 24, gold);
        foreach (var side in new[] { -1, 1 })
        {
            var end = middle + new Vector2(side * 380, -side * swing);
            var bowl = end + new Vector2(0, 170);
            DrawLine(end, bowl + new Vector2(-96, 0), gold, 5, true);
            DrawLine(end, bowl + new Vector2(96, 0), gold, 5, true);
            DrawColoredPolygon(CurveOf(bowl, [new(-110, 0), new(-70, 50), new(0, 66), new(70, 50), new(110, 0)]), gold);
            DrawCircle(bowl - new Vector2(0, 40), 40, new Color(Kit.Paper, 0.5f * _seen));
        }
    }

    /// <summary>Волна проходит через весь экран.</summary>
    private void DrawWave()
    {
        for (var row = 0; row < 3; row++)
        {
            var points = new Vector2[43];
            for (var i = 0; i <= 40; i++)
            {
                var x = i * Kit.Screen.X / 40;
                var swell = Mathf.Exp(-Mathf.Pow((x - Mathf.Lerp(-300, Kit.Screen.X + 300, _done)) / 380, 2)) * 210;
                points[i] = new Vector2(x, 720 + row * 90 - swell + Mathf.Sin(x * 0.008f + _done * 9 + row * 2) * 24);
            }

            (points[41], points[42]) = (Kit.Screen, new Vector2(0, Kit.Screen.Y));
            DrawColoredPolygon(points, new Color(_color.Darkened(row * 0.14f), 0.55f * _seen));
            DrawPolyline(points[..41], new Color(_color.Lightened(0.55f), 0.8f * _seen), 7, true);
        }
    }

    /// <summary>Солнце встаёт из воды.</summary>
    private void DrawSunrise()
    {
        var place = _center + new Vector2(0, Mathf.Lerp(330, -60, EaseOut(Math.Min(1, _done * 1.6f))));
        for (var i = 0; i < 16; i++)
        {
            var ray = Vector2.FromAngle(Mathf.Tau * i / 16 + _done * 0.7f);
            var side = ray.Orthogonal() * 17;
            DrawColoredPolygon([place + ray * 170 - side, place + ray * 170 + side, place + ray * (290 + i % 2 * 90)], new Color(_color, 0.55f * _seen));
        }

        DrawCircle(place, 230, new Color(_color, 0.2f * _seen));
        DrawCircle(place, 150, new Color(_color, _seen));
        DrawCircle(place, 118, new Color(_color.Lightened(0.45f), _seen));
    }

    /// <summary>Подвесная койка качается на двух верёвках.</summary>
    private void DrawCradle()
    {
        var swing = Mathf.Sin(_done * 9) * 0.26f;
        DrawSetTransform(_center + new Vector2(0, -420), swing, Vector2.One);
        foreach (var side in new[] { -1, 1 })
        {
            DrawLine(new Vector2(side * 120, 0), new Vector2(side * 250, 470), new Color(_color, _seen), 9, true);
        }

        DrawColoredPolygon(CurveOf(Vector2.Zero, [new(-262, 462), new(-150, 580), new(0, 614), new(150, 580), new(262, 462), new(140, 520), new(0, 536), new(-140, 520)]), new Color(_color, 0.95f * _seen));
        DrawCircle(new Vector2(-150, 486), 42, new Color("e2bb9c", _seen));
        DrawColoredPolygon(CurveOf(Vector2.Zero, [new(-110, 530), new(-60, 456), new(80, 450), new(196, 500), new(100, 544)]), new Color(_color.Darkened(0.35f), _seen));
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Мягкий рукав тянется через экран и ложится на лицо.</summary>
    private void DrawSleeve()
    {
        var reach = _from.Lerp(_to + new Vector2(0, -120), EaseOut(Math.Min(1, _done * 1.9f)));
        var way = (reach - _from).Normalized();
        var side = way.Orthogonal();
        DrawColoredPolygon([_from - side * 46, _from + side * 46, reach + side * 118, reach - side * 118], new Color(_color, 0.88f * _seen));
        for (var i = 1; i < 6; i++)
        {
            var fold = _from.Lerp(reach, i / 6f);
            DrawLine(fold - side * (46 + i * 11), fold + side * (30 + i * 9), new Color(_color.Darkened(0.25f), 0.7f * _seen), 7, true);
        }

        DrawLine(reach - side * 118, reach + side * 118, new Color(Kit.Gold, _seen), 22, true);
    }

    /// <summary>Игла идёт стежок за стежком, за ней тянется нитка.</summary>
    private void DrawNeedle()
    {
        var thread = new Color(_color, _seen);
        var stitches = 9 * EaseInOut(Math.Min(1, _done * 1.2f));
        var start = _center + new Vector2(-230, 40);
        for (var i = 0; i < 9 && i < stitches; i++)
        {
            var from = start + new Vector2(i * 52, Mathf.Sin(i * 0.7f) * 26);
            DrawLine(from, from + new Vector2(32 * Math.Min(1, stitches - i), -14), thread, 9, true);
        }

        var tip = start + new Vector2(stitches * 52, -30 + Mathf.Sin(stitches * Mathf.Tau) * 42);
        DrawLine(tip, tip + new Vector2(118, -58), new Color("f4f6fa", _seen), 9, true);
        DrawArc(tip + new Vector2(6, -3), 10, 0, Mathf.Tau, 12, new Color("f4f6fa", _seen), 4, true);
        DrawPolyline([start + new Vector2(stitches * 52 - 30, 0), tip + new Vector2(-34, 30), tip], thread, 4, true);
    }

    /// <summary>Ветка сирени распускается гроздь за гроздью.</summary>
    private void DrawLilac()
    {
        var root = _center + new Vector2(-150, 260);
        var tip = _center + new Vector2(150, -250);
        DrawPolyline([root, _center + new Vector2(20, 60), tip], new Color("6a5444", _seen), 15, true);
        for (var i = 0; i < 26; i++)
        {
            var part = i / 26f;
            var size = 34 * EaseOut(Math.Clamp(_done * 3 - part, 0, 1));
            var place = root.Lerp(tip, 0.25f + part * 0.75f) + new Vector2(Mathf.Sin(i * 2.4f) * 92, Mathf.Cos(i * 1.7f) * 52);
            DrawCircle(place, size, new Color(i % 5 == 0 ? new Color("7a9a68") : _color.Lightened(i % 3 * 0.16f), 0.92f * _seen));
            DrawCircle(place, size * 0.3f, new Color(Kit.Paper, 0.8f * _seen));
        }
    }

    private static Vector2[] CurveOf(Vector2 place, Vector2[] shape) => Array.ConvertAll(shape, p => place + p);
}

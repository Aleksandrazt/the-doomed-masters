using System;
using DoomedMasters.Game.Ui;
using Godot;

namespace DoomedMasters.Game.Battle;

/// <summary>Молния, барс, крылья и парус: слои приёмов из книг Лермонтова.</summary>
public partial class ShowLayerView
{
    /// <summary>Молнии одна за другой бьют сверху в того, на ком разыгрывается приём.</summary>
    private void DrawLightning()
    {
        for (var i = 0; i < _layer.Count; i++)
        {
            var done = Math.Clamp(_done * (1 + 0.4f * (_layer.Count - 1)) - 0.4f * i, 0, 1);
            if (done is <= 0 or >= 1)
            {
                continue;
            }

            var points = new Vector2[8];
            var target = _center + new Vector2((_pieces[i].Phase - 0.5f) * 300, 140);
            for (var p = 0; p < points.Length; p++)
            {
                var way = p / (points.Length - 1f);
                var jag = p == points.Length - 1 ? 0 : Mathf.Sin(p * 5.3f + _pieces[i].Angle) * 62;
                points[p] = new Vector2(target.X + jag, target.Y * way);
            }

            var seen = Mathf.Sin(done * Mathf.Pi);
            DrawPolyline(points, new Color(_color, 0.28f * seen), 30, true);
            DrawPolyline(points, new Color(_color.Lightened(0.4f), seen), 9, true);
        }
    }

    /// <summary>Барс летит дугой, вытянув лапы.</summary>
    private void DrawLeopard()
    {
        var way = EaseInOut(Math.Min(1, _done * 1.5f));
        var flip = _to.X > _from.X ? 1 : -1;
        var coat = new Color(_color, _seen);
        var dark = new Color(Kit.Ink, _seen);
        DrawSetTransform(Arc(_from, _to, way, -230), (way - 0.5f) * 0.9f * flip, new Vector2(flip, 1) * 1.7f);
        DrawPolyline([new(-108, -4), new(-160, -34), new(-200, -8), new(-226, -40)], coat, 15, true);
        DrawColoredPolygon([new(-116, 6), new(-84, -38), new(20, -44), new(84, -30), new(96, 4), new(40, 26), new(-70, 28)], coat);
        foreach (var (hip, reach) in new[] { (new Vector2(74, 6), new Vector2(150, 34)), (new Vector2(50, 14), new Vector2(118, 58)), (new Vector2(-84, 14), new Vector2(-138, 56)), (new Vector2(-64, 20), new Vector2(-100, 72)) })
        {
            DrawLine(hip, reach, coat, 20, true);
            DrawCircle(reach, 11, coat);
        }

        DrawCircle(new Vector2(112, -34), 32, coat);
        DrawColoredPolygon([new(94, -56), new(98, -80), new(114, -64)], coat);
        DrawColoredPolygon([new(118, -64), new(134, -78), new(136, -52)], coat);
        DrawCircle(new Vector2(122, -38), 5, new Color("ffe08a", _seen));
        DrawColoredPolygon([new(126, -20), new(146, -24), new(132, -10)], dark);
        for (var i = 0; i < 12; i++)
        {
            DrawCircle(new Vector2(-86 + i * 14, -20 + i % 3 * 16), 5, dark);
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Очаг: дрова, огонь и спокойный дым.</summary>
    private void DrawHearth()
    {
        var foot = _center + new Vector2(0, 210);
        for (var i = 0; i < 9; i++)
        {
            var rise = Mathf.PosMod(_done * 1.4f + i / 9f, 1);
            DrawCircle(foot + new Vector2(Mathf.Sin(rise * 5 + i) * 34, -120 - rise * 430), 18 + rise * 44, new Color(Kit.Faded, 0.22f * (1 - rise) * _seen));
        }

        DrawCircle(foot - new Vector2(0, 60), 230, new Color(_color, 0.14f * _seen));
        for (var i = 0; i < 5; i++)
        {
            var x = (i - 2) * 38;
            var height = (170 - Mathf.Abs(x)) * (0.85f + 0.15f * Mathf.Sin(_done * 26 + i * 2));
            DrawColoredPolygon([foot + new Vector2(x - 28, 0), foot + new Vector2(x, -height), foot + new Vector2(x + 28, 0)], new Color(_color, 0.85f * _seen));
            DrawColoredPolygon([foot + new Vector2(x - 14, 0), foot + new Vector2(x, -height * 0.55f), foot + new Vector2(x + 14, 0)], new Color("fff0b0", 0.85f * _seen));
        }

        DrawLine(foot + new Vector2(-110, 14), foot + new Vector2(110, -8), new Color("5a3a26", _seen), 26, true);
        DrawLine(foot + new Vector2(-110, -8), foot + new Vector2(110, 14), new Color("6e4a30", _seen), 26, true);
    }

    /// <summary>Три солнца проходят над героем, последнее садится красным.</summary>
    private void DrawSuns()
    {
        for (var i = 0; i < _layer.Count; i++)
        {
            var done = Math.Clamp(_done * (_layer.Count + 0.6f) - i, 0, 1.6f) / 1.6f;
            if (done is <= 0 or >= 1)
            {
                continue;
            }

            var angle = Mathf.Pi * (1 - done);
            var place = _center + new Vector2(Mathf.Cos(angle) * 420, 180 - Mathf.Sin(angle) * 520);
            var color = i == _layer.Count - 1 ? _color.Lerp(Kit.Blood, done) : _color;
            DrawCircle(place, 118, new Color(color, 0.2f * _seen));
            DrawCircle(place, 74, new Color(color, _seen));
        }
    }

    /// <summary>Дуэльный пистолет поднимается, ждёт и вздрагивает.</summary>
    private void DrawPistol()
    {
        var flip = _to.X > _from.X ? 1 : -1;
        var lift = EaseOut(Math.Min(1, _done * 2.4f));
        var kick = _done > 0.55f ? Mathf.Max(0, 1 - (_done - 0.55f) * 7) : 0;
        var metal = new Color(_color, _seen);
        DrawSetTransform(
            _center + new Vector2(flip * (190 - kick * 34), 130 - 170 * lift), flip * (0.5f * (1 - lift) - kick * 0.16f), new Vector2(flip, 1) * 1.8f);
        DrawColoredPolygon([new(-50, -8), new(-20, -14), new(-6, 14), new(-30, 24), new(-44, 82), new(-78, 74), new(-62, 20)], new Color("6a4028", _seen));
        DrawRect(new Rect2(-30, -20, 170, 17), metal);
        DrawRect(new Rect2(-24, -2, 120, 9), new Color("6a4028", _seen));
        DrawPolyline([new(-24, -20), new(-32, -42), new(-14, -40)], metal, 9, true);
        DrawArc(new Vector2(-12, 18), 15, 0, Mathf.Pi, 14, metal, 5, true);
        DrawCircle(new Vector2(140, -11), 5, new Color(Kit.Ink, _seen));
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Карты ложатся рубашкой вверх и открываются по одной.</summary>
    private void DrawCards()
    {
        for (var i = 0; i < _layer.Count; i++)
        {
            var turn = Math.Clamp(_done * 3.4f - i * 0.7f, 0, 1);
            var width = Mathf.Max(0.05f, Mathf.Abs(Mathf.Cos(turn * Mathf.Pi)));
            var open = turn > 0.5f;
            DrawSetTransform(_center + new Vector2((i - (_layer.Count - 1) / 2f) * 190, -40), (i - 1) * 0.09f, new Vector2(width, 1));
            DrawRect(new Rect2(-76, -116, 152, 232), new Color(open ? _color : new Color("4a3c7a"), _seen));
            DrawRect(new Rect2(-66, -106, 132, 212), new Color(open ? Kit.Blood : Kit.Gold, 0.7f * _seen), false, 4);
            if (open)
            {
                var ink = new Color(i % 2 == 0 ? Kit.Ink : Kit.Blood, _seen);
                DrawColoredPolygon([new(0, -52), new(38, 0), new(0, 52), new(-38, 0)], ink);
            }

            DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        }
    }

    /// <summary>Тетрадь раскрыта, строки появляются сами, одна за другой.</summary>
    private void DrawJournal()
    {
        var open = EaseOut(Math.Min(1, _done * 2.6f));
        var place = _center + new Vector2(0, 30);
        foreach (var side in new[] { -1, 1 })
        {
            var far = side * 230 * open;
            DrawColoredPolygon([place + new Vector2(0, -150), place + new Vector2(far, -176), place + new Vector2(far, 146), place + new Vector2(0, 176)], new Color(_color.Darkened(side > 0 ? 0.08f : 0), _seen));
            for (var line = 0; line < 9; line++)
            {
                var written = Math.Clamp(_done * 16 - (side > 0 ? 9 : 0) - line, 0, 1);
                var y = -112 + line * 29;
                var from = side > 0 ? 24 : -206;
                if (written > 0 && open >= 1)
                {
                    DrawLine(place + new Vector2(from, y), place + new Vector2(from + 176 * written, y), new Color(Kit.Ink, 0.8f * _seen), 4, true);
                }
            }
        }

        DrawLine(place + new Vector2(0, -150), place + new Vector2(0, 176), new Color(Kit.Ink, 0.5f * _seen), 5);
    }

    /// <summary>Крылья тени раскрываются. Левое сломано и висит.</summary>
    private void DrawBrokenWings()
    {
        var open = EaseOut(Math.Min(1, _done * 2.2f));
        foreach (var side in new[] { -1, 1 })
        {
            var broken = side < 0;
            for (var i = 0; i < 7; i++)
            {
                var spread = broken ? 0.5f + i * 0.13f : -1.05f + i * 0.24f;
                var way = new Vector2(Mathf.Cos(spread * open) * side, Mathf.Sin(spread * open));
                var root = _center + new Vector2(side * 40, -90) + (broken ? new Vector2(-90 * open, -60 * open) : Vector2.Zero);
                var tip = root + way * (broken ? 270 : 470 - i * 34) * open;
                var wide = way.Orthogonal() * 24;
                if (open > 0.05f)
                {
                    DrawColoredPolygon([root, root.Lerp(tip, 0.6f) + wide, tip, root.Lerp(tip, 0.6f) - wide], new Color(_color.Darkened(i * 0.06f), 0.8f * _seen));
                }
            }

            if (broken)
            {
                DrawLine(_center + new Vector2(-40, -90), _center + new Vector2(-40 - 90 * open, -90 - 60 * open), new Color(_color, _seen), 16, true);
            }
        }
    }

    /// <summary>Воздух идёт полосами через весь экран и гнётся вокруг того, в кого дует.</summary>
    private void DrawGale()
    {
        for (var i = 0; i < 16; i++)
        {
            var points = new Vector2[14];
            var y = 60 + i * 62f;
            for (var p = 0; p < points.Length; p++)
            {
                var x = p * 160f - 60;
                var bend = Mathf.Exp(-Mathf.Pow((x - _center.X) / 260, 2)) * Mathf.Sign(y - _center.Y) * 70;
                points[p] = new Vector2(x, y + bend + Mathf.Sin(p * 0.9f - _done * 16 + i) * 16);
            }

            DrawPolyline(points, new Color(_color, (0.2f + i % 3 * 0.16f) * _seen), 3 + i % 3 * 3, true);
        }
    }

    /// <summary>Следы: левый, правый, левый. Медленно, зато до самого места.</summary>
    private void DrawFootprints()
    {
        const int steps = 11;
        for (var i = 0; i < steps; i++)
        {
            var seen = Math.Clamp(_done * steps * 1.3f - i, 0, 1) * _seen;
            var place = _from.Lerp(_to, i / (steps - 1f)) + new Vector2(0, 250 + i % 2 * 52);
            DrawSetTransform(place, 0.05f, new Vector2(1.5f, 0.8f));
            DrawCircle(new Vector2(12, 0), 20, new Color(_color, seen));
            DrawCircle(new Vector2(-22, 0), 14, new Color(_color, seen));
            DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        }
    }

    private void DrawFeathers()
    {
        foreach (var piece in _pieces)
        {
            var done = Mathf.PosMod(_done + piece.Phase, 1);
            var place = _center + new Vector2(Mathf.Cos(piece.Angle) * 340 + Mathf.Sin(done * 7 + piece.Angle) * 60, -380 + done * 700);
            var way = Vector2.FromAngle(Mathf.Sin(done * 6 + piece.Angle) * 0.8f) * (36 + piece.Size * 30);
            var wide = way.Orthogonal() * 0.24f;
            var seen = Mathf.Sin(done * Mathf.Pi) * _seen;
            DrawColoredPolygon([place - way, place + wide, place + way, place - wide], new Color(_color, seen));
            DrawLine(place - way * 1.3f, place + way * 0.8f, new Color(Kit.Paper, 0.6f * seen), 2, true);
        }
    }

    /// <summary>Скала поднимается за спиной, и волны бьются внизу.</summary>
    private void DrawCrag()
    {
        var up = EaseOut(Math.Min(1, _done * 2));
        var foot = _center.Y + 560;
        var top = foot - 1000 * up;
        DrawColoredPolygon(
            [new(_center.X - 330, foot), new(_center.X - 270, top + 460), new(_center.X - 190, top + 190), new(_center.X - 60, top), new(_center.X + 90, top + 70), new(_center.X + 230, top + 330), new(_center.X + 340, foot)],
            new Color(_color, 0.92f * _seen));
        DrawColoredPolygon(
            [new(_center.X - 60, top), new(_center.X + 90, top + 70), new(_center.X + 230, top + 330), new(_center.X + 340, foot), new(_center.X + 60, foot)],
            new Color(_color.Darkened(0.3f), 0.92f * _seen));
        DrawPolyline([new(_center.X - 40, top + 130), new(_center.X - 70, top + 280), new(_center.X - 20, top + 400), new(_center.X - 60, top + 560)], new Color(Kit.Ink, 0.7f * _seen), 7, true);
    }

    /// <summary>Листья идут по ветру от хозяина к противнику.</summary>
    private void DrawOakLeaves()
    {
        foreach (var piece in _pieces)
        {
            var way = Mathf.Clamp(_done * 1.5f - piece.Phase * 0.4f, 0, 1);
            var around = _center + Vector2.FromAngle(piece.Angle + _done * 3) * 260 * piece.Reach;
            var place = _layer.OnSelf ? around : Arc(_from, _to, EaseInOut(way), -260 * piece.Reach);
            DrawSetTransform(place, piece.Angle + _done * 8, Vector2.One * (0.8f + piece.Size * 0.7f));
            DrawColoredPolygon(
                [new(-44, 0), new(-30, -16), new(-18, -10), new(-6, -24), new(8, -12), new(22, -20), new(42, 0), new(22, 20), new(8, 12), new(-6, 24), new(-18, 10), new(-30, 16)],
                new Color(_color.Darkened(piece.Phase * 0.25f), _seen));
            DrawLine(new Vector2(-62, 0), new Vector2(36, 0), new Color(Kit.Ink, 0.5f * _seen), 3, true);
            DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        }
    }

    /// <summary>Парус кренится и идёт прямо в шторм.</summary>
    private void DrawSail()
    {
        var place = _center + new Vector2(Mathf.Lerp(-330, 330, EaseInOut(_done)), 170 + Mathf.Sin(_done * 10) * 24);
        DrawSetTransform(place, 0.22f + Mathf.Sin(_done * 10) * 0.16f, Vector2.One * 1.5f);
        DrawColoredPolygon([new(-100, 0), new(110, 0), new(72, 40), new(-66, 40)], new Color("3c2c34", _seen));
        DrawLine(new Vector2(0, 0), new Vector2(0, -270), new Color("3c2c34", _seen), 8);
        DrawColoredPolygon([new(8, -262), new(120, -110), new(128, -24), new(8, -20)], new Color(_color, _seen));
        DrawColoredPolygon([new(-8, -230), new(-84, -30), new(-8, -20)], new Color(_color.Darkened(0.14f), _seen));
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        for (var row = 0; row < 3; row++)
        {
            var points = new Vector2[14];
            for (var p = 0; p < points.Length; p++)
            {
                points[p] = new Vector2(_center.X - 520 + p * 80, _center.Y + 230 + row * 44 + Mathf.Sin(p * 0.9f + _done * 9 + row) * 24);
            }

            DrawPolyline(points, new Color(new Color("8c9cd0"), 0.7f * _seen), 9, true);
        }
    }
}

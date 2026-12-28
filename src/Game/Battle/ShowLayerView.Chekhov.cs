using System;
using System.Linq;
using DoomedMasters.Game.Ui;
using Godot;

namespace DoomedMasters.Game.Battle;

/// <summary>Чайка, ружьё, часы и ключи: слои приёмов из пьес Чехова.</summary>
public partial class ShowLayerView
{
    /// <summary>Чайка летит к противнику и падает.</summary>
    private void DrawGull()
    {
        var done = Math.Min(1, _done * 1.5f);
        var place = Arc(_from + new Vector2(0, -160), _to + new Vector2(0, -60), done, -240)
            + new Vector2(0, 380 * Math.Max(0, _done - 0.66f));
        var flap = done < 1 ? 20 + Mathf.Sin(_done * 34) * 42 : 48;
        var way = Mathf.Sign(_to.X - _from.X);
        DrawSetTransform(place, 0, new Vector2(way, 1));
        var color = new Color(_color, _seen);
        DrawColoredPolygon([new(-10, -8), new(-60, -40 - flap), new(-168, -14 - flap * 0.4f), new(-36, 12)], color);
        DrawColoredPolygon(
            [new(14, -8), new(20, -46 - flap), new(104, -36 - flap * 0.7f), new(36, 10)],
            new Color(_color.Darkened(0.2f), _seen));
        DrawColoredPolygon([new(-66, 4), new(0, -20), new(62, -14), new(80, -2), new(56, 12), new(0, 20)], color);
        DrawColoredPolygon([new(78, -6), new(104, 2), new(76, 6)], new Color(Kit.Gold, _seen));
        DrawCircle(new Vector2(62, -5), 4, new Color(Kit.Ink, _seen));
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Шкаф открывается, а в нём чучело с одним глазом.</summary>
    private void DrawWardrobe()
    {
        var open = EaseInOut(Math.Clamp(_done * 3 - 0.4f, 0, 1));
        DrawRect(new Rect2(_center + new Vector2(-170, -300), new Vector2(340, 600)), new Color(_color.Darkened(0.3f), _seen));
        DrawRect(new Rect2(_center + new Vector2(-150, -280), new Vector2(300, 560)), new Color(Kit.Ink, _seen));
        var white = new Color(Kit.Paper, open * _seen);
        DrawColoredPolygon(
            [_center + new Vector2(-60, 90), _center + new Vector2(-74, -40), _center + new Vector2(-20, -130), _center + new Vector2(34, -130), _center + new Vector2(66, -30), _center + new Vector2(46, 90)],
            white);
        DrawColoredPolygon(
            [_center + new Vector2(30, -112), _center + new Vector2(84, -94), _center + new Vector2(32, -84)],
            new Color(Kit.Gold, open * _seen));
        DrawCircle(_center + new Vector2(14, -104), 9, new Color(Kit.Ink, open * _seen));
        DrawRect(new Rect2(_center + new Vector2(-90, 90), new Vector2(180, 26)), new Color(_color, open * _seen));
        foreach (var side in new[] { -1, 1 })
        {
            var hinge = _center.X + side * 150;
            var edge = hinge - side * 150 * (1 - 1.5f * open);
            var lift = 34 * open;
            DrawColoredPolygon(
                [new(hinge, _center.Y - 280), new(edge, _center.Y - 280 - lift), new(edge, _center.Y + 280 + lift), new(hinge, _center.Y + 280)],
                new Color(side < 0 ? _color : _color.Darkened(0.15f), _seen));
        }
    }

    /// <summary>Занавес сходится, стоит и расходится.</summary>
    private void DrawCurtain()
    {
        var shut = Mathf.Sin(Math.Min(1, _done * 1.15f) * Mathf.Pi);
        var width = Kit.Screen.X / 2 * EaseInOut(Math.Min(1, shut * 1.5f));
        foreach (var side in new[] { -1, 1 })
        {
            var outer = side < 0 ? 0 : Kit.Screen.X;
            const int folds = 9;
            for (var i = 0; i < folds; i++)
            {
                var from = outer - side * width * i / folds;
                var to = outer - side * width * (i + 1) / folds;
                var color = i % 2 == 0 ? _color : _color.Darkened(0.28f);
                DrawRect(new Rect2(Math.Min(from, to), 0, Math.Abs(to - from) + 1, Kit.Screen.Y), new Color(color, 0.94f));
            }

            DrawRect(new Rect2(outer - side * width - 7, 0, 14, Kit.Screen.Y), new Color(Kit.Gold, 0.8f * Math.Min(1, width / 60)));
        }
    }

    /// <summary>Стулья один за другим опрокидываются. В зале никого.</summary>
    private void DrawChairs()
    {
        for (var i = 0; i < _layer.Count; i++)
        {
            var fall = EaseOut(Math.Clamp(_done * 3 - i * 0.12f, 0, 1));
            var place = new Vector2(180 + i % 7 * 260 + i / 7 * 110, 560 + i / 7 * 170);
            DrawSetTransform(place, (i % 2 == 0 ? 1.5f : -1.5f) * fall, Vector2.One);
            var color = new Color(_color.Darkened(_pieces[i].Phase * 0.4f), _seen);
            DrawRect(new Rect2(-34, -120, 10, 160), color);
            DrawRect(new Rect2(26, -20, 10, 60), color);
            DrawRect(new Rect2(-34, -30, 70, 14), color);
            DrawRect(new Rect2(-34, -116, 48, 12), color);
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Рюмка наполняется, а рука, которая её держит, дрожит.</summary>
    private void DrawCordial()
    {
        var full = EaseOut(Math.Min(1, _done * 2));
        var shake = new Vector2(Mathf.Sin(_done * 70) * 7 * full, 0);
        DrawSetTransform(_center + shake, Mathf.Sin(_done * 46) * 0.05f * full, Vector2.One);
        var top = 30 - 130 * full;
        DrawColoredPolygon(
            [new(-44 - 36 * full, top), new(44 + 36 * full, top), new(40, 34), new(-40, 34)], new Color(_color, _seen));
        DrawPolyline(
            [new(-86, -130), new(-46, 40), new(-10, 60), new(-10, 150), new(-64, 168), new(64, 168), new(10, 150), new(10, 60), new(46, 40), new(86, -130)],
            new Color(Kit.Paper, 0.85f * _seen), 7, true);
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Ружьё опускается на гвоздь, и на него вешают полотенце.</summary>
    private void DrawGun()
    {
        var down = EaseOut(Math.Min(1, _done * 2.4f));
        var place = new Vector2(Kit.Screen.X / 2, 690 - 300 * (1 - down));
        DrawSetTransform(place, -0.16f, Vector2.One);
        DrawColoredPolygon(
            [new(-300, 6), new(-290, 62), new(-150, 26), new(-60, 22), new(-60, -14), new(-160, -10)], new Color(_color, _seen));
        DrawRect(new Rect2(-70, -14, 380, 16), new Color(Kit.Ink.Lightened(0.25f), _seen));
        DrawRect(new Rect2(-70, 2, 250, 12), new Color(_color.Darkened(0.2f), _seen));
        DrawArc(new Vector2(-84, 26), 20, 0, Mathf.Pi, 12, new Color(Kit.Gold, _seen), 5, true);
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        var towel = Math.Clamp(_done * 3 - 1.2f, 0, 1);
        DrawColoredPolygon(
            [place + new Vector2(40, -30), place + new Vector2(130, -44), place + new Vector2(136, 130 * towel - 40), place + new Vector2(46, 146 * towel - 30)],
            new Color(Kit.Paper, 0.95f * _seen * towel));
        DrawLine(
            place + new Vector2(45, 110 * towel - 30), place + new Vector2(135, 96 * towel - 40),
            new Color(Kit.Blood, _seen * towel), 7);
    }

    /// <summary>Поезд проходит через весь экран в другую сторону.</summary>
    private void DrawTrain()
    {
        var x = Mathf.Lerp(Kit.Screen.X + 200, -2300, EaseInOut(_done));
        for (var car = 0; car < 4; car++)
        {
            var left = x + car * 540;
            DrawRect(new Rect2(left, 470, 510, 250), new Color(_color, 0.95f * _seen));
            DrawRect(new Rect2(left - 10, 452, 530, 26), new Color(_color.Darkened(0.4f), _seen));
            for (var i = 0; i < 5; i++)
            {
                DrawRect(new Rect2(left + 34 + i * 94, 520, 62, 84), new Color(Kit.Gold.Lightened(0.2f), 0.85f * _seen));
            }

            foreach (var wheel in new[] { 90, 190, 330, 430 })
            {
                DrawCircle(new Vector2(left + wheel, 730), 34, new Color(Kit.Ink, _seen));
                DrawLine(
                    new Vector2(left + wheel, 730),
                    new Vector2(left + wheel, 730) + Vector2.FromAngle(-_done * 40) * 30, new Color(Kit.Faded, _seen), 5);
            }
        }
    }

    /// <summary>Костяшки перекидывают туда, а потом точно так же обратно.</summary>
    private void DrawAbacus()
    {
        DrawRect(new Rect2(_center + new Vector2(-250, -230), new Vector2(500, 460)), new Color(Kit.Ink, 0.75f * _seen));
        DrawPolyline(
            [_center + new Vector2(-250, -230), _center + new Vector2(250, -230), _center + new Vector2(250, 230), _center + new Vector2(-250, 230), _center + new Vector2(-250, -230)],
            new Color(_color.Darkened(0.3f), _seen), 24, true);
        for (var row = 0; row < _layer.Count; row++)
        {
            var y = _center.Y - 170 + row * 340f / Math.Max(1, _layer.Count - 1);
            DrawLine(new(_center.X - 236, y), new(_center.X + 236, y), new Color(Kit.Faded, _seen), 4);
            var slide = Mathf.Sin(Math.Clamp(_done * 1.6f - row * 0.1f, 0, 1) * Mathf.Pi);
            for (var i = 0; i < 6; i++)
            {
                var x = _center.X - 205 + i * 36 + (i >= 3 ? 190 * slide : 0);
                DrawColoredPolygon(
                    [new(x - 15, y), new(x - 8, y - 27), new(x + 8, y - 27), new(x + 15, y), new(x + 8, y + 27), new(x - 8, y + 27)],
                    new Color(i is 2 or 3 ? Kit.Ink.Lightened(0.3f) : _color, _seen));
            }
        }
    }

    /// <summary>Пар поднимается над остывающим чаем.</summary>
    private void DrawSteam()
    {
        var glass = _center + new Vector2(0, 190);
        DrawColoredPolygon(
            [glass + new Vector2(-46, -70), glass + new Vector2(46, -70), glass + new Vector2(36, 50), glass + new Vector2(-36, 50)],
            new Color("a8602c") { A = 0.85f * _seen });
        DrawArc(glass + new Vector2(52, -10), 26, -Mathf.Pi / 2, Mathf.Pi / 2, 14, new Color(Kit.Gold, _seen), 8, true);
        DrawRect(new Rect2(glass + new Vector2(-48, -20), new Vector2(96, 72)), new Color(Kit.Gold.Darkened(0.2f), _seen));
        foreach (var piece in _pieces)
        {
            var rise = (_done + piece.Phase) % 1;
            var points = Enumerable.Range(0, 8).Select(i => glass + new Vector2(
                Mathf.Cos(piece.Angle) * 40 + Mathf.Sin(i * 0.9f + rise * 7 + piece.Angle) * 18, -90 - rise * 220 - i * 18));
            DrawPolyline([.. points], new Color(_color, 0.5f * Mathf.Sin(rise * Mathf.Pi) * _seen), 11, true);
        }
    }

    /// <summary>Стрелки обгоняют время, и циферблат трескается.</summary>
    private void DrawDial()
    {
        DrawCircle(_center, 236, new Color(Kit.Gold.Darkened(0.35f), 0.95f * _seen));
        DrawCircle(_center, 212, new Color(_color, 0.95f * _seen));
        var ink = new Color(Kit.Ink, _seen);
        for (var i = 0; i < 12; i++)
        {
            var ray = Vector2.FromAngle(Mathf.Tau * i / 12);
            DrawLine(_center + ray * 170, _center + ray * 198, ink, i % 3 == 0 ? 11 : 5, true);
        }

        var turn = EaseInOut(Math.Min(1, _done * 1.4f)) * Mathf.Tau * 2;
        DrawLine(_center, _center + Vector2.FromAngle(turn - Mathf.Pi / 2) * 158, ink, 8, true);
        DrawLine(_center, _center + Vector2.FromAngle(turn / 12 - Mathf.Pi / 2) * 100, ink, 13, true);
        foreach (var angle in new[] { 0.5f, 2.4f, 4.3f })
        {
            var ray = Vector2.FromAngle(angle);
            DrawPolyline(
                [_center + ray * 40, _center + ray.Rotated(0.16f) * 120, _center + ray * 212], new Color(Kit.Faded, _seen), 4, true);
        }
    }

    /// <summary>Встают рядом: первая в синем, вторая в чёрном, третья в белом.</summary>
    private void DrawSisters()
    {
        Color[] dresses = [new("34466e"), new("1e1a26"), new("e8e2dc")];
        // Посередине стоит сам Чехов, поэтому сёстры встают по бокам
        float[] places = [-250, 190, 310];
        for (var i = 0; i < _layer.Count; i++)
        {
            var come = EaseOut(Math.Clamp(_done * 3 - i * 0.45f, 0, 1));
            var place = _center + new Vector2(places[i % places.Length], 40 + 140 * (1 - come));
            var dress = new Color(dresses[i % dresses.Length], 0.95f * come * _seen);
            DrawColoredPolygon(
                [place + new Vector2(-28, -110), place + new Vector2(28, -110), place + new Vector2(50, -30), place + new Vector2(30, 30), place + new Vector2(96, 330), place + new Vector2(-96, 330), place + new Vector2(-30, 30), place + new Vector2(-50, -30)],
                dress);
            DrawCircle(place + new Vector2(0, -164), 58, new Color("4a3830") { A = come * _seen });
            DrawCircle(place + new Vector2(0, -150), 44, new Color(_color, come * _seen));
            DrawCircle(place + new Vector2(0, -222), 24, new Color("4a3830") { A = come * _seen });
        }
    }

    /// <summary>Цветочки, цветочки, и ничего другого уже не видно.</summary>
    private void DrawBlossoms()
    {
        foreach (var (i, piece) in _pieces.Index())
        {
            var size = 46 * (0.5f + piece.Size) * EaseOut(Math.Clamp(_done * 4 - piece.Phase * 2, 0, 1));
            if (size < 2)
            {
                continue;
            }

            var place = _center + Vector2.FromAngle(piece.Angle) * new Vector2(300, 330) * piece.Reach;
            var color = i % 3 == 0 ? _color.Lightened(0.4f) : i % 3 == 1 ? _color : _color.Lerp(Kit.Gold, 0.5f);
            for (var petal = 0; petal < 5; petal++)
            {
                DrawCircle(
                    place + Vector2.FromAngle(Mathf.Tau * petal / 5 + piece.Angle) * size * 0.62f, size * 0.46f, new Color(color, _seen));
            }

            DrawCircle(place, size * 0.34f, new Color(Kit.Gold, _seen));
        }
    }

    /// <summary>Связка ключей поворачивается, как в замке.</summary>
    private void DrawKeyring()
    {
        var turn = EaseInOut(Math.Clamp(_done * 2 - 0.5f, 0, 1)) * Mathf.Pi / 2;
        var color = new Color(_color, _seen);
        DrawArc(_center + new Vector2(0, -150), 74, 0, Mathf.Tau, 28, color, 13, true);
        for (var i = -2; i <= 2; i++)
        {
            DrawSetTransform(_center + new Vector2(i * 22, -84), i * 0.28f + (i == 0 ? turn : 0), Vector2.One);
            DrawArc(new Vector2(0, 26), 26, 0, Mathf.Tau, 18, color, 11, true);
            DrawRect(new Rect2(-6, 50, 12, 160), color);
            DrawRect(new Rect2(6, 170, 34, 12), color);
            DrawRect(new Rect2(6, 194, 24, 12), color);
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Доски ложатся одна за другой: дверь заколотили, а за ней кто-то есть.</summary>
    private void DrawBoards()
    {
        for (var i = 0; i < _layer.Count; i++)
        {
            var come = EaseOut(Math.Clamp(_done * 4 - i * 0.5f, 0, 1));
            var place = _center + new Vector2((i % 2 == 0 ? -700 : 700) * (1 - come), -260 + i * 130);
            DrawSetTransform(place, i % 2 == 0 ? 0.07f : -0.09f, Vector2.One);
            DrawRect(new Rect2(-300, -34, 600, 68), new Color(_color.Darkened(_pieces[i].Phase * 0.3f), 0.92f * come * _seen));
            foreach (var x in new[] { -270, 262 })
            {
                DrawCircle(new Vector2(x, 0), 7, new Color(Kit.Ink, come * _seen));
            }
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Белый сад встаёт стеной, и человека за ним не видно.</summary>
    private void DrawOrchard()
    {
        for (var i = 0; i < _layer.Count; i++)
        {
            var piece = _pieces[i];
            var grow = EaseOut(Math.Clamp(_done * 2.4f - piece.Phase * 0.5f, 0, 1));
            var root = new Vector2(_center.X - 420 + i * 840f / Math.Max(1, _layer.Count - 1), 860);
            var top = root + new Vector2(0, -460 * grow - 60 * piece.Size);
            DrawLine(root, top, new Color(Kit.Ink.Lightened(0.15f), _seen), 18, true);
            for (var puff = 0; puff < 7; puff++)
            {
                var place = top + Vector2.FromAngle(piece.Angle + puff * 0.9f) * new Vector2(82, 64) * grow;
                DrawCircle(place, 58 * grow, new Color(puff % 2 == 0 ? _color : _color.Darkened(0.12f), 0.85f * _seen));
            }
        }
    }

    /// <summary>Вспышка у ствола и дым.</summary>
    private void DrawMuzzle()
    {
        var way = Mathf.Sign(_to.X - _from.X);
        var place = _center + new Vector2(way * 180, 40);
        var flash = Math.Max(0, 1 - _done * 3);
        if (flash > 0.02f)
        {
            Vector2[] star =
            [
                .. Enumerable.Range(0, 14).Select(i =>
                    place + Vector2.FromAngle(Mathf.Tau * i / 14) * (i % 2 == 0 ? 150 : 52) * flash),
            ];
            DrawColoredPolygon(star, new Color(_color, flash));
        }

        for (var i = 0; i < 5; i++)
        {
            DrawCircle(
                place + new Vector2(way * (30 + i * 46) * _done * 2, -70 * _done * (i + 1) * 0.5f), 26 + 50 * _done,
                new Color(Kit.Faded, 0.3f * _seen));
        }
    }

    /// <summary>Вилка втыкается в скамью.</summary>
    private void DrawFork()
    {
        var down = EaseOut(Math.Min(1, _done * 4));
        var shake = Mathf.Sin(_done * 60) * 0.12f * Math.Max(0, 1 - _done * 1.4f) * down;
        DrawSetTransform(_center + new Vector2(0, 190 - 700 * (1 - down)), shake, Vector2.One);
        var color = new Color(_color, _seen);
        DrawRect(new Rect2(-9, -420, 18, 270), color);
        DrawColoredPolygon([new(-9, -160), new(9, -160), new(50, -110), new(50, -84), new(-50, -84), new(-50, -110)], color);
        foreach (var x in new[] { -44, -16, 12, 40 })
        {
            DrawRect(new Rect2(x - 5, -90, 11, 96), color);
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        DrawRect(new Rect2(_center + new Vector2(-220, 186), new Vector2(440, 34)), new Color("6a4a38") { A = _seen });
    }
}

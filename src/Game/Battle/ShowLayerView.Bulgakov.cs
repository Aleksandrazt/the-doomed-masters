using System;
using System.Linq;
using DoomedMasters.Game.Ui;
using Godot;

namespace DoomedMasters.Game.Battle;

/// <summary>Больница, печь, ящики и лунная дорога: слои приёмов из книг Булгакова.</summary>
public partial class ShowLayerView
{
    /// <summary>Температурный лист: ломаная линия ползёт вверх и упирается в край.</summary>
    private void DrawChart()
    {
        var corner = _center + new Vector2(-190, -190);
        DrawRect(new Rect2(corner, new Vector2(380, 320)), new Color(_color, 0.92f * _seen));
        for (var i = 1; i < 8; i++)
        {
            var line = new Color("9ab0c0", 0.7f * _seen);
            DrawLine(corner + new Vector2(i * 47, 0), corner + new Vector2(i * 47, 320), line, 3);
            DrawLine(corner + new Vector2(0, i * 40), corner + new Vector2(380, i * 40), line, 3);
        }

        ReadOnlySpan<float> fever = [270, 230, 250, 180, 200, 110, 130, 40];
        var shown = Math.Min(1, _done * 1.8f) * (fever.Length - 1);
        for (var i = 0; i < fever.Length - 1 && i < shown; i++)
        {
            var from = corner + new Vector2(20 + i * 48, fever[i]);
            var to = corner + new Vector2(68 + i * 48, fever[i + 1]);
            DrawLine(from, from.Lerp(to, Math.Min(1, shown - i)), new Color(Kit.Blood, _seen), 11, true);
        }
    }

    /// <summary>Стальное кольцо у горла: воздух входит и выходит.</summary>
    private void DrawThroat()
    {
        var breath = Mathf.Sin(_done * Mathf.Pi * 4);
        var radius = 86 + 14 * breath;
        DrawArc(_center, radius, 0, Mathf.Tau, 48, new Color(_color, _seen), 30, true);
        DrawArc(_center, radius + 5, -2.4f, -1.2f, 20, new Color(1, 1, 1, _seen), 9, true);
        for (var i = 0; i < _layer.Count; i++)
        {
            var angle = Mathf.Tau * i / _layer.Count;
            var reach = 150 + 90 * Mathf.PosMod(_done * 2 + i * 0.37f, 1);
            var place = _center + Vector2.FromAngle(angle) * reach;
            DrawLine(place, place + Vector2.FromAngle(angle) * 34, new Color(_color, 0.7f * _seen), 7, true);
        }
    }

    /// <summary>Полотенце разворачивают, и на нём вышит красный петух.</summary>
    private void DrawTowel()
    {
        var open = EaseOut(Math.Min(1, _done * 2.2f));
        var top = _center + new Vector2(-150, -200);
        DrawRect(new Rect2(top, new Vector2(300, 400 * open)), new Color(_color, _seen));
        var red = new Color("c43a38", _seen * Math.Clamp((open - 0.6f) * 2.5f, 0, 1));
        foreach (var y in new[] { 24f, 360f })
        {
            for (var i = 0; i < 9; i++)
            {
                DrawLine(top + new Vector2(14 + i * 31, y), top + new Vector2(30 + i * 31, y + 16), red, 7, true);
                DrawLine(top + new Vector2(30 + i * 31, y), top + new Vector2(14 + i * 31, y + 16), red, 7, true);
            }
        }

        // Петух немного косой: вышивали впервые
        DrawSetTransform(_center + new Vector2(0, 10), -0.08f, Vector2.One);
        DrawColoredPolygon([new(-70, 20), new(-20, 70), new(40, 60), new(66, 0), new(50, -70), new(20, -40), new(-10, 0)], red);
        DrawCircle(new Vector2(44, -78), 25, red);
        DrawColoredPolygon([new(64, -88), new(98, -74), new(64, -66)], red);
        for (var i = 0; i < 3; i++)
        {
            DrawCircle(new Vector2(28 + i * 16, -108), 11, red);
            DrawArc(new Vector2(-62, 4), 34 + i * 18, 2.4f, 4.6f, 14, red, 10, true);
        }

        DrawLine(new Vector2(-4, 66), new Vector2(-8, 104), red, 8, true);
        DrawLine(new Vector2(22, 64), new Vector2(24, 104), red, 8, true);
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Рама зеркала, а в ней тот же человек: рука у него не дрожит.</summary>
    private void DrawReflection()
    {
        var box = new Rect2(_center + new Vector2(-200, -290), new Vector2(400, 580));
        DrawRect(box, new Color(_color, 0.45f * _seen));
        DrawRect(box, new Color(Kit.Gold, _seen), false, 24);
        var pale = new Color("f8fcff", 0.85f * _seen);
        DrawCircle(_center + new Vector2(0, -130), 62, pale);
        DrawColoredPolygon(
            [_center + new Vector2(-60, -60), _center + new Vector2(60, -60), _center + new Vector2(140, 270), _center + new Vector2(-140, 270)], pale);
        var hand = _center + new Vector2(-120, 20);
        DrawLine(_center + new Vector2(-60, -20), hand, pale, 38, true);
        DrawLine(hand, hand + new Vector2(0, -150), new Color("dfe9f0", _seen), 9, true);
        var shine = -200 + 400 * _done;
        DrawLine(_center + new Vector2(shine - 40, 270), _center + new Vector2(shine + 40, -270), new Color(1, 1, 1, 0.35f * _seen), 34, true);
    }

    /// <summary>Белые изразцы, и по ним сами собой ложатся строчки.</summary>
    private void DrawTile()
    {
        for (var i = 0; i < 9; i++)
        {
            var place = _center + new Vector2((i % 3 - 1.5f) * 130, (i / 3 - 1.5f) * 130);
            DrawRect(new Rect2(place + new Vector2(4, 4), new Vector2(122, 122)), new Color(_color, _seen));
        }

        const int letters = 20;
        for (var row = 0; row < 3; row++)
        {
            var written = (int)Math.Clamp((_done * 5 - row) * letters, 0, letters);
            if (written > 1)
            {
                DrawPolyline(
                    [.. Enumerable.Range(0, written).Select(i => _center + new Vector2(
                        -160 + i * 16, -110 + row * 96 + (i % 2 * 26) - (i * (row + 2) % 5 * 5)))],
                    new Color("3c4684", _seen), 9, true);
            }
        }
    }

    /// <summary>Музейный шнурок между двумя столбиками, а над ним стекло.</summary>
    private void DrawRope()
    {
        var rise = EaseOut(Math.Min(1, _done * 2.4f));
        var glass = new Rect2(_center + new Vector2(-230, 200 - 480 * rise), new Vector2(460, 480 * rise));
        DrawRect(glass, new Color(_color, 0.22f * _seen));
        DrawRect(glass, new Color(_color, 0.9f * _seen), false, 8);
        foreach (var side in new[] { -1, 1 })
        {
            var post = _center + new Vector2(side * 250, 260);
            DrawLine(post, post - new Vector2(0, 190), new Color(Kit.Gold, _seen), 20, true);
            DrawCircle(post - new Vector2(0, 200), 22, new Color(Kit.Gold, _seen));
        }

        DrawPolyline(
            [.. Enumerable.Range(0, 21).Select(i => _center + new Vector2(
                -250 + i * 25, 80 + 90 * Mathf.Sin(i / 20f * Mathf.Pi) + 6 * Mathf.Sin(_done * 14 + i)))],
            new Color("a82c44", _seen), 24, true);
    }

    /// <summary>Ящик летит, раскрывается, и оттуда торчит то, чего в накладной нет.</summary>
    private void DrawCrate()
    {
        var fly = EaseInOut(Math.Min(1, _done * 2.2f));
        var open = Math.Clamp(_done * 3 - 1.4f, 0, 1);
        var place = Arc(_from, _to, fly, -190);
        for (var i = 0; i < 5; i++)
        {
            var root = place + new Vector2((i - 2) * 40, -70);
            var neck = root + new Vector2((i - 2) * 26 + 12 * Mathf.Sin(_done * 20 + i), -150 * open);
            DrawLine(root, neck, new Color(i % 2 == 0 ? "7e9654" : "c8a878", _seen * open), 24, true);
            DrawCircle(neck, 21, new Color(i % 2 == 0 ? "92aa62" : "dcc090", _seen * open));
        }

        DrawRect(new Rect2(place + new Vector2(-130, -80), new Vector2(260, 180)), new Color(_color, _seen));
        for (var y = -80; y <= 100; y += 60)
        {
            DrawLine(place + new Vector2(-130, y), place + new Vector2(130, y), new Color(_color.Darkened(0.35f), _seen), 9);
        }

        DrawString(Kit.Bold, place + new Vector2(-130, 24), "КУРЫ", HorizontalAlignment.Center, 260, 54, new Color(Kit.Paper, _seen));
        var lid = place + new Vector2(-130, -80);
        DrawLine(lid, lid + Vector2.FromAngle(-1.9f * open) * 260, new Color(_color.Lightened(0.2f), _seen), 20, true);
    }

    /// <summary>Красный луч вырывается из чёрной камеры и расширяется.</summary>
    private void DrawBeam()
    {
        var reach = EaseOut(Math.Min(1, _done * 2.4f));
        var beat = 0.8f + 0.2f * Mathf.Sin(_done * 40);
        var way = (_to - _from).Normalized();
        var side = way.Orthogonal();
        var source = _from + way * 90;
        var end = source.Lerp(_to + way * 200, reach);
        foreach (var (wide, power) in new[] { (190f, 0.35f), (110f, 0.6f), (40f, 1f) })
        {
            DrawColoredPolygon(
                [source + side * 12, end + side * wide * reach, end - side * wide * reach, source - side * 12],
                new Color(_color.Lightened(power * 0.35f), power * beat * _seen));
        }

        DrawRect(new Rect2(source + new Vector2(-90, -60), new Vector2(100, 120)), new Color("1e1a22", _seen));
        DrawCircle(source, 36, new Color(Kit.Gold, _seen));
        DrawCircle(source, 22, new Color(_color, _seen));
    }

    /// <summary>Размашистая подпись через всё поле, потом печать.</summary>
    private void DrawSignature()
    {
        const int points = 60;
        var written = (int)Math.Clamp(_done * 2.2f * points, 2, points);
        DrawPolyline(
            [.. Enumerable.Range(0, written).Select(i => i / (float)points).Select(t => _center + new Vector2(
                -300 + 600 * t + 60 * Mathf.Cos(t * 26), 100 * Mathf.Sin(t * 22) * (1 - t * 0.8f) - 40 * t))],
            new Color(_color, _seen), 13, true);
        var press = Math.Clamp((_done - 0.5f) * 8, 0, 1);
        if (press <= 0)
        {
            return;
        }

        var seal = new Color("5a4a9c", 0.85f * _seen * press);
        var place = _center + new Vector2(170, 130);
        var radius = Mathf.Lerp(170, 96, press);
        DrawArc(place, radius, 0, Mathf.Tau, 40, seal, 13, true);
        DrawArc(place, radius * 0.72f, 0, Mathf.Tau, 40, seal, 6, true);
        DrawString(Kit.Bold, place + new Vector2(-90, 14), "ВЕРНО", HorizontalAlignment.Center, 180, 38, seal);
    }

    /// <summary>Длинное, без ног и с гребешком: по бумагам курица.</summary>
    private void DrawLongHen()
    {
        var crawl = EaseInOut(Math.Min(1, _done * 1.5f));
        var head = _layer.OnSelf ? _center + new Vector2(200 * crawl - 60, -120) : _from.Lerp(_to, crawl);
        var back = _to.X > _from.X ? -1 : 1;
        var body = Enumerable.Range(0, 26)
            .Select(i => head + new Vector2(back * i * 22, 34 * Mathf.Sin(i * 0.6f - _done * 22) * Math.Min(1, i * 0.2f))).ToArray();
        DrawPolyline(body, new Color(_color, _seen), 52, true);
        DrawPolyline([.. body.Where((_, i) => i % 3 == 0)], new Color(_color.Darkened(0.3f), 0.6f * _seen), 12, true);
        DrawCircle(head, 42, new Color(_color.Lightened(0.1f), _seen));
        for (var i = 0; i < 3; i++)
        {
            DrawCircle(head + new Vector2((i - 1) * 22, -44 - (i % 2 * 10)), 15, new Color("d03c38", _seen));
        }

        DrawColoredPolygon(
            [head + new Vector2(-back * 36, -12), head + new Vector2(-back * 80, 4), head + new Vector2(-back * 36, 18)], new Color("e0ac48", _seen));
        DrawCircle(head + new Vector2(-back * 16, -12), 8, new Color(Kit.Ink, _seen));
    }

    /// <summary>Чёрный кот идёт на задних лапах мимо и что-то уносит.</summary>
    private void DrawCat()
    {
        var walk = EaseInOut(_done);
        var step = Mathf.Sin(_done * 34);
        var place = _from.Lerp(_to, Math.Min(1, walk * 1.25f)) + new Vector2(0, 70 - 14 * Mathf.Abs(step));
        var ahead = _to.X > _from.X ? 1 : -1;
        var fur = new Color(_color, _seen);
        DrawPolyline(
            [.. Enumerable.Range(0, 9).Select(i => place + new Vector2(-ahead * (90 + i * 16), 60 - i * 26 + 18 * Mathf.Sin(_done * 12 + i * 0.7f)))], fur, 26, true);
        foreach (var side in new[] { -1, 1 })
        {
            DrawLine(place + new Vector2(side * 40, 100), place + new Vector2(side * 46 + side * step * 22, 210), fur, 40, true);
            DrawColoredPolygon(
                [place + new Vector2(side * 14, -170), place + new Vector2(side * 66, -246), place + new Vector2(side * 78, -140)], fur);
        }

        DrawSetTransform(place, 0, new Vector2(1, 1.25f));
        DrawCircle(Vector2.Zero, 108, fur);
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        DrawCircle(place + new Vector2(0, -130), 82, fur);
        foreach (var side in new[] { -1, 1 })
        {
            DrawCircle(place + new Vector2(side * 32 + ahead * 8, -140), 15, new Color("ecc046", _seen));
            DrawCircle(place + new Vector2(side * 32 + ahead * 12, -140), 7, new Color(Kit.Ink, _seen));
            for (var i = -1; i <= 1; i++)
            {
                DrawLine(place + new Vector2(side * 30, -108 + i * 6), place + new Vector2(side * 128, -116 + i * 24), new Color(Kit.Paper, _seen), 4, true);
            }
        }

        var paw = place + new Vector2(ahead * 130, -30 + 10 * step);
        DrawLine(place + new Vector2(ahead * 60, -20), paw, fur, 40, true);
        DrawCircle(paw + new Vector2(ahead * 14, -26), 20, new Color(Kit.Gold, _seen));
    }

    /// <summary>Окно распахивается в ночь, и щётка уносит всадника за край.</summary>
    private void DrawBroom()
    {
        var open = EaseOut(Math.Min(1, _done * 2.4f));
        var frame = new Rect2(_center + new Vector2(-150, -260), new Vector2(300, 420));
        DrawRect(frame, new Color("1c2450", 0.9f * _seen));
        DrawCircle(_center + new Vector2(60, -170), 46, new Color("f8f2d8", _seen));
        foreach (var side in new[] { -1, 1 })
        {
            var hinge = _center + new Vector2(side * 150, 0);
            var edge = hinge - new Vector2(side * 150 * Mathf.Cos(open * 2.2f), 0);
            Vector2[] sash =
            [
                hinge + new Vector2(0, -260), edge + new Vector2(0, -260 - 40 * open), edge + new Vector2(0, 160 + 40 * open), hinge + new Vector2(0, 160),
            ];
            DrawPolyline([.. sash, sash[0]], new Color(_color, _seen), 15, true);
        }

        var fly = Math.Clamp(_done * 1.6f - 0.35f, 0, 1);
        var place = _center + new Vector2(-40 + 1100 * fly * fly, 60 - 460 * fly);
        DrawSetTransform(place, -0.4f, Vector2.One);
        DrawLine(new Vector2(-120, 0), new Vector2(120, 0), new Color("a87c50", _seen), 13, true);
        for (var i = -3; i <= 3; i++)
        {
            DrawLine(new Vector2(-112, 0), new Vector2(-190, i * 13), new Color("dcb878", _seen), 7, true);
        }

        DrawColoredPolygon([new(-34, 0), new(-14, -84), new(26, -84), new(34, 0)], new Color(Kit.Ink, _seen));
        DrawCircle(new Vector2(12, -108), 25, new Color(_color, _seen));
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Лунная дорога ложится от горизонта, и по ней уходят двое с собакой.</summary>
    private void DrawMoonRoad()
    {
        var foot = Kit.Screen.Y;
        var sky = new Vector2(_center.X, 170);
        var unroll = EaseOut(Math.Min(1, _done * 1.8f));
        DrawCircle(sky, 120, new Color(_color, _seen));
        DrawColoredPolygon(
            [
                sky + new Vector2(-20, 110), sky + new Vector2(20, 110),
                new(_center.X + 20 + 330 * unroll, 280 + (foot - 280) * unroll), new(_center.X - 20 - 330 * unroll, 280 + (foot - 280) * unroll),
            ],
            new Color(_color, 0.6f * _seen));
        var away = Mathf.Lerp(1, 0.35f, _done);
        var place = new Vector2(_center.X, Mathf.Lerp(780, 380, _done));
        foreach (var side in new[] { -1, 1 })
        {
            var man = place + new Vector2(side * 62 * away, 0);
            DrawColoredPolygon(
                [man + new Vector2(-44, 0) * away, man + new Vector2(-26, -160) * away, man + new Vector2(26, -160) * away, man + new Vector2(44, 0) * away],
                new Color(side < 0 ? "a04058" : "4c548c", _seen));
            DrawCircle(man + new Vector2(0, -186) * away, 28 * away, new Color("dcb89c", _seen));
        }

        var dog = place + new Vector2(170 * away, 0);
        DrawLine(dog + new Vector2(-34, -34) * away, dog + new Vector2(34, -34) * away, new Color(Kit.Ink, _seen), 34 * away, true);
        DrawCircle(dog + new Vector2(52, -58) * away, 21 * away, new Color(Kit.Ink, _seen));
        DrawLine(dog + new Vector2(-46, -44) * away, dog + new Vector2(-76, -84 - 10 * Mathf.Sin(_done * 50)) * away, new Color(Kit.Ink, _seen), 9 * away, true);
    }

    /// <summary>Судейское кресло вырастает за спиной и роняет молоток.</summary>
    private void DrawJudge()
    {
        var rise = 420 * (1 - EaseOut(Math.Min(1, _done * 2)));
        var seat = _center + new Vector2(0, rise);
        DrawColoredPolygon(
            [seat + new Vector2(-190, 420), seat + new Vector2(-190, -230), seat + new Vector2(0, -360), seat + new Vector2(190, -230), seat + new Vector2(190, 420)],
            new Color(_color, _seen));
        DrawPolyline(
            [seat + new Vector2(-190, 420), seat + new Vector2(-190, -230), seat + new Vector2(0, -360), seat + new Vector2(190, -230), seat + new Vector2(190, 420)],
            new Color(Kit.Gold, _seen), 18, true);
        var fall = Math.Clamp(_done * 3 - 1.2f, 0, 1);
        var angle = Mathf.Lerp(-1.3f, 0.3f, fall * fall);
        var grip = _center + new Vector2(-250, -120);
        var head = grip + Vector2.FromAngle(angle) * 220;
        DrawLine(grip, head, new Color("8a5c3c", _seen), 20, true);
        DrawLine(head - Vector2.FromAngle(angle + 1.57f) * 62, head + Vector2.FromAngle(angle + 1.57f) * 62, new Color("b07a4c", _seen), 66, true);
    }

    /// <summary>Номерки из очереди: каждый следующий больше прежнего.</summary>
    private void DrawNumbers()
    {
        for (var i = 0; i < _layer.Count; i++)
        {
            var own = Math.Clamp(_done * 1.6f - i * 0.6f / _layer.Count, 0, 1);
            if (own is <= 0 or >= 1)
            {
                continue;
            }

            var place = Arc(_from, _to, own, -130 + 260 * i / Math.Max(1, _layer.Count - 1));
            DrawCircle(place, 46, new Color(_color, _seen));
            DrawArc(place, 46, 0, Mathf.Tau, 28, new Color(Kit.Ink, _seen), 6, true);
            DrawString(Kit.Bold, place + new Vector2(-46, 15), $"{(i + 1) * 17}", HorizontalAlignment.Center, 92, 42, new Color(Kit.Ink, _seen));
        }
    }

    /// <summary>Буквы осыпаются, как старая кожа.</summary>
    private void DrawLetters()
    {
        const string letters = "ОПЕЧАТКА";
        foreach (var (i, piece) in _pieces.Index())
        {
            var fall = Mathf.PosMod(_done * 1.3f + piece.Phase, 1);
            var place = _center + new Vector2(Mathf.Cos(piece.Angle) * 230, -260 + 560 * fall);
            DrawSetTransform(place, piece.Angle + _done * 5, Vector2.One);
            DrawString(Kit.Bold, new Vector2(-20, 20), letters[i % letters.Length].ToString(), HorizontalAlignment.Center, 40,
                38 + (int)(piece.Size * 34), new Color(_color, _seen * (1 - fall)));
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Примус гудит, раздувается и плюётся огнём.</summary>
    private void DrawPrimus()
    {
        var fly = EaseInOut(Math.Min(1, _done * 1.8f));
        var place = Arc(_from, _to, fly, -200);
        var brass = new Color(_color, _seen);
        DrawSetTransform(place, 0.2f * Mathf.Sin(_done * 30), new Vector2(1, 0.62f));
        DrawCircle(new Vector2(0, 60), 92, brass);
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        for (var i = -1; i <= 1; i++)
        {
            DrawLine(place + new Vector2(i * 74, 40), place + new Vector2(i * 74, -90), brass, 11, true);
            var lick = 130 + 60 * Mathf.Sin(_done * 40 + i * 2);
            DrawColoredPolygon(
                [place + new Vector2(i * 36 - 30, -50), place + new Vector2(i * 36, -50 - lick), place + new Vector2(i * 36 + 30, -50)],
                new Color(i == 0 ? "7ab4f0" : "f0903c", 0.9f * _seen));
        }

        DrawLine(place + new Vector2(-88, -90), place + new Vector2(88, -90), brass, 13, true);
    }

    /// <summary>Люстра качается, а на ней кто-то толстый.</summary>
    private void DrawChandelier()
    {
        var angle = 0.6f * Mathf.Sin(_done * Mathf.Pi * 3);
        var hook = new Vector2(_center.X, -160);
        var place = hook + new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * 560;
        DrawLine(hook, place, new Color(Kit.Gold, _seen), 9, true);
        DrawSetTransform(place, -angle, Vector2.One);
        DrawArc(Vector2.Zero, 210, 0.25f, Mathf.Pi - 0.25f, 30, new Color(_color, _seen), 17, true);
        for (var i = -3; i <= 3; i++)
        {
            var candle = new Vector2(i * 64, 200 - (i * i * 19) - 60);
            DrawLine(candle, candle + new Vector2(0, -46), new Color(Kit.Paper, _seen), 14, true);
            DrawCircle(candle + new Vector2(0, -62), 15 + 4 * Mathf.Sin(_done * 40 + i), new Color("ffc85c", _seen));
        }

        var fur = new Color(Kit.Ink, _seen);
        DrawCircle(new Vector2(0, 20), 84, fur);
        DrawCircle(new Vector2(0, -84), 56, fur);
        foreach (var side in new[] { -1, 1 })
        {
            DrawColoredPolygon([new(side * 10, -120), new(side * 46, -172), new(side * 54, -98)], fur);
            DrawCircle(new Vector2(side * 21, -90), 10, new Color("ecc046", _seen));
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}

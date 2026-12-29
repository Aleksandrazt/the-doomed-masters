using System;
using DoomedMasters.Game.Ui;
using Godot;

namespace DoomedMasters.Game.Battle;

/// <summary>Сундук, кубок, письмо и мельница: слои приёмов из книг Пушкина.</summary>
public partial class ShowLayerView
{
    /// <summary>Крышка сундука поднимается, и изнутри светит золото.</summary>
    private void DrawChest()
    {
        var open = EaseInOut(Math.Clamp(_done * 2.6f - 0.3f, 0, 1));
        var wood = new Color(_color, _seen);
        var iron = new Color(Kit.Ink, _seen);
        DrawColoredPolygon(
            [_center + new Vector2(-120, 20), _center + new Vector2(120, 20), _center + new Vector2(230, -330), _center + new Vector2(-230, -330)],
            new Color(Kit.Gold.Lightened(0.3f), 0.3f * open * _seen));
        foreach (var piece in _pieces)
        {
            var place = _center + new Vector2(Mathf.Cos(piece.Angle) * 118, 18 - 30 * piece.Phase * open);
            DrawCircle(place, 14 + 8 * piece.Size, new Color(Kit.Gold.Darkened(piece.Phase * 0.3f), open * _seen));
        }

        DrawRect(new Rect2(_center + new Vector2(-150, 20), new Vector2(300, 160)), wood);
        foreach (var x in new[] { -150, -14, 122 })
        {
            DrawRect(new Rect2(_center + new Vector2(x, 20), new Vector2(28, 160)), iron);
        }

        DrawSetTransform(_center + new Vector2(-150, 20), -1.1f * open, Vector2.One);
        DrawColoredPolygon([new(0, 0), new(300, 0), new(288, -56), new(230, -84), new(70, -84), new(12, -56)], new Color(_color.Darkened(0.15f), _seen));
        DrawLine(new Vector2(0, -3), new Vector2(300, -3), iron, 8);
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Кубки поднимают все сразу; один стоит — его подают противнику.</summary>
    private void DrawGoblets()
    {
        for (var i = 0; i < _layer.Count; i++)
        {
            var lift = EaseOut(Math.Clamp(_done * 2.4f - i * 0.1f, 0, 1));
            var x = (i - (_layer.Count - 1) / 2f) * 150;
            var place = _center + new Vector2(x, 220 - 260 * lift);
            DrawSetTransform(place, Mathf.Sin(_done * 9 + i) * 0.1f, Vector2.One * (_layer.Count == 1 ? 1.7f : 1));
            DrawColoredPolygon([new(-34, -46), new(34, -46), new(22, 6), new(-22, 6)], new Color(_color, _seen));
            DrawPolyline(
                [new(-42, -70), new(-28, 10), new(-7, 24), new(-7, 76), new(-34, 88), new(34, 88), new(7, 76), new(7, 24), new(28, 10), new(42, -70)],
                new Color(Kit.Gold, _seen), 7, true);
            DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        }
    }

    /// <summary>Птица падает на противника или, если вокруг себя, кружит не спеша.</summary>
    private void DrawBird()
    {
        var way = EaseInOut(Math.Min(1, _done * 1.3f));
        var place = _layer.OnSelf
            ? _center + Vector2.FromAngle(_done * 5) * new Vector2(210, 120) - new Vector2(0, 110)
            : Arc(_from - new Vector2(0, 420), _to - new Vector2(0, 40), way, -120);
        var flap = Mathf.Sin(_done * 26) * 46;
        var color = new Color(_color, _seen);
        DrawSetTransform(place, _layer.OnSelf ? 0 : 0.5f, Vector2.One * (_layer.OnSelf ? 0.8f : 1.5f));
        foreach (var side in new[] { -1, 1 })
        {
            DrawColoredPolygon(
                [new(side * 10, -10), new(side * 90, -58 - flap), new(side * 190, -20 - flap), new(side * 130, 6 - flap * 0.4f), new(side * 60, 22)],
                new Color(side < 0 ? _color : _color.Darkened(0.2f), _seen));
        }

        DrawColoredPolygon([new(-22, -20), new(0, -50), new(22, -20), new(16, 44), new(30, 84), new(-30, 84), new(-16, 44)], color);
        DrawColoredPolygon([new(-8, -44), new(8, -44), new(0, -18)], new Color(Kit.Gold, _seen));
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Стекло встаёт перед лицом, и по нему бежит трещина.</summary>
    private void DrawGlass()
    {
        var shown = EaseOut(Math.Min(1, _done * 2.5f));
        var pane = new Rect2(_center - new Vector2(230, 320), new Vector2(460, 600 * shown));
        DrawRect(pane, new Color(_color, 0.26f * _seen));
        DrawRect(pane, new Color(Kit.Gold.Darkened(0.1f), _seen), false, 18);
        for (var i = 0; i < 3; i++)
        {
            var x = pane.Position.X + 60 + i * 70;
            DrawLine(new(x, pane.Position.Y + 170 * shown), new(x + 120 * shown, pane.Position.Y + 30), new Color(Kit.Paper, 0.5f * _seen), 7);
        }

        var crack = Math.Clamp((_done - 0.5f) * 3, 0, 1);
        if (crack > 0)
        {
            var from = pane.Position + new Vector2(400, 60);
            DrawPolyline(
                [from, from + new Vector2(-60, 90) * crack, from + new Vector2(-30, 170) * crack, from + new Vector2(-150, 260) * crack],
                new Color(Kit.Paper, _seen), 4, true);
        }
    }

    /// <summary>Конверт с печатью улетает вверх: придёт потом.</summary>
    private void DrawEnvelope()
    {
        var place = _center + new Vector2(120 * _done, 60 - 520 * EaseInOut(_done));
        DrawSetTransform(place, Mathf.Sin(_done * 8) * 0.18f, Vector2.One * 1.3f);
        DrawRect(new Rect2(-100, -62, 200, 124), new Color(_color, _seen));
        DrawPolyline([new(-100, -62), new(0, 18), new(100, -62)], new Color(Kit.Ink, 0.55f * _seen), 5, true);
        DrawCircle(new Vector2(0, 14), 20, new Color(Kit.Blood, _seen));
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Гости из сна выскакивают по одному: рога, клюв, колпак.</summary>
    private void DrawDreamers()
    {
        for (var i = 0; i < _layer.Count; i++)
        {
            var done = Math.Clamp(_done * 2.2f - i * 0.45f, 0, 1);
            if (done <= 0)
            {
                continue;
            }

            var place = Arc(_from, _to + new Vector2((i - 1) * 150, (i % 2) * 90), EaseInOut(done), -230);
            DrawSetTransform(place, Mathf.Sin(_done * 20 + i) * 0.2f, Vector2.One * (0.7f + done * 0.6f));
            var dark = new Color(_color.Darkened(i * 0.15f), _seen);
            DrawColoredPolygon([new(-60, -40), new(0, -70), new(60, -40), new(50, 40), new(0, 76), new(-50, 40)], dark);
            switch (i % 3)
            {
                case 0:
                    DrawPolyline([new(-40, -52), new(-86, -92), new(-70, -130)], dark, 15, true);
                    DrawPolyline([new(40, -52), new(86, -92), new(70, -130)], dark, 15, true);
                    break;
                case 1:
                    DrawColoredPolygon([new(-14, 10), new(-120, 34), new(-10, 44)], new Color(Kit.Gold, _seen));
                    break;
                default:
                    DrawColoredPolygon([new(-46, -46), new(30, -160), new(46, -46)], new Color(Kit.Blood, _seen));
                    break;
            }

            DrawCircle(new Vector2(-22, -12), 10, new Color(Kit.Paper, _seen));
            DrawCircle(new Vector2(22, -12), 10, new Color(Kit.Paper, _seen));
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Перо проводит ровную черту по строке.</summary>
    private void DrawQuill()
    {
        var done = EaseInOut(Math.Min(1, _done * 1.5f));
        var start = _center + new Vector2(-260, 60);
        for (var line = -1; line <= 1; line++)
        {
            DrawLine(start + new Vector2(0, line * 70), start + new Vector2(520, line * 70), new Color(Kit.Paper, 0.35f * _seen), 6);
        }

        var tip = start + new Vector2(520 * done, 0);
        DrawLine(start, tip, new Color(Kit.Blood, _seen), 12, true);
        DrawColoredPolygon(
            [tip, tip + new Vector2(38, -70), tip + new Vector2(150, -250), tip + new Vector2(176, -170), tip + new Vector2(70, -56)],
            new Color(_color, _seen));
        DrawLine(tip, tip + new Vector2(150, -226), new Color(Kit.Ink, _seen), 5, true);
    }

    /// <summary>Шапка опускается, и под ней никого.</summary>
    private void DrawHat()
    {
        var down = EaseOut(Math.Min(1, _done * 2));
        var place = _center + new Vector2(0, -520 + 330 * down);
        DrawRect(new Rect2(_center.X - 250, place.Y + 20, 500, 640 * down), new Color(Kit.Ink, 0.55f * _seen));
        DrawColoredPolygon(
            [place + new Vector2(-130, 30), place + new Vector2(-96, -70), place + new Vector2(-10, -160), place + new Vector2(80, -80), place + new Vector2(130, 30)],
            new Color(_color, _seen));
        DrawRect(new Rect2(place + new Vector2(-146, 14), new Vector2(292, 46)), new Color(Kit.Paper.Darkened(0.2f), _seen));
        foreach (var piece in _pieces)
        {
            DrawShard(
                _center + new Vector2(Mathf.Cos(piece.Angle) * 260, 300 - 560 * ((_done + piece.Phase) % 1)), 14 * piece.Size, piece.Angle, _seen);
        }
    }

    /// <summary>Два кувшина льют по очереди: сперва тёмная вода, потом светлая.</summary>
    private void DrawJugs()
    {
        // Один кувшин — это светлый, второй по счёту
        for (var i = 2 - _layer.Count; i < 2; i++)
        {
            var pour = Math.Clamp(_done * 2.4f - i, 0, 1);
            var side = i == 0 ? -1 : 1;
            var water = i == 0 ? new Color("2c3d52") : _color;
            var place = _center + new Vector2(side * 200, -240);
            if (pour > 0)
            {
                DrawColoredPolygon(
                    [place + new Vector2(-side * 60, 24), place + new Vector2(-side * 84, 20), _center + new Vector2(-side * 36, -200 + 480 * pour), _center + new Vector2(side * 16, -200 + 480 * pour)],
                    new Color(water, 0.75f * _seen));
            }

            DrawSetTransform(place, -side * 1.1f * Math.Min(1, pour * 4), Vector2.One);
            DrawColoredPolygon(
                [new(-22, -80), new(22, -80), new(18, -44), new(54, 10), new(36, 76), new(-36, 76), new(-54, 10), new(-18, -44)],
                new Color(new Color("a06a48").Darkened(i == 0 ? 0.35f : 0), _seen));
            DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        }
    }

    /// <summary>Золотая цепь натягивается и рассыпается по звену.</summary>
    private void DrawChain()
    {
        for (var i = 0; i < _layer.Count; i++)
        {
            var part = i / (float)Math.Max(1, _layer.Count - 1);
            var fall = Math.Max(0, _done * 2.4f - 0.7f - Math.Abs(part - 0.5f));
            var place = _center + new Vector2(
                (part - 0.5f) * 760, Mathf.Sin(part * Mathf.Pi) * 90 - 60 + 620 * fall * fall);
            var turn = (i % 2 == 0 ? 0 : 0.9f) + fall * 4 * _pieces[i].Reach;
            DrawSetTransform(place, turn, new Vector2(1.5f, 0.8f));
            DrawArc(Vector2.Zero, 32, 0, Mathf.Tau, 20, new Color(_color, _seen), 11, true);
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Крылья мельницы раскручиваются во весь экран.</summary>
    private void DrawMill()
    {
        var turn = _done * _done * 9;
        var length = 420 * EaseOut(Math.Min(1, _done * 2));
        for (var i = 0; i < 4; i++)
        {
            DrawSetTransform(_center, turn + i * Mathf.Pi / 2, Vector2.One);
            DrawRect(new Rect2(0, -8, length, 16), new Color(_color.Darkened(0.4f), _seen));
            DrawRect(new Rect2(length * 0.2f, 8, length * 0.8f, 84), new Color(_color, 0.85f * _seen));
            for (var slat = 1; slat < 6; slat++)
            {
                DrawLine(new Vector2(length * (0.2f + slat * 0.14f), 8), new Vector2(length * (0.2f + slat * 0.14f), 92), new Color(Kit.Ink, 0.6f * _seen), 4);
            }
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        DrawCircle(_center, 30, new Color(Kit.Ink, _seen));
    }

    /// <summary>Борода разматывается через весь экран.</summary>
    private void DrawBeard()
    {
        const int joints = 26;
        var grown = EaseInOut(Math.Min(1, _done * 1.8f));
        for (var strand = 0; strand < _layer.Count; strand++)
        {
            var points = new Vector2[joints];
            for (var i = 0; i < joints; i++)
            {
                var part = i / (joints - 1f) * grown;
                points[i] = Arc(_from, _to, part, 120)
                    + new Vector2(0, strand * 15 - 40 + Mathf.Sin(part * 12 - _done * 10 + strand * 0.3f) * 34);
            }

            DrawPolyline(points, new Color(strand % 2 == 0 ? _color : _color.Darkened(0.2f), _seen), 12, true);
        }
    }
}

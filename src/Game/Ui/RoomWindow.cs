using System;
using System.Collections.Generic;
using System.Linq;
using DoomedMasters.Core.State;
using Godot;

namespace DoomedMasters.Game.Ui;

/// <summary>
/// Окно в комнате Гончарова: за каждым своя книга. До книги там полдень и кто-то работает.
/// После светлого исхода темнеет, и там отдыхают. После тёмного полдень становится золотым и не проходит.
/// </summary>
public partial class RoomWindow : Control
{
    private static readonly Vector2 View = new(250, 340);
    private static readonly Color Frame = new("e9dcc4");
    private static readonly Color Skin = new("e2bb9c");
    private static readonly Color Night = new("1b2140");
    private static readonly Color Lamp = new("ffcf7a");

    private static readonly Dictionary<string, Action<RoomWindow>> Views = new()
    {
        ["oblomov"] = w => w.DrawKitchen(),
        ["ordinary_story"] = w => w.DrawStreet(),
        ["precipice"] = w => w.DrawGarden(),
        ["frigate"] = w => w.DrawSea(),
    };

    private readonly string _book;
    private readonly QuestOutcome _outcome;

    public RoomWindow(string book, QuestOutcome outcome) => (_book, _outcome) = (book, outcome);

    private static float Now => Time.GetTicksMsec() / 1000f;

    private bool IsRest => _outcome == QuestOutcome.Light;

    private bool IsGolden => _outcome is QuestOutcome.Dark or QuestOutcome.OtherDark;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ClipContents = true;
        Size = View;
        Position -= View / 2;
    }

    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        Views[_book](this);
        if (IsGolden)
        {
            DrawRect(new Rect2(Vector2.Zero, View), new Color("ffc23c", 0.24f + 0.05f * Mathf.Sin(Now)));
            for (var i = 0; i < 9; i++)
            {
                var rise = Mathf.PosMod(Now * 0.06f + i / 9f, 1);
                DrawCircle(new Vector2(28 * i + 14 + Mathf.Sin(Now + i) * 8, View.Y * (1 - rise)), 3, new Color("fff2b8", 0.8f));
            }
        }

        DrawRect(new Rect2(Vector2.Zero, View), Frame, false, 18);
        DrawLine(new Vector2(View.X / 2, 0), new Vector2(View.X / 2, View.Y), Frame, 8);
        DrawLine(new Vector2(0, 112), new Vector2(View.X, 112), Frame, 8);
    }

    private void Fill(Color top, Color bottom) => DrawPolygon(
        [Vector2.Zero, new(View.X, 0), View, new(0, View.Y)], [top, top, bottom, bottom]);

    private void Person(Vector2 foot, float height, Color coat)
    {
        var wide = height * 0.2f;
        DrawColoredPolygon(
            [foot - new Vector2(wide, 0), foot + new Vector2(-wide * 0.6f, -height * 0.76f), foot + new Vector2(wide * 0.6f, -height * 0.76f), foot + new Vector2(wide, 0)], coat);
        DrawCircle(foot - new Vector2(0, height * 0.87f), height * 0.13f, Skin);
    }

    private void Glow(Vector2 place, float radius)
    {
        var breath = 0.9f + 0.1f * Mathf.Sin(Now * 3 + place.X);
        for (var i = 4; i > 0; i--)
        {
            DrawCircle(place, radius * breath * i / 4, new Color(Lamp, 0.13f));
        }

        DrawCircle(place, 7, Lamp.Lightened(0.5f));
    }

    /// <summary>Кухня: пирог и локти с иглой, а вечером кто-то спит под халатом у печи.</summary>
    private void DrawKitchen()
    {
        Fill(IsRest ? new Color("3a2a34") : new Color("f3d9a8"), IsRest ? new Color("20182a") : new Color("d9a870"));
        DrawRect(new Rect2(150, 60, 90, 200), IsRest ? new Color("6a5a60") : new Color("f4eee2"));
        DrawRect(new Rect2(168, 170, 54, 60), IsRest ? new Color("4a2a24") : new Color("5a3426"));
        if (IsRest)
        {
            Glow(new Vector2(195, 206), 90);
            DrawRect(new Rect2(14, 268, 170, 16), new Color("5a4038"));
            var breath = Mathf.Sin(Now * 1.1f) * 5;
            DrawCircle(new Vector2(48, 246), 19, Skin);
            DrawColoredPolygon([new(56, 268), new(74, 232 - breath), new(120, 224 - breath), new(168, 244), new(184, 268)], new Color("9a6a98"));
            return;
        }

        // Локти ходят, лица за косяком не видно
        var stitch = Mathf.Sin(Now * (IsGolden ? 9 : 4));
        var hand = new Vector2(112 + stitch * 22, 176 - stitch * 16);
        DrawColoredPolygon([new(18, 262), new(26, 140), new(76, 128), new(92, 262)], new Color("7c8cae"));
        DrawLine(new Vector2(66, 154), new Vector2(92, 206), Skin, 19, true);
        DrawLine(new Vector2(92, 206), hand, Skin, 16, true);
        DrawLine(hand, hand + new Vector2(24, -13), new Color("fafafa"), 3, true);
        DrawRect(new Rect2(0, 262, View.X, 78), new Color("a87850"));
        DrawColoredPolygon([new(94, 262), new(108, 238), new(206, 238), new(220, 262)], new Color("e0a04c"));
        for (var i = 0; i < 3; i++)
        {
            var rise = Mathf.PosMod(Now * (IsGolden ? 0.5f : 0.25f) + i / 3f, 1);
            DrawCircle(new Vector2(130 + i * 26 + Mathf.Sin(rise * 7) * 7, 234 - rise * 90), 7 + rise * 9, new Color("fffaf0", 0.45f * (1 - rise)));
        }
    }

    /// <summary>Улица: прохожие по часам, а вечером двое у одной лампы.</summary>
    private void DrawStreet()
    {
        Fill(IsRest ? new Color("5a5684") : new Color("a8c8e4"), IsRest ? new Color("2c2a4c") : new Color("e6dcc8"));
        DrawRect(new Rect2(24, 46, 202, 214), IsRest ? new Color("443e60") : new Color("cdb89c"));
        for (var i = 0; i < 6; i++)
        {
            DrawRect(new Rect2(42 + i % 3 * 62, 66 + i / 3 * 96, 42, 62), IsRest ? new Color("2a2644") : new Color("7890a8"));
        }

        DrawRect(new Rect2(0, 260, View.X, 80), IsRest ? new Color("39365a") : new Color("b0a698"));
        if (IsRest)
        {
            DrawRect(new Rect2(66, 150, 118, 92), new Color("f0b862"));
            Glow(new Vector2(125, 176), 74);
            Person(new Vector2(100, 242), 66, new Color("5a5470"));
            Person(new Vector2(150, 242), 62, new Color("8a5a78"));
            return;
        }

        if (IsGolden)
        {
            // Карета отъезжает и никак не отъедет
            var x = Mathf.PosMod(Now * 46, View.X + 220) - 110;
            DrawRect(new Rect2(x - 46, 226, 92, 52), new Color("faf4ea"));
            DrawRect(new Rect2(x - 28, 234, 34, 24), new Color("8aa0b8"));
            foreach (var wheel in new[] { x - 32, x + 32 })
            {
                DrawArc(new Vector2(wheel, 284), 17, 0, Mathf.Tau, 20, new Color("6a4a30"), 5, true);
                DrawLine(new Vector2(wheel, 284), new Vector2(wheel, 284) + Vector2.FromAngle(Now * 3) * 16, new Color("6a4a30"), 4);
            }

            DrawCircle(new Vector2(x + 46, 224), 8, new Color("f0a0b8"));
            return;
        }

        for (var i = 0; i < 4; i++)
        {
            var way = Mathf.PosMod(Now * 34 + i * 84, View.X + 70) - 35;
            Person(new Vector2(i % 2 == 0 ? way : View.X - way, 316 + i * 5), 74, new[] { new Color("3e4256"), new Color("6a5044"), new Color("4c5a50"), new Color("5c4a66") }[i]);
        }
    }

    /// <summary>Сад кончается внезапно. Вечером в старом доме свеча и двое, а в вечном полдне края уже не видно.</summary>
    private void DrawGarden()
    {
        Fill(IsRest ? Night : new Color("b4d8ee"), IsRest ? new Color("38406a") : new Color("eef0d8"));
        var land = IsRest ? new Color("22304a") : new Color("86a860");
        if (IsRest)
        {
            for (var i = 0; i < 12; i++)
            {
                DrawCircle(new Vector2(18 + i * 71 % 214, 24 + i * 37 % 84), 2, new Color(1, 1, 1, 0.5f + 0.4f * Mathf.Sin(Now * 2 + i)));
            }

            DrawRect(new Rect2(0, 270, View.X, 70), land);
            DrawRect(new Rect2(38, 150, 174, 126), new Color("4a3e52"));
            DrawColoredPolygon([new(22, 154), new(125, 92), new(228, 154)], new Color("342c40"));
            DrawRect(new Rect2(82, 176, 86, 78), new Color("e8a850"));
            Glow(new Vector2(125, 200), 66);
            Person(new Vector2(104, 254), 58, new Color("d8d2e0"));
            Person(new Vector2(146, 254), 58, new Color("4a4066"));
            return;
        }

        DrawRect(new Rect2(0, 210, View.X, 130), new Color("7ea4c0"));
        if (IsGolden)
        {
            DrawColoredPolygon([new(0, 170), new(View.X, 262), new(View.X, 340), new(0, 340)], land.Lightened(0.15f));
            for (var i = 0; i < 46; i++)
            {
                var x = i * 53 % 246;
                var place = new Vector2(x + Mathf.Sin(Now * 1.2f + i) * 2, 190 + x * 0.37f + i * 31 % 70);
                DrawCircle(place, 9, new[] { new Color("f08aa8"), new Color("fbe6ee"), new Color("f4c050") }[i % 3]);
                DrawCircle(place, 3, new Color("fff4b0"));
            }

            return;
        }

        DrawColoredPolygon([new(0, 186), new(150, 192), new(158, 236), new(136, 290), new(148, 340), new(0, 340)], land);
        DrawColoredPolygon([new(150, 192), new(158, 236), new(136, 290), new(148, 340), new(186, 340), new(172, 270)], new Color("3a3040"));
        var walk = Mathf.PosMod(Now * 9, 190) - 26;
        if (walk < 142)
        {
            Person(new Vector2(walk, 192), 62, new Color("6a5a70"));
        }
    }

    /// <summary>Море: на палубе кто-то стоит, утром у борта кувшин, а в вечном полдне корабль всё проходит мимо.</summary>
    private void DrawSea()
    {
        Fill(IsRest ? new Color("f2b8a4") : new Color("9ccbe8"), IsRest ? new Color("f8e2c4") : new Color("dcebe6"));
        if (IsRest)
        {
            DrawCircle(new Vector2(125, 192), 40, new Color("ffe6a0"));
        }

        DrawRect(new Rect2(0, 190, View.X, 150), IsRest ? new Color("7a8cb0") : new Color("3f7ea6"));
        for (var i = 0; i < 7; i++)
        {
            var x = Mathf.PosMod(i * 67 + Now * 11, View.X + 40) - 20;
            DrawLine(new Vector2(x - 17, 206 + i * 13), new Vector2(x + 17, 206 + i * 13), new Color(1, 1, 1, 0.35f), 4, true);
        }

        if (IsRest)
        {
            DrawRect(new Rect2(0, 268, View.X, 14), new Color("8a6244"));
            DrawRect(new Rect2(0, 300, View.X, 40), new Color("6e4c38"));
            for (var i = 0; i < 5; i++)
            {
                DrawRect(new Rect2(20 + i * 54, 280, 10, 24), new Color("7a563e"));
            }

            DrawColoredPolygon([new(150, 268), new(142, 236), new(154, 214), new(150, 200), new(180, 200), new(176, 214), new(190, 236), new(182, 268)], new Color("d8dce4"));
            DrawArc(new Vector2(190, 230), 14, -1.2f, 1.6f, 12, new Color("d8dce4"), 6, true);
            return;
        }

        var ship = IsGolden ? Mathf.PosMod(Now * 20, View.X + 190) - 95 : 125 + Mathf.Sin(Now * 0.3f) * 10;
        var deck = new Vector2(ship, 226 + Mathf.Sin(Now * 1.1f) * 4);
        DrawColoredPolygon([deck + new Vector2(-64, -8), deck + new Vector2(70, -12), deck + new Vector2(48, 18), deck + new Vector2(-46, 18)], new Color("3c2c30"));
        foreach (var mast in new[] { -34, 4, 40 })
        {
            DrawLine(deck + new Vector2(mast, -8), deck + new Vector2(mast, -112), new Color("4a3830"), 4);
            for (var i = 0; i < 3; i++)
            {
                var half = 11 + i * 4;
                DrawColoredPolygon(
                    [deck + new Vector2(mast - half, -100 + i * 30), deck + new Vector2(mast + half, -100 + i * 30), deck + new Vector2(mast + half + 5, -76 + i * 30), deck + new Vector2(mast - half + 5, -76 + i * 30)], new Color("f8f2e4"));
            }
        }

        Person(deck + new Vector2(-54, -7), 22, new Color("27304a"));
    }
}

/// <summary>Диван занят: там спит кто-то другой, а Гончаров сидит рядом. Кто именно, решим вместе с финалами.</summary>
public partial class RoomSleeper : Control
{
    public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;

    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        var breath = Mathf.Sin(Time.GetTicksMsec() / 1000f * 1.1f) * 5;
        DrawCircle(new Vector2(-168, -26), 30, new Color("8a7484"));
        Vector2[] blanket = [new(-150, 10), new(-120, -46 - breath), new(-30, -66 - breath), new(90, -50 - breath), new(196, -34), new(214, 10)];
        DrawColoredPolygon(blanket, new Color("6e527c"));
        DrawPolyline(blanket[1..5], new Color("9a7aa6"), 6, true);
        // Сидит на полу, спиной к дивану, и смотрит на калитку
        var seat = new Vector2(140, 100);
        DrawColoredPolygon([seat + new Vector2(-46, 0), seat + new Vector2(-32, -92), seat + new Vector2(26, -96), seat + new Vector2(66, -16), seat + new Vector2(70, 0)], new Color("5a4a48"));
        DrawCircle(seat + new Vector2(-2, -120), 29, new Color("b08e7e"));
        DrawArc(seat + new Vector2(-2, -122), 29, Mathf.Pi, Mathf.Tau, 16, new Color("6a5a54"), 10, true);
    }
}

/// <summary>Сирень разрослась и заслонила калитку. Открыть её всё равно можно.</summary>
public partial class RoomLilac : Control
{
    private static readonly (Vector2 Place, float Size, int Tone)[] Clusters =
        [.. Enumerable.Range(0, 64).Select(i => (new Vector2(-104 + i * 47 % 208, -470 + i * 29 % 270), 15f + i * 7 % 12, i % 4))];

    private static readonly Color[] Tones = [new("a888cc"), new("c4a4e0"), new("dcc4f0"), new("6a9060")];

    public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;

    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        var now = Time.GetTicksMsec() / 1000f;
        foreach (var (place, size, tone) in Clusters)
        {
            DrawCircle(place + new Vector2(Mathf.Sin(now * 0.8f + place.Y) * 3, 0), size, Tones[tone]);
        }
    }
}

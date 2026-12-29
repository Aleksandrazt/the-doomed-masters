using System;
using System.Linq;
using DoomedMasters.Core.State;
using DoomedMasters.Game.Ui;
using Godot;

namespace DoomedMasters.Game.Battle;

/// <summary>Рисует один слой зрелища приёма и исчезает, когда он кончился.</summary>
public partial class ShowLayerView : Control
{
    private readonly ShowLayer _layer;
    private readonly Vector2 _from;
    private readonly Vector2 _to;
    private readonly Vector2 _center;
    private readonly Color _color;
    private readonly Piece[] _pieces;
    private double _time;

    // Насколько слой прошёл, от 0 до 1, и насколько он сейчас заметен
    private float _done;
    private float _seen;

    public ShowLayerView(ShowLayer layer, Vector2 own, Vector2 foe)
    {
        (_layer, _from, _to) = (layer, own, foe);
        _center = layer.OnSelf ? own : foe;
        _color = new Color(layer.Color);
        _time = -layer.Delay;
        _pieces = [.. Enumerable.Range(0, layer.Count).Select(_ => Piece.Random())];
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>Такой слой рисуется за спинами бойцов, чтобы не закрывать лица.</summary>
    public static bool IsBehind(ShowKind kind) =>
        kind is ShowKind.Wash or ShowKind.Rays or ShowKind.Shadow or ShowKind.Gaze or ShowKind.Moon
            or ShowKind.Oak or ShowKind.Sky or ShowKind.Door
            or ShowKind.Blaze or ShowKind.Wings or ShowKind.Ally or ShowKind.Boat
            or ShowKind.Edge or ShowKind.Masks or ShowKind.LongShadow
            or ShowKind.Chairs or ShowKind.Train or ShowKind.Abacus or ShowKind.Dial
            or ShowKind.Sisters or ShowKind.Orchard or ShowKind.Mill or ShowKind.Hat
            or ShowKind.Suns or ShowKind.BrokenWings or ShowKind.Crag or ShowKind.Gale
            or ShowKind.Stove or ShowKind.Divan or ShowKind.Abyss or ShowKind.Wave or ShowKind.Sunrise or ShowKind.Cradle
            or ShowKind.Judge or ShowKind.Reflection;

    public override void _Process(double delta)
    {
        _time += delta;
        if (_time > _layer.Seconds)
        {
            QueueFree();
            return;
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_time < 0)
        {
            return;
        }

        _done = (float)(_time / _layer.Seconds);
        _seen = Math.Min(1, _done * 6) * Math.Min(1, (1 - _done) * 3);
        switch (_layer.Kind)
        {
            case ShowKind.Slash:
                DrawSlashes();
                break;
            case ShowKind.Shards:
                DrawShards();
                break;
            case ShowKind.Rise:
                DrawDrift(-560);
                break;
            case ShowKind.Fall:
                DrawDrift(420);
                break;
            case ShowKind.Ring:
                DrawRings(Mathf.Lerp(120, 380, EaseOut(_done)));
                break;
            case ShowKind.Snare:
                DrawRings(Mathf.Lerp(460, 150, EaseOut(_done)));
                break;
            case ShowKind.Rays:
                DrawRays();
                break;
            case ShowKind.Web:
                DrawWeb();
                break;
            case ShowKind.Flames:
                DrawFlames();
                break;
            case ShowKind.Swarm:
                DrawSwarm();
                break;
            case ShowKind.Crosses:
                DrawCross(Arc(_from, _to, EaseInOut(_done), -170));
                DrawCross(Arc(_to, _from, EaseInOut(_done), 170));
                break;
            case ShowKind.Ticket:
                DrawTicket();
                break;
            case ShowKind.Shadow:
                DrawShadows();
                break;
            case ShowKind.Hands:
                DrawHands();
                break;
            case ShowKind.Stone:
                DrawStone();
                break;
            case ShowKind.Gaze:
                DrawGaze();
                break;
            case ShowKind.Moon:
                DrawMoon();
                break;
            case ShowKind.Nose:
                DrawNose();
                break;
            case ShowKind.Coat:
                DrawCoats();
                break;
            case ShowKind.Papers:
                DrawPapers();
                break;
            case ShowKind.Horses:
                DrawHorses();
                break;
            case ShowKind.Frame:
                DrawFrame();
                break;
            case ShowKind.Toy:
                DrawToy();
                break;
            case ShowKind.Grass:
                DrawGrass();
                break;
            case ShowKind.Candle:
                DrawCandle();
                break;
            case ShowKind.Blank:
                DrawBlank();
                break;
            case ShowKind.Smoke:
                DrawSmoke();
                break;
            case ShowKind.Oak:
                DrawOak();
                break;
            case ShowKind.Drops:
                DrawDrops();
                break;
            case ShowKind.Sky:
                DrawSky();
                break;
            case ShowKind.Sleigh:
                DrawSleigh();
                break;
            case ShowKind.Steps:
                DrawSteps();
                break;
            case ShowKind.Screen:
                DrawScreen();
                break;
            case ShowKind.Shoulders:
                DrawShoulders();
                break;
            case ShowKind.Door:
                DrawDoor();
                break;
            case ShowKind.Whisper:
                DrawWhisper();
                break;
            case ShowKind.Heart:
                DrawHeart();
                break;
            case ShowKind.Blaze:
                DrawBlaze();
                break;
            case ShowKind.Stairs:
                DrawStairs();
                break;
            case ShowKind.Notes:
                DrawNotes();
                break;
            case ShowKind.Oar:
                DrawOar();
                break;
            case ShowKind.Coins:
                DrawCoins();
                break;
            case ShowKind.Ally:
                DrawAlly();
                break;
            case ShowKind.Boat:
                DrawBoat();
                break;
            case ShowKind.Snake:
                DrawSnake();
                break;
            case ShowKind.Wings:
                DrawWings();
                break;
            case ShowKind.Grins:
                DrawGrins();
                break;
            case ShowKind.Hush:
                DrawHush();
                break;
            case ShowKind.Edge:
                DrawEdge();
                break;
            case ShowKind.Masks:
                DrawMasks();
                break;
            case ShowKind.Double:
                DrawDouble();
                break;
            case ShowKind.Bars:
                DrawBars();
                break;
            case ShowKind.Scrawl:
                DrawScrawl();
                break;
            case ShowKind.LongShadow:
                DrawLongShadow();
                break;
            case ShowKind.Butterfly:
                DrawButterfly();
                break;
            case ShowKind.Box:
                DrawBox();
                break;
            case ShowKind.Coffin:
                DrawCoffin();
                break;
            case ShowKind.Gull:
                DrawGull();
                break;
            case ShowKind.Wardrobe:
                DrawWardrobe();
                break;
            case ShowKind.Curtain:
                DrawCurtain();
                break;
            case ShowKind.Chairs:
                DrawChairs();
                break;
            case ShowKind.Cordial:
                DrawCordial();
                break;
            case ShowKind.Gun:
                DrawGun();
                break;
            case ShowKind.Train:
                DrawTrain();
                break;
            case ShowKind.Abacus:
                DrawAbacus();
                break;
            case ShowKind.Steam:
                DrawSteam();
                break;
            case ShowKind.Dial:
                DrawDial();
                break;
            case ShowKind.Sisters:
                DrawSisters();
                break;
            case ShowKind.Blossoms:
                DrawBlossoms();
                break;
            case ShowKind.Keyring:
                DrawKeyring();
                break;
            case ShowKind.Boards:
                DrawBoards();
                break;
            case ShowKind.Orchard:
                DrawOrchard();
                break;
            case ShowKind.Muzzle:
                DrawMuzzle();
                break;
            case ShowKind.Fork:
                DrawFork();
                break;
            case ShowKind.Chest:
                DrawChest();
                break;
            case ShowKind.Goblets:
                DrawGoblets();
                break;
            case ShowKind.Bird:
                DrawBird();
                break;
            case ShowKind.Glass:
                DrawGlass();
                break;
            case ShowKind.Envelope:
                DrawEnvelope();
                break;
            case ShowKind.Dreamers:
                DrawDreamers();
                break;
            case ShowKind.Quill:
                DrawQuill();
                break;
            case ShowKind.Hat:
                DrawHat();
                break;
            case ShowKind.Jugs:
                DrawJugs();
                break;
            case ShowKind.Chain:
                DrawChain();
                break;
            case ShowKind.Mill:
                DrawMill();
                break;
            case ShowKind.Beard:
                DrawBeard();
                break;
            case ShowKind.Lightning:
                DrawLightning();
                break;
            case ShowKind.Leopard:
                DrawLeopard();
                break;
            case ShowKind.Hearth:
                DrawHearth();
                break;
            case ShowKind.Suns:
                DrawSuns();
                break;
            case ShowKind.Pistol:
                DrawPistol();
                break;
            case ShowKind.Cards:
                DrawCards();
                break;
            case ShowKind.Journal:
                DrawJournal();
                break;
            case ShowKind.BrokenWings:
                DrawBrokenWings();
                break;
            case ShowKind.Gale:
                DrawGale();
                break;
            case ShowKind.Footprints:
                DrawFootprints();
                break;
            case ShowKind.Feathers:
                DrawFeathers();
                break;
            case ShowKind.Crag:
                DrawCrag();
                break;
            case ShowKind.OakLeaves:
                DrawOakLeaves();
                break;
            case ShowKind.Sail:
                DrawSail();
                break;
            case ShowKind.Robe:
                DrawRobe();
                break;
            case ShowKind.Calendar:
                DrawCalendar();
                break;
            case ShowKind.Stove:
                DrawStove();
                break;
            case ShowKind.Divan:
                DrawDivan();
                break;
            case ShowKind.Schedule:
                DrawSchedule();
                break;
            case ShowKind.Abyss:
                DrawAbyss();
                break;
            case ShowKind.Scales:
                DrawScales();
                break;
            case ShowKind.Wave:
                DrawWave();
                break;
            case ShowKind.Sunrise:
                DrawSunrise();
                break;
            case ShowKind.Cradle:
                DrawCradle();
                break;
            case ShowKind.Sleeve:
                DrawSleeve();
                break;
            case ShowKind.Needle:
                DrawNeedle();
                break;
            case ShowKind.Lilac:
                DrawLilac();
                break;
            case ShowKind.Chart:
                DrawChart();
                break;
            case ShowKind.Throat:
                DrawThroat();
                break;
            case ShowKind.Towel:
                DrawTowel();
                break;
            case ShowKind.Reflection:
                DrawReflection();
                break;
            case ShowKind.Tile:
                DrawTile();
                break;
            case ShowKind.Rope:
                DrawRope();
                break;
            case ShowKind.Crate:
                DrawCrate();
                break;
            case ShowKind.Beam:
                DrawBeam();
                break;
            case ShowKind.Signature:
                DrawSignature();
                break;
            case ShowKind.LongHen:
                DrawLongHen();
                break;
            case ShowKind.Cat:
                DrawCat();
                break;
            case ShowKind.Broom:
                DrawBroom();
                break;
            case ShowKind.MoonRoad:
                DrawMoonRoad();
                break;
            case ShowKind.Judge:
                DrawJudge();
                break;
            case ShowKind.Numbers:
                DrawNumbers();
                break;
            case ShowKind.Letters:
                DrawLetters();
                break;
            case ShowKind.Primus:
                DrawPrimus();
                break;
            case ShowKind.Chandelier:
                DrawChandelier();
                break;
            case ShowKind.Wash:
                DrawRect(new Rect2(Vector2.Zero, Kit.Screen), new Color(_color, 0.62f * _seen));
                break;
        }
    }

    private void DrawSlashes()
    {
        for (var i = 0; i < _layer.Count; i++)
        {
            // Удары идут друг за другом крест-накрест
            var done = Math.Clamp(_done * (1 + 0.35f * (_layer.Count - 1)) - 0.35f * i, 0, 1);
            var width = 30 * (1 - done);
            if (done <= 0 || width < 1)
            {
                continue;
            }

            var along = Vector2.FromAngle(i % 2 == 0 ? 0.95f + i * 0.15f : 2.2f);
            var start = _center - along * 340;
            var end = start + along * 680 * EaseOut(Math.Min(1, done * 3));
            var middle = start.Lerp(end, 0.6f);
            var side = along.Orthogonal() * width;
            DrawColoredPolygon([start, middle + side * 2.2f, end, middle - side], new Color(_color, 0.35f));
            DrawColoredPolygon([start, middle + side, end, middle - side * 0.4f], _color);
        }
    }

    private void DrawShards()
    {
        foreach (var piece in _pieces)
        {
            var place = _center + Vector2.FromAngle(piece.Angle) * piece.Reach * 420 * EaseOut(_done)
                + new Vector2(0, 260 * _done * _done);
            DrawShard(place, piece.Size * 40 * (1 - _done * 0.7f), piece.Angle + _done * 5, _seen);
        }
    }

    private void DrawDrift(float height)
    {
        foreach (var piece in _pieces)
        {
            var done = (_done + piece.Phase) % 1;
            var place = _center + new Vector2(
                Mathf.Cos(piece.Angle) * 290 + Mathf.Sin(done * 5 + piece.Angle) * 26,
                height * (done - 0.5f));
            var seen = Mathf.Sin(done * Mathf.Pi) * _seen;
            DrawShard(place, piece.Size * 24, piece.Angle + done * 2, seen);
        }
    }

    /// <summary>Кольца сложены из отдельных граней, как мозаика.</summary>
    private void DrawRings(float radius)
    {
        const int parts = 24;
        for (var ring = 0; ring < _layer.Count; ring++)
        {
            var turn = _done * (ring % 2 == 0 ? 1.4f : -1.4f);
            var far = radius * (1 - ring * 0.22f);
            for (var i = 0; i < parts; i++)
            {
                var angle = Mathf.Tau * i / parts + turn;
                var place = _center + Vector2.FromAngle(angle) * far;
                DrawShard(place, 34, angle + Mathf.Pi / 2, _seen * (i % 3 == 0 ? 1 : 0.65f));
            }
        }
    }

    private void DrawRays()
    {
        for (var i = 0; i < _layer.Count; i++)
        {
            var angle = Mathf.Tau * i / _layer.Count + _done * 0.35f;
            var length = (i % 2 == 0 ? 760 : 520) * EaseOut(Math.Min(1, _done * 2));
            var tip = _center + Vector2.FromAngle(angle) * length;
            var side = Vector2.FromAngle(angle).Orthogonal() * length * 0.09f;
            if (length > 1)
            {
                DrawColoredPolygon([_center, tip + side, tip - side], new Color(_color, 0.24f * _seen));
            }
        }
    }

    private void DrawWeb()
    {
        const int spokes = 12;
        const int turns = 6;
        var color = new Color(_color, 0.8f * _seen);
        var grown = EaseOut(Math.Min(1, _done * 2.2f));
        for (var i = 0; i < spokes; i++)
        {
            DrawLine(_center, Knot(i, grown), color, 3, true);
            for (var turn = 1; turn <= turns; turn++)
            {
                var reach = turn / (float)turns;
                if (reach <= grown)
                {
                    DrawLine(Knot(i, reach), Knot(i + 1, reach), color, 2, true);
                }
            }
        }

        var body = _center + new Vector2(0, Mathf.Lerp(-560, -30, EaseOut(Math.Min(1, _done * 1.8f))));
        DrawLine(new Vector2(body.X, 0), body, color, 2, true);
        var dark = new Color(Kit.Ink, _seen);
        for (var leg = 0; leg < 8; leg++)
        {
            var side = leg < 4 ? -1 : 1;
            var lift = (leg % 4 - 1.5f) * 34;
            var knee = body + new Vector2(side * 78, lift - 40 + Mathf.Sin(_done * 24 + leg) * 7);
            DrawPolyline([body, knee, knee + new Vector2(side * 38, 74)], dark, 8, true);
        }

        DrawCircle(body, 42, dark);
        DrawCircle(body + new Vector2(-13, 10), 6, new Color(Kit.Blood, _seen));
        DrawCircle(body + new Vector2(13, 10), 6, new Color(Kit.Blood, _seen));

        Vector2 Knot(int spoke, float reach) => _center
            + Vector2.FromAngle(Mathf.Tau * spoke / spokes + 0.12f) * 330 * reach;
    }

    private void DrawFlames()
    {
        var grown = EaseOut(Math.Min(1, _done * 2.5f)) * Math.Min(1, (1 - _done) * 4);
        foreach (var (i, piece) in _pieces.Index())
        {
            var x = _center.X + (i / (float)Math.Max(1, _layer.Count - 1) - 0.5f) * 600;
            var flicker = 0.8f + 0.2f * Mathf.Sin(_done * 40 + piece.Angle);
            var height = (300 + 260 * piece.Size) * grown * flicker;
            var sway = Mathf.Sin(_done * 22 + piece.Angle) * 34;
            Tongue(x, 62, height, sway, new Color(_color, 0.75f));
            Tongue(x, 34, height * 0.6f, sway * 0.6f, new Color(Kit.Gold.Lightened(0.35f), 0.85f));
        }

        void Tongue(float x, float width, float height, float sway, Color color)
        {
            var bottom = _center.Y + 300;
            if (height > 2)
            {
                DrawColoredPolygon(
                    [
                        new(x - width * 0.6f, bottom), new(x - width, bottom - height * 0.3f),
                        new(x + sway, bottom - height), new(x + width, bottom - height * 0.3f),
                        new(x + width * 0.6f, bottom),
                    ],
                    color);
            }
        }
    }

    private void DrawSwarm()
    {
        foreach (var piece in _pieces)
        {
            var way = Math.Clamp(_done * 2.2f - piece.Phase * 0.7f, 0, 1);
            var orbit = Vector2.FromAngle(piece.Angle + _done * 9) * new Vector2(230, 170) * piece.Reach;
            var place = Arc(_from, _to, EaseInOut(way), -260 * (piece.Reach - 0.6f)) + orbit * way;
            DrawImp(place, 9 + 13 * piece.Size, piece.Angle);
        }
    }

    /// <summary>Бесёнок: тёмный осколок с рожками, лапками и двумя глазами.</summary>
    private void DrawImp(Vector2 place, float size, float phase)
    {
        var dark = new Color(Kit.Ink, _seen);
        for (var leg = -1; leg <= 1; leg++)
        {
            var step = Mathf.Sin(_done * 60 + phase + leg * 2) * size * 0.4f;
            DrawLine(place, place + new Vector2(leg * size * 0.9f + step, size * 1.7f), dark, 3, true);
        }

        foreach (var side in new[] { -1, 1 })
        {
            Vector2[] horn =
            [
                place + new Vector2(side * size * 0.4f, -size * 0.6f),
                place + new Vector2(side * size * 1.1f, -size * 1.1f),
                place + new Vector2(side * size * 0.8f, -size * 2),
            ];
            DrawPolyline(horn, dark, size * 0.28f, true);
        }

        DrawColoredPolygon(
            [
                place + new Vector2(0, -size * 0.9f), place + new Vector2(size, -size * 0.3f),
                place + new Vector2(size * 0.5f, size), place + new Vector2(-size * 0.5f, size),
                place + new Vector2(-size, -size * 0.3f),
            ],
            dark);
        var eye = new Color(_color, _seen);
        DrawCircle(place + new Vector2(-size * 0.4f, -size * 0.2f), size * 0.24f, eye);
        DrawCircle(place + new Vector2(size * 0.4f, -size * 0.2f), size * 0.24f, eye);
    }

    private void DrawCross(Vector2 place)
    {
        foreach (var (grow, color) in new[] { (12f, _color.Darkened(0.6f)), (0f, _color) })
        {
            var shade = new Color(color, _seen);
            DrawRect(new Rect2(place.X - 11 - grow / 2, place.Y - 74 - grow / 2, 22 + grow, 148 + grow), shade);
            DrawRect(new Rect2(place.X - 46 - grow / 2, place.Y - 38 - grow / 2, 92 + grow, 22 + grow), shade);
        }
    }

    private void DrawTicket()
    {
        const float torn = 0.55f;
        var flight = Math.Min(1, _done / torn);
        var apart = Math.Max(0, (_done - torn) / (1 - torn));
        var place = Arc(_from, _to, EaseInOut(flight), -160);
        foreach (var side in new[] { -1, 1 })
        {
            var shift = new Vector2(side * 130, 220 * apart) * apart;
            DrawSetTransform(place + shift, flight * Mathf.Tau + side * apart * 0.9f, Vector2.One * 1.4f);
            // Край разрыва неровный
            DrawColoredPolygon(
                [
                    new(0, -46), new(side * 88, -46), new(side * 88, 46), new(0, 46),
                    new(side * 9, 22), new(side * -5, 2), new(side * 8, -22),
                ],
                new Color(_color, _seen));
            for (var line = 0; line < 3; line++)
            {
                var y = -22 + line * 20;
                DrawLine(new(side * 20, y), new(side * 72, y), new Color(Kit.Ink, 0.7f * _seen), 4);
            }
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Тени выглядывают из-за плеч: первая ближе к середине экрана, третья над головой.</summary>
    private void DrawShadows()
    {
        var inner = _center.X < Kit.Screen.X / 2 ? 205 : -205;
        Vector2[] places = [new(inner, -40), new(-inner, -20), new(0, -150)];
        var dark = new Color(Kit.Ink, 0.9f * _seen);
        for (var i = 0; i < _layer.Count; i++)
        {
            var risen = new Vector2(0, 170 * (1 - EaseOut(Math.Min(1, _done * 2.5f))));
            var sway = Mathf.Sin(_done * 9 + i * 2) * 0.05f;
            DrawSetTransform(_center + places[i % places.Length] + risen, sway, Vector2.One);
            DrawColoredPolygon(
                [
                    new(-44, -150), new(44, -150), new(66, -96), new(40, -22), new(120, 30),
                    new(160, 480), new(-160, 480), new(-120, 30), new(-40, -22), new(-66, -96),
                ],
                dark);
            foreach (var side in new[] { -1, 1 })
            {
                DrawPolyline(
                    [new(side * 34, -140), new(side * 74, -176), new(side * 84, -226), new(side * 58, -262)],
                    dark, 15, true);
                DrawCircle(new Vector2(side * 25, -92), 8, new Color(_color, _seen));
            }
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    private void DrawHands()
    {
        var reach = Mathf.Sin(Math.Min(1, _done * 1.4f) * Mathf.Pi * 0.5f) * Math.Min(1, (1 - _done) * 4);
        foreach (var (i, piece) in _pieces.Index())
        {
            var angle = Mathf.Tau * i / _layer.Count + piece.Phase * 0.4f;
            var inward = -Vector2.FromAngle(angle);
            var side = inward.Orthogonal();
            var shoulder = _center - inward * 760;
            var palm = shoulder + inward * (560 * reach + 40 * Mathf.Sin(_done * 18 + piece.Angle));
            var color = new Color(_color.Darkened(piece.Phase * 0.4f), 0.95f * Math.Min(1, _done * 6));
            DrawColoredPolygon(
                [shoulder + side * 46, palm + side * 20, palm - side * 20, shoulder - side * 46], color);
            DrawCircle(palm, 30, color);
            for (var finger = -2; finger <= 2; finger++)
            {
                var tip = palm + inward.Rotated(finger * 0.32f) * (finger == -2 ? 54 : 78);
                DrawLine(palm + side * finger * 8, tip, color, 13, true);
            }
        }
    }

    private void DrawStone()
    {
        var apart = 330 * EaseInOut(Math.Clamp((_done - 0.3f) / 0.6f, 0, 1));
        var glow = Math.Min(1, apart / 80) * _seen;
        DrawRect(
            new Rect2(_center.X - apart * 0.5f, _center.Y - 300, apart, 600),
            new Color(Kit.Gold.Lightened(0.5f), 0.3f * glow));
        foreach (var side in new[] { -1, 1 })
        {
            var x = _center.X + side * apart;
            Vector2[] slab =
            [
                new(x, _center.Y - 290), new(x + side * 150, _center.Y - 250),
                new(x + side * 215, _center.Y - 40), new(x + side * 180, _center.Y + 270),
                new(x, _center.Y + 300),
            ];
            DrawColoredPolygon(slab, new Color(side < 0 ? _color : _color.Darkened(0.18f), _seen));
            DrawPolyline([.. slab, slab[0]], new Color(Kit.Ink, _seen), 6, true);
            DrawPolyline(
                [slab[1], new(x + side * 90, _center.Y - 60), new(x + side * 130, _center.Y + 90), slab[3]],
                new Color(Kit.Ink, 0.6f * _seen), 4, true);
        }
    }

    private void DrawShard(Vector2 place, float size, float angle, float seen)
    {
        if (size < 1)
        {
            return;
        }

        var along = Vector2.FromAngle(angle) * size;
        var side = along.Orthogonal() * 0.55f;
        Vector2[] corners = [place + along, place + side, place - along * 0.7f, place - side * 0.8f];
        DrawColoredPolygon(corners, new Color(_color, seen));
        DrawColoredPolygon(
            [corners[0], corners[1], place], new Color(_color.Lightened(0.35f), seen));
    }

    private static Vector2 Arc(Vector2 from, Vector2 to, float done, float lift) =>
        from.Lerp(to, done) + new Vector2(0, lift * Mathf.Sin(done * Mathf.Pi));

    private static float EaseOut(float done) => 1 - (1 - done) * (1 - done) * (1 - done);

    private static float EaseInOut(float done) => done * done * (3 - 2 * done);

    /// <summary>Случайные черты одной части, чтобы осколки и бесы не были одинаковыми.</summary>
    private readonly record struct Piece(float Angle, float Reach, float Size, float Phase)
    {
        public static Piece Random() => new(
            GD.Randf() * Mathf.Tau, 0.35f + GD.Randf() * 0.65f, 0.3f + GD.Randf() * 0.7f, GD.Randf());
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace DoomedMasters.Game.Ui;

/// <summary>
/// Улица реального мира. От каждого писателя на ней есть след: у Гоголя тени, у Лермонтова звёзды.
/// Когда его мир гибнет, след исчезает, а прохожие идут дальше.
/// </summary>
public partial class RealStreet(IReadOnlyCollection<string> lost, string leaving) : Control
{
    private const float Ground = 806;
    private const float Delay = 1.6f;
    private const float Fading = 3.2f;

    private const string GreyCode = """
        shader_type canvas_item;
        uniform float power = 0.0;
        void fragment() {
            COLOR.rgb = mix(COLOR.rgb, vec3(dot(COLOR.rgb, vec3(0.3, 0.59, 0.11))), power);
        }
        """;

    private static readonly Color Cloth = new("15131d");
    private static readonly Color Warm = new(0.96f, 0.72f, 0.36f);

    private readonly ShaderMaterial _grey = new() { Shader = new Shader { Code = GreyCode } };
    private readonly Texture2D _picture = GameFiles.Art("real_street");
    private float _time;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Scale = new Vector2(Backdrop.DriftScale, Backdrop.DriftScale);
        Material = _grey;
        Modulate = Colors.Transparent;
        CreateTween().TweenProperty(this, "modulate", Colors.White, 0.9);
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        _grey.SetShaderParameter("power", (1 - Trace("pushkin")) * 0.92f);
        QueueRedraw();
    }

    /// <summary>Сколько осталось от писателя на этой улице: от единицы до нуля.</summary>
    private float Trace(string author) => !lost.Contains(author) ? 1
        : author != leaving ? 0
        : 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp((_time - Delay) / Fading, 0, 1));

    public override void _Draw()
    {
        // Улица нарисована вместе с людьми, чтобы серело всё разом
        DrawTextureRect(_picture, new Rect2(Vector2.Zero, Kit.Screen), false);
        DrawStars(Trace("lermontov"));
        DrawWindows(Trace("goncharov"));
        DrawDoor(Trace("tolstoy"));
        DrawSign(Trace("bulgakov"));
        DrawLamp(Trace("andreev"));
        DrawFire(Trace("gorky"));
        DrawBench(Trace("chekhov"));
        DrawMeeting(Trace("dostoevsky"));
        DrawPassers();
    }

    private void DrawStars(float seen)
    {
        for (var i = 0; i < 60; i++)
        {
            var place = new Vector2(Mathf.PosMod(i * 0.618f, 1) * 1900 + 10, 20 + Mathf.PosMod(i * 0.377f, 1) * 250);
            var twinkle = 0.65f + 0.35f * Mathf.Sin(_time * 1.3f + i);
            DrawCircle(place, 1.6f + i % 3, new Color(0.96f, 0.93f, 0.8f, seen * twinkle));
        }
    }

    private void DrawWindows(float seen)
    {
        foreach (var (index, x) in new[] { 130, 290, 450, 1420, 1580, 1740 }.Index())
        {
            for (var row = 0; row < 3; row++)
            {
                // Окна гаснут не разом, а одно за другим
                var order = (index * 5 + row * 7) % 18 / 18f;
                var light = Mathf.Clamp((seen - order * 0.6f) / 0.4f, 0, 1);
                var box = new Rect2(x, 336 + row * 140, 74, 88);
                DrawRect(box.Grow(16), new Color(Warm, 0.09f * light));
                DrawRect(box, new Color(Warm, 0.82f * light));
                DrawLine(box.Position + new Vector2(37, 0), box.Position + new Vector2(37, 88), new Color(Cloth, light), 5);
                DrawLine(box.Position + new Vector2(0, 38), box.Position + new Vector2(74, 38), new Color(Cloth, light), 5);
            }
        }
    }

    private void DrawDoor(float seen)
    {
        DrawRect(new Rect2(906, 640, 96, 164), new Color(Warm, 0.9f * seen));
        DrawColoredPolygon(
            [new(906, 804), new(1002, 804), new(1002 + 110 * seen, 868), new(906 - 110 * seen, 868)],
            new Color(Warm, 0.3f * seen + 0.001f));
        // Дверь закрывается
        DrawRect(new Rect2(906, 640, 20 + 76 * (1 - seen), 164), new Color("2c2027"));
    }

    private void DrawSign(float seen)
    {
        const string words = "КНИГИ";
        foreach (var (index, letter) in words.Index())
        {
            // Буквы осыпаются с конца
            var own = Mathf.Clamp(seen * words.Length - index, 0, 1);
            DrawString(Kit.Bold, new Vector2(872 + index * 36, 604 + (1 - own) * 34), letter.ToString(),
                HorizontalAlignment.Left, -1, 42, new Color(Kit.Gold, own));
        }
    }

    private void DrawLamp(float seen)
    {
        DrawLine(new Vector2(1190, Ground), new Vector2(1190, 440), Cloth, 12);
        DrawLine(new Vector2(1190, 446), new Vector2(1146, 430), Cloth, 9);
        var light = seen * (seen is > 0 and < 1 ? 0.6f + 0.4f * Mathf.Sin(_time * 9) : 1);
        for (var ring = 5; ring > 0; ring--)
        {
            DrawCircle(new Vector2(1140, 446), ring * 30, new Color(1, 0.85f, 0.55f, 0.07f * light));
        }

        DrawColoredPolygon([new(1130, 450), new(1150, 450), new(1270, Ground), new(1010, Ground)],
            new Color(1, 0.85f, 0.55f, 0.11f * light + 0.001f));
        DrawCircle(new Vector2(1140, 446), 15, new Color("2a2631").Lerp(new Color(1, 0.94f, 0.76f), light));
    }

    private void DrawFire(float seen)
    {
        const float x = 1310;
        DrawColoredPolygon([new(x - 30, 756), new(x + 30, 756), new(x + 24, Ground), new(x - 24, Ground)], new Color("241a1c"));
        for (var i = 0; i < 3 && seen > 0.02f; i++)
        {
            var size = (62 - i * 17) * seen * (1 + 0.12f * Mathf.Sin(_time * 7 + i * 2));
            DrawColoredPolygon([new(x - size * 0.42f, 758), new(x + Mathf.Sin(_time * 5 + i) * 6, 758 - size * 1.3f), new(x + size * 0.42f, 758)],
                new[] { new Color("ce4a20"), new Color("f69632"), new Color("ffe8a0") }[i]);
        }

        DrawCircle(new Vector2(x, 740), 120, new Color(0.9f, 0.4f, 0.12f, 0.1f * seen));
        DrawPerson(x - 84, Ground, 128, Cloth, 1);
        // Второй грелся рядом, а без огня ему здесь делать нечего
        DrawPerson(x + 88 + (1 - seen) * 90, Ground, 136, Cloth, seen);
    }

    private void DrawBench(float seen)
    {
        DrawRect(new Rect2(300, 756, 210, 12), new Color("3a2c2a"));
        DrawRect(new Rect2(316, 768, 10, 38), new Color("3a2c2a"));
        DrawRect(new Rect2(484, 768, 10, 38), new Color("3a2c2a"));
        DrawPerson(360, 790, 108, new Color("2b2433"), 1);
        DrawPerson(444, 790, 112, Cloth, seen);
        DrawRect(new Rect2(394, 738, 18, 14), new Color(0.9f, 0.88f, 0.82f, seen));
    }

    private void DrawMeeting(float seen)
    {
        var apart = (1 - seen) * 120;
        DrawPerson(690 - apart, Ground, 138, Cloth, 1);
        DrawPerson(770 + apart, Ground, 132, new Color("2b2433"), 1);
        DrawLine(new Vector2(704, 730), new Vector2(756, 734), new Color(Cloth, seen), 9);
    }

    private void DrawPassers()
    {
        for (var i = 0; i < 5; i++)
        {
            var way = Mathf.PosMod(_time * (17 + i * 4) + i * 431, 2100) - 90;
            var x = i % 2 == 0 ? way : Kit.Screen.X - way;
            DrawPerson(x, 850 + i % 3 * 8 + Mathf.Abs(Mathf.Sin(_time * 3 + i)) * 3, 150, i % 2 == 0 ? Cloth : new Color("221f2c"), 1);
        }
    }

    /// <summary>Человек вдали. Тень у него своя, пока есть Гоголь.</summary>
    private void DrawPerson(float x, float y, float height, Color coat, float seen)
    {
        if (seen <= 0.01f)
        {
            return;
        }

        var shadow = Trace("gogol") * seen;
        if (shadow > 0.01f)
        {
            var sway = Mathf.Sin(_time * 1.1f + x * 0.01f) * 14;
            DrawColoredPolygon(
                [new(x - height * 0.18f, y), new(x + height * 0.18f, y), new(x + height * 0.75f + sway, y + height * 0.42f), new(x + height * 0.45f + sway, y + height * 0.42f)],
                new Color(0, 0, 0, 0.5f * shadow));
        }

        DrawColoredPolygon(
            [new(x - height * 0.19f, y), new(x - height * 0.12f, y - height * 0.76f), new(x + height * 0.12f, y - height * 0.76f), new(x + height * 0.19f, y)],
            new Color(coat, seen));
        DrawCircle(new Vector2(x, y - height * 0.87f), height * 0.105f, new Color(0.62f, 0.5f, 0.45f, seen));
    }
}

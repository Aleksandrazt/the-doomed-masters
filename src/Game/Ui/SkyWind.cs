using DoomedMasters.Core.Story;
using Godot;

namespace DoomedMasters.Game.Ui;

/// <summary>
/// Погода, которой правит игрок. В штиль над водой светло и пусто, в ветер летят полосы,
/// в бурю темнеет и бьют молнии. Небо меняется плавно, чтобы было видно, что он сделал.
/// </summary>
public partial class SkyWind : Control
{
    private const int Streaks = 70;
    private const float Speed = 1.4f;
    private const float StrikeEvery = 4.2f;
    private const float StrikeLasts = 0.9f;

    private static readonly Color Dark = new("0c1022");
    private static readonly Color Gust = new("c8d0ec");
    private static readonly Color Bolt = new("dfe4ff");

    private int? _wanted;
    private float _shown;
    private float _time;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        this.At(0, 0, Kit.Screen.X, Kit.Screen.Y);
    }

    /// <summary>Меняет погоду; без ступени погоды в сцене нет.</summary>
    public void Blow(WindRequest? wind)
    {
        if (wind is { } blown && _wanted is { } before && blown.Level != before)
        {
            SoundBank.Play("wind", 0.7f + blown.Level * 0.15f);
        }

        _wanted = wind?.Level;
    }

    public override void _Process(double delta)
    {
        var target = _wanted ?? 0;
        if (_shown == 0 && target == 0)
        {
            return;
        }

        _time += (float)delta;
        _shown = Mathf.MoveToward(_shown, target, (float)delta * Speed);
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_shown <= 0)
        {
            return;
        }

        var part = _shown / WindRequest.Storm;
        DrawRect(new Rect2(Vector2.Zero, Kit.Screen), new Color(Dark, 0.42f * part * part));
        for (var i = 0; i < Streaks * part; i++)
        {
            DrawStreak(i, part);
        }

        if (part > 0.8f)
        {
            DrawBolt();
        }
    }

    private void DrawStreak(int index, float part)
    {
        // Дробь от произведения раскидывает полосы ровно, но без видимого порядка
        var row = Mathf.PosMod(index * 0.618f, 1);
        var own = 0.6f + Mathf.PosMod(index * 0.377f, 1) * 0.8f;
        var length = (120 + 420 * part) * own;
        var x = Mathf.PosMod(index * 311 + _time * (300 + 1500 * part) * own, Kit.Screen.X + length * 2) - length;
        var y = row * Kit.Screen.Y + Mathf.Sin(_time * own + index) * 14;
        var end = new Vector2(x + length, y + length * 0.12f * part);
        DrawLine(new Vector2(x, y), end, new Color(Gust, 0.16f + 0.2f * part), 1.5f + 2 * part, true);
    }

    /// <summary>Молния проступает и гаснет плавно: резкие вспышки опасны.</summary>
    private void DrawBolt()
    {
        var strike = Mathf.FloorToInt(_time / StrikeEvery);
        var done = _time % StrikeEvery / StrikeLasts;
        if (done >= 1)
        {
            return;
        }

        var seen = Mathf.Sin(done * Mathf.Pi);
        var points = new Vector2[8];
        var x = 200 + Mathf.PosMod(strike * 0.618f, 1) * (Kit.Screen.X - 400);
        for (var i = 0; i < points.Length; i++)
        {
            points[i] = new Vector2(x, i * 86);
            x += (Mathf.PosMod((strike + 1) * (i + 3) * 0.733f, 1) - 0.5f) * 170;
        }

        DrawRect(new Rect2(Vector2.Zero, Kit.Screen), new Color(Bolt, 0.07f * seen));
        DrawPolyline(points, new Color(Bolt, 0.25f * seen), 20, true);
        DrawPolyline(points, new Color(Bolt, seen), 6, true);
    }
}

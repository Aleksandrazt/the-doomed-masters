using Godot;

namespace DoomedMasters.Game.Ui;

/// <summary>Огонь на берегу Горького: после светлого исхода у него тесно, после тёмного он выше, а рядом никого.</summary>
public partial class ShoreFire(bool isShared) : Control
{
    private static readonly Color Red = new("d2502a");
    private static readonly Color Orange = new("f49a38");
    private static readonly Color Pale = new("fff0c4");

    // Кто и где сидит у общего огня, и насколько он велик
    private static readonly (float X, float Size)[] People = [(-104, 0.9f), (-62, 0.7f), (66, 0.8f), (108, 1f)];

    public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;

    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        var time = Time.GetTicksMsec() / 1000f;
        var height = isShared ? 78f : 210f;
        var halo = isShared ? Orange : Pale;
        for (var ring = 4; ring > 0; ring--)
        {
            DrawCircle(new Vector2(0, -height * 0.4f), ring * (isShared ? 42 : 50), new Color(halo, 0.07f));
        }

        Tongue(1, Red);
        Tongue(0.66f, Orange);
        Tongue(0.36f, Pale);
        if (!isShared)
        {
            return;
        }

        foreach (var (x, size) in People)
        {
            Sitting(x, size);
        }

        void Tongue(float share, Color color)
        {
            var wide = (isShared ? 34 : 40) * share;
            var tall = height * share * (1 + Mathf.Sin(time * 7 + share * 4) * 0.08f);
            var sway = Mathf.Sin(time * 3.1f + share) * 9;
            DrawColoredPolygon(
                [
                    new(-wide * 0.7f, 0), new(-wide, -tall * 0.32f), new(sway, -tall),
                    new(wide, -tall * 0.36f), new(wide * 0.7f, 0),
                ],
                color);
        }
    }

    /// <summary>Согнутая спина, повёрнутая к огню.</summary>
    private void Sitting(float x, float size)
    {
        var way = Mathf.Sign(x);
        DrawSetTransform(new Vector2(x, 14), 0, new Vector2(way * size, size));
        DrawColoredPolygon(
            [new(-26, 0), new(-20, -30), new(-6, -46), new(16, -42), new(28, -20), new(30, 0)],
            new Color(Kit.Ink, 0.95f));
        DrawCircle(new Vector2(-10, -56), 13, new Color(Kit.Ink, 0.95f));
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}

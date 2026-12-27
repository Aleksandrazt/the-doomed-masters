using Godot;

namespace DoomedMasters.Game.Ui;

/// <summary>Тень на улице Гоголя: после светлого исхода обычная, после тёмного чужая и живая.</summary>
public partial class StreetShadow(bool isOwn) : Control
{
    private static readonly Vector2[] Person =
    [
        new(-34, 0), new(-40, -70), new(-30, -118), new(-13, -126), new(-15, -148), new(-30, -150),
        new(-30, -157), new(-17, -158), new(-15, -190), new(15, -190), new(17, -158), new(30, -157),
        new(30, -150), new(15, -148), new(13, -126), new(30, -118), new(40, -70), new(34, 0),
    ];

    public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;

    public override void _Process(double delta)
    {
        if (!isOwn)
        {
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        if (isOwn)
        {
            DrawSetTransform(Vector2.Zero, 0.12f, Vector2.One);
            DrawColoredPolygon(Person, new Color(Kit.Ink, 0.6f));
            return;
        }

        var time = Time.GetTicksMsec() / 1000f;
        DrawSetTransform(
            Vector2.Zero, Mathf.Sin(time * 1.3f) * 0.12f, new Vector2(1.15f, 1.3f + Mathf.Sin(time * 0.9f) * 0.12f));
        var dark = new Color(Kit.Ink, 0.88f);
        DrawColoredPolygon(Person, dark);
        foreach (var side in new[] { -1, 1 })
        {
            // Руки длиннее человеческих и что-то ищут по земле
            var reach = Mathf.Sin(time * 2.1f + side) * 14;
            DrawPolyline(
                [new(side * 30, -112), new(side * 66, -70 + reach), new(side * 58, 4 + reach * 0.5f)], dark, 10);
            var open = Mathf.Sin(time * 0.7f) > -0.8f ? 4f : 0.8f;
            DrawCircle(new Vector2(side * 6, -140), open, new Color(Kit.Gold, 0.9f));
        }
    }
}

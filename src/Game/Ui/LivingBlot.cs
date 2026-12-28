using Godot;

namespace DoomedMasters.Game.Ui;

/// <summary>
/// Клякса. Ползёт за указателем, как за хозяином, а если он не двигается, садится и моргает.
/// На игру не влияет: только следит и пачкает.
/// </summary>
public partial class LivingBlot : Control
{
    private const float Speed = 150;
    private const int Sand = 1;
    private const int Moustache = 2;

    private static readonly Color Ink = new("1c1a2c");

    private readonly int _look;
    private readonly float _left;
    private readonly float _right;
    private float _step;

    /// <param name="look">Что с ней сделали во вступлении: стирали, посыпали песком или пририсовали усы.</param>
    /// <param name="left">Левый край, докуда она доползает.</param>
    /// <param name="right">Правый край.</param>
    public LivingBlot(int look, float left, float right) => (_look, _left, _right) = (look, left, right);

    public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;

    public override void _Process(double delta)
    {
        var target = Mathf.Clamp(GetViewport().GetMousePosition().X, _left, _right);
        var before = Position.X;
        // Держится чуть поодаль, вплотную не подходит
        if (Mathf.Abs(target - before) > 70)
        {
            Position = new Vector2(Mathf.MoveToward(before, target, Speed * (float)delta), Position.Y);
        }

        _step += Mathf.Abs(Position.X - before);
        QueueRedraw();
    }

    public override void _Draw()
    {
        var now = Time.GetTicksMsec() / 1000f;
        var hop = Mathf.Abs(Mathf.Sin(_step * 0.07f));
        var breath = Mathf.Sin(now * 2) * 0.04f;
        DrawSetTransform(new Vector2(0, -hop * 9), 0, new Vector2(1.1f - hop * 0.15f - breath, 0.9f + hop * 0.2f + breath));
        DrawCircle(new Vector2(0, -20), 24, Ink);
        DrawCircle(new Vector2(-20, -10), 13, Ink);
        DrawCircle(new Vector2(20, -9), 12, Ink);
        DrawCircle(new Vector2(12, -40), 10, Ink);
        DrawCircle(new Vector2(-12, -38), 8, Ink);
        if (Mathf.PosMod(now, 4.3f) > 0.16f)
        {
            DrawCircle(new Vector2(-8, -24), 4, Kit.Paper);
            DrawCircle(new Vector2(9, -24), 4, Kit.Paper);
        }

        if (_look == Sand)
        {
            for (var i = 0; i < 9; i++)
            {
                DrawCircle(new Vector2(-18 + i * 4.6f, -14 + i * 7 % 11 - 5), 2, Kit.Gold);
            }
        }
        else if (_look == Moustache)
        {
            DrawPolyline([new(-22, -20), new(-14, -11), new(0, -15), new(14, -11), new(22, -20)], Kit.Paper, 4, true);
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}

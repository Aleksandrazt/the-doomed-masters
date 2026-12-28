using DoomedMasters.Game.Ui;
using Godot;

namespace DoomedMasters.Game.Battle;

/// <summary>Свеча у арены Андреева: с каждым ходом короче, а когда догорит, остаётся дымок.</summary>
public partial class CandleView : Control
{
    private const float Full = 130;

    private readonly int _turns;
    private float _height = Full;
    private int _left;

    public CandleView(int turns) => (_turns, _left) = (turns, turns);

    public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;

    public void Burn(int left) => _left = left;

    public override void _Process(double delta)
    {
        _height = Mathf.MoveToward(_height, 14 + (Full - 14) * _left / _turns, (float)delta * 40);
        QueueRedraw();
    }

    public override void _Draw()
    {
        var time = Time.GetTicksMsec() / 1000f;
        DrawColoredPolygon([new(-46, 0), new(46, 0), new(34, 14), new(-34, 14)], new Color("6a5434"));
        DrawRect(new Rect2(-13, -_height, 26, _height), new Color("d8ccb0"));
        DrawRect(new Rect2(4, -_height, 9, _height), new Color("a89a88"));
        var wick = new Vector2(0, -_height - 8);
        DrawLine(new(0, -_height), wick, Kit.Ink, 3);
        if (_left == 0)
        {
            var sway = Mathf.Sin(time * 1.4f) * 9;
            DrawPolyline(
                [wick, wick + new Vector2(sway, -30), wick + new Vector2(-sway, -62), wick + new Vector2(sway, -96)],
                new Color(Kit.Faded, 0.45f), 4, true);
            return;
        }

        var lean = Mathf.Sin(time * 2.3f) * 4;
        for (var ring = 3; ring > 0; ring--)
        {
            DrawCircle(wick + new Vector2(0, -12), ring * 24, new Color(Kit.Gold, 0.08f));
        }

        DrawColoredPolygon(
            [wick + new Vector2(-9, 0), wick + new Vector2(lean, -38), wick + new Vector2(9, 0), wick + new Vector2(0, 7)],
            new Color("f4c060"));
    }
}

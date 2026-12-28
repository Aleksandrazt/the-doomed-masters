using DoomedMasters.Core.Story;
using Godot;

namespace DoomedMasters.Game.Ui;

/// <summary>
/// Мамины часы в углу экрана. Осколки прошлого ровные и с розой, осколки про «сейчас» кривые,
/// но если их больше, часы идут: отстают, хромают и всё-таки идут.
/// </summary>
public partial class MotherClock : Control
{
    private const float Radius = 84;

    // Один оборот минутной стрелки за столько секунд: так видно, что часы не стоят
    private const float Lap = 24;

    private ClockRequest _clock = new(0, 0);

    public override void _Ready() => (MouseFilter, Visible) = (MouseFilterEnum.Ignore, false);

    public void Show(ClockRequest clock) => (_clock, Visible) = (clock, true);

    public override void _Process(double delta)
    {
        if (Visible)
        {
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        DrawCircle(Vector2.Zero, Radius + 16, new Color(Kit.Ink, 0.75f));
        DrawArc(Vector2.Zero, Radius + 6, 0, Mathf.Tau, 48, Kit.Gold.Darkened(0.2f), 8, true);
        for (var i = 0; i < ClockRequest.Pieces; i++)
        {
            if (i < _clock.Past)
            {
                DrawPiece(i, 0, new Color("f0e8dc"));
                DrawRose(Vector2.FromAngle(Middle(i)) * Radius * 0.58f);
            }
            else if (i < _clock.Past + _clock.Now)
            {
                DrawPiece(i, 0.09f, new Color("b9b2a6"));
            }
        }

        var time = _clock.Runs ? Time.GetTicksMsec() / 1000f : 0;
        // Хромает: сначала помедлит, потом догоняет
        var turn = time / Lap * Mathf.Tau + (_clock.Runs ? Mathf.Sin(time * 2) * 0.05f : 0) - Mathf.Pi / 2;
        DrawLine(Vector2.Zero, Vector2.FromAngle(turn) * 62, Kit.Ink.Lightened(0.1f), 5, true);
        DrawLine(Vector2.Zero, Vector2.FromAngle((turn + Mathf.Pi / 2) / 12 - Mathf.Pi / 2) * 40, Kit.Ink.Lightened(0.1f), 8, true);
        DrawCircle(Vector2.Zero, 6, Kit.Gold);
    }

    private static float Middle(int piece) => -Mathf.Pi / 2 + (piece + 0.5f) * Mathf.Tau / ClockRequest.Pieces;

    private void DrawPiece(int piece, float askew, Color color)
    {
        const int steps = 10;
        var from = -Mathf.Pi / 2 + piece * Mathf.Tau / ClockRequest.Pieces + askew;
        var points = new Vector2[steps + 2];
        points[0] = Vector2.FromAngle(Middle(piece)) * (askew > 0 ? 7 : 1);
        for (var i = 0; i <= steps; i++)
        {
            points[i + 1] = Vector2.FromAngle(from + i * (Mathf.Tau / ClockRequest.Pieces - askew) / steps) * Radius;
        }

        DrawColoredPolygon(points, color);
        DrawPolyline([.. points, points[0]], new Color(Kit.Ink, 0.6f), askew > 0 ? 4 : 1.5f, true);
        for (var hour = 0; hour < 4; hour++)
        {
            var ray = Vector2.FromAngle(from + (hour + 0.2f) * Mathf.Tau / 12);
            DrawLine(ray * 68, ray * 78, Kit.Ink, 4, true);
        }
    }

    private void DrawRose(Vector2 place)
    {
        for (var petal = 0; petal < 5; petal++)
        {
            DrawCircle(place + Vector2.FromAngle(Mathf.Tau * petal / 5) * 8, 7, new Color("d88a94"));
        }

        DrawCircle(place, 6, new Color("b04a58"));
    }
}

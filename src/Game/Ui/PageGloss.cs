using DoomedMasters.Core.Story;
using Godot;

namespace DoomedMasters.Game.Ui;

/// <summary>
/// Чем красивее сказали о чужой беде, тем площе мир: тени светлеют, а по краю проступает белый обрез бумаги.
/// </summary>
public partial class PageGloss : Control
{
    private static readonly Color Page = new("fbf8f0");

    private float _shown;
    private int _level;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        this.At(0, 0, Kit.Screen.X, Kit.Screen.Y);
    }

    public void Show(GlossRequest gloss) => _level = gloss.Level;

    public override void _Process(double delta)
    {
        if (Mathf.IsEqualApprox(_shown, _level))
        {
            return;
        }

        _shown = Mathf.MoveToward(_shown, _level, (float)delta * 1.2f);
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_shown <= 0)
        {
            return;
        }

        var part = _shown / GlossRequest.Flat;
        DrawRect(new Rect2(Vector2.Zero, Kit.Screen), new Color(Page, 0.2f * part));
        var edge = 34 * part;
        DrawRect(new Rect2(0, 0, Kit.Screen.X, edge), Page);
        DrawRect(new Rect2(0, Kit.Screen.Y - edge, Kit.Screen.X, edge), Page);
        DrawRect(new Rect2(0, 0, edge, Kit.Screen.Y), Page);
        DrawRect(new Rect2(Kit.Screen.X - edge, 0, edge, Kit.Screen.Y), Page);
    }
}

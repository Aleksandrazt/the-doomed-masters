using DoomedMasters.Core.Story;
using Godot;

namespace DoomedMasters.Game.Ui;

/// <summary>Портрет того, кого вспоминают: лицо проступает из-под вуали.</summary>
public partial class VeiledPortrait : Control
{
    private TextureRect _face = null!;
    private TextureRect _veil = null!;
    private string _picture = "";
    private Tween? _light;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Modulate = Colors.Transparent;
        _face = Layer();
        _veil = Layer();
    }

    /// <summary>Показывает портрет, а уже показанному приоткрывает лицо.</summary>
    public void Reveal(RecallRequest recall)
    {
        var veil = new Color(Colors.White, 1 - recall.Percent / 100f);
        if (recall.Picture != _picture)
        {
            _picture = recall.Picture;
            _face.Texture = GameFiles.Art(_picture);
            _veil.Texture = GameFiles.Art($"{_picture}_veil");
            _veil.Modulate = veil;
        }

        var light = Restart();
        light.TweenProperty(this, "modulate", Colors.White, 0.6);
        light.TweenProperty(_veil, "modulate", veil, 1.6);
    }

    /// <summary>Убирает портрет: разговор о человеке кончился.</summary>
    public void Dismiss()
    {
        if (_picture.Length > 0)
        {
            _picture = "";
            Restart().TweenProperty(this, "modulate", Colors.Transparent, 0.3);
        }
    }

    private Tween Restart()
    {
        _light?.Kill();
        _light = CreateTween().SetParallel();
        return _light;
    }

    private TextureRect Layer() => new TextureRect
    {
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        MouseFilter = MouseFilterEnum.Ignore,
    }.At(0, 0, Size.X, Size.Y).In(this);
}

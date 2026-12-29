using DoomedMasters.Core.Story;
using Godot;

namespace DoomedMasters.Game.Ui;

/// <summary>Застилает сцену по краям красным, тьмой, инеем или закатом, а то и ставит поверх неё прутья.</summary>
public partial class SceneVeil : Control
{
    // Меняется медленно и никогда не мигает: резкие вспышки красного опасны
    private const float Speed = 0.35f;

    private const string EdgeCode = """
        shader_type canvas_item;
        uniform vec4 tint : source_color = vec4(0.0);
        uniform float power = 0.0;
        void fragment() {
            float far = distance(UV, vec2(0.5, 0.42)) * 1.42;
            float edge = smoothstep(1.02 - power * 0.72, 1.12 - power * 0.12, far);
            COLOR = vec4(tint.rgb, edge * (0.35 + power * 0.6) * step(0.001, power));
        }
        """;

    private readonly ShaderMaterial _edges = new() { Shader = new Shader { Code = EdgeCode } };
    private VeilRequest _wanted = new(VeilKind.None, 0);
    private VeilKind _shown;
    private float _power;

    /// <summary>В тишине не слышно даже того, как печатается текст.</summary>
    public bool IsSilent => _wanted.Kind == VeilKind.Hush;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        new ColorRect { Material = _edges, MouseFilter = MouseFilterEnum.Ignore }
            .At(0, 0, Kit.Screen.X, Kit.Screen.Y).In(this);
    }

    public void Cover(VeilRequest wanted) => _wanted = wanted;

    public override void _Process(double delta)
    {
        // Одно сменяет другое, только когда прежнее сошло совсем
        var target = _wanted.Kind == _shown ? _wanted.Power / (float)VeilRequest.Strongest : 0;
        if (_power == target && _wanted.Kind == _shown)
        {
            return;
        }

        _power = Mathf.MoveToward(_power, target, (float)delta * Speed);
        if (_power == 0)
        {
            _shown = _wanted.Kind;
        }

        _edges.SetShaderParameter("tint", _shown switch
        {
            VeilKind.Laugh => new Color("a01820"),
            VeilKind.Hush => new Color("030207"),
            VeilKind.Frost => new Color("a8c4d8"),
            VeilKind.Dusk => new Color("4a2478"),
            _ => Colors.Transparent,
        });
        _edges.SetShaderParameter("power", _shown == VeilKind.Bars ? 0 : _power);
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_shown != VeilKind.Bars)
        {
            return;
        }

        var all = _power * VeilRequest.Strongest;
        for (var i = 0; i < Mathf.CeilToInt(all); i++)
        {
            // Прутья встают от краёв к середине, последний ещё опускается
            var side = i % 2 == 0 ? -1 : 1;
            var x = Kit.Screen.X / 2 + side * (900 - i / 2 * 250);
            var height = Kit.Screen.Y * Mathf.Min(1, all - i);
            DrawRect(new Rect2(x - 11, 0, 22, height), new Color(Kit.Ink, 0.94f));
            DrawRect(new Rect2(x - 7, 0, 4, height), new Color(Kit.Faded, 0.35f));
        }
    }
}

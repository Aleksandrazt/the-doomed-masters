using System.Collections.Generic;
using Godot;

namespace DoomedMasters.Game.Ui;

/// <summary>Проигрывает звуки и фоновый шум двора.</summary>
public partial class SoundBank : Node
{
    private const int Voices = 6;
    private const float Silence = -40;
    private const double FadeSeconds = 0.8;
    private static SoundBank? _instance;

    private readonly List<AudioStreamPlayer> _voices = [];
    private int _next;
    private AudioStreamPlayer _surroundings = null!;
    private Tween? _change;
    private string _place = "";

    public static bool Muted
    {
        get => AudioServer.IsBusMute(0);
        set => AudioServer.SetBusMute(0, value);
    }

    public static void Play(string name, float pitch = 1)
    {
        if (_instance is not { } bank)
        {
            return;
        }

        var voice = bank._voices[bank._next];
        bank._next = (bank._next + 1) % Voices;
        voice.Stream = GameFiles.Sound(name);
        voice.PitchScale = pitch;
        voice.Play();
    }

    public override void _Ready()
    {
        _instance = this;
        for (var i = 0; i < Voices; i++)
        {
            _voices.Add(new AudioStreamPlayer().In(this));
        }

        _surroundings = new AudioStreamPlayer { Stream = Looped("ambience") }.In(this);
        _surroundings.Play();
    }

    /// <summary>Меняет фоновый шум: у каждого мира он свой. Пустое имя — общий шум титула и карты.</summary>
    public static void Settle(string world)
    {
        if (_instance is not { } bank || bank._place == world)
        {
            return;
        }

        bank._place = world;
        bank._change?.Kill();
        bank._change = bank.CreateTween();
        bank._change.TweenProperty(bank._surroundings, "volume_db", Silence, FadeSeconds);
        bank._change.TweenCallback(Callable.From(() =>
        {
            bank._surroundings.Stream = Looped(world.Length == 0 ? "ambience" : $"ambience_{world}");
            bank._surroundings.Play();
        }));
        bank._change.TweenProperty(bank._surroundings, "volume_db", 0f, FadeSeconds);
    }

    private static AudioStreamWav Looped(string name)
    {
        var sound = GameFiles.Sound(name);
        sound.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
        sound.LoopEnd = Mathf.RoundToInt(sound.GetLength() * sound.MixRate);
        return sound;
    }

    public override void _ExitTree() => _instance = null;
}

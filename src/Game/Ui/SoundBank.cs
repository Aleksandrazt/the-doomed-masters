using System.Collections.Generic;
using Godot;

namespace DoomedMasters.Game.Ui;

/// <summary>Проигрывает звуки и фоновый шум двора.</summary>
public partial class SoundBank : Node
{
    private const int Voices = 6;
    private static SoundBank? _instance;

    private readonly List<AudioStreamPlayer> _voices = [];
    private int _next;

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

        var ambience = GameFiles.Sound("ambience");
        ambience.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
        ambience.LoopEnd = Mathf.RoundToInt(ambience.GetLength() * ambience.MixRate);
        new AudioStreamPlayer { Stream = ambience, Autoplay = true }.In(this);
    }

    public override void _ExitTree() => _instance = null;
}

using System.IO;
using Godot;

namespace DoomedMasters.Game.Ui;

/// <summary>Настройки игрока: звук, текст, пролистывание и окно.</summary>
public static class Settings
{
    private const string Section = "game";
    public const float SlowestText = 25;
    public const float FastestText = 160;

    /// <summary>Во сколько раз текст сцен может быть крупнее обычного.</summary>
    public static readonly float[] TextScales = [1, 1.2f, 1.4f];

    private static float _volume = 0.8f;
    private static bool _fullscreen;

    private static string FilePath => Path.Combine(SaveStore.Folder, "settings.cfg");

    public static float Volume
    {
        get => _volume;
        set
        {
            _volume = Mathf.Clamp(value, 0, 1);
            AudioServer.SetBusVolumeDb(0, Mathf.LinearToDb(Mathf.Max(_volume, 0.0001f)));
        }
    }

    /// <summary>Видел ли игрок вступление: само оно идёт только в первый запуск.</summary>
    public static bool IntroSeen { get; set; }

    /// <summary>Сколько букв появляется за секунду.</summary>
    public static float TextSpeed { get; set; } = 62;

    /// <summary>Во сколько раз крупнее текст в сценах.</summary>
    public static float TextScale { get; set; } = 1;

    /// <summary>Останавливаться ли при пролистывании на реплике, которой игрок ещё не видел.</summary>
    public static bool SkipsSeenOnly { get; set; } = true;

    public static bool Fullscreen
    {
        get => _fullscreen;
        set
        {
            _fullscreen = value;
            DisplayServer.WindowSetMode(value
                ? DisplayServer.WindowMode.Fullscreen
                : DisplayServer.WindowMode.Windowed);
        }
    }

    public static void Load()
    {
        var file = new ConfigFile();
        var isSaved = file.Load(FilePath) == Error.Ok;
        Volume = (float)file.GetValue(Section, "volume", Volume);
        // Файл могли поправить руками, а с нулевой скоростью текст не появился бы вовсе
        TextSpeed = Mathf.Clamp((float)file.GetValue(Section, "text_speed", TextSpeed), SlowestText, FastestText);
        TextScale = Mathf.Clamp((float)file.GetValue(Section, "text_scale", TextScale), TextScales[0], TextScales[^1]);
        SkipsSeenOnly = (bool)file.GetValue(Section, "skip_seen_only", SkipsSeenOnly);
        IntroSeen = (bool)file.GetValue(Section, "intro_seen", false);
        if (isSaved && (bool)file.GetValue(Section, "fullscreen", false))
        {
            Fullscreen = true;
        }
    }

    /// <exception cref="IOException">Файл не записался.</exception>
    public static void Save()
    {
        Directory.CreateDirectory(SaveStore.Folder);
        var file = new ConfigFile();
        file.SetValue(Section, "volume", Volume);
        file.SetValue(Section, "text_speed", TextSpeed);
        file.SetValue(Section, "text_scale", TextScale);
        file.SetValue(Section, "skip_seen_only", SkipsSeenOnly);
        file.SetValue(Section, "fullscreen", Fullscreen);
        file.SetValue(Section, "intro_seen", IntroSeen);
        if (file.Save(FilePath) is not Error.Ok and var error)
        {
            throw new IOException($"settings.cfg: {error}");
        }
    }
}

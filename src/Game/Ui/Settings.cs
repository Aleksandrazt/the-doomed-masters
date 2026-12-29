using System.IO;
using Godot;

namespace DoomedMasters.Game.Ui;

/// <summary>Настройки игрока: громкость, скорость текста и размер окна.</summary>
public static class Settings
{
    private const string Section = "game";
    private static float _volume = 0.8f;
    private static bool _fullscreen;

    private static string FilePath => Path.Combine(SaveStore.Folder, "settings.cfg");

    public static float Volume
    {
        get => _volume;
        set
        {
            _volume = value;
            AudioServer.SetBusVolumeDb(0, Mathf.LinearToDb(Mathf.Max(value, 0.0001f)));
        }
    }

    /// <summary>Видел ли игрок вступление: само оно идёт только в первый запуск.</summary>
    public static bool IntroSeen { get; set; }

    /// <summary>Сколько букв появляется за секунду.</summary>
    public static float TextSpeed { get; set; } = 62;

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
        TextSpeed = (float)file.GetValue(Section, "text_speed", TextSpeed);
        IntroSeen = (bool)file.GetValue(Section, "intro_seen", false);
        if (isSaved && (bool)file.GetValue(Section, "fullscreen", false))
        {
            Fullscreen = true;
        }
    }

    public static void Save()
    {
        Directory.CreateDirectory(SaveStore.Folder);
        var file = new ConfigFile();
        file.SetValue(Section, "volume", Volume);
        file.SetValue(Section, "text_speed", TextSpeed);
        file.SetValue(Section, "fullscreen", Fullscreen);
        file.SetValue(Section, "intro_seen", IntroSeen);
        file.Save(FilePath);
    }
}

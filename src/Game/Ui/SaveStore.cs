using System;
using System.IO;
using DoomedMasters.Core.State;
using Godot;

namespace DoomedMasters.Game.Ui;

/// <summary>Файлы сохранений и настроек в папке пользователя.</summary>
public static class SaveStore
{
    public const int Slots = 3;

    /// <summary>Сюда игра сама пишет прогресс перед разговором, после которого союзник может уйти.</summary>
    public const string BeforeTalk = "before_talk";
    private const string FolderFlag = "--saves";
    private const string GalleryFile = "gallery";

    /// <summary>Проверочный прогон хранит свои файлы отдельно, чтобы не задеть чужое прохождение.</summary>
    public static string Folder { get; } = FindFolder();

    /// <summary>Читает сохранение; null, если его нет.</summary>
    /// <exception cref="InvalidDataException">Файл испорчен.</exception>
    /// <exception cref="IOException">Система не дала прочитать файл.</exception>
    public static SaveData? Read(string slot)
    {
        var path = PathOf(slot);
        try
        {
            return File.Exists(path) ? SaveData.Parse(File.ReadAllText(path)) : null;
        }
        catch (UnauthorizedAccessException error)
        {
            throw new IOException(error.Message, error);
        }
    }

    /// <summary>Испорчен или пропал ли файл так, что вместо него можно взять запасную копию.</summary>
    public static bool CanRescue(string slot)
    {
        try
        {
            // Запись могла сорваться между шагами: основного файла нет, а прошлый цел
            return Read(slot) is null && IsWhole(BackupOf(slot));
        }
        catch (InvalidDataException)
        {
            return !SaveData.IsNewer(File.ReadAllText(PathOf(slot))) && IsWhole(BackupOf(slot));
        }
        catch (IOException)
        {
            return false;
        }
    }

    /// <summary>Ставит запасную копию на место испорченного файла, а его откладывает в сторону.</summary>
    /// <exception cref="IOException">Система не дала переписать файл.</exception>
    public static void Rescue(string slot)
    {
        try
        {
            // Сначала копия: если на диске нет места, испорченный файл останется там, где его ищут
            var fresh = $"{PathOf(slot)}.new";
            File.Copy(BackupOf(slot), fresh, overwrite: true);
            SetAsideBroken(slot, () => Read(slot));
            File.Move(fresh, PathOf(slot));
        }
        catch (UnauthorizedAccessException error)
        {
            throw new IOException(error.Message, error);
        }
    }

    private static bool IsWhole(string path)
    {
        try
        {
            return File.Exists(path) && SaveData.Parse(File.ReadAllText(path)) is not null;
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Записывает сохранение, а прежнее оставляет рядом с пометкой bak.</summary>
    public static void Write(string slot, SaveData save)
    {
        Directory.CreateDirectory(Folder);
        var path = PathOf(slot);
        var fresh = $"{path}.new";
        // Сначала пишем рядом: если игру закроют посреди записи, старый файл уцелеет
        File.WriteAllText(fresh, save.ToJson());
        SetAsideBroken(slot, () => Read(slot));
        if (File.Exists(path))
        {
            File.Replace(fresh, path, BackupOf(slot));
        }
        else
        {
            File.Move(fresh, path);
        }
    }

    /// <summary>Читает виденные финалы; пусто, если их ещё нет.</summary>
    /// <exception cref="InvalidDataException">Файл испорчен.</exception>
    /// <exception cref="IOException">Система не дала прочитать файл.</exception>
    public static Gallery ReadGallery()
    {
        var path = PathOf(GalleryFile);
        try
        {
            return File.Exists(path) ? Gallery.Parse(File.ReadAllText(path)) : new Gallery();
        }
        catch (UnauthorizedAccessException error)
        {
            throw new IOException(error.Message, error);
        }
    }

    /// <summary>Добавляет финал к виденным. Испорченный список откладывает в сторону и начинает новый.</summary>
    /// <exception cref="IOException">Система не дала прочитать или записать файл: прежний список цел.</exception>
    public static void AddEnding(string hero, Ending ending)
    {
        Directory.CreateDirectory(Folder);
        SetAsideBroken(GalleryFile, () => ReadGallery());
        var path = PathOf(GalleryFile);
        File.WriteAllText($"{path}.new", ReadGallery().With(hero, ending).ToJson());
        File.Move($"{path}.new", path, overwrite: true);
    }

    /// <summary>Нечитаемый файл не затираем: вдруг его ещё можно спасти.</summary>
    private static void SetAsideBroken(string slot, Action read)
    {
        try
        {
            read();
        }
        catch (InvalidDataException)
        {
            var path = PathOf(slot);
            File.Move(path, $"{path}.{DateTime.Now:yyyyMMdd-HHmmss}.broken", overwrite: true);
        }
    }

    /// <summary>Где лежит файл с таким именем.</summary>
    public static string PathOf(string slot) => Path.Combine(Folder, $"{slot}.json");

    private static string BackupOf(string slot) => $"{PathOf(slot)}.bak";

    private static string FindFolder()
    {
        var args = OS.GetCmdlineUserArgs();
        var index = Array.IndexOf(args, FolderFlag);
        return index >= 0 ? args[index + 1] : ProjectSettings.GlobalizePath("user://saves");
    }
}

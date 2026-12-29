using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DoomedMasters.Core.Battle;
using DoomedMasters.Core.State;
using DoomedMasters.Core.Story;
using DoomedMasters.Game.Battle;
using DoomedMasters.Game.Story;
using DoomedMasters.Game.Ui;
using DoomedMasters.Game.World;
using Godot;

namespace DoomedMasters.Game;

/// <summary>Переключает экраны, хранит прогресс рута и сохраняет его.</summary>
public partial class Main : Control
{
    private const string Prologue = RouteProgress.Prologue;
    private const string SceneFlag = "--scene";
    private const int MemoryResource = 3;

    private GameData _data = null!;
    private Backdrop _backdrop = null!;
    private Control _screens = null!;
    private Control _menus = null!;
    private Label _notice = null!;
    private RouteProgress _progress = new("");
    private NovelScreen? _novel;
    private GameMenu? _menu;
    private bool _isTitle;

    // Переход к сцене из списка проверяет её и не должен затирать настоящее прохождение
    private bool _isRehearsal;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ProcessMode = ProcessModeEnum.Always;
        new SoundBank().In(this);
        Settings.Load();
        _backdrop = new Backdrop { ProcessMode = ProcessModeEnum.Pausable }.In(this);
        _screens = new Control
        {
            MouseFilter = MouseFilterEnum.Ignore,
            ProcessMode = ProcessModeEnum.Pausable,
        }.In(this);
        _menus = new Control { MouseFilter = MouseFilterEnum.Ignore }.In(this);
        _notice = Kit.Text("", 28, Kit.Gold, Kit.Italic, HorizontalAlignment.Center)
            .At(260, 20, 1400, 120).In(this);
        if (AutoPilot.FromCommandLine() is { } pilot)
        {
            pilot.In(this);
        }

        try
        {
            _data = GameData.Load(GameFiles.ReadData);
        }
        catch (Exception error) when (error is IOException or InvalidDataException)
        {
            // Без данных нет ни меню, ни подписей, остаётся поправить файл и попробовать снова
            SetProcessUnhandledKeyInput(false);
            Open(new ProblemScreen(
                error.Message, "Попробовать снова", () => GetTree().ReloadCurrentScene()));
            return;
        }

        ShowTitle();
        var args = OS.GetCmdlineUserArgs();
        var scene = Array.IndexOf(args, SceneFlag);
        if (scene >= 0)
        {
            Rehearse(_data.Jumps.Single(j => j.Knot == args[scene + 1]));
        }
    }

    public override void _UnhandledKeyInput(InputEvent input)
    {
        if (input is not InputEventKey { Pressed: true, Echo: false } key)
        {
            return;
        }

        switch (key.Keycode)
        {
            case Key.Escape when _menu is not null:
                _menu.Back();
                break;
            case Key.Escape when !_isTitle:
                OpenMenu(MenuPage.Pause);
                break;
            case Key.H when _menu is null && _novel is { Visible: true }:
                OpenMenu(MenuPage.History);
                break;
            case Key.M:
                SoundBank.Muted = !SoundBank.Muted;
                Notify(_data.Text(SoundBank.Muted ? "sound.off" : "sound.on"));
                break;
        }
    }

    private void ShowTitle()
    {
        _novel = null;
        _isTitle = true;
        _backdrop.ShowScene(_data.Authors.First(a => a.Open).Route!.Yard);
        _backdrop.Dim(0.45f);
        var title = Open(new TitleScreen(_data));
        title.Started += StartNew;
        title.Continued += Load;
        title.MenuChosen += page => OpenMenu((MenuPage)page);
        title.Jumped += index => Rehearse(_data.Jumps[index]);
    }

    private AuthorRoute Route => _data.Author(_progress.Hero).Route!;

    private void StartNew(string author)
    {
        _isRehearsal = false;
        _progress = new RouteProgress(author);
        PlayStory(Prologue, Route.Prologue);
    }

    private void Rehearse(SceneJump jump)
    {
        _isRehearsal = true;
        _progress = new RouteProgress(_data.AuthorOf(jump));
        foreach (var skill in jump.Skills)
        {
            _progress.Unlock(skill);
        }

        var quest = jump.Knot == Route.Prologue
            ? Prologue
            : _data.Quests.Single(q => q.Name == jump.Group).Id;
        PlayStory(quest, jump.Knot);
    }

    private void PlayStory(string quest, string knot)
    {
        StoryRunner story;
        try
        {
            story = new StoryRunner(
                GameFiles.ReadData, GameFiles.MainStory, _data.Characters.Select(c => c.Name));
        }
        catch (Exception error) when (error is IOException or InvalidDataException)
        {
            _novel = null;
            Open(new ProblemScreen(
                error.Message, "Вернуться", _isTitle ? ShowTitle : ShowYard));
            return;
        }

        _isTitle = false;
        story.Restore(_progress.Variables);

        var novel = Open(new NovelScreen(_data, story, _backdrop, _progress.Hero));
        _novel = novel;
        story.CheckpointReached += (reached, variables) =>
        {
            _progress.Reach(quest, reached, variables, novel.IsHeroShown);
            AutoSave();
        };
        novel.SkillFound += skill => _progress.Unlock(skill);
        novel.LeftForYard += LeaveToYard;
        // Дальняя дверь не книга: её нельзя пройти, из неё просто возвращаются
        novel.YardReached += quest == Route.FarDoor ? LeaveToYard : () => FinishQuest(quest);
        novel.EndingReached += () => FinishQuest(quest);
        novel.BattleRequested += request => StartStoryBattle(novel, BattleRequest.Parse(request));
        // Сцену из старого сохранения могли убрать, тогда книга начинается сначала
        if (story.Has(knot))
        {
            novel.Play(knot, _progress.CheckpointOf(quest) == knot && _progress.IsHeroShownIn(quest));
        }
        else
        {
            novel.Play(StartOf(quest), false);
        }
    }

    private void FinishQuest(string quest)
    {
        _progress.Finish(quest);
        AutoSave();
        ShowYard();
    }

    private void ShowYard()
    {
        _novel = null;
        _isTitle = false;
        _backdrop.ShowScene(Route.Yard);
        YardScreen.Decorate(_backdrop, _data, _progress);
        _backdrop.Dim(1);
        var yard = Open(new YardScreen(_data, _progress, _backdrop));
        yard.MenuChosen += () => OpenMenu(MenuPage.Pause);
        yard.Entered += Enter;
        yard.FarDoorChosen += OpenFarDoor;
        yard.MemoryChosen += quest => StartMemory(QuestOf(quest));
    }

    private void OpenFarDoor()
    {
        PlayStory(Route.FarDoor, Route.FarDoor);
        // Если сцена идёт в том же месте, следы пройденных книг должны остаться
        if (_backdrop.SceneName == Route.Yard)
        {
            YardScreen.Decorate(_backdrop, _data, _progress);
        }
    }

    private Quest QuestOf(string id) => _data.Quests.Single(q => q.Id == id);

    private string StartOf(string quest) =>
        quest == Prologue ? Route.Prologue
        : quest == Route.FarDoor ? quest
        : QuestOf(quest).Start;

    private void Enter(string quest) =>
        PlayStory(quest, _progress.CheckpointOf(quest) ?? StartOf(quest));

    private void StartStoryBattle(NovelScreen novel, BattleRequest request)
    {
        var enemy = _data.Fighters[request.Enemy].WithEdge(request.Edge);
        StartBattle(enemy, request.Resource, false, result =>
        {
            novel.Visible = true;
            _backdrop.Dim(1);
            novel.Resume(result);
        });
    }

    private void StartMemory(Quest quest)
    {
        _backdrop.ShowScene(quest.Scene);
        // В памяти бьются до конца: выбор об этом человеке уже сделан
        var enemy = _data.Fighters[quest.Enemy!] with { PleadsAt = 0, TalkEndsAt = 0 };
        StartBattle(enemy, MemoryResource, true, _ => ShowYard());
    }

    private void StartBattle(
        FighterProfile enemy, int startResource, bool isMemory, Action<string> finished)
    {
        foreach (var screen in _screens.GetChildren().OfType<Control>())
        {
            screen.Visible = false;
        }

        _backdrop.Dim(0.55f);
        var hero = _data.Fighters[_progress.Hero] with { Skills = [.. _progress.Skills] };
        var duel = new Duel(
            hero, enemy.Facing(_progress.Skills.Count), _data.Skills, new Random(), startResource);
        var battle = new BattleScreen(_data, duel, isMemory).In(_screens);
        battle.Finished += result =>
        {
            battle.QueueFree();
            finished(result);
        };
    }

    private void OpenMenu(MenuPage page)
    {
        GetTree().Paused = true;
        IReadOnlyList<string> history = _novel?.History ?? [];
        var menu = new GameMenu(_data, page, history, canSave: !_isRehearsal,
            canLeaveToYard: _novel is not null && _progress.Current != Prologue,
            hero: _progress.Hero).In(_menus);
        _menu = menu;
        menu.Closed += CloseMenu;
        menu.TitleChosen += () =>
        {
            CloseMenu();
            ShowTitle();
        };
        menu.YardChosen += () =>
        {
            CloseMenu();
            LeaveToYard();
        };
        menu.SaveChosen += slot => menu.Refresh(TrySave(slot) ?? _data.Text("save.done"));
        menu.LoadChosen += Load;
    }

    /// <summary>Книга остаётся на последней отметке, к ней можно вернуться.</summary>
    private void LeaveToYard()
    {
        _progress.LeaveToYard();
        AutoSave();
        ShowYard();
    }

    private void CloseMenu()
    {
        GetTree().Paused = false;
        Kit.Clear(_menus);
        _menu = null;
    }

    private void Load(string slot)
    {
        RouteProgress progress;
        try
        {
            if (SaveStore.Read(slot) is not { } save)
            {
                return;
            }

            progress = RouteProgress.From(save, _data);
        }
        catch (Exception error) when (error is IOException or InvalidDataException)
        {
            Notify(error.Message);
            return;
        }

        CloseMenu();
        _isRehearsal = false;
        _progress = progress;
        if (_progress.CheckpointOf(_progress.Current) is { } knot)
        {
            PlayStory(_progress.Current, knot);
        }
        else
        {
            ShowYard();
        }
    }

    private void AutoSave()
    {
        if (!_isRehearsal && TrySave(Route.AutoSave) is { } trouble)
        {
            Notify(trouble);
        }
    }

    /// <summary>Сохраняет прогресс. Возвращает null или объяснение, почему не вышло.</summary>
    private string? TrySave(string slot)
    {
        try
        {
            SaveStore.Write(slot, _progress.ToSave(DateTime.Now));
            return null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return string.Format(_data.Text("save.failed"), error.Message);
        }
    }

    private void Notify(string text)
    {
        _notice.Text = text;
        _notice.Modulate = Colors.White;
        var fade = CreateTween();
        fade.TweenInterval(2);
        fade.TweenProperty(_notice, "modulate", Colors.Transparent, 0.6);
    }

    private T Open<T>(T screen)
        where T : Control
    {
        Kit.Clear(_screens);
        return screen.In(_screens);
    }
}

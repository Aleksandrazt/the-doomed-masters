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
    private const string MapScene = "night_sky";
    private const string IntroStart = "in_start";
    private const int MemoryResource = 3;

    // Кто смотрит вступление: писателя он ещё не выбрал
    private const string Reader = "reader";
    private const string ReaderSkill = "kind_word";

    private GameData _data = null!;
    private Backdrop _backdrop = null!;
    private Control _screens = null!;
    private Control _menus = null!;
    private Label _notice = null!;
    private RouteProgress _progress = new("");
    private NovelScreen? _novel;
    private StoryShelf _shelf = null!;
    private Tween? _noticeFade;

    // Картинки главного меню остаются в памяти: иначе при каждом выходе в него игра замирала бы на их загрузку
    private Texture2D[] _titleArt = [];

    // С кем сейчас дуэль: уйти из неё значит проиграть
    private string? _duelWith;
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
        SeenLines.Load();
        _backdrop = new Backdrop { ProcessMode = ProcessModeEnum.Pausable }.In(this);
        _screens = new Control
        {
            MouseFilter = MouseFilterEnum.Ignore,
            ProcessMode = ProcessModeEnum.Pausable,
        }.In(this);
        _menus = new Control { MouseFilter = MouseFilterEnum.Ignore }.In(this);
        _notice = Kit.Text("", 28, Kit.Gold, Kit.Italic, HorizontalAlignment.Center)
            .At(260, 20, 1400, 160).In(this);
        new KeyWalk().In(this);
        if (OS.IsDebugBuild() && AutoPilot.FromCommandLine() is { } pilot)
        {
            pilot.In(this);
        }

        try
        {
            _data = GameData.Load(GameFiles.ReadData);
            _shelf = new StoryShelf([.. _data.Characters.Select(c => c.Name)]);
            _titleArt = [GameFiles.Art(TitleScene), .. _data.Authors.Select(a => GameFiles.Art(a.Id))];
        }
        catch (Exception error) when (error is IOException or InvalidDataException)
        {
            // Без данных нет ни меню, ни подписей, остаётся поправить файл и попробовать снова
            SetProcessUnhandledKeyInput(false);
            Open(new ProblemScreen(
                error.Message, "Попробовать снова", () => GetTree().ReloadCurrentScene()));
            return;
        }

        var args = OS.GetCmdlineUserArgs();
        var scene = OS.IsDebugBuild() ? Array.IndexOf(args, SceneFlag) : -1;
        if (scene >= 0)
        {
            Rehearse(_data.Jumps.Single(j => j.Knot == args[scene + 1]));
        }
        else if (Settings.IntroSeen)
        {
            ShowTitle();
        }
        else
        {
            PlayIntro();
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
            case Key.Escape:
                _screens.GetChildren().OfType<TitleScreen>().FirstOrDefault()?.Back();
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

    /// <summary>Рассказывает, что такое Слой, и учит драться. Прогресса здесь ещё нет.</summary>
    private void PlayIntro()
    {
        // Если в текстах ошибка, вернуться можно только к выбору писателя
        (_isTitle, _isRehearsal) = (true, true);
        _progress = new RouteProgress(Reader);
        _progress.Unlock(ReaderSkill);
        if (OpenNovel() is not var (novel, _))
        {
            return;
        }

        novel.BattleRequested += request => StartStoryBattle(novel, BattleRequest.Parse(request));
        novel.EndingReached += ShowTitle;
        novel.Play(IntroStart, false);
    }

    /// <summary>Само вступление больше не начнётся, даже если его не досмотрели.</summary>
    private void RememberIntro()
    {
        if (!Settings.IntroSeen)
        {
            Settings.IntroSeen = true;
            SaveSettings();
        }
    }

    private void SaveSettings()
    {
        if (TryWrite(Settings.Save) is { } trouble)
        {
            Notify(trouble);
        }
    }

    private void ShowTitle()
    {
        RememberIntro();
        _novel = null;
        _isTitle = true;
        SoundBank.Settle("");
        _backdrop.ShowScene(TitleScene);
        _backdrop.Dim(0.45f);
        var title = Open(new TitleScreen(_data, ReadGallery(), OS.IsDebugBuild()));
        title.Started += StartNew;
        title.IntroChosen += PlayIntro;
        title.Continued += Load;
        title.MenuChosen += page => OpenMenu((MenuPage)page);
        title.Jumped += index => Rehearse(_data.Jumps[index]);
        title.MeetingRehearsed += (author, kind) => Rehearse(author, (Rehearsal)kind);
    }

    private string TitleScene => _data.Authors.First(a => a.Open).Route!.Yard;

    private AuthorRoute Route => _data.Author(_progress.Hero).Route!;

    private Travels Travels => _progress.Travels;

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

    private void Rehearse(string author, Rehearsal kind)
    {
        _isRehearsal = true;
        _progress = Rehearsals.Prepare(_data, author, kind);
        ShowMap();
    }

    /// <summary>Открывает экран новеллы; null, если в текстах ошибка и о ней уже сказано.</summary>
    /// <param name="talk">Разговор, который нельзя отложить: он состоялся, когда дошёл до карты.</param>
    private (NovelScreen Novel, StoryRunner Story)? OpenNovel(CrossroadsTalk? talk = null)
    {
        StoryRunner story;
        try
        {
            story = _shelf.Take();
        }
        catch (Exception error) when (error is IOException or InvalidDataException)
        {
            _novel = null;
            Open(new ProblemScreen(
                error.Message, "Вернуться", _isTitle ? ShowTitle : ShowYard));
            return null;
        }

        _isTitle = false;
        story.Restore(_progress.Variables);
        story.Set("guest", _progress.Hero);
        story.Set("beaten", Travels.WasBeatenBy(Travels.Place));
        story.Set("broken", Travels.FateOf(Travels.Place) == Fate.Broken);
        story.Set("allies", Crossroads.Allies(_data, _progress).Count());
        foreach (var author in _data.Authors.Where(a => a.Open))
        {
            story.Set($"fate_{author.Id}", Travels.FateOf(author.Id) switch
            {
                Fate.Ally => "ally",
                Fate.Destroyed => "destroyed",
                _ => "",
            });
        }

        story.Set("lost", _data.Authors.Count(a => Travels.FateOf(a.Id) == Fate.Destroyed));

        var novel = Open(new NovelScreen(_data, story, _backdrop, _progress.Hero, Travels.Place));
        _novel = novel;
        SoundBank.Settle(_progress.Hero == Reader ? "" : Travels.Place);
        novel.Noticed += Notify;
        novel.LeftForYard += LeaveToYard;
        novel.MapReached += () =>
        {
            if (talk is not null)
            {
                Travels.Answer(talk.Id);
            }

            ShowMap();
        };
        return (novel, story);
    }

    private void PlayStory(string quest, string knot)
    {
        if (OpenNovel() is not var (novel, story))
        {
            return;
        }

        if (Travels.IsGuest)
        {
            story.Guest = new GuestVoice(
                _data.Author(_progress.Hero).Name, _data.Guests[_progress.Hero], quest, QuestOf(quest).Light,
                _progress.CheckpointOf(quest) is null,
                _data.Quests.Count(q => q.Author != _progress.Hero && _progress.IsFinished(q.Id)));
        }

        story.CheckpointReached += (reached, variables) =>
        {
            _progress.Reach(quest, reached, variables, novel.IsHeroShown);
            AutoSave();
        };
        novel.SkillFound += skill =>
        {
            if (Travels.IsGuest)
            {
                Travels.Witness(skill);
            }
            else
            {
                _progress.Unlock(skill);
            }
        };
        novel.YardReached += () => FinishQuest(quest);
        novel.EndingReached += () => FinishQuest(quest);
        novel.BattleRequested += request => StartStoryBattle(novel, BattleRequest.Parse(request));
        // Сцену из старого сохранения могли убрать, тогда книга начинается сначала
        if (story.Has(knot))
        {
            novel.Play(knot, _progress.CheckpointOf(quest) == knot && _progress.IsHeroShownIn(quest));
        }
        else
        {
            if (_data.Quests.FirstOrDefault(q => q.Id == quest) is { } book)
            {
                _progress.StartOver(book);
            }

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
        SoundBank.Settle(Travels.Place);
        _backdrop.ShowScene(_data.Author(Travels.Place).Route!.Yard);
        YardScreen.Decorate(_backdrop, _data, _progress);
        // Мир, где победила чужая идея, гаснет
        _backdrop.Dim(Travels.FateOf(Travels.Place) == Fate.Destroyed ? 0.45f : 1);
        var yard = Open(new YardScreen(_data, _progress, _backdrop));
        yard.MenuChosen += () => OpenMenu(MenuPage.Pause);
        yard.Entered += Enter;
        yard.FarDoorChosen += OpenFarDoor;
        yard.AllianceOffered += () => PlayMeeting($"wr_talk_{Travels.Place}");
        yard.Challenged += () => PlayMeeting($"wr_fight_{Travels.Place}");
        yard.MemoryChosen += quest => StartMemory(QuestOf(quest));
    }

    /// <summary>Дорога к другим показывается один раз, потом дверь сразу ведёт на карту.</summary>
    private void OpenFarDoor()
    {
        if (Travels.IsGuest || _data.Authors.Any(a => Travels.HasMet(a.Id)))
        {
            ShowMap();
            return;
        }

        PlayStory(Route.FarDoor, Route.FarDoor);
        // Если сцена идёт в том же месте, следы пройденных книг должны остаться
        if (_backdrop.SceneName == Route.Yard)
        {
            YardScreen.Decorate(_backdrop, _data, _progress);
        }
    }

    /// <summary>Показывает карту, если союзники не требуют разговора и рут ещё не кончается.</summary>
    private void ShowMap()
    {
        _progress.LeaveToYard();
        AutoSave();
        if (Crossroads.NextTalk(_data, _progress) is { } talk)
        {
            Travels.GoHome();
            KeepBeforeTalk(talk);
            PlayMeeting(talk.Knot, talk);
            return;
        }

        _novel = null;
        _isTitle = false;
        _backdrop.ShowScene(MapScene);
        _backdrop.Dim(0.7f);
        var map = Open(new MapScreen(_data, _progress));
        map.MenuChosen += () => OpenMenu(MenuPage.Pause);
        map.WorldChosen += Visit;
    }

    /// <summary>После ссоры союзника не вернуть, поэтому к началу разговора можно возвратиться.</summary>
    private void KeepBeforeTalk(CrossroadsTalk talk)
    {
        if (!_isRehearsal && talk.Ending is null && TrySave(SaveStore.BeforeTalk) is { } trouble)
        {
            Notify(trouble);
        }
    }

    private void Visit(string author)
    {
        Travels.Visit(author);
        AutoSave();
        EnterWorld();
    }

    /// <summary>Незнакомый хозяин сначала встречает гостя, и только потом открываются его книги.</summary>
    private void EnterWorld()
    {
        if (Travels.IsStranger)
        {
            PlayMeeting($"wr_meet_{Travels.Place}");
        }
        else
        {
            ShowYard();
        }
    }

    /// <summary>Сцена с другим писателем. Отметок в ней нет: если уйти, она начнётся сначала.</summary>
    private void PlayMeeting(string knot, CrossroadsTalk? talk = null)
    {
        if (OpenNovel(talk) is not var (novel, _))
        {
            return;
        }

        novel.FateDecided += (fate, author) =>
        {
            Action<string> settle = fate switch
            {
                "ally" => Travels.Unite,
                "destroy" => Travels.Destroy,
                _ => Travels.Part,
            };
            settle(author);
            // До карты ещё идёт сцена: если выйти из неё, решённое не должно пропасть
            AutoSave();
        };
        novel.DuelRequested += author => StartDuel(novel, author);
        novel.YardReached += () =>
        {
            Travels.Meet(Travels.Place);
            LeaveToYard();
        };
        novel.HomeReached += () =>
        {
            Travels.GoHome();
            LeaveToYard();
        };
        novel.EndingReached += () => FinishRoute(talk!.Ending!.Value);
        novel.Play(knot, false);
    }

    private void StartDuel(NovelScreen novel, string author)
    {
        _duelWith = author;
        StartBattle(_data.RivalOf(author, _progress), 0, false, result =>
        {
            _duelWith = null;
            if (result == "lost")
            {
                Travels.LoseTo(author);
                // Дальше ещё идут реплики: если выйти из них, проигрыш не должен забыться
                AutoSave();
            }

            novel.Visible = true;
            _backdrop.Dim(1);
            novel.Resume(result);
        });
    }

    /// <summary>Кто вышел из дуэли через меню, тот проиграл: противник это запомнит, а игрок окажется дома.</summary>
    private void ForfeitDuel()
    {
        if (_duelWith is not { } author)
        {
            return;
        }

        _duelWith = null;
        Travels.LoseTo(author);
        Travels.GoHome();
        _progress.LeaveToYard();
        AutoSave();
    }

    private void FinishRoute(Ending ending)
    {
        Travels.Finish(ending);
        AutoSave();
        if (!_isRehearsal && TryWrite(() => SaveStore.AddEnding(_progress.Hero, ending)) is { } trouble)
        {
            Notify(trouble);
        }

        var gallery = ReadGallery().With(_progress.Hero, ending);

        _novel = null;
        _backdrop.Dim(0.3f);
        var end = Open(new RouteEndScreen(_data, _progress, gallery));
        end.NextChosen += ShowTitle;
        end.StayChosen += ShowYard;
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
        var allies = Crossroads.Allies(_data, _progress).ToArray();
        var data = _data.WithAllies(_progress.Hero, allies);
        var foe = enemy.Facing(_progress.Skills.Count);
        if (allies.Length > 0)
        {
            foe = foe with { Helpers = [.. foe.Helpers, GameData.CallAlly] };
        }

        var duel = new Duel(hero, foe, data.Skills, new Random(), startResource);
        var battle = new BattleScreen(data, duel, isMemory).In(_screens);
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
        var menu = new GameMenu(_data, page, history, canSave: !_isRehearsal && _duelWith is null,
            canLeaveToYard: _novel is not null && _progress.Current != Prologue && _progress.Hero != Reader,
            hero: Travels.Place, isIntro: _progress.Hero == Reader, isDuel: _duelWith is not null).In(_menus);
        _menu = menu;
        menu.Closed += CloseMenu;
        menu.TitleChosen += () =>
        {
            CloseMenu();
            ForfeitDuel();
            ShowTitle();
        };
        menu.YardChosen += () =>
        {
            CloseMenu();
            ForfeitDuel();
            LeaveToYard();
        };
        menu.SaveChosen += slot => menu.Refresh(TrySave(slot) ?? _data.Text("save.done"));
        menu.LoadChosen += Load;
        menu.SettingsChanged += SaveSettings;
    }

    /// <summary>Книга остаётся на последней отметке, к ней можно вернуться.</summary>
    private void LeaveToYard()
    {
        if (Travels.IsStranger)
        {
            // Со знакомства уходят обратно на карту: во двор без него не попасть
            Travels.GoHome();
            ShowMap();
            return;
        }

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
            if (SaveStore.CanRescue(slot))
            {
                SaveStore.Rescue(slot);
            }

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
        RememberIntro();
        _isRehearsal = false;
        _duelWith = null;
        _progress = progress;
        if (_progress.CheckpointOf(_progress.Current) is { } knot)
        {
            PlayStory(_progress.Current, knot);
        }
        else
        {
            EnterWorld();
        }
    }

    private void AutoSave()
    {
        // Список прочитанного не стоит сообщения: без него только пролистывание остановится лишний раз
        TryWrite(SeenLines.Save);
        if (!_isRehearsal && TrySave(Route.AutoSave) is { } trouble)
        {
            Notify(trouble);
        }
    }

    /// <summary>Сохраняет прогресс. Возвращает null или объяснение, почему не вышло.</summary>
    private string? TrySave(string slot) =>
        TryWrite(() => SaveStore.Write(slot, _progress.ToSave(DateTime.Now)));

    private string? TryWrite(Action write)
    {
        try
        {
            write();
            return null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return string.Format(_data.Text("save.failed"), error.Message);
        }
    }

    /// <summary>Испорченный список финалов не мешает играть: считаем, что он пуст.</summary>
    private static Gallery ReadGallery()
    {
        try
        {
            return SaveStore.ReadGallery();
        }
        catch (Exception error) when (error is IOException or InvalidDataException)
        {
            return new Gallery();
        }
    }

    private void Notify(string text) => Notify(text, 2);

    private void Notify(string text, double seconds)
    {
        _notice.Text = text;
        _notice.Modulate = Colors.White;
        // Прежнее сообщение не должно погасить новое по своему сроку
        _noticeFade?.Kill();
        _noticeFade = CreateTween();
        _noticeFade.TweenInterval(seconds);
        _noticeFade.TweenProperty(_notice, "modulate", Colors.Transparent, 0.6);
    }

    private T Open<T>(T screen)
        where T : Control
    {
        Kit.Clear(_screens);
        return screen.In(_screens);
    }
}

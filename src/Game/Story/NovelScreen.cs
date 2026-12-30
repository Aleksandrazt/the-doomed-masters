using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DoomedMasters.Core.State;
using DoomedMasters.Core.Story;
using DoomedMasters.Game.Ui;
using Godot;

namespace DoomedMasters.Game.Story;

/// <summary>Экран новеллы: печатает реплики, показывает портреты и варианты ответа.</summary>
public partial class NovelScreen : Control
{
    private const float PanelLeft = 150;
    private const float PanelWidth = 1620;
    private const float PanelBottom = 1030;
    private const float PanelHeight = 250;
    private const float OptionHeight = 62;
    private const int TextSize = 34;
    private const int OptionSize = 29;

    // В кадре кино под реплику отведена узкая полоса, и крупнее текст туда не войдёт
    private const float CinemaScale = 1.2f;
    private const double AutoPause = 1.1;
    private const double AutoPausePerLetter = 0.035;
    private const float OptionGap = 12;
    private const double SkipPause = 0.07;

    // Столько карточка нового приёма держится, если сцены идут сами
    private const double CardSeconds = 4;

    private readonly GameData _data;
    private readonly StoryRunner _story;
    private readonly Backdrop _backdrop;
    private readonly string _hero;
    private readonly string _world;
    private readonly Dictionary<string, string> _pictures;

    private RisingLetters _letters = null!;
    private CinemaBars _bars = null!;
    private Portrait _own = null!;
    private Portrait _other = null!;
    private VeiledPortrait _recalled = null!;
    private SceneVeil _veil = null!;
    private MotherClock _clock = null!;
    private PageGloss _gloss = null!;
    private SkyWind _wind = null!;
    private ThoughtLine _thought = null!;
    private Label _hint = null!;
    private Label _speaker = null!;
    private Label _text = null!;
    private Label _title = null!;
    private Control _plate = null!;
    private Control _choices = null!;
    private Control _card = null!;
    private double _typed;
    private bool _waiting;
    private double _untilSkip;
    private double _untilAuto;
    private bool _isAuto;
    private bool _isSeen;
    private bool _toldNew;

    // Сколько реплик было сказано к последней отметке: после F5 сцена начнётся с неё
    private int _saidBefore;
    private readonly List<string> _history = [];

    /// <param name="data">Данные игры.</param>
    /// <param name="story">Сцены.</param>
    /// <param name="backdrop">Фон за экраном.</param>
    /// <param name="hero">За кого играем: он стоит слева.</param>
    /// <param name="world">В чьём мире идёт сцена.</param>
    public NovelScreen(GameData data, StoryRunner story, Backdrop backdrop, string hero, string world)
    {
        (_data, _story, _backdrop, _hero, _world) = (data, story, backdrop, hero, world);
        _pictures = data.Characters.ToDictionary(c => c.Name, c => c.Id);
        story.CheckpointReached += (_, _) => _saidBefore = _history.Count;
    }

    [Signal]
    public delegate void BattleRequestedEventHandler(string request);

    [Signal]
    public delegate void LeftForYardEventHandler();

    [Signal]
    public delegate void YardReachedEventHandler();

    [Signal]
    public delegate void EndingReachedEventHandler();

    [Signal]
    public delegate void MapReachedEventHandler();

    [Signal]
    public delegate void HomeReachedEventHandler();

    [Signal]
    public delegate void DuelRequestedEventHandler(string author);

    /// <summary>Судьба писателя решилась: ally, destroy или part.</summary>
    [Signal]
    public delegate void FateDecidedEventHandler(string fate, string author);

    [Signal]
    public delegate void SkillFoundEventHandler(string skill);

    /// <summary>Просит показать короткое сообщение вверху экрана.</summary>
    [Signal]
    public delegate void NoticedEventHandler(string text, double seconds);

    /// <summary>Всё, что уже сказано, по порядку.</summary>
    public IReadOnlyList<string> History => _history;

    /// <summary>Стоит ли на экране герой: после загрузки сцену нужно показать такой же.</summary>
    public bool IsHeroShown => _own.IsShown;

    public override void _Ready()
    {
        this.At(0, 0, Kit.Screen.X, Kit.Screen.Y);
        // Щелчок в любом месте должен дойти до _UnhandledInput
        MouseFilter = MouseFilterEnum.Ignore;
        _wind = new SkyWind().In(this);
        _gloss = new PageGloss().In(this);
        _own = new Portrait().At(20, 130, 690, 920).In(this);
        _other = new Portrait().At(1210, 130, 690, 920).In(this);
        _recalled = new VeiledPortrait().At(745, 90, 430, 573).In(this);
        _veil = new SceneVeil().In(this);
        _letters = new RisingLetters().In(this);
        _bars = new CinemaBars().In(this);
        _thought = new ThoughtLine().In(this);
        _clock = new MotherClock().At(1790, 130, 0, 0).In(this);
        _plate = Kit.Plate(0.9f).In(this);
        _speaker = Kit.Text("", 34, Kit.Gold, Kit.Bold).In(this);
        _text = Kit.Text("", 34).In(this);
        PlaceText(PanelHeight);
        _text.VisibleCharactersBehavior = TextServer.VisibleCharactersBehavior.CharsAfterShaping;
        _hint = Kit.Text(_data.Text("novel.hint"), 22, Kit.Paper, null, HorizontalAlignment.Center)
            .At(110, 1036, 1700, 34).In(this);
        // Подсказка лежит прямо на картинке, а картинки бывают и светлыми
        _hint.AddThemeColorOverride("font_outline_color", Kit.Ink);
        _hint.AddThemeConstantOverride("outline_size", 10);
        _choices = new Control { MouseFilter = MouseFilterEnum.Ignore }.In(this);
        _title = Kit.Text("", 60, Kit.Paper, Kit.Bold, HorizontalAlignment.Center)
            .At(0, 90, Kit.Screen.X, 90).In(this);
        // Название появляется и на ярком фоне, поэтому буквы обведены тёмным
        _title.AddThemeColorOverride("font_outline_color", Kit.Ink);
        _title.AddThemeConstantOverride("outline_size", 18);
        _title.Modulate = Colors.Transparent;
        _card = new Control().At(0, 0, Kit.Screen.X, Kit.Screen.Y).In(this);
        _card.MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>Начинает сцену с указанного узла.</summary>
    /// <param name="knot">Узел сцены.</param>
    /// <param name="isHeroShown">Герой уже был на экране, когда сцену оставили.</param>
    public void Play(string knot, bool isHeroShown)
    {
        if (isHeroShown)
        {
            _own.Show(_hero);
            _own.Speak(false);
        }

        _story.Start(knot);
        Advance();
    }

    /// <summary>Возвращает бой в сюжет.</summary>
    public void Resume(string battleResult)
    {
        _story.Set("battle_result", battleResult);
        Advance();
    }

    public override void _Process(double delta)
    {
        if (Input.IsKeyPressed(Key.Ctrl) && !_waiting && IsVisibleInTree())
        {
            Skip(delta);
        }

        if (_text.VisibleCharacters < 0)
        {
            if (_isAuto && !_waiting && IsVisibleInTree() && (_untilAuto -= delta) < 0)
            {
                Continue();
            }

            return;
        }

        var before = (int)_typed;
        _typed += delta * Settings.TextSpeed;
        _text.VisibleCharacters = (int)_typed;
        if ((int)_typed / 4 > before / 4 && !_veil.IsSilent)
        {
            SoundBank.Play("tick", (float)GD.RandRange(0.85, 1.15));
        }

        if (_typed >= _text.Text.Length)
        {
            _text.VisibleCharacters = -1;
        }
    }

    /// <summary>Пролистывает реплики. На той, что игрок ещё не читал, останавливается и говорит об этом.</summary>
    private void Skip(double delta)
    {
        if (Settings.SkipsSeenOnly && !_isSeen)
        {
            if (!_toldNew)
            {
                _toldNew = true;
                EmitSignal(SignalName.Noticed, _data.Text("novel.new_line"), 1.5);
            }
        }
        else if ((_untilSkip -= delta) < 0)
        {
            _untilSkip = SkipPause;
            Continue();
        }
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (!IsVisibleInTree())
        {
            return;
        }

        // В готовой игре тексты не меняются, а повтор сцены отменил бы уже решённое
        if (OS.IsDebugBuild() && input is InputEventKey { Pressed: true, Echo: false, Keycode: Key.F5 })
        {
            Reload();
            return;
        }

        if (input is InputEventKey { Pressed: true, Echo: false, Keycode: Key.A })
        {
            _isAuto = !_isAuto;
            EmitSignal(SignalName.Noticed, _data.Text(_isAuto ? "novel.auto.on" : "novel.auto.off"), 1.5);
            return;
        }

        var next = input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }
            or InputEventKey { Pressed: true, Echo: false, Keycode: Key.Space or Key.Enter };
        if (next)
        {
            Continue();
        }
        else if (input is InputEventKey { Pressed: true, Echo: false } key)
        {
            ChooseByNumber((int)(key.Keycode - Key.Key1));
        }
    }

    /// <summary>Дописывает реплику сразу, а если она уже дописана, переходит дальше.</summary>
    public void Continue()
    {
        if (_text.VisibleCharacters >= 0)
        {
            _text.VisibleCharacters = -1;
            return;
        }

        if (!_waiting)
        {
            Kit.Clear(_card);
            Advance();
        }
    }

    private void Advance()
    {
        _waiting = false;
        while (true)
        {
            switch (_story.Next())
            {
                case StoryLine line:
                    Say(line);
                    return;
                case StoryChoices choices:
                    Offer(choices.Options, index =>
                    {
                        _history.Add($"—  {choices.Options[index]}");
                        _story.Choose(index);
                        Advance();
                    });
                    return;
                case StoryCommand command:
                    if (Execute(command))
                    {
                        return;
                    }

                    break;
                case StoryEnd:
                    _waiting = true;
                    return;
            }
        }
    }

    /// <summary>Выполняет указание сцены. Возвращает true, если дальше пойдём не сразу.</summary>
    private bool Execute(StoryCommand command)
    {
        switch (command.Name)
        {
            case "scene":
                _backdrop.ShowScene(command.Argument);
                _backdrop.Dim(1);
                _veil.Cover(new VeilRequest(VeilKind.None, 0));
                _wind.Blow(null);
                _thought.Think("");
                _other.Show("");
                _recalled.Dismiss();
                return false;
            case "black":
                _backdrop.Dim(0);
                _own.Show("");
                _other.Show("");
                _recalled.Dismiss();
                return false;
            case "cinema":
                _bars.Turn(command.Argument == "on");
                ShowPanel(!_bars.IsOn);
                (_speaker.Visible, _text.Visible, _hint.Visible) = (true, true, true);
                return false;
            case "camera":
                var move = CameraRequest.Parse(command.Argument);
                _backdrop.MoveCamera(_bars.IsOn ? move with { Y = move.Y + CinemaBars.Lift / move.Zoom } : move);
                return false;
            case "letters":
                _letters.Turn(command.Argument == "on");
                return false;
            case "sound":
                SoundBank.Play(command.Argument);
                return false;
            case "street":
                HidePeople();
                _backdrop.ShowStreet(LostWriters(), command.Argument);
                _backdrop.Dim(1);
                return false;
            case "world":
                ShowWorld(command.Argument);
                return false;
            case "recall":
                _recalled.Reveal(RecallRequest.Parse(command.Argument));
                return false;
            case "veil":
                _veil.Cover(VeilRequest.Parse(command.Argument));
                return false;
            case "clock":
                _clock.Show(ClockRequest.Parse(command.Argument));
                return false;
            case "gloss":
                _gloss.Show(GlossRequest.Parse(command.Argument));
                return false;
            case "wind":
                _wind.Blow(WindRequest.Parse(command.Argument));
                return false;
            case "thought":
                _thought.Think(command.Argument);
                return false;
            case "quiet":
                FallSilent();
                return true;
            case "title":
                ShowTitle(command.Argument);
                return false;
            case "unlock":
                EmitSignal(SignalName.SkillFound, command.Argument);
                if (_hero != _world)
                {
                    EmitSignal(SignalName.Noticed,
                        string.Format(_data.Text("guest.unlock"), _data.Skills[command.Argument].Name), 3.0);
                    return false;
                }

                ShowCard(command.Argument);
                return true;
            // Место для слов гостя: сам он говорит раньше, а здесь показывать нечего
            case "guest":
                return false;
            case "phase":
                return OfferBreak();
            case "battle":
                _waiting = true;
                EmitSignal(SignalName.BattleRequested, command.Argument);
                return true;
            case "yard":
                _waiting = true;
                EmitSignal(SignalName.YardReached);
                return true;
            case "duel":
                _waiting = true;
                EmitSignal(SignalName.DuelRequested, command.Argument);
                return true;
            case "ally" or "destroy" or "part":
                EmitSignal(SignalName.FateDecided, command.Name, command.Argument);
                return false;
            case "map":
                _waiting = true;
                EmitSignal(SignalName.MapReached);
                return true;
            case "home":
                _waiting = true;
                EmitSignal(SignalName.HomeReached);
                return true;
            case "ending":
                _waiting = true;
                EmitSignal(SignalName.EndingReached);
                return true;
            default:
                throw new InvalidOperationException($"Неизвестная команда сцены: {command.Name}");
        }
    }

    private void HidePeople()
    {
        _own.Show("");
        _other.Show("");
        _recalled.Dismiss();
    }

    private string[] LostWriters() =>
        [.. _data.Authors.Where(a => a.Open && FateOf(a.Id) == "destroyed").Select(a => a.Id)];

    /// <summary>Судьба писателя в сценах: её записывает игра, когда открывает разговор.</summary>
    private string FateOf(string author) => _story.Get<string>($"fate_{author}");

    /// <summary>Мир писателя издалека: погибший медленно гаснет. Без имени это мир самого героя.</summary>
    private void ShowWorld(string author)
    {
        HidePeople();
        var isOwn = author.Length == 0;
        _backdrop.ShowScene(_data.Author(isOwn ? _hero : author).Route!.Yard);
        var isLost = !isOwn && FateOf(author) == "destroyed";
        _backdrop.Dim(isLost ? 0.3f : 1, isLost ? 4 : 1);
    }

    /// <summary>Слов больше нет: экран пуст, пока игрок сам не решит уйти.</summary>
    private void FallSilent()
    {
        _waiting = true;
        ShowText(null, "");
        ShowPanel(false);
        Kit.Button("…", () =>
        {
            Kit.Clear(_choices);
            ShowPanel(true);
            Advance();
        }, 30).At(Kit.Screen.X / 2 - 45, 970, 90, 60).In(_choices);
    }

    private void ShowPanel(bool visible) =>
        (_plate.Visible, _speaker.Visible, _text.Visible, _hint.Visible) = (visible, visible, visible, visible);

    private void Say(StoryLine line)
    {
        var picture = line.Speaker is null ? "" : _pictures[line.Speaker];
        if (picture == _hero)
        {
            _own.Show(_hero);
        }
        else if (picture.Length > 0)
        {
            _other.Show(picture);
        }

        _history.Add(line.Speaker is null ? line.Text : $"{line.Speaker}: {line.Text}");
        // Когда говорит рассказчик, видно всех одинаково
        _own.Speak(picture == _hero || picture.Length == 0);
        _other.Speak(picture != _hero);
        ShowText(line.Speaker, line.Text);
    }

    private void ShowText(string? speaker, string text)
    {
        var size = Mathf.RoundToInt(TextSize
            * (_bars.IsOn ? Mathf.Min(CinemaScale, Settings.TextScale) : Settings.TextScale));
        var align = _bars.IsOn ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        (_speaker.HorizontalAlignment, _text.HorizontalAlignment) = (align, align);
        _speaker.Text = speaker ?? "";
        _text.AddThemeFontOverride("font", speaker is null ? Kit.Italic : Kit.Regular);
        _text.AddThemeColorOverride("font_color", speaker is null && !_bars.IsOn ? Kit.Faded : Kit.Paper);
        _text.AddThemeFontSizeOverride("font_size", size);
        _text.Text = text;
        PlaceText(PanelHeight);
        // Крупный текст занимает больше строк, и панель растёт вместе с ним
        PlaceText(Mathf.Max(PanelHeight, WordsHeight() + 20));
        _text.VisibleCharacters = 0;
        _typed = 0;
        _untilAuto = AutoPause + (text.Length * AutoPausePerLetter);
        (_isSeen, _toldNew) = (SeenLines.Contains(text), false);
        SeenLines.Add(text);
    }

    /// <summary>Сколько места от верха панели занимают имя и слова.</summary>
    private float WordsHeight() => 76 + (_text.GetLineCount() * _text.GetLineHeight());

    /// <summary>Между фазами предлагает выйти во двор. Вернувшихся не спрашивает снова.</summary>
    private bool OfferBreak()
    {
        if (_history.Count == 0)
        {
            return false;
        }

        ShowText(null, _data.Text("phase.text", _world));
        Offer([_data.Text("phase.next"), _data.Text("phase.yard", _world)], index =>
        {
            if (index == 0)
            {
                Advance();
            }
            else
            {
                EmitSignal(SignalName.LeftForYard);
            }
        });
        return true;
    }

    private void Offer(IReadOnlyList<string> options, Action<int> chosen)
    {
        _waiting = true;
        _text.VisibleCharacters = -1;
        // Варианты стоят внутри нижней панели и не закрывают героев
        var columns = options.Count > 1 ? 2 : 1;
        var rows = (options.Count + columns - 1) / columns;
        var textHeight = WordsHeight();
        var width = (PanelWidth - 80 - (columns - 1) * OptionGap) / columns;
        var size = Mathf.RoundToInt(OptionSize * Settings.TextScale);
        string[] titles = [.. options.Select((option, index) => $"{index + 1}.  {option}")];
        var height = Mathf.Max(OptionHeight, titles.Max(title => Kit.Regular.GetMultilineStringSize(
            title, HorizontalAlignment.Center, width - 30, size).Y) + 26);
        PlaceText(textHeight + rows * (height + OptionGap) + 12);
        // В кино текст стоит на нижней полосе, поэтому ответы поднимаем над ней
        var first = _bars.IsOn
            ? CinemaBars.Floor - rows * (height + OptionGap) - 10
            : _plate.Position.Y + textHeight;
        foreach (var (index, title) in titles.Index())
        {
            Kit.Button(title, () =>
            {
                Kit.Clear(_choices);
                chosen(index);
            }, size).At(
                PanelLeft + 40 + index % columns * (width + OptionGap),
                first + index / columns * (height + OptionGap),
                width, height).In(_choices);
        }
    }

    /// <summary>Ставит нижнюю панель нужной высоты и текст в ней.</summary>
    private void PlaceText(float height)
    {
        if (_bars.IsOn)
        {
            _speaker.At(260, 876, 1400, 44);
            _text.At(260, 922, 1400, 150);
            return;
        }

        var top = PanelBottom - height;
        _plate.At(PanelLeft, top, PanelWidth, height);
        _speaker.At(PanelLeft + 40, top + 12, 900, 46);
        _text.At(PanelLeft + 40, top + 62, PanelWidth - 80, 170);
    }

    private void ChooseByNumber(int index)
    {
        if (index >= 0 && index < _choices.GetChildCount())
        {
            _choices.GetChild<Button>(index).EmitSignal(BaseButton.SignalName.Pressed);
        }
    }

    private void Reload()
    {
        try
        {
            _story.Reload(GameFiles.ReadData, GameFiles.MainStory);
        }
        catch (Exception error) when (error is IOException or InvalidDataException)
        {
            EmitSignal(SignalName.Noticed, $"{_data.Text("novel.reload_failed")}\n{error.Message}", 12.0);
            return;
        }

        // Сцена пойдёт с отметки, и сказанное после неё прозвучит снова
        _history.RemoveRange(_saidBefore, _history.Count - _saidBefore);
        Kit.Clear(_choices);
        Kit.Clear(_card);
        _bars.Turn(false);
        _letters.Turn(false);
        ShowPanel(true);
        EmitSignal(SignalName.Noticed, _data.Text("novel.reloaded"), 2.0);
        Advance();
    }

    private void ShowTitle(string text)
    {
        SoundBank.Play("bell");
        _title.Text = text;
        _title.Position = new Vector2(_title.Position.X, _bars.IsOn ? 130 : 90);
        var fade = CreateTween();
        fade.TweenProperty(_title, "modulate", Colors.White, 0.8);
        fade.TweenInterval(3.2);
        fade.TweenProperty(_title, "modulate", Colors.Transparent, 1.2);
    }

    private void ShowCard(string skillId)
    {
        SoundBank.Play("weakness");
        // Иначе в режиме «сами» карточка исчезла бы, не успев появиться
        _untilAuto = CardSeconds;
        var skill = _data.Skills[skillId];
        Kit.Plate(0.95f, Kit.Gold).At(560, 250, 800, 420).In(_card);
        Line(_data.Text("novel.unlocked"), 28, Kit.Faded, Kit.Italic, 280);
        Line(skill.Name, 58, Kit.Gold, Kit.Bold, 326);
        Line($"«{skill.Book}»", 26, Kit.Faded, Kit.Regular, 412);
        Line(skill.Description, 30, Kit.Paper, Kit.Regular, 470);

        void Line(string text, int size, Color color, Font font, float y) =>
            Kit.Text(text, size, color, font, HorizontalAlignment.Center)
                .At(610, y, 700, size * 1.4f).In(_card);
    }
}

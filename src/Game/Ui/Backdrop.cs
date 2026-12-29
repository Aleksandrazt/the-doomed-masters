using System.Collections.Generic;
using System.Linq;
using DoomedMasters.Core.State;
using DoomedMasters.Core.Story;
using Godot;

namespace DoomedMasters.Game.Ui;

/// <summary>Фон сцены: медленно плывёт, а поверх него идёт дождь и сгущается тень по краям.</summary>
public partial class Backdrop : Control
{
    internal const float DriftScale = 1.06f;

    private const string WeatherCode = """
        shader_type canvas_item;
        uniform float rain = 1.0;
        uniform float snow = 0.0;
        float hash(vec2 p) { return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453); }
        void fragment() {
            vec2 uv = UV * vec2(1.78, 1.0);
            float drops = 0.0;
            for (int i = 0; i < 2; i++) {
                float depth = float(i);
                vec2 p = uv * (70.0 + depth * 50.0);
                p.x += p.y * 0.12;
                float column = floor(p.x);
                float fall = TIME * (24.0 + depth * 9.0 + hash(vec2(column, 1.0)) * 14.0);
                vec2 cell = vec2(column, floor((p.y - fall) / 9.0));
                float inside = fract((p.y - fall) / 9.0);
                float seen = step(0.93, hash(cell)) * smoothstep(0.0, 0.7, inside);
                drops += seen * smoothstep(0.5, 0.0, abs(fract(p.x) - 0.5) * 3.0) * 0.20;
            }
            float flakes = 0.0;
            for (int i = 0; i < 3; i++) {
                float depth = float(i);
                vec2 p = uv * (14.0 + depth * 9.0);
                p.y -= TIME * (1.1 + depth * 0.5);
                p.x += sin(TIME * 0.5 + p.y * 0.6 + depth) * 0.4;
                vec2 cell = floor(p);
                vec2 spot = vec2(hash(cell + depth), hash(cell.yx + 7.0)) * 0.6 + 0.2;
                flakes += smoothstep(0.09, 0.02, distance(fract(p), spot)) * step(0.55, hash(cell + 3.0));
            }
            float edge = smoothstep(0.35, 0.95, distance(UV, vec2(0.5, 0.45)) * 1.25);
            float light = drops * rain + flakes * 0.55 * snow;
            COLOR = vec4(vec3(0.72, 0.74, 0.9) * light, max(light, edge * 0.72));
        }
        """;

    private static readonly HashSet<string> Outdoors =
    [
        "yard", "yard_lazarus", "yard_spider", "square", "stairs", "dacha", "storm", "storm_slope", "endless_storm",
    ];

    private static readonly HashSet<string> Snowy =
        ["night_square", "village", "mill_field", "pass_night", "kazbek_church", "blizzard_gate"];

    private static readonly GradientTexture2D Halo = new()
    {
        Width = 320,
        Height = 320,
        Fill = GradientTexture2D.FillEnum.Radial,
        FillFrom = new Vector2(0.5f, 0.5f),
        FillTo = new Vector2(1, 0.5f),
        Gradient = new Gradient
        {
            Colors = [new Color(0.75f, 0.46f, 0.16f, 0.8f), new Color(0.75f, 0.46f, 0.16f, 0)],
            Offsets = [0, 1],
        },
    };

    private readonly ShaderMaterial _weather = new()
    {
        Shader = new Shader { Code = WeatherCode },
    };

    private Vector2 _focus = Kit.Screen / 2;
    private float _zoom = 1;
    private Tween? _camera;
    private Tween? _dimming;
    private TextureRect _current = null!;
    private Control _pictures = null!;
    private Control _marks = null!;

    public string SceneName { get; private set; } = "";

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ClipContents = true;
        this.At(0, 0, Kit.Screen.X, Kit.Screen.Y);
        _pictures = new Control { MouseFilter = MouseFilterEnum.Ignore }.In(this);
        _current = Picture().In(_pictures);
        _marks = new Control { MouseFilter = MouseFilterEnum.Ignore };
        _marks.In(_pictures);
        new ColorRect { Material = _weather, MouseFilter = MouseFilterEnum.Ignore }
            .At(0, 0, Kit.Screen.X, Kit.Screen.Y).In(this);
    }

    /// <summary>Плавно меняет место действия.</summary>
    public void ShowScene(string name)
    {
        Kit.Clear(_marks);
        _camera?.Kill();
        (_focus, _zoom) = (Kit.Screen / 2, 1);
        if (name == SceneName)
        {
            return;
        }

        SceneName = name;
        _weather.SetShaderParameter("rain", Outdoors.Contains(name) ? 1f : 0f);
        _weather.SetShaderParameter("snow", Snowy.Contains(name) ? 1f : 0f);
        var old = _current;
        _current = Picture().In(_pictures);
        _pictures.MoveChild(_marks, -1);
        _current.Texture = GameFiles.Art(name);
        _current.Modulate = Colors.Transparent;
        var fade = CreateTween();
        fade.TweenProperty(_current, "modulate", Colors.White, 0.9);
        fade.TweenCallback(Callable.From(old.QueueFree));
    }

    /// <summary>Медленно наезжает на место или отъезжает от него.</summary>
    public void MoveCamera(CameraRequest move)
    {
        _camera?.Kill();
        _camera = CreateTween().SetParallel();
        _camera.TweenMethod(Callable.From<Vector2>(focus => _focus = focus), _focus, new Vector2(move.X, move.Y), move.Seconds)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _camera.TweenMethod(Callable.From<float>(zoom => _zoom = zoom), _zoom, move.Zoom, move.Seconds)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
    }

    /// <summary>Показывает улицу людей: чьих миров больше нет, того на ней не хватает.</summary>
    /// <param name="lost">Уничтоженные писатели.</param>
    /// <param name="leaving">Чей след исчезает прямо сейчас; пусто, если ничей.</param>
    public void ShowStreet(IReadOnlyCollection<string> lost, string leaving)
    {
        ShowScene("real_street");
        // Без размера движок не рисует то, чей угол ушёл за край экрана
        new RealStreet(lost, leaving).At(0, 0, Kit.Screen.X, Kit.Screen.Y).In(_marks);
    }

    /// <summary>Зажигает и гасит окна поверх двора.</summary>
    public void ShowWindows(IEnumerable<BookMark> windows)
    {
        foreach (var window in windows)
        {
            var isLit = window.IsLight;
            var center = window.Place * DriftScale;
            var size = new Vector2(52, 82);
            new ColorRect
            {
                Color = isLit ? new Color(0.95f, 0.72f, 0.36f, 0.85f) : new Color(Kit.Ink, 0.85f),
                MouseFilter = MouseFilterEnum.Ignore,
            }.At(center.X - size.X / 2, center.Y - size.Y / 2, size.X, size.Y).In(_marks);
            if (isLit)
            {
                new TextureRect
                {
                    Texture = Halo,
                    Material = new CanvasItemMaterial
                    {
                        BlendMode = CanvasItemMaterial.BlendModeEnum.Add,
                    },
                    MouseFilter = MouseFilterEnum.Ignore,
                }.At(center.X - 160, center.Y - 160, 320, 320).In(_marks);
            }
        }
    }

    /// <summary>Оставляет у дверей тени: свои стоят, чужие шевелятся.</summary>
    public void ShowShadows(IEnumerable<BookMark> shadows)
    {
        foreach (var shadow in shadows)
        {
            Mark(new StreetShadow(shadow.IsLight), shadow.Place);
        }
    }

    /// <summary>Разжигает на берегу огни пройденных книг.</summary>
    public void ShowFires(IEnumerable<BookMark> fires)
    {
        foreach (var fire in fires)
        {
            Mark(new ShoreFire(fire.IsLight), fire.Place);
        }
    }

    /// <summary>Ставит в зал вещь; пустое имя оставляет чистое место.</summary>
    public void ShowThing(string thing, Vector2 place) => Mark(new HallThing(thing), place);

    /// <summary>Вешает зеркало: в нём видны и пройденные книги, и те, что ещё ждут.</summary>
    public void ShowMirror(IEnumerable<BookMark> marks, Vector2 place) => Mark(new StudyMirror(marks), place);

    /// <summary>Расставляет на сцене декорации: и пройденных книг, и тех, что ещё ждут.</summary>
    public void ShowSets(IEnumerable<BookMark> sets)
    {
        foreach (var set in sets)
        {
            Mark(new StageSet(set.Book, set.Outcome), set.Place);
        }
    }

    /// <summary>Выпускает на набережную прохожих: у каждой книги свой.</summary>
    public void ShowPassers(IEnumerable<BookMark> passers)
    {
        foreach (var passer in passers)
        {
            Mark(new PaperPasser(passer.Book, passer.Outcome), passer.Place);
        }
    }

    /// <summary>Перекидывает через пропасть мосты: и к пройденным книгам, и к тем, что ещё ждут.</summary>
    public void ShowBridges(IEnumerable<BookMark> bridges)
    {
        foreach (var bridge in bridges)
        {
            Mark(new PassBridge(bridge.Book, bridge.Outcome), bridge.Place);
        }
    }

    /// <summary>Открывает вид из окон комнаты и решает, кто лежит на диване, когда все книги закрыты.</summary>
    public void ShowRoom(IEnumerable<BookMark> marks, Vector2 sofa)
    {
        var windows = marks.ToArray();
        var isOver = windows.All(w => w.Outcome != QuestOutcome.None);
        var isNight = isOver && windows.All(w => w.IsLight);
        if (isNight)
        {
            new ColorRect { Color = new Color(0.05f, 0.05f, 0.14f, 0.72f), MouseFilter = MouseFilterEnum.Ignore }
                .At(0, 0, Kit.Screen.X * DriftScale, Kit.Screen.Y * DriftScale).In(_marks);
            Mark(new RoomSleeper(), sofa);
        }
        else if (isOver && windows.All(w => !w.IsLight))
        {
            Mark(new RoomLilac(), sofa);
        }

        foreach (var window in windows)
        {
            Mark(new RoomWindow(window.Book, window.Outcome), window.Place);
        }
    }

    /// <summary>Клеит афиши и решает, кто стоит у тумбы, когда все книги закрыты.</summary>
    public void ShowPosters(IEnumerable<BookMark> marks)
    {
        var posters = marks.ToArray();
        foreach (var poster in posters)
        {
            Mark(new PosterView(poster.Book, poster.Outcome), poster.Place);
        }

        // Те, кого отпустили в последней книге, прошли здесь
        if (posters.Any(p => p is { Book: "master_and_margarita", IsLight: true }))
        {
            Mark(new MoonTracks(), new Vector2(1836, 730));
        }

        if (posters.All(p => p.Outcome != QuestOutcome.None) && posters.Select(p => p.IsLight).Distinct().Count() == 1)
        {
            Mark(new PosterCrowd(posters[0].IsLight), new Vector2(960, 836));
        }
    }

    private void Mark(Control mark, Vector2 place) =>
        mark.At(place.X * DriftScale, place.Y * DriftScale, 0, 0).In(_marks);

    /// <summary>Где на экране сейчас место, нарисованное на плывущем фоне.</summary>
    public Vector2 OnScreen(Vector2 place) => place * DriftScale * _zoom + _pictures.Position;

    /// <summary>Затемняет картинку, чтобы на ней лучше читались бойцы.</summary>
    public void Dim(float brightness, double seconds = 0.5)
    {
        // Прежнее, ещё не законченное затемнение спорило бы с новым
        _dimming?.Kill();
        _dimming = CreateTween();
        _dimming.TweenProperty(
            _pictures, "modulate", new Color(brightness, brightness, brightness), seconds);
    }

    public override void _Process(double delta)
    {
        var time = Time.GetTicksMsec() / 1000f;
        var spare = Kit.Screen * (DriftScale - 1);
        _pictures.Scale = new Vector2(_zoom, _zoom);
        var place = Kit.Screen / 2 - _focus * DriftScale * _zoom + new Vector2(
            Mathf.Sin(time * 0.11f) * spare.X / 2, Mathf.Sin(time * 0.17f) * spare.Y / 2);
        // За край картинки заглядывать нельзя
        _pictures.Position = place.Clamp(Kit.Screen * (1 - DriftScale * _zoom), Vector2.Zero);
    }

    private static TextureRect Picture() => new TextureRect
    {
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.Scale,
        MouseFilter = MouseFilterEnum.Ignore,
    }.At(0, 0, Kit.Screen.X * DriftScale, Kit.Screen.Y * DriftScale);
}

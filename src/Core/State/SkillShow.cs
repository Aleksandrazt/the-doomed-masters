namespace DoomedMasters.Core.State;

/// <summary>Из чего складывается зрелище приёма.</summary>
public enum ShowKind
{
    /// <summary>Росчерк лезвия.</summary>
    Slash,

    /// <summary>Осколки мозаики разлетаются.</summary>
    Shards,

    /// <summary>Искры поднимаются.</summary>
    Rise,

    /// <summary>Хлопья тихо падают.</summary>
    Fall,

    /// <summary>Кольцо из граней расходится, как щит.</summary>
    Ring,

    /// <summary>Кольца сходятся и держат.</summary>
    Snare,

    /// <summary>Лучи из-за спины.</summary>
    Rays,

    /// <summary>Паутина и паук на нитке.</summary>
    Web,

    /// <summary>Костры.</summary>
    Flames,

    /// <summary>Мелкие бесы перебегают к противнику.</summary>
    Swarm,

    /// <summary>Двое меняются крестами.</summary>
    Crosses,

    /// <summary>Билет летит к противнику и рвётся пополам.</summary>
    Ticket,

    /// <summary>Рогатая тень за спиной.</summary>
    Shadow,

    /// <summary>Чужие руки тянутся со всех сторон.</summary>
    Hands,

    /// <summary>Камень раздвигается, и за ним свет.</summary>
    Stone,

    /// <summary>Весь экран меняет цвет.</summary>
    Wash,

    /// <summary>Тяжёлые веки поднимаются, и за ними глаз.</summary>
    Gaze,

    /// <summary>Месяц уходит с неба.</summary>
    Moon,

    /// <summary>Нос в мундире уходит и возвращается.</summary>
    Nose,

    /// <summary>Шинель, в которой никого нет.</summary>
    Coat,

    /// <summary>Исписанные листы летят к противнику.</summary>
    Papers,

    /// <summary>Лошади проносятся через весь экран.</summary>
    Horses,

    /// <summary>Золочёная рама смыкается вокруг лица.</summary>
    Frame,
}

/// <summary>Один слой зрелища.</summary>
/// <param name="Kind">Что рисуем.</param>
/// <param name="Color">Главный цвет, шесть шестнадцатеричных цифр.</param>
/// <param name="OnSelf">Вокруг хозяина приёма, а не вокруг противника.</param>
/// <param name="Count">Сколько частей: ударов, осколков, рук.</param>
/// <param name="Delay">Через сколько секунд начать.</param>
/// <param name="Seconds">Сколько секунд длится.</param>
public sealed record ShowLayer(
    ShowKind Kind,
    string Color,
    bool OnSelf = false,
    int Count = 1,
    double Delay = 0,
    double Seconds = 1);

/// <summary>Как приём выглядит и звучит.</summary>
/// <param name="Sound">Звук из папки assets/sound.</param>
/// <param name="Pause">Сколько секунд бой ждёт, прежде чем показать урон.</param>
/// <param name="Layers">Слои от дальнего к ближнему.</param>
public sealed record SkillShow(string Sound, double Pause, IReadOnlyList<ShowLayer> Layers);

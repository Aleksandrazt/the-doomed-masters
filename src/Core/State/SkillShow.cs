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

    /// <summary>Деревянная лошадка качается.</summary>
    Toy,

    /// <summary>Трава ложится под косой.</summary>
    Grass,

    /// <summary>Одна свеча горит на ветру.</summary>
    Candle,

    /// <summary>На месте лица остаётся чистый прямоугольник от снятой картины.</summary>
    Blank,

    /// <summary>Дым застилает поле.</summary>
    Smoke,

    /// <summary>Дуб вырастает за спиной, и на нём проступают листья.</summary>
    Oak,

    /// <summary>Капли падают в подставленную посуду.</summary>
    Drops,

    /// <summary>Высокое небо раскрывается на весь экран.</summary>
    Sky,

    /// <summary>Сани проезжают мимо.</summary>
    Sleigh,

    /// <summary>Мокрые следы идут за человеком.</summary>
    Steps,

    /// <summary>Створки ширмы встают перед хозяином.</summary>
    Screen,

    /// <summary>Крепкие плечи поднимают лежащего.</summary>
    Shoulders,

    /// <summary>Дверь открывается, и за ней свет.</summary>
    Door,

    /// <summary>Рты без лиц шепчут со всех сторон.</summary>
    Whisper,

    /// <summary>Сердце поднимают над головой, и оно горит.</summary>
    Heart,

    /// <summary>Высокий костёр, у которого никого нет.</summary>
    Blaze,

    /// <summary>Ступени поднимаются из подвала.</summary>
    Stairs,

    /// <summary>Ноты гаснут одна за другой.</summary>
    Notes,

    /// <summary>Весло описывает дугу.</summary>
    Oar,

    /// <summary>Монеты разлетаются.</summary>
    Coins,

    /// <summary>Плечом к плечу встаёт второй.</summary>
    Ally,

    /// <summary>Лодка проходит по тёмной воде.</summary>
    Boat,

    /// <summary>Уж сворачивается кольцами вокруг хозяина.</summary>
    Snake,

    /// <summary>Крылья раскрываются и бьют.</summary>
    Wings,

    /// <summary>Рты без лиц раскрываются и смеются.</summary>
    Grins,

    /// <summary>Тьма сходится, и звук выпрямляется в линию.</summary>
    Hush,

    /// <summary>Узкая полоса между красным и чёрным.</summary>
    Edge,

    /// <summary>Чёрные маски поднимаются и обступают.</summary>
    Masks,

    /// <summary>Из человека выходит второй такой же.</summary>
    Double,

    /// <summary>Прутья падают и встают вокруг.</summary>
    Bars,

    /// <summary>Перо пишет кривые линии.</summary>
    Scrawl,

    /// <summary>Тень ложится через весь экран.</summary>
    LongShadow,

    /// <summary>Бабочка садится там, где ей нечего делать.</summary>
    Butterfly,

    /// <summary>Картонная коробочка открывается.</summary>
    Box,

    /// <summary>Мёртвый садится в гробу.</summary>
    Coffin,

    /// <summary>Чайка летит к противнику и падает.</summary>
    Gull,

    /// <summary>Шкаф открывается, а в нём чучело.</summary>
    Wardrobe,

    /// <summary>Занавес сходится и расходится.</summary>
    Curtain,

    /// <summary>Стулья в пустом зале опрокидываются.</summary>
    Chairs,

    /// <summary>Рюмка наполняется и дрожит.</summary>
    Cordial,

    /// <summary>Ружьё вешают на стену, а на него полотенце.</summary>
    Gun,

    /// <summary>Поезд проходит через весь экран.</summary>
    Train,

    /// <summary>Костяшки на счетах ходят туда и обратно.</summary>
    Abacus,

    /// <summary>Пар поднимается над остывающим чаем.</summary>
    Steam,

    /// <summary>Стрелки на треснувшем циферблате обгоняют время.</summary>
    Dial,

    /// <summary>Три сестры встают рядом.</summary>
    Sisters,

    /// <summary>Цветочки закрывают всё.</summary>
    Blossoms,

    /// <summary>Связка ключей поворачивается в замке.</summary>
    Keyring,

    /// <summary>Доски заколачивают дверь.</summary>
    Boards,

    /// <summary>Белый сад встаёт стеной.</summary>
    Orchard,

    /// <summary>Вспышка выстрела и дым.</summary>
    Muzzle,

    /// <summary>Вилка втыкается в скамью.</summary>
    Fork,

    /// <summary>Крышка сундука поднимается, и изнутри светит золото.</summary>
    Chest,

    /// <summary>Кубки поднимают все сразу.</summary>
    Goblets,

    /// <summary>Птица падает на противника или кружит над хозяином.</summary>
    Bird,

    /// <summary>Стекло встаёт перед лицом, и по нему бежит трещина.</summary>
    Glass,

    /// <summary>Конверт с печатью улетает: придёт потом.</summary>
    Envelope,

    /// <summary>Гости из сна выскакивают по одному.</summary>
    Dreamers,

    /// <summary>Перо проводит ровную черту по строке.</summary>
    Quill,

    /// <summary>Шапка опускается, и под ней никого.</summary>
    Hat,

    /// <summary>Два кувшина льют по очереди.</summary>
    Jugs,

    /// <summary>Золотая цепь рассыпается по звену.</summary>
    Chain,

    /// <summary>Крылья мельницы раскручиваются.</summary>
    Mill,

    /// <summary>Борода разматывается через весь экран.</summary>
    Beard,

    /// <summary>Молнии бьют сверху.</summary>
    Lightning,

    /// <summary>Барс прыгает, вытянувшись в воздухе.</summary>
    Leopard,

    /// <summary>Очаг в сакле, и дым идёт вверх.</summary>
    Hearth,

    /// <summary>Три солнца встают и садятся одно за другим.</summary>
    Suns,

    /// <summary>Дуэльный пистолет поднимается и ждёт.</summary>
    Pistol,

    /// <summary>Карты открываются по одной.</summary>
    Cards,

    /// <summary>Тетрадь раскрыта, и строки бегут сами.</summary>
    Journal,

    /// <summary>Тень с крыльями: левое сломано.</summary>
    BrokenWings,

    /// <summary>Ветер гнёт полосы воздуха через весь экран.</summary>
    Gale,

    /// <summary>Следы идут по одному, без крыльев и без спешки.</summary>
    Footprints,

    /// <summary>Перья падают, кружась.</summary>
    Feathers,

    /// <summary>Скала поднимается вокруг хозяина.</summary>
    Crag,

    /// <summary>Дубовые листья летят по ветру.</summary>
    OakLeaves,

    /// <summary>Парус кренится на волне.</summary>
    Sail,

    /// <summary>Халат запахивается вокруг и держит.</summary>
    Robe,

    /// <summary>Листок календаря переворачивается: завтра.</summary>
    Calendar,

    /// <summary>Печь, в которой кто-то следит за огнём.</summary>
    Stove,

    /// <summary>На диване спят, и одеяло дышит.</summary>
    Divan,

    /// <summary>Список дел, и строки вычёркиваются одна за другой.</summary>
    Schedule,

    /// <summary>Земля обрывается под ногами.</summary>
    Abyss,

    /// <summary>Две чаши сходятся на одной высоте.</summary>
    Scales,

    /// <summary>Волна идёт через весь экран.</summary>
    Wave,

    /// <summary>Солнце встаёт из воды.</summary>
    Sunrise,

    /// <summary>Подвесная койка качается.</summary>
    Cradle,

    /// <summary>Мягкий рукав закрывает лицо.</summary>
    Sleeve,

    /// <summary>Игла тянет нитку стежок за стежком.</summary>
    Needle,

    /// <summary>Ветка сирени.</summary>
    Lilac,

    /// <summary>Температурный лист, и линия на нём ползёт вверх.</summary>
    Chart,

    /// <summary>Стальное кольцо дышит.</summary>
    Throat,

    /// <summary>Полотенце с вышитым петухом.</summary>
    Towel,

    /// <summary>Зеркало, и у того, кто в нём, рука не дрожит.</summary>
    Reflection,

    /// <summary>Изразцы, на которых появляются строчки.</summary>
    Tile,

    /// <summary>Музейный шнурок и стекло.</summary>
    Rope,

    /// <summary>Ящик раскрывается, а внутри не то.</summary>
    Crate,

    /// <summary>Красный луч из чёрной камеры.</summary>
    Beam,

    /// <summary>Подпись и печать.</summary>
    Signature,

    /// <summary>Длинная курица без ног.</summary>
    LongHen,

    /// <summary>Чёрный кот проходит мимо и что-то уносит.</summary>
    Cat,

    /// <summary>Окно распахивается, и кто-то улетает на щётке.</summary>
    Broom,

    /// <summary>По лунной дороге уходят двое с собакой.</summary>
    MoonRoad,

    /// <summary>Судейское кресло и молоток.</summary>
    Judge,

    /// <summary>Номерки из очереди.</summary>
    Numbers,

    /// <summary>Буквы осыпаются.</summary>
    Letters,

    /// <summary>Примус плюётся огнём.</summary>
    Primus,

    /// <summary>На люстре кто-то качается.</summary>
    Chandelier,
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

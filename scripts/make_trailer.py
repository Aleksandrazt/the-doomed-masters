# /// script
# requires-python = ">=3.12"
# dependencies = ["numpy", "scipy", "pillow"]
# ///
"""
Снимает и монтирует трейлеры: кадры записывает сама игра, музыку синтезирует trailer_music.py

Запуск: uv run scripts/make_trailer.py [ролик или съёмка ...]
Имя ролика (trailer, heroes) собирает только его, без имени собираются оба. Имя съёмки переснимает её,
недостающие снимаются сами. Нужны Godot и ffmpeg, пути к ним задают переменные GODOT и FFMPEG.
Готовые ролики лежат в dist
"""

import json
import os
import shutil
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

from build_game import DIST, GAME, GODOT, ROOT, tool
from PIL import Image, ImageDraw, ImageEnhance, ImageFont
from trailer_music import BAR, compose

FFMPEG = Path.home() / "Godot" / "tools" / "ffmpeg-dl" / "ffmpeg.exe"
FOLDER = ROOT / "build" / "trailer"
ART = GAME / "assets" / "art"
FONTS = GAME / "assets" / "fonts"
SIZE = (1920, 1080)
FPS = 30
FADE = 0.3
GOLD = (208, 166, 86)
PAPER = (230, 220, 200)
SITE = "github.com/Aleksandrazt/the-doomed-masters"

MEETINGS = "жди 1|Перейти к сцене|Встречи и финалы|"

# Что снимаем: секунды, зерно случайных нажатий и остальные ключи проверочного прогона
SHOTS = {
    "intro": (44, 1, "--steps", "A|жди 42"),
    "map": (14, 1, "--steps", f"{MEETINGS}Карта: договориться|жди 6"),
    "triumph": (34, 1, "--steps", f"{MEETINGS}Финал: триумф|A|жди 26"),
    "stairs": (12, 1, "--scene", "stairs", "--steps", "A|жди 10"),
    "waters": (12, 1, "--scene", "he_waters", "--steps", "A|жди 10"),
    "balcony": (12, 1, "--scene", "mm_balcony", "--steps", "A|жди 10"),
    "viy": (24, 3, "--scene", "vi_viy"),
    "cat": (26, 2, "--scene", "mm_fight"),
    "axe": (22, 2, "--scene", "first_fight"),
}

# Монтаж: что показать, такты, накал музыки и слова. На экране одна фраза за раз, и на неё есть
# время. Все длины в тактах, поэтому склейки попадают в удар. Слова — черновик.
# После черты | стоит тот, чья это реплика: такие строки взяты из боёв игры
# art — картинка игры, writer — писатель, shot — съёмка и её начало в секундах, end — конец
CUTS = [
    ("shot", ("intro", 1.5), 3, 1, "Вот один попросил прощения,\nхотя мог промолчать."),
    ("shot", ("intro", 27), 3, 1, "Он не знает, что это у него из книг.\nОдну он даже не дочитал."),
    ("art", "storm", 3, 1, "Писателей здесь десять,\nи они не ладят."),
    *(("writer", name, 1, 2, "") for name in (
        "dostoevsky", "gogol", "tolstoy", "gorky", "andreev",
        "chekhov", "pushkin", "lermontov", "goncharov", "bulgakov")),
    ("art", "noon_room", 2, 2, "«Помилуйте, драться? До обеда?»|Гончаров"),
    ("art", "empty_stage", 2, 0, "«Дождь, кажется, собирается.\nНу что ж, начнём.»|Чехов"),
    ("shot", ("axe", 13.5), 2, 3, ""),
    ("shot", ("viy", 7.5), 2, 3, ""),
    ("shot", ("cat", 14), 2, 3, ""),
    ("shot", ("stairs", 5), 2, 4, "Раскольников всё ещё на лестнице."),
    ("shot", ("waters", 5), 2, 4, "Печорин всё ещё скучает на водах."),
    ("shot", ("balcony", 6), 2, 4, "Пилат всё ещё сидит на балконе."),
    ("shot", ("map", 7), 2, 4, ""),
    ("art", "night_sky", 3, 4, "Можно помирить всех десятерых.\nМожно никого не оставить."),
    ("shot", ("triumph", 17), 3, 1, "Погаснет один мир, и утром люди\nперестанут что-то чувствовать.\nОни этого не заметят."),
    ("art", "culture_layer", 3, 0, "Сами они не договорятся.\nНужен тот, кто читает."),
    ("end", "culture_layer", 4, 5, ""),
]

# Второй ролик: писатель с репликой из боя, потом мир одной из его книг и трое героев.
# Реплики дословно из data/battle/rivals.json. Накал, сцена, реплика, герои и их книги
WRITERS = {
    "dostoevsky": (2, "room", "Вот теперь мы, пожалуй,\nзаговорили. Только теперь!", (
        ("raskolnikov", "Преступление и наказание"), ("myshkin", "Идиот"), ("devil", "Братья Карамазовы"))),
    "gogol": (3, "church", "Что-то стало тихо.\nНе люблю, когда тихо.\nКто там стоит за вами?", (
        ("vakula", "Ночь перед Рождеством"), ("viy", "Вий"), ("nose", "Нос"))),
    "tolstoy": (1, "village", "Чего я боюсь?\nЧто останется пустая комната\nи я в ней.", (
        ("natasha", "Война и мир"), ("levin", "Анна Каренина"), ("katyusha", "Воскресение"))),
    "gorky": (3, "steppe", "Жалко ли мне кого?\nНе спрашивай. Всех.\nОттого и кричу.", (
        ("satin", "На дне"), ("larra", "Старуха Изергиль"), ("chelkash", "Челкаш"))),
    "andreev": (4, "ball", "Смеётся кто-то. Это не я.\nЭто ведь не я?", (
        ("lorenzo", "Чёрные маски"), ("eleazar", "Елеазар"), ("kerzhentsev", "Мысль"))),
    "chekhov": (1, "old_stage", "Никто ведь не спросит.\nА вы спросили. Чаю хотите?", (
        ("nina", "Чайка"), ("vanya", "Дядя Ваня"), ("irina", "Три сестры"))),
    "pushkin": (2, "chernomor_garden", "Дуэль? Извольте.\nТолько, чур,\nбез длинных предисловий.", (
        ("tatyana", "Евгений Онегин"), ("cat", "Сказки"), ("pugachev", "Капитанская дочка"))),
    "lermontov": (3, "moon_glade", "Вы пришли.\nДолго же вы собирались.\nСтреляйте первым,\nмне всё равно.", (
        ("pechorin", "Герой нашего времени"), ("demon", "Демон"), ("lone_sail", "Парус"))),
    "goncharov": (1, "agafya_room", "Отчего не сплю? А вы заметили.\nКому-то ведь надо\nи дверь притворить.", (
        ("oblomov", "Обломов"), ("vera", "Обрыв"), ("alexander", "Обыкновенная история"))),
    "bulgakov": (4, "ball_flat", "Добрый вечер.\nПредупреждаю официально:\nвсё, что здесь случится,\nбудет записано.", (
        ("young_doctor", "Записки юного врача"), ("behemoth", "Мастер и Маргарита"), ("lariosik", "Белая гвардия"))),
}
HEROES = [
    ("shot", ("intro", 27), 2, 1, "Десять писателей\nи те, кого они придумали."),
    *(cut for name, (heat, *_) in WRITERS.items() for cut in (
        ("host", name, 3, heat, ""), ("heroes", name, 2, heat, ""))),
    ("end", "culture_layer", 4, 5, ""),
]
FILMS = {"trailer": CUTS, "heroes": HEROES}

# Мелкий текст игры в ролике не прочесть, поэтому в кадр берём только картинку над ним:
# ширина, высота и левый верхний угол
CROPS = {name: (1360, 765, 280, 0) for name in ("stairs", "waters", "balcony")}
CROPS |= {name: (1360, 765, 280, 88) for name in ("intro", "triumph")}


def record(name: str) -> str:
    """
    Снимает одну сцену. Звук игры не пишется: у ролика своя музыка
    """
    seconds, seed, *rest = SHOTS[name]
    saves = FOLDER / name
    shutil.rmtree(saves, ignore_errors=True)
    saves.mkdir(parents=True)
    if name != "intro":
        (saves / "settings.cfg").write_text("[game]\nintro_seen=true\n", encoding="utf-8")
    command = [tool("GODOT", GODOT), "--path", GAME, "--audio-driver", "Dummy",
               "--fixed-fps", FPS, "--write-movie", FOLDER / f"{name}.avi", "--",
               "--saves", saves.as_posix(), "--autopilot", saves.as_posix(), seconds, seed, *rest]
    done = subprocess.run([str(c) for c in command], capture_output=True, text=True,
                          encoding="utf-8", check=False)
    lost = [line for line in (done.stdout + done.stderr).splitlines() if "[autopilot] ERROR" in line]
    return f"{name}: {'; '.join(lost) or 'снято'}"


def shoot(names: list[str]) -> None:
    """
    Снимает сцены по четыре сразу в полном размере экрана
    """
    size = GAME / "override.cfg"
    size.write_text(f"[display]\n\nwindow/size/window_width_override={SIZE[0]}\n"
                    f"window/size/window_height_override={SIZE[1]}\n", encoding="utf-8")
    try:
        with ThreadPoolExecutor(4) as pool:
            for line in pool.map(record, names):
                print(line)
    finally:
        size.unlink()


def write(draw: ImageDraw.ImageDraw, text: str, font: str, size: int, place: tuple[int, int], color) -> None:
    """
    Пишет строки с тенью, place — их середина
    """
    face = ImageFont.truetype(str(FONTS / f"OldStandard-{font}.ttf"), size)
    x, y = place
    for offset in (6, 3):
        draw.multiline_text((x + offset, y + offset), text, (0, 0, 0, 200), face, "mm", 30, "center")
    draw.multiline_text(place, text, color, face, "mm", 30, "center")


def caption(text: str, path: Path) -> None:
    """
    Рисует слова на полупрозрачной тени, её кладут поверх кадра
    """
    image = Image.new("RGBA", SIZE, (6, 4, 14, 155))
    words, _, speaker = text.partition("|")
    draw = ImageDraw.Draw(image)
    write(draw, words, "Bold", 92, (SIZE[0] // 2, SIZE[1] // 2), PAPER)
    if speaker:
        write(draw, speaker, "Italic", 68, (SIZE[0] // 2, SIZE[1] // 2 + 190), GOLD)
    image.save(path)


def quote(name: str, place: int, path: Path) -> None:
    """
    Рисует реплику писателя под его именем
    """
    image = Image.new("RGBA", SIZE)
    write(ImageDraw.Draw(image), f"«{WRITERS[name][2]}»", "Bold", 62, (text_middle(place), 700), PAPER)
    image.save(path)


def darken(image: Image.Image) -> Image.Image:
    """
    Затемняет низ кадра под подписи
    """
    shade = Image.new("L", (1, 330))
    shade.putdata([min(225, y * 2) for y in range(330)])
    dark = Image.new("RGBA", (SIZE[0], 330), (6, 4, 14, 255))
    dark.putalpha(shade.resize(dark.size))
    image = image.convert("RGBA")
    image.alpha_composite(dark, (0, 750))
    return image


def hero(who: str, book: str, column: int, path: Path) -> None:
    """
    Рисует одного героя книги с подписью, column — его место слева направо
    """
    people = json.loads((GAME / "data" / "characters.json").read_text(encoding="utf-8"))
    # У одного портрета бывает два имени, в ролик идёт последнее, настоящее
    name = {p.get("id"): p["name"] for p in people}[who]
    image = Image.new("RGBA", SIZE)
    middle = 320 + 640 * column
    portrait = Image.open(ART / f"{who}.webp").convert("RGBA").resize((675, 900))
    image.paste(portrait, (middle - portrait.width // 2, 110), portrait)
    # Темнеет только сам герой: подложка под подписями уже есть на фоне
    outline = image.getchannel("A")
    image = darken(image)
    image.putalpha(outline)
    draw = ImageDraw.Draw(image)
    write(draw, name, "Bold", 64, (middle, 930), PAPER)
    write(draw, book, "Italic", 46, (middle, 1010), GOLD)
    image.save(path)


def layers(kind: str, what, index: int, words: str, film: str) -> list[tuple[Path, float]]:
    """
    Готовит то, что проступает поверх кадра: картинка и секунда появления
    """
    path = FOLDER / f"{film}_words{index}.png"
    if words:
        caption(words, path)
        return [(path, 0.3)]
    if kind == "host":
        path = FOLDER / f"{film}_quote{index}.png"
        quote(what, index, path)
        return [(path, 1.2)]
    if kind == "heroes":
        ready = []
        for column, (who, book) in enumerate(WRITERS[what][3]):
            ready.append((FOLDER / f"{film}_hero{index}_{column}.png", 0.5 + 0.4 * column))
            hero(who, book, column, ready[-1][0])
        return ready
    return []


def text_middle(place: int) -> int:
    """
    Середина текста рядом с портретом: писатели стоят то слева, то справа
    """
    return 1370 if place % 2 == 0 else SIZE[0] - 1370


def scenery(name: str, light: float) -> Image.Image:
    """
    Открывает фон игры и приглушает его
    """
    image = Image.open(ART / f"{name}.webp").convert("RGB").resize(SIZE)
    return ImageEnhance.Brightness(image).enhance(light)


def still(kind: str, what: str, place: int, path: Path) -> None:
    """
    Рисует неподвижный кадр: фон, писателя в его мире или конец ролика
    """
    if kind in ("writer", "host"):
        authors = json.loads((GAME / "data" / "authors.json").read_text(encoding="utf-8"))
        author = next(a for a in authors if a["id"] == what)
        image = scenery(author["route"]["yard"], 0.5 if kind == "writer" else 0.36)
        portrait = Image.open(ART / f"{what}.webp").convert("RGBA")
        left = place % 2 == 0
        image.paste(portrait, (60 if left else SIZE[0] - portrait.width - 60, 40), portrait)
        middle = text_middle(place)
        top = 470 if kind == "writer" else 280
        draw = ImageDraw.Draw(image)
        write(draw, author["name"], "Bold", 128, (middle, top), PAPER)
        write(draw, author["idea"], "Italic", 84, (middle, top + 150), GOLD)
    elif kind == "heroes":
        image = darken(scenery(WRITERS[what][1], 0.8)).convert("RGB")
    elif kind == "end":
        image = scenery(what, 0.5)
        draw = ImageDraw.Draw(image)
        middle = SIZE[0] // 2
        write(draw, "The Doomed Masters", "Bold", 170, (middle, 410), PAPER)
        write(draw, "Каждая истина требует жертвы.", "Italic", 72, (middle, 570), GOLD)
        write(draw, "Бесплатно. Черновая версия для Windows", "Regular", 44, (middle, 850), PAPER)
        write(draw, SITE, "Regular", 44, (middle, 920), GOLD)
    else:
        image = scenery(what, 0.85)
    image.save(path)


def picture(index: int, kind: str, what, length: float, film: str) -> tuple[list, str]:
    """
    Готовит один кадр ролика: что подать ffmpeg и как это обработать
    """
    if kind == "shot":
        name, start = what
        crop = "crop={}:{}:{}:{},".format(*CROPS[name]) if name in CROPS else ""
        return (["-ss", start, "-t", length, "-i", FOLDER / f"{name}.avi"],
                f"fps={FPS},{crop}scale={SIZE[0]}:{SIZE[1]}:flags=lanczos:out_range=tv")
    path = FOLDER / f"{film}_still{index}.png"
    still(kind, what, index // 2 if kind == "host" else index, path)
    # Медленный наезд. Картинку сначала увеличиваем, иначе она заметно дрожит
    frames = round(length * FPS)
    return (["-i", path],
            f"scale={SIZE[0] * 3}:-1,zoompan=z='1+0.07*on/{frames}':x='(iw-iw/zoom)/2':y='(ih-ih/zoom)/2'"
            f":d={frames}:s={SIZE[0]}x{SIZE[1]}:fps={FPS},scale=out_range=tv")


def part(film: str, index: int) -> Path:
    """
    Собирает одну часть ролика без звука
    """
    kind, what, bars, _, words = FILMS[film][index]
    length = bars * BAR
    source, look = picture(index, kind, what, length, film)
    fade = f"fade=in:st=0:d={FADE},fade=out:st={length - FADE:.3f}:d={FADE}"
    chain = f"[0:v]{look},format=yuv420p,setsar=1"
    place = index // 2 if kind == "host" else index
    for number, (path, start) in enumerate(layers(kind, what, place, words, film), 1):
        source += ["-framerate", FPS, "-i", path]
        chain += (f"[b{number}];[{number}:v]format=rgba,loop={round(length * FPS)}:1,setpts=N/{FPS}/TB,fade=in:st={start:.1f}:d=0.6:alpha=1,"
                  f"fade=out:st={length - 0.7:.3f}:d=0.5:alpha=1[w{number}];"
                  f"[b{number}][w{number}]overlay=format=auto,format=yuv420p")
    ready = FOLDER / f"{film}_part{index:02}.mp4"
    command = [tool("FFMPEG", FFMPEG), "-v", "error", "-y", *source, "-filter_complex", f"{chain},{fade}[v]",
               "-map", "[v]", "-frames:v", round(length * FPS), "-c:v", "libopenh264", "-b:v", "6M", ready]
    subprocess.run([str(c) for c in command], check=True)
    return ready


def assemble(film: str) -> None:
    """
    Монтирует один ролик и кладёт под него музыку
    """
    sections, total = [], 0.0
    for _, _, bars, heat, _ in FILMS[film]:
        sections.append((total, bars, heat))
        total += bars * BAR
    music = FOLDER / f"{film}_music.wav"
    with ThreadPoolExecutor(5) as pool:
        song = pool.submit(compose, sections, total, music)
        parts = list(pool.map(lambda index: part(film, index), range(len(FILMS[film]))))
        song.result()
    order = FOLDER / f"{film}_parts.txt"
    order.write_text("".join(f"file '{p.as_posix()}'\n" for p in parts), encoding="utf-8")
    ready = DIST / f"{film}.mp4"
    command = [tool("FFMPEG", FFMPEG), "-v", "error", "-y", "-f", "concat", "-safe", 0, "-i", order, "-i", music,
               "-map", "0:v", "-map", "1:a", "-c:v", "copy", "-c:a", "aac", "-b:a", "256k",
               "-movflags", "+faststart", "-shortest", ready]
    subprocess.run([str(c) for c in command], check=True)
    print(f"{ready}: {total:.0f} с, {ready.stat().st_size // 2**20} МБ")


def main() -> None:
    """
    Снимает недостающее и собирает ролики
    """
    sys.stdout.reconfigure(encoding="utf-8")
    FOLDER.mkdir(parents=True, exist_ok=True)
    DIST.mkdir(exist_ok=True)
    asked = sys.argv[1:]
    names = [n for n in SHOTS if n in asked or not (FOLDER / f"{n}.avi").exists()]
    if names:
        shoot(names)
    for film in [f for f in FILMS if f in asked] or FILMS:
        assemble(film)


if __name__ == "__main__":
    main()

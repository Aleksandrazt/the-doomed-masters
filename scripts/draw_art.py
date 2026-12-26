# /// script
# requires-python = ">=3.12"
# dependencies = ["numpy", "scipy", "pillow"]
# ///
"""
Рисует временные портреты и фоны демки: гладкий набросок превращается в мозаику из граней

Запуск: uv run scripts/draw_art.py [имя картинки ...]
"""

import math
import random
import sys
import zlib
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage
from scipy.spatial import cKDTree

OUT = Path(__file__).resolve().parent.parent / "src" / "Game" / "assets" / "art"
PORTRAIT = (900, 1200)
SCENE = (1920, 1080)
GOLD = (201, 160, 84)

# Кожа, волосы, одежда, акцент и приметы: по ним персонажа узнают в силуэте
PEOPLE = {
    "dostoevsky": dict(skin=(188, 168, 158), hair=(74, 58, 58), coat=(46, 42, 58),
                       accent=(110, 88, 140), beard="long", hairline="high", cracks=True),
    "raskolnikov": dict(skin=(196, 178, 172), hair=(38, 32, 42), coat=(62, 58, 62),
                        accent=(140, 58, 48), hairline="messy", young=True, ragged=True),
    "sonya": dict(skin=(214, 194, 184), hair=(178, 146, 98), coat=(56, 88, 78),
                  accent=(96, 138, 118), hairline="shawl", woman=True, eyes=(120, 160, 205)),
    "dunya": dict(skin=(214, 190, 178), hair=(92, 62, 48), coat=(52, 44, 72),
                  accent=(206, 200, 206), hairline="up", woman=True, collar=True),
    "svidrigailov": dict(skin=(222, 196, 184), hair=(206, 184, 132), coat=(104, 98, 92),
                         accent=(150, 48, 56), beard="full", eyes=(130, 176, 216),
                         lips=(178, 56, 58), collar=True, cravat=True),
    "gogol": dict(skin=(200, 180, 168), hair=(62, 44, 36), coat=(52, 60, 48),
                  accent=(150, 120, 60), hairline="bob", moustache=True, nose=1.5),
    "tolstoy": dict(skin=(196, 172, 156), hair=(176, 172, 166), coat=(128, 122, 108),
                    accent=(90, 80, 60), beard="huge", hairline="high"),
    "gorky": dict(skin=(190, 160, 140), hair=(66, 50, 42), coat=(48, 42, 42),
                  accent=(170, 70, 40), moustache=True, hat="wide"),
    "andreev": dict(skin=(190, 164, 156), hair=(28, 24, 32), coat=(58, 30, 38),
                    accent=(170, 36, 40), beard="goatee", hairline="messy"),
    "chekhov": dict(skin=(204, 184, 170), hair=(82, 64, 52), coat=(70, 74, 80),
                    accent=(150, 160, 150), beard="goatee", glasses=True, collar=True),
    "pushkin": dict(skin=(176, 142, 122), hair=(42, 30, 28), coat=(38, 56, 84),
                    accent=(200, 170, 90), hairline="curly", sideburns=True, collar=True),
    "lermontov": dict(skin=(194, 170, 156), hair=(36, 28, 30), coat=(72, 34, 40),
                      accent=(196, 160, 80), moustache=True, young=True, collar=True),
    "goncharov": dict(skin=(206, 180, 162), hair=(120, 104, 90), coat=(88, 70, 56),
                      accent=(160, 130, 90), hairline="high", sideburns=True),
    "bulgakov": dict(skin=(208, 188, 172), hair=(120, 96, 64), coat=(36, 38, 46),
                     accent=(190, 190, 190), glasses=True, collar=True, cravat=True),
    "platonov": dict(skin=(190, 164, 146), hair=(70, 58, 50), coat=(84, 78, 64),
                     accent=(120, 110, 80), hat="cap"),
    "ivan": dict(skin=(204, 186, 168), hair=(58, 46, 44), coat=(44, 50, 66),
                 accent=(120, 130, 160), collar=True, eyes=(120, 130, 150)),
    "devil": dict(skin=(196, 178, 158), hair=(104, 92, 84), coat=(104, 74, 48),
                  accent=(150, 120, 80), beard="goatee", collar=True, cravat=True,
                  eyes=(170, 150, 70), nose=1.4),
    "mitya": dict(skin=(200, 166, 146), hair=(52, 36, 30), coat=(128, 116, 104),
                  accent=(150, 60, 50), moustache=True, hairline="messy"),
    "alyosha": dict(skin=(216, 188, 170), hair=(112, 80, 54), coat=(58, 56, 64),
                    accent=(200, 170, 110), hairline="curly", eyes=(110, 120, 130)),
    "grushenka": dict(skin=(222, 194, 178), hair=(96, 62, 44), coat=(96, 34, 44),
                      accent=(200, 150, 90), hairline="up", woman=True, lips=(176, 74, 74)),
    "snegiryov": dict(skin=(194, 166, 146), hair=(150, 104, 62), coat=(92, 84, 62),
                      accent=(130, 110, 70), beard="goatee", hairline="high", ragged=True),
    "kolya": dict(skin=(218, 190, 172), hair=(120, 92, 62), coat=(60, 70, 88),
                  accent=(180, 140, 80), hat="cap"),
    "stavrogin": dict(skin=(222, 206, 198), hair=(24, 20, 26), coat=(28, 28, 36),
                      accent=(150, 40, 60), collar=True, cravat=True, lips=(170, 84, 88),
                      eyes=(150, 170, 190)),
    "liza": dict(skin=(214, 188, 172), hair=(44, 32, 34), coat=(60, 84, 92),
                 accent=(200, 190, 180), hairline="up", woman=True, collar=True),
    "shatov": dict(skin=(206, 180, 158), hair=(196, 160, 100), coat=(70, 62, 58),
                   accent=(120, 90, 60), hairline="messy", eyes=(130, 160, 180)),
    "kirillov": dict(skin=(190, 170, 150), hair=(34, 28, 30), coat=(48, 58, 52),
                     accent=(120, 150, 90), eyes=(60, 48, 40)),
    "verkhovensky": dict(skin=(208, 190, 172), hair=(170, 140, 92), coat=(116, 104, 60),
                         accent=(170, 60, 40), collar=True, nose=1.3, eyes=(140, 140, 90)),
    "tikhon": dict(skin=(206, 182, 160), hair=(156, 146, 136), coat=(40, 36, 44),
                   accent=(190, 156, 84), beard="full", hairline="high"),
    "myshkin": dict(skin=(222, 202, 186), hair=(214, 188, 134), coat=(92, 100, 110),
                    accent=(150, 170, 180), beard="goatee", eyes=(120, 170, 215)),
    "rogozhin": dict(skin=(200, 176, 156), hair=(26, 20, 24), coat=(42, 34, 36),
                     accent=(150, 34, 34), hairline="curly", eyes=(90, 84, 70)),
    "aglaya": dict(skin=(224, 200, 186), hair=(86, 54, 42), coat=(56, 72, 104),
                   accent=(214, 206, 200), hairline="up", woman=True, collar=True,
                   lips=(180, 84, 84)),
    "lizaveta": dict(skin=(210, 182, 162), hair=(128, 116, 108), coat=(86, 48, 76),
                     accent=(200, 160, 90), hairline="up", woman=True, nose=1.2),
    "evgeny": dict(skin=(212, 186, 166), hair=(74, 54, 42), coat=(74, 72, 86),
                   accent=(170, 150, 110), moustache=True, collar=True, cravat=True),
    "varya": dict(skin=(212, 188, 172), hair=(128, 96, 62), coat=(66, 70, 66),
                  accent=(140, 140, 130), hairline="up", woman=True, collar=True),
}


def mosaic(base: Image.Image, points: np.ndarray, rng: np.random.Generator) -> Image.Image:
    """
    Делит картинку на грани вокруг точек и красит каждую средним цветом
    """
    data = np.asarray(base.convert("RGBA")).astype(np.float32)
    height, width = data.shape[:2]
    ys, xs = np.mgrid[0:height, 0:width]
    pixels = np.column_stack([xs.ravel(), ys.ravel()])
    distance, index = cKDTree(points).query(pixels, k=2)
    cell = index[:, 0]
    count = np.maximum(np.bincount(cell, minlength=len(points)), 1)
    flat = data.reshape(-1, 4)
    weight = flat[:, 3] / 255
    weights = np.maximum(np.bincount(cell, weight, len(points)), 1e-3)
    color = np.stack(
        [np.bincount(cell, flat[:, c] * weight, len(points)) / weights for c in range(3)], axis=1
    )
    color *= rng.normal(1.0, 0.09, (len(points), 1))
    color += rng.normal(0, 4.0, (len(points), 3))
    # Каждая грань чуть светлее с одной стороны, как осколок смальты
    angle = rng.uniform(0, 2 * math.pi, len(points))
    offset = pixels - points[cell]
    tilt = offset[:, 0] * np.cos(angle[cell]) + offset[:, 1] * np.sin(angle[cell])
    size = np.sqrt(count)[cell]
    seam = np.clip((distance[:, 1] - distance[:, 0]) / 2.2, 0, 1)
    shade = (1 + 0.16 * tilt / size) * (0.62 + 0.38 * seam)
    result = np.empty_like(flat)
    result[:, :3] = color[cell] * shade[:, None]
    # Край силуэта остаётся гранёным, но без полупрозрачной бахромы
    cover = np.bincount(cell, weight, len(points)) / count
    result[:, 3] = np.where(cover[cell] > 0.5, 255, 0)
    image = np.clip(result, 0, 255).astype(np.uint8).reshape(height, width, 4)
    return Image.fromarray(image, "RGBA")


def scatter(size: tuple[int, int], density: np.ndarray, amount: int, rng) -> np.ndarray:
    """
    Разбрасывает точки: где плотность выше, там грани мельче
    """
    flat = density.ravel() / density.sum()
    chosen = rng.choice(flat.size, amount, replace=False, p=flat)
    return np.column_stack([chosen % size[0], chosen // size[0]]).astype(np.float64)


def edges(image: Image.Image) -> np.ndarray:
    """
    Находит границы форм, чтобы сгустить там грани
    """
    gray = np.asarray(image.convert("L")).astype(np.float32)
    found = np.hypot(ndimage.sobel(gray, 0), ndimage.sobel(gray, 1))
    return ndimage.gaussian_filter(found, 4) / 60


def curve(points: list[tuple[float, float]], steps: int = 14) -> list[tuple[float, float]]:
    """
    Скругляет замкнутую ломаную
    """
    result = []
    n = len(points)
    for i in range(n):
        a, b, c, d = (points[(i + k) % n] for k in (-1, 0, 1, 2))
        for s in range(steps):
            t = s / steps
            result.append(tuple(
                0.5 * (2 * b[k] + (c[k] - a[k]) * t + (2 * a[k] - 5 * b[k] + 4 * c[k] - d[k]) * t**2
                       + (3 * b[k] - a[k] - 3 * c[k] + d[k]) * t**3)
                for k in (0, 1)
            ))
    return result


def dim(color, k: float):
    """
    Затемняет или осветляет цвет
    """
    return tuple(int(min(255, max(0, c * k))) for c in color[:3])


def mirror(points):
    """
    Достраивает правую половину формы по левой
    """
    return points + [(900 - x, y) for x, y in reversed(points)]


def portrait(name: str) -> Image.Image:
    """
    Рисует поясной портрет по приметам персонажа
    """
    look = PEOPLE[name]
    seed = zlib.crc32(name.encode())
    rng, rnd = np.random.default_rng(seed), random.Random(seed)
    image = Image.new("RGBA", PORTRAIT, (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)
    skin, hair, coat, accent = look["skin"], look["hair"], look["coat"], look["accent"]
    woman = look.get("woman", False)
    jaw = 92 if woman else 104
    shoulder = 250 if woman else 330
    kind = look.get("hairline")

    # Волосы за головой
    back = {
        "bob": [(450, 190), (320, 215), (262, 340), (256, 500), (290, 590), (380, 600)],
        "curly": [(450, 170), (330, 190), (262, 280), (258, 400), (300, 490), (380, 520)],
        "messy": [(450, 178), (350, 172), (284, 230), (272, 340), (286, 450), (380, 480)],
        "up": [(450, 140), (380, 150), (306, 230), (288, 350), (310, 460), (390, 480)],
    }.get(kind, [(450, 200), (350, 215), (300, 300), (296, 420), (320, 480), (390, 500)])
    if kind != "shawl":
        draw.polygon(curve(mirror(back)), fill=dim(hair, 0.75))
    if kind == "up":
        draw.ellipse((385, 90, 515, 215), fill=dim(hair, 0.9))

    # Одежда и шея
    body = mirror([(450, 660), (385, 690), (450 - shoulder * 0.72, 770), (450 - shoulder, 850),
                   (450 - shoulder - 50, 1040), (450 - shoulder - 60, 1230), (450, 1230)])
    draw.polygon(body, fill=coat)
    draw.polygon([(388, 560), (512, 560), (530, 730), (450, 800), (370, 730)], fill=dim(skin, 0.62))
    draw.polygon([(376, 690), (450, 1230), (290, 1230), (300, 800)], fill=dim(coat, 0.72))
    draw.polygon([(524, 690), (450, 1230), (610, 1230), (600, 800)], fill=dim(coat, 1.35))
    for i in range(7):
        x = 170 + i * 92
        draw.line([(x, 830 + rnd.randint(0, 60)), (x + rnd.randint(-50, 50), 1200)],
                  fill=accent if i % 3 == 0 else dim(coat, 0.55), width=14)
    if look.get("collar"):
        white = (206, 202, 204)
        draw.polygon([(372, 655), (450, 770), (400, 800), (348, 700)], fill=white)
        draw.polygon([(528, 655), (450, 770), (500, 800), (552, 700)], fill=dim(white, 0.8))
    if look.get("cravat"):
        draw.polygon([(450, 745), (390, 720), (400, 800), (450, 770), (500, 800), (510, 720)],
                     fill=accent)
    if look.get("ragged"):
        for _ in range(9):
            x, y = rnd.randint(170, 730), rnd.randint(860, 1140)
            draw.polygon([(x, y), (x + 60, y + 14), (x + 38, y + 66)], fill=dim(coat, 0.5))

    # Лицо
    face = mirror([(450, 222), (372, 238), (322, 310), (318, 410), (334, 500),
                   (450 - jaw + 26, 580), (418, 634), (450, 644)])
    draw.polygon(curve(face), fill=skin)
    draw.polygon([(326, 440), (400, 470), (394, 590), (346, 540)], fill=dim(skin, 0.74))
    draw.polygon([(574, 440), (506, 470), (510, 590), (556, 540)], fill=dim(skin, 0.6))
    for x in (-1, 1):
        draw.ellipse((450 + x * 62 - 50, 366, 450 + x * 62 + 50, 436), fill=dim(skin, 0.55))
    nose = look.get("nose", 1.0)
    draw.polygon([(442, 390), (462, 390), (450 + 34 * nose, 496 + 14 * nose), (430, 506)],
                 fill=dim(skin, 0.72))
    draw.polygon([(440, 390), (452, 390), (450, 500), (428, 500)], fill=dim(skin, 1.14))
    lips = look.get("lips", dim(skin, 0.62))
    draw.polygon([(408, 556), (450, 545), (492, 556), (450, 574)], fill=lips)

    # Борода и усы
    beards = {
        "long": [(450, 575), (352, 520), (330, 600), (366, 740), (410, 850), (450, 905)],
        "full": [(450, 585), (346, 500), (330, 590), (360, 680), (410, 728), (450, 738)],
        "huge": [(450, 575), (330, 480), (288, 620), (316, 800), (390, 930), (450, 975)],
        "goatee": [(450, 588), (410, 580), (402, 640), (426, 700), (450, 712)],
    }
    if beard := look.get("beard"):
        draw.polygon(curve(mirror(beards[beard])), fill=hair)
        for i in range(16):
            x = 372 + i * 10
            draw.line([(x, 600), (450 + (x - 450) * 0.6, 600 + rnd.randint(60, 230))],
                      fill=dim(hair, rnd.choice((0.6, 1.4))), width=5)
            if beard in ("goatee", "full") and i > 9:
                break
        draw.polygon([(412, 558), (450, 550), (488, 558), (450, 574)], fill=lips)
    if beard or look.get("moustache"):
        draw.polygon(curve([(450, 522), (404, 532), (366, 566), (420, 556), (450, 546),
                            (480, 556), (534, 566), (496, 532)]), fill=dim(hair, 0.85))
    if look.get("sideburns"):
        for x in (-1, 1):
            draw.polygon([(450 + x * 134, 360), (450 + x * 138, 520), (450 + x * 104, 590),
                          (450 + x * 100, 470)], fill=hair)

    # Волосы спереди
    front = {
        "high": [(450, 212), (380, 214), (318, 280), (306, 410), (330, 380), (350, 290), (410, 246)],
        "messy": [(450, 176), (350, 180), (296, 260), (300, 400), (334, 350), (352, 300), (400, 330)],
        "curly": [(450, 166), (340, 190), (280, 280), (300, 400), (334, 340), (380, 280), (430, 292)],
        "up": [(450, 170), (366, 186), (306, 270), (308, 400), (336, 330), (390, 270), (446, 256)],
        "bob": [(450, 190), (340, 212), (280, 330), (290, 520), (330, 480), (336, 330), (420, 270)],
    }.get(kind, [(450, 196), (356, 206), (306, 280), (306, 400), (334, 340), (380, 282), (440, 272)])
    if kind == "shawl":
        shawl = mirror([(450, 150), (340, 176), (262, 300), (250, 480), (290, 640), (210, 800),
                        (330, 800), (330, 600), (312, 420), (340, 300), (400, 256), (450, 250)])
        draw.polygon(curve([(x, y) for x, y in shawl]), fill=coat)
        draw.polygon(curve(face), fill=skin)
        draw.polygon(mirror([(450, 232), (380, 242), (330, 306), (322, 380), (372, 300),
                             (450, 262)]), fill=hair)
        for x in (-1, 1):
            draw.ellipse((450 + x * 60 - 48, 366, 450 + x * 60 + 48, 434), fill=dim(skin, 0.6))
        draw.polygon([(444, 390), (458, 390), (470, 500), (434, 500)], fill=dim(skin, 0.78))
        draw.polygon([(416, 556), (450, 546), (484, 556), (450, 570)], fill=(168, 104, 104))
        draw.polygon([(300, 640), (450, 770), (600, 640), (660, 830), (450, 960), (240, 830)],
                     fill=dim(coat, 1.2))
    else:
        draw.polygon(curve(mirror(front)), fill=hair)
    if kind == "messy":
        for x, y in ((360, 330), (410, 350), (470, 320), (530, 345)):
            draw.polygon([(x - 28, 240), (x + 28, 240), (x + rnd.randint(-14, 14), y)], fill=hair)
    if kind == "curly":
        for _ in range(26):
            x, y = rnd.randint(290, 610), rnd.randint(165, 290)
            draw.ellipse((x - 26, y - 26, x + 26, y + 26), fill=dim(hair, rnd.uniform(0.8, 1.5)))
    if look.get("hat") == "wide":
        draw.polygon(curve(mirror([(450, 110), (350, 124), (320, 230), (450, 236)])),
                     fill=dim(coat, 0.9))
        draw.ellipse((180, 218, 720, 300), fill=dim(coat, 0.7))
    if look.get("hat") == "cap":
        draw.polygon(curve(mirror([(450, 130), (330, 150), (270, 230), (320, 288), (450, 290)])),
                     fill=dim(coat, 0.8))
        draw.polygon([(330, 276), (570, 276), (600, 318), (300, 318)], fill=dim(coat, 0.5))

    # Боковой свет: слева холодное золото, справа фиолетовая тень
    lit = np.asarray(image).astype(np.float32)
    ys, xs = np.mgrid[0:1200, 0:900]
    light = np.clip(1.22 - (xs - 260) / 620 - np.clip(ys - 640, 0, None) / 1500, 0.34, 1.25)
    lit[..., :3] *= light[..., None]
    lit[..., 2] += (1 - np.clip(light, 0, 1)) * 34
    lit[..., 0] += (1 - np.clip(light, 0, 1)) * 14
    base = Image.fromarray(np.clip(lit, 0, 255).astype(np.uint8), "RGBA")
    base = base.filter(ImageFilter.GaussianBlur(3))

    density = 0.10 + edges(base) + 2.2 * np.exp(-(((xs - 450) / 150) ** 2 + ((ys - 430) / 210) ** 2))
    result = mosaic(base, scatter(PORTRAIT, density, 2600, rng), rng)
    details(result, look, rnd)
    return result


def details(image: Image.Image, look: dict, rnd: random.Random) -> None:
    """
    Дорисовывает поверх граней глаза, брови и золотые трещины
    """
    draw = ImageDraw.Draw(image)
    iris = look.get("eyes", (150, 128, 96))
    dark = (22, 16, 26)
    for x in (-1, 1):
        cx = 450 + x * 62
        draw.polygon(curve([(cx - 40, 404), (cx, 380), (cx + 40, 402), (cx, 422)]),
                     fill=(206, 198, 196) if x < 0 else (160, 150, 162))
        draw.ellipse((cx - 19, 382, cx + 19, 420), fill=iris if x < 0 else dim(iris, 0.75))
        draw.ellipse((cx - 9, 392, cx + 9, 410), fill=dark)
        draw.ellipse((cx - 9, 388, cx - 2, 395), fill=(240, 232, 220))
        draw.line(curve([(cx - 42, 404), (cx - 18, 383), (cx + 18, 381), (cx + 42, 402)])[:42],
                  fill=dark, width=6)
        inner, outer = (cx - x * 40, 358), (cx + x * 50, 354)
        draw.line([inner, (cx, 340 if look.get("woman") else 346), outer],
                  fill=dim(look["hair"], 0.6), width=7 if look.get("woman") else 12)
        if look.get("glasses"):
            draw.ellipse((cx - 50, 356, cx + 50, 444), outline=GOLD, width=5)
    if look.get("glasses"):
        draw.line([(438, 396), (462, 396)], fill=GOLD, width=5)
    if look.get("cracks"):
        for start in ((330, 300), (560, 470), (300, 800), (600, 860), (500, 1010), (250, 1000)):
            crack(draw, start, rnd)


def crack(draw: ImageDraw.ImageDraw, start: tuple[int, int], rnd: random.Random) -> None:
    """
    Рисует ветвящуюся золотую трещину, как на повреждённой иконе
    """
    x, y = start
    angle = rnd.uniform(0.8, 2.2)
    for step in range(9):
        nx = x + math.cos(angle) * rnd.randint(16, 34)
        ny = y + math.sin(angle) * rnd.randint(16, 34)
        draw.line([(x, y), (nx, ny)], fill=GOLD, width=max(1, 5 - step // 2))
        if rnd.random() < 0.4:
            side = angle + rnd.choice((-1, 1))
            draw.line([(nx, ny), (nx + math.cos(side) * 26, ny + math.sin(side) * 26)],
                      fill=dim(GOLD, 0.8), width=2)
        x, y, angle = nx, ny, angle + rnd.uniform(-0.6, 0.6)


def glow(image: Image.Image, center, radius: int, color, power: float) -> Image.Image:
    """
    Добавляет мягкое пятно света
    """
    data = np.asarray(image.convert("RGB")).astype(np.float32)
    ys, xs = np.mgrid[0 : data.shape[0], 0 : data.shape[1]]
    distance = np.hypot(xs - center[0], ys - center[1])
    halo = np.exp(-((distance / radius) ** 2)) * power
    data += halo[..., None] * np.array(color, dtype=np.float32)
    return Image.fromarray(np.clip(data, 0, 255).astype(np.uint8)).convert("RGBA")


def gradient(top, bottom) -> Image.Image:
    """
    Заливает фон переходом сверху вниз
    """
    t = np.linspace(0, 1, SCENE[1])[:, None, None]
    column = np.array(top) * (1 - t) + np.array(bottom) * t
    return Image.fromarray(np.repeat(column, SCENE[0], 1).astype(np.uint8)).convert("RGBA")


def yard(rnd: random.Random, outcome: str) -> Image.Image:
    """
    Двор-колодец: стены сходятся к клочку неба, внизу четыре двери и дальняя пятая
    """
    image = gradient((74, 72, 92), (30, 26, 40))
    draw = ImageDraw.Draw(image)
    draw.polygon([(0, 0), (720, 0), (760, 640), (0, 860)], fill=(52, 46, 62))
    draw.polygon([(1920, 0), (1200, 0), (1160, 640), (1920, 860)], fill=(40, 36, 54))
    draw.rectangle((740, 130, 1180, 660), fill=(62, 54, 68))
    draw.polygon([(0, 860), (760, 640), (1160, 640), (1920, 860), (1920, 1080), (0, 1080)],
                 fill=(36, 34, 46))
    glows = []
    for side in (0, 1):
        for column in range(4):
            for row in range(4):
                x = 60 + column * 170
                scale = 1 - column * 0.14
                y = 60 + row * 170 * scale + column * 26
                w, h = 74 * scale, 108 * scale
                left = x if side == 0 else 1920 - x - w
                lit = outcome == "lazarus" and rnd.random() < 0.3 or (side, column, row) == (0, 2, 1)
                if outcome == "spider":
                    lit = False
                draw.rectangle((left, y, left + w, y + h),
                               fill=(214, 160, 78) if lit else (24, 22, 34))
                draw.line([(left + w / 2, y), (left + w / 2, y + h)], fill=(40, 34, 44), width=6)
                if lit:
                    glows.append((left + w / 2, y + h / 2))
    for x, y in ((180, 610), (480, 545), (1280, 545), (1590, 610)):
        draw.rectangle((x - 14, y - 14, x + 164, y + 274), fill=(28, 24, 34))
        draw.rectangle((x, y, x + 150, y + 270), fill=(74, 50, 46))
        draw.line([(x + 75, y), (x + 75, y + 270)], fill=(44, 30, 32), width=6)
    draw.pieslice((880, 400, 1040, 560), 180, 360, fill=(16, 14, 22))
    draw.rectangle((880, 478, 1040, 650), fill=(16, 14, 22))
    draw.polygon([(975, 440), (1040, 480), (1040, 650), (975, 650)], fill=(130, 116, 160))
    for _ in range(26):
        x, y, w = rnd.randint(60, 1860), rnd.randint(890, 1060), rnd.randint(60, 240)
        draw.ellipse((x, y, x + w, y + w * 0.13), fill=rnd.choice(((70, 68, 92), (92, 78, 74))))
    for _ in range(50):
        x, y = rnd.randint(0, 1900), rnd.randint(0, 500)
        draw.line([(x, y), (x + rnd.randint(-6, 6), y + rnd.randint(80, 260))],
                  fill=(34, 30, 44), width=rnd.randint(3, 10))
    for center in glows:
        image = glow(image, center, 120, (150, 96, 30), 0.75)
    return glow(image, (960, 60), 420, (60, 60, 90), 0.5)


def stairs(rnd: random.Random) -> Image.Image:
    """
    Чёрная лестница: марш уходит вверх к двери, внизу коптит лампа
    """
    image = gradient((40, 34, 44), (22, 18, 28))
    draw = ImageDraw.Draw(image)
    draw.polygon([(0, 0), (620, 0), (620, 760), (0, 1080)], fill=(64, 56, 52))
    draw.rectangle((620, 0, 1920, 560), fill=(82, 74, 58))
    draw.rectangle((1240, 60, 1520, 520), fill=(44, 32, 34))
    draw.rectangle((1262, 82, 1498, 520), fill=(92, 58, 46))
    draw.rectangle((1320, 170, 1440, 220), fill=(190, 172, 130))
    for i in range(11):
        y = 520 + i * 52
        left = 1120 - i * 105
        draw.polygon([(left, y), (1920, y), (1920, y + 30), (left - 40, y + 30)],
                     fill=(104, 92, 84))
        draw.polygon([(left - 40, y + 30), (1920, y + 30), (1920, y + 56), (left - 40, y + 56)],
                     fill=(44, 38, 46))
    draw.line([(80, 900), (1090, 330)], fill=(38, 28, 32), width=26)
    for i in range(12):
        x = 100 + i * 88
        draw.line([(x, 890 - i * 50), (x, 1080 - i * 46)], fill=(34, 28, 34), width=10)
    for _ in range(40):
        x, y = rnd.randint(0, 1900), rnd.randint(0, 420)
        draw.line([(x, y), (x, y + rnd.randint(60, 200))], fill=(56, 50, 48), width=8)
    draw.ellipse((770, 200, 810, 260), fill=(255, 214, 130))
    image = glow(image, (790, 230), 420, (190, 128, 44), 0.75)
    return glow(image, (1380, 540), 200, (120, 80, 40), 0.3)


def room(rnd: random.Random) -> Image.Image:
    """
    Каморка под крышей: скошенный потолок, жёлтые обои, диван и топор
    """
    image = gradient((116, 96, 52), (88, 70, 44))
    draw = ImageDraw.Draw(image)
    for x in range(0, 1920, 64):
        draw.line([(x, 0), (x, 800)], fill=(98, 80, 44), width=12)
    for _ in range(16):
        x, y = rnd.randint(0, 1800), rnd.randint(120, 620)
        draw.polygon([(x, y), (x + 80, y + 10), (x + 60, y + 130), (x + 14, y + 90)],
                     fill=(62, 52, 46))
    draw.polygon([(0, 0), (1920, 0), (1920, 90), (1100, 150), (0, 420)], fill=(50, 42, 46))
    draw.polygon([(0, 800), (1920, 760), (1920, 1080), (0, 1080)], fill=(50, 38, 38))
    for i in range(9):
        draw.line([(i * 240, 800 - i * 4), (i * 300 - 260, 1080)], fill=(34, 26, 30), width=8)
    draw.rectangle((1330, 230, 1590, 560), fill=(38, 30, 34))
    draw.rectangle((1350, 250, 1570, 540), fill=(110, 118, 140))
    draw.line([(1460, 250), (1460, 540)], fill=(38, 30, 34), width=14)
    draw.line([(1350, 380), (1570, 380)], fill=(38, 30, 34), width=14)
    draw.polygon([(120, 600), (860, 580), (900, 700), (900, 850), (100, 880)], fill=(70, 44, 44))
    draw.polygon([(100, 720), (900, 700), (900, 770), (100, 800)], fill=(98, 62, 56))
    draw.polygon([(1180, 700), (1700, 690), (1740, 740), (1150, 752)], fill=(82, 56, 44))
    for x in (1200, 1680):
        draw.rectangle((x, 740, x + 22, 930), fill=(50, 34, 32))
    draw.line([(930, 930), (1100, 850)], fill=(126, 88, 58), width=18)
    draw.polygon([(1075, 822), (1150, 800), (1160, 872), (1108, 878)], fill=(160, 162, 174))
    draw.rectangle((1420, 636, 1436, 694), fill=(226, 214, 186))
    draw.ellipse((1416, 600, 1440, 640), fill=(255, 220, 140))
    image = glow(image, (1428, 610), 330, (170, 110, 36), 0.7)
    return glow(image, (1460, 390), 300, (40, 50, 90), 0.5)


def square(rnd: random.Random) -> Image.Image:
    """
    Душная площадь: перекрёсток, купол в мареве, лужи и редкие прохожие
    """
    image = gradient((132, 112, 84), (64, 54, 62))
    draw = ImageDraw.Draw(image)
    draw.rectangle((880, 330, 1080, 660), fill=(96, 84, 82))
    draw.pieslice((870, 210, 1090, 450), 180, 360, fill=(122, 104, 82))
    draw.line([(980, 130), (980, 220)], fill=GOLD, width=10)
    draw.line([(956, 164), (1004, 164)], fill=GOLD, width=8)
    for side in (0, 1):
        for i in range(4):
            near = i * 190
            left = near if side == 0 else 1920 - near - 230
            top = 90 + i * 95
            draw.rectangle((left, top, left + 230, 700), fill=dim((78, 66, 68), 1 + i * 0.12))
            for row in range(5):
                for column in range(3):
                    x, y = left + 28 + column * 66, top + 46 + row * 96
                    if y < 620:
                        fill = (200, 156, 84) if rnd.random() < 0.13 else (44, 38, 48)
                        draw.rectangle((x, y, x + 34, y + 54), fill=fill)
    draw.polygon([(0, 700), (1920, 700), (1920, 1080), (0, 1080)], fill=(70, 60, 62))
    draw.polygon([(860, 700), (1100, 700), (1500, 1080), (420, 1080)], fill=(98, 84, 76))
    draw.polygon([(0, 780), (1920, 760), (1920, 850), (0, 880)], fill=(98, 84, 76))
    for x, h in ((300, 170), (380, 150), (620, 120), (1290, 120), (1510, 165), (1700, 190)):
        y = 700 + h * 0.6
        draw.polygon([(x - h * 0.2, y), (x - h * 0.13, y - h * 0.75), (x + h * 0.13, y - h * 0.75),
                      (x + h * 0.2, y)], fill=(36, 30, 40))
        draw.ellipse((x - h * 0.1, y - h, x + h * 0.1, y - h * 0.74), fill=(36, 30, 40))
    for _ in range(14):
        x, y = rnd.randint(100, 1700), rnd.randint(860, 1050)
        draw.ellipse((x, y, x + 190, y + 24), fill=(140, 120, 96))
    return glow(image, (980, 330), 520, (120, 88, 30), 0.5)


def window(draw: ImageDraw.ImageDraw, box, glass, frame=(34, 28, 36)) -> None:
    """
    Окно с переплётом
    """
    x0, y0, x1, y1 = box
    draw.rectangle((x0 - 16, y0 - 16, x1 + 16, y1 + 16), fill=frame)
    draw.rectangle(box, fill=glass)
    draw.line([((x0 + x1) / 2, y0), ((x0 + x1) / 2, y1)], fill=frame, width=12)
    draw.line([(x0, (y0 + y1) / 2), (x1, (y0 + y1) / 2)], fill=frame, width=12)


def boards(draw: ImageDraw.ImageDraw, top: int, color) -> None:
    """
    Дощатый пол, уходящий вглубь
    """
    draw.rectangle((0, top, 1920, 1080), fill=color)
    for i in range(-8, 18):
        draw.line([(960 + (i - 5) * 130, top), (960 + (i - 5) * 330, 1080)],
                  fill=dim(color, 0.7), width=8)


def house(rnd: random.Random) -> Image.Image:
    """
    Зала старого дома Карамазовых: длинный стол, пустой стул, догоревшие свечи
    """
    image = gradient((74, 52, 50), (50, 36, 40))
    draw = ImageDraw.Draw(image)
    for x in range(0, 1920, 120):
        draw.line([(x, 0), (x, 700)], fill=(62, 42, 44), width=20)
    window(draw, (180, 120, 430, 520), (72, 84, 118))
    draw.rectangle((1380, 90, 1640, 420), fill=(120, 92, 46))
    draw.rectangle((1404, 114, 1616, 396), fill=(44, 34, 38))
    boards(draw, 700, (58, 40, 38))
    draw.rectangle((880, 380, 1040, 700), fill=(48, 32, 32))
    draw.rectangle((900, 400, 1020, 520), fill=(104, 46, 44))
    draw.polygon([(420, 690), (1500, 690), (1640, 800), (280, 800)], fill=(142, 126, 112))
    draw.polygon([(280, 800), (1640, 800), (1630, 850), (290, 850)], fill=(98, 84, 80))
    lights = ((640, 560), (720, 590), (1220, 570))
    for x, y in lights:
        draw.rectangle((x - 9, y, x + 9, 720), fill=(214, 200, 170))
        draw.ellipse((x - 12, y - 44, x + 12, y), fill=(255, 220, 140))
    for x in (520, 1360, 980):
        draw.ellipse((x - 60, 716, x + 60, 752), fill=(184, 176, 176))
    for x, y in lights:
        image = glow(image, (x, y), 260, (150, 90, 34), 0.55)
    return image


def izba(rnd: random.Random) -> Image.Image:
    """
    Изба Снегирёвых: печь, верёвка с бельём, лавка и маленькие сапожки
    """
    image = gradient((104, 80, 56), (74, 56, 46))
    draw = ImageDraw.Draw(image)
    for y in range(0, 740, 92):
        draw.line([(0, y), (1920, y)], fill=(70, 50, 40), width=14)
    draw.polygon([(60, 160), (520, 160), (560, 760), (40, 760)], fill=(176, 162, 146))
    draw.pieslice((190, 420, 410, 640), 180, 360, fill=(40, 28, 28))
    draw.rectangle((190, 528, 410, 680), fill=(40, 28, 28))
    draw.ellipse((240, 590, 360, 680), fill=(232, 120, 40))
    window(draw, (1180, 180, 1420, 470), (150, 156, 172))
    draw.line([(540, 150), (1920, 90)], fill=(50, 40, 40), width=8)
    for i, color in enumerate(((160, 150, 140), (110, 90, 100), (150, 120, 90), (90, 104, 110))):
        x = 640 + i * 130
        y = 146 - i * 6
        draw.polygon([(x, y), (x + 96, y - 4), (x + 88, y + 190), (x + 12, y + 180)], fill=color)
    boards(draw, 760, (84, 62, 48))
    draw.polygon([(1040, 660), (1860, 650), (1900, 700), (1020, 712)], fill=(118, 84, 56))
    for x in (1080, 1800):
        draw.rectangle((x, 708, x + 30, 850), fill=(78, 54, 40))
    for x in (1240, 1300):
        draw.polygon([(x, 590), (x + 34, 590), (x + 36, 640), (x + 58, 662), (x, 662)],
                     fill=(150, 92, 54))
    image = glow(image, (300, 620), 380, (190, 96, 30), 0.65)
    return glow(image, (1300, 330), 300, (70, 76, 90), 0.5)


def manor(rnd: random.Random) -> Image.Image:
    """
    Пустая зала у реки перед рассветом: высокие окна, зеркало, одна свеча
    """
    image = gradient((48, 52, 78), (34, 32, 50))
    draw = ImageDraw.Draw(image)
    for i in range(4):
        x = 150 + i * 330
        window(draw, (x, 70, x + 190, 620), dim((96, 108, 146), 0.8 + i * 0.12), (30, 30, 46))
        draw.rectangle((x, 440, x + 190, 470), fill=(150, 124, 132))
    draw.rectangle((1540, 120, 1780, 620), fill=(150, 118, 62))
    draw.rectangle((1564, 144, 1756, 596), fill=(68, 76, 104))
    draw.ellipse((1620, 230, 1700, 340), fill=(98, 100, 124))
    draw.polygon([(1590, 596), (1610, 390), (1710, 390), (1730, 596)], fill=(88, 90, 116))
    boards(draw, 700, (52, 46, 62))
    for i in range(4):
        x = 150 + i * 330
        draw.polygon([(x, 710), (x + 190, 710), (x + 60, 1060), (x - 220, 1060)],
                     fill=(78, 76, 102))
    draw.polygon([(1240, 640), (1420, 640), (1440, 670), (1220, 670)], fill=(84, 58, 50))
    draw.rectangle((1318, 668, 1342, 860), fill=(64, 44, 42))
    draw.rectangle((1322, 570, 1338, 640), fill=(220, 208, 180))
    draw.ellipse((1318, 530, 1342, 572), fill=(255, 218, 140))
    return glow(image, (1330, 550), 240, (170, 104, 40), 0.7)


def cell(rnd: random.Random) -> Image.Image:
    """
    Каменная келья или палата: свод, решётка, лампадка, узкая койка
    """
    image = gradient((92, 86, 92), (58, 52, 62))
    draw = ImageDraw.Draw(image)
    for row in range(8):
        for column in range(12):
            x = column * 180 - (row % 2) * 90
            draw.rectangle((x + 5, row * 94 + 5, x + 174, row * 94 + 88),
                           fill=dim((92, 86, 92), rnd.uniform(0.85, 1.12)))
    draw.polygon([(0, 0), (1920, 0), (1920, 420), (1700, 150), (960, 50), (220, 150), (0, 420)],
                 fill=(50, 44, 56))
    draw.rectangle((820, 190, 1100, 500), fill=(38, 34, 44))
    draw.rectangle((840, 210, 1080, 480), fill=(130, 146, 176))
    for x in (890, 950, 1010):
        draw.line([(x, 210), (x, 480)], fill=(38, 34, 44), width=14)
    boards(draw, 740, (60, 50, 52))
    draw.polygon([(80, 640), (760, 640), (800, 720), (60, 720)], fill=(140, 130, 124))
    draw.rectangle((60, 720, 800, 760), fill=(74, 56, 48))
    for x in (80, 760):
        draw.rectangle((x, 760, x + 24, 880), fill=(60, 44, 40))
    draw.polygon([(1240, 660), (1720, 650), (1760, 700), (1210, 712)], fill=(104, 72, 50))
    for x in (1260, 1680):
        draw.rectangle((x, 706, x + 24, 880), fill=(66, 46, 38))
    draw.polygon([(1380, 652), (1500, 648), (1512, 676), (1376, 680)], fill=(206, 200, 190))
    draw.rectangle((1500, 220, 1600, 350), fill=(150, 116, 56))
    draw.rectangle((1514, 234, 1586, 336), fill=(86, 50, 40))
    draw.ellipse((1536, 390, 1564, 426), fill=(255, 190, 110))
    image = glow(image, (1550, 400), 280, (170, 100, 40), 0.65)
    return glow(image, (960, 340), 340, (60, 70, 100), 0.5)


def dark_room(rnd: random.Random) -> Image.Image:
    """
    Тёмный дом: закрытые ставни, тяжёлая портьера, щель света на полу
    """
    image = gradient((40, 44, 44), (24, 22, 30))
    draw = ImageDraw.Draw(image)
    for x in range(0, 1920, 150):
        draw.line([(x, 0), (x, 720)], fill=(32, 36, 36), width=34)
    for left in (240, 1180):
        draw.rectangle((left - 20, 110, left + 280, 600), fill=(20, 18, 24))
        for row in range(11):
            draw.rectangle((left, 130 + row * 42, left + 260, 160 + row * 42), fill=(54, 46, 44))
        draw.rectangle((left + 124, 130, left + 136, 590), fill=(206, 170, 96))
    draw.polygon([(640, 40), (1080, 40), (1060, 740), (660, 740)], fill=(46, 62, 50))
    for i in range(7):
        x = 670 + i * 60
        draw.line([(x, 40), (x + rnd.randint(-10, 10), 740)], fill=(30, 44, 36), width=16)
    boards(draw, 730, (44, 34, 34))
    for left in (240, 1180):
        draw.polygon([(left + 120, 740), (left + 140, 740), (left + 60, 1080), (left - 30, 1080)],
                     fill=(150, 116, 66))
    draw.rectangle((1560, 180, 1780, 470), fill=(110, 84, 44))
    draw.rectangle((1580, 200, 1760, 450), fill=(40, 40, 44))
    draw.polygon([(120, 850), (820, 830), (900, 900), (80, 930)], fill=(70, 50, 54))
    image = glow(image, (370, 380), 260, (110, 80, 34), 0.55)
    return glow(image, (1310, 380), 260, (110, 80, 34), 0.55)


def dacha(rnd: random.Random) -> Image.Image:
    """
    Дачи под дождём: мокрый парк, зелёная скамейка, размытая дорога
    """
    image = gradient((112, 122, 134), (66, 78, 72))
    draw = ImageDraw.Draw(image)
    for i in range(30):
        x, y = rnd.randint(-60, 1900), rnd.randint(120, 430)
        size = rnd.randint(90, 210)
        draw.ellipse((x, y, x + size, y + size * 0.9), fill=dim((66, 94, 70), rnd.uniform(0.7, 1.2)))
    draw.polygon([(1180, 300), (1420, 170), (1660, 300)], fill=(108, 60, 54))
    draw.rectangle((1210, 300, 1630, 590), fill=(178, 162, 126))
    for x in (1250, 1380, 1510):
        draw.rectangle((x, 360, x + 76, 480), fill=(222, 176, 96) if x == 1380 else (60, 62, 76))
    draw.rectangle((0, 580, 1920, 1080), fill=(74, 90, 64))
    draw.polygon([(880, 580), (1040, 580), (1540, 1080), (360, 1080)], fill=(130, 112, 92))
    for x, width in ((90, 60), (560, 44), (1000, 34), (1760, 70)):
        draw.polygon([(x, 0), (x + width, 0), (x + width * 1.3, 700), (x - width * 0.3, 700)],
                     fill=(52, 46, 50))
    for y in (600, 644, 700):
        draw.rectangle((150, y, 620, y + 26), fill=(70, 124, 84))
    for x in (180, 570):
        draw.rectangle((x, 590, x + 22, 800), fill=(44, 62, 54))
    for _ in range(12):
        x, y = rnd.randint(420, 1400), rnd.randint(680, 1050)
        draw.ellipse((x, y, x + 180, y + 26), fill=(164, 168, 176))
    return glow(image, (1418, 420), 220, (130, 84, 30), 0.5)


def scene(name: str) -> Image.Image:
    """
    Собирает фон и превращает его в мозаику
    """
    seed = zlib.crc32(name.encode())
    painters = {
        "yard": lambda r: yard(r, "start"),
        "yard_lazarus": lambda r: yard(r, "lazarus"),
        "yard_spider": lambda r: yard(r, "spider"),
        "stairs": stairs, "room": room, "square": square, "house": house, "izba": izba,
        "manor": manor, "cell": cell, "dark_room": dark_room, "dacha": dacha,
    }
    # Двор во всех вариантах один и тот же, меняются только окна
    layout = random.Random(7 if name.startswith("yard") else seed)
    base = painters[name](layout).filter(ImageFilter.GaussianBlur(3))
    rng = np.random.default_rng(7 if name.startswith("yard") else seed)
    density = 0.16 + edges(base)
    points = scatter(SCENE, density, 7000, rng)
    result = mosaic(base, points, rng).convert("RGB")
    return Image.blend(result, base.convert("RGB"), 0.25)


SCENES = ("yard", "yard_lazarus", "yard_spider", "stairs", "room", "square",
          "house", "izba", "manor", "cell", "dark_room", "dacha")


def save(name: str) -> str:
    """
    Рисует одну картинку и кладёт её в игру
    """
    image = scene(name) if name in SCENES else portrait(name)
    path = OUT / f"{name}.webp"
    image.save(path, quality=88, method=4)
    return f"{path.name}: {path.stat().st_size // 1024} КБ"


def main() -> None:
    """
    Рисует указанные картинки, а без указаний все
    """
    sys.stdout.reconfigure(encoding="utf-8")
    OUT.mkdir(parents=True, exist_ok=True)
    names = sys.argv[1:] or [*PEOPLE, *SCENES]
    with ProcessPoolExecutor(max_workers=4) as pool:
        for line in pool.map(save, names):
            print(line)


if __name__ == "__main__":
    main()

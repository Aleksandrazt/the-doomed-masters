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
    # Гоголь: Вий, Панночка и прочие
    "khoma": dict(skin=(206, 172, 146), hair=(92, 66, 44), coat=(58, 54, 66),
                  accent=(130, 110, 70), hairline="messy", moustache=True, young=True),
    "pannochka": dict(skin=(214, 220, 222), hair=(22, 20, 28), coat=(196, 200, 206),
                      accent=(96, 130, 150), hairline="loose", woman=True, lips=(150, 40, 52),
                      eyes=(214, 220, 224)),
    "viy": dict(skin=(104, 104, 100), hair=(54, 44, 36), coat=(44, 36, 30),
                accent=(92, 74, 50), beard="huge", hairline="messy", nose=1.7, lids=True),
    "vakula": dict(skin=(206, 168, 142), hair=(36, 28, 28), coat=(120, 84, 56),
                   accent=(180, 60, 44), moustache=True, hairline="curly", soot=True),
    "false_vakula": dict(skin=(232, 190, 158), hair=(24, 18, 22), coat=(150, 58, 44),
                         accent=(230, 184, 90), moustache=True, hairline="curly",
                         lips=(190, 70, 70), eyes=(214, 150, 50), collar=True),
    "oksana": dict(skin=(226, 192, 172), hair=(40, 28, 30), coat=(214, 206, 196),
                   accent=(186, 52, 48), hairline="wreath", woman=True, lips=(186, 66, 66),
                   eyes=(92, 66, 48)),
    "horned": dict(skin=(120, 96, 84), hair=(40, 30, 30), coat=(66, 48, 44),
                   accent=(170, 90, 50), beard="goatee", hairline="messy", snout=True,
                   horns=True, eyes=(226, 180, 60)),
    "chichikov": dict(skin=(226, 194, 172), hair=(104, 78, 56), coat=(132, 56, 40),
                      accent=(214, 170, 110), hairline="high", collar=True, cravat=True,
                      sideburns=True),
    "manilov": dict(skin=(230, 206, 188), hair=(196, 166, 118), coat=(92, 116, 108),
                    accent=(200, 200, 170), hairline="curly", collar=True, eyes=(130, 170, 206)),
    "korobochka": dict(skin=(206, 178, 156), hair=(150, 144, 140), coat=(112, 82, 74),
                       accent=(170, 140, 90), hairline="shawl", woman=True, nose=1.3),
    "sobakevich": dict(skin=(190, 132, 104), hair=(58, 42, 34), coat=(86, 60, 40),
                       accent=(120, 90, 56), hairline="messy", nose=1.6, sideburns=True),
    "buyer": dict(skin=(196, 190, 192), hair=(86, 82, 90), coat=(52, 50, 60),
                  accent=(160, 150, 130), hairline="high", collar=True, cravat=True,
                  sideburns=True, eyes=(196, 196, 200)),
    "kovalyov": dict(skin=(224, 188, 166), hair=(70, 52, 40), coat=(48, 66, 88),
                     accent=(196, 160, 80), hairline="high", sideburns=True, collar=True, nose=0),
    "nose": dict(skin=(216, 168, 144), hair=(60, 44, 40), coat=(32, 44, 72), accent=GOLD),
    "akaky": dict(skin=(204, 178, 158), hair=(150, 120, 88), coat=(104, 98, 74),
                  accent=(120, 90, 60), hairline="high", eyes=(140, 150, 160), ragged=True),
    "chartkov": dict(skin=(212, 186, 168), hair=(92, 60, 40), coat=(66, 50, 84),
                     accent=(200, 150, 80), hairline="bob", beard="goatee", cravat=True),
    "moneylender": dict(skin=(146, 108, 80), hair=(52, 44, 44), coat=(110, 44, 40),
                        accent=(214, 166, 76), beard="full", hat="turban", eyes=(240, 206, 90)),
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
    if name == "nose":
        return walking_nose(name)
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
        "loose": [(450, 170), (330, 190), (250, 320), (226, 560), (190, 860), (330, 900)],
        "wreath": [(450, 160), (350, 180), (290, 280), (276, 440), (300, 560), (390, 560)],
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
    # Нулевой нос — это Ковалёв: место посреди лица совершенно гладкое
    if nose:
        draw.polygon([(442, 390), (462, 390), (450 + 34 * nose, 496 + 14 * nose), (430, 506)],
                     fill=dim(skin, 0.72))
        draw.polygon([(440, 390), (452, 390), (450, 500), (428, 500)], fill=dim(skin, 1.14))
    if look.get("snout"):
        draw.ellipse((396, 440, 504, 532), fill=dim(skin, 1.35))
        for x in (428, 472):
            draw.ellipse((x - 11, 470, x + 11, 502), fill=dim(skin, 0.35))
    if look.get("soot"):
        for x, y in ((350, 500), (536, 460), (400, 610)):
            draw.ellipse((x - 26, y - 14, x + 26, y + 14), fill=(60, 48, 48))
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
        "loose": [(450, 180), (350, 196), (290, 300), (270, 520), (318, 480), (334, 340), (440, 240)],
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
    if kind == "wreath":
        for i in range(13):
            x, y = 306 + i * 24, 262 - math.sin(i / 12 * math.pi) * 74
            color = ((192, 48, 46), (226, 180, 70), (70, 110, 160), (232, 226, 216))[i % 4]
            draw.ellipse((x - 22, y - 22, x + 22, y + 22), fill=color)
        for x, color in ((262, (192, 48, 46)), (290, (226, 180, 70)), (616, (70, 110, 160))):
            draw.line([(x, 330), (x - 14, 760)], fill=color, width=15)
        for y in range(690, 900, 34):
            draw.ellipse((420, y, 480, y + 26), fill=(186, 44, 44))
    if look.get("horns"):
        for x in (-1, 1):
            draw.polygon(curve([(450 + x * 70, 210), (450 + x * 130, 160), (450 + x * 150, 70),
                                (450 + x * 110, 120), (450 + x * 40, 176)]), fill=(206, 186, 150))
            draw.polygon([(450 + x * 130, 330), (450 + x * 214, 270), (450 + x * 140, 420)],
                         fill=dim(skin, 0.8))
    if look.get("hat") == "turban":
        draw.polygon(curve(mirror([(450, 90), (330, 120), (270, 220), (310, 296), (450, 306)])),
                     fill=(206, 176, 120))
        for i in range(5):
            draw.line([(290, 240 - i * 26), (610, 280 - i * 40)], fill=(150, 112, 66), width=10)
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
    if look.get("lids"):
        heavy_lids(draw, look, rnd)
        return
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


def heavy_lids(draw: ImageDraw.ImageDraw, look: dict, rnd: random.Random) -> None:
    """
    Веки Вия: глаз не видно, тяжёлые складки свисают до самой земли
    """
    for x in (-1, 1):
        cx = 450 + x * 66
        draw.polygon([(cx - 50, 376), (cx + 50, 376), (cx + 46 + x * 30, 760), (cx + x * 40, 1190),
                      (cx - 40 + x * 26, 780)], fill=dim(look["skin"], 0.86 if x < 0 else 0.62))
        for i in range(6):
            left = cx - 40 + i * 16
            draw.line([(left, 390), (left + x * 24 + rnd.randint(-8, 8), rnd.randint(700, 1150))],
                      fill=dim(look["skin"], 0.45), width=5)
        draw.line([(cx - 54, 376), (cx + 54, 376)], fill=(30, 26, 28), width=12)


def walking_nose(name: str) -> Image.Image:
    """
    Господин Нос: мундир, шитый золотом, треуголка, а вместо лица сам нос
    """
    look = PEOPLE[name]
    rng = np.random.default_rng(zlib.crc32(name.encode()))
    image = Image.new("RGBA", PORTRAIT, (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)
    skin, coat = look["skin"], look["coat"]
    draw.polygon(mirror([(450, 690), (330, 710), (190, 780), (110, 880), (80, 1230), (450, 1230)]),
                 fill=coat)
    draw.polygon(mirror([(450, 660), (330, 640), (300, 790), (450, 850)]), fill=(166, 44, 44))
    for i in range(6):
        y = 860 + i * 62
        draw.line([(320, y), (580, y)], fill=GOLD, width=12)
        draw.ellipse((432, y - 18, 468, y + 18), fill=(240, 206, 120))
    for x in (-1, 1):
        draw.ellipse((450 + x * 270 - 84, 770, 450 + x * 270 + 84, 850), fill=GOLD)
        for i in range(8):
            left = 450 + x * 270 - 74 + i * 21
            draw.line([(left, 820), (left, 910)], fill=dim(GOLD, 0.75), width=8)
    draw.polygon(curve([(410, 236), (490, 236), (520, 360), (560, 480), (640, 580), (620, 680),
                        (530, 700), (450, 716), (360, 700), (280, 676), (270, 590), (350, 480),
                        (384, 360)]), fill=skin)
    draw.polygon(curve([(420, 250), (452, 250), (450, 470), (420, 600), (360, 640), (370, 520)]),
                 fill=dim(skin, 1.2))
    draw.polygon([(500, 300), (600, 560), (630, 640), (540, 560)], fill=dim(skin, 0.72))
    for x in (-1, 1):
        draw.ellipse((450 + x * 88 - 44, 640, 450 + x * 88 + 44, 694), fill=(76, 40, 40))
    draw.polygon(curve([(200, 250), (450, 90), (700, 250), (560, 262), (450, 236), (340, 262)]),
                 fill=(28, 26, 38))
    draw.line([(250, 240), (450, 116), (650, 240)], fill=GOLD, width=10)
    base = image.filter(ImageFilter.GaussianBlur(3))
    density = 0.12 + edges(base)
    return mosaic(base, scatter(PORTRAIT, density, 2600, rng), rng)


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


def snow_ground(draw: ImageDraw.ImageDraw, top: int, rnd: random.Random) -> None:
    """
    Сугробы и синие тени на них
    """
    draw.rectangle((0, top, 1920, 1080), fill=(150, 162, 190))
    for _ in range(26):
        x, y, w = rnd.randint(-100, 1800), rnd.randint(top, 1050), rnd.randint(160, 420)
        draw.ellipse((x, y, x + w, y + w * 0.16),
                     fill=rnd.choice(((186, 196, 216), (124, 136, 170), (206, 212, 224))))


def stars(draw: ImageDraw.ImageDraw, rnd: random.Random, bottom: int, amount: int) -> None:
    """
    Звёзды разной яркости
    """
    for _ in range(amount):
        x, y, r = rnd.randint(0, 1920), rnd.randint(0, bottom), rnd.randint(2, 6)
        draw.ellipse((x - r, y - r, x + r, y + r), fill=(236, 226, 190))


def street(rnd: random.Random) -> Image.Image:
    """
    Улица Гоголя: слева хутор и церковь на пригорке, справа проспект, а плетень один на всех
    """
    image = gradient((60, 54, 92), (196, 122, 86))
    draw = ImageDraw.Draw(image)
    stars(draw, rnd, 260, 40)
    draw.polygon([(0, 560), (240, 500), (520, 620), (960, 650), (1920, 640), (1920, 1080), (0, 1080)],
                 fill=(74, 76, 60))
    # Церковь
    draw.polygon([(90, 400), (330, 400), (330, 690), (90, 690)], fill=(58, 48, 50))
    draw.polygon([(70, 410), (210, 270), (350, 410)], fill=(40, 34, 42))
    draw.rectangle((180, 200, 240, 300), fill=(58, 48, 50))
    draw.ellipse((168, 130, 252, 226), fill=(50, 62, 58))
    draw.line([(210, 60), (210, 140)], fill=GOLD, width=8)
    draw.line([(190, 90), (230, 90)], fill=GOLD, width=7)
    for x in (120, 264):
        draw.rectangle((x, 460, x + 40, 540), fill=(20, 26, 26))
        for _ in range(6):
            y = rnd.randint(450, 540)
            draw.line([(x - 12, y), (x + 54, y + rnd.randint(-40, 40))], fill=(60, 82, 48), width=7)
    # Кузница: дым из трубы, а над крышей пустое место вместо месяца
    draw.rectangle((470, 520, 750, 690), fill=(190, 172, 146))
    draw.polygon([(436, 534), (610, 400), (786, 534)], fill=(118, 90, 56))
    draw.rectangle((672, 380, 712, 470), fill=(86, 66, 60))
    draw.rectangle((500, 566, 576, 640), fill=(238, 130, 50))
    for i in range(7):
        r = 22 + i * 9
        draw.ellipse((690 + i * 16 - r, 350 - i * 38 - r, 690 + i * 16 + r, 350 - i * 38 + r),
                     fill=(92 + i * 8, 80 + i * 6, 104 + i * 4))
    draw.ellipse((548, 90, 668, 210), fill=(44, 38, 72))
    # Дорога и тройка
    draw.polygon([(900, 630), (980, 630), (1180, 1080), (560, 1080)], fill=(128, 104, 86))
    for i, x in enumerate((868, 906, 944)):
        draw.ellipse((x, 590, x + 34, 612), fill=(38, 30, 36))
        draw.line([(x + 28, 596), (x + 42, 572)], fill=(38, 30, 36), width=9)
        for leg in (4, 28):
            draw.line([(x + leg, 606), (x + leg, 634)], fill=(38, 30, 36), width=5)
    draw.polygon([(990, 590), (1050, 582), (1046, 616), (996, 618)], fill=(70, 44, 40))
    # Трактир
    draw.rectangle((1110, 470, 1400, 690), fill=(122, 92, 66))
    draw.polygon([(1080, 480), (1140, 390), (1370, 390), (1430, 480)], fill=(76, 58, 54))
    for x in (1140, 1310):
        draw.rectangle((x, 520, x + 60, 590), fill=(236, 178, 88))
    draw.rectangle((1220, 430, 1300, 466), fill=(186, 150, 84))
    # Департамент с мастерской наверху
    draw.rectangle((1470, 220, 1920, 700), fill=(196, 170, 118))
    draw.polygon([(1440, 230), (1695, 110), (1920, 210), (1920, 240), (1440, 240)], fill=(150, 126, 96))
    for x in range(1490, 1900, 104):
        draw.rectangle((x, 250, x + 30, 690), fill=(222, 206, 170))
        draw.rectangle((x + 44, 300, x + 88, 390), fill=(66, 70, 96))
        draw.rectangle((x + 44, 450, x + 88, 550), fill=(66, 70, 96))
    draw.rectangle((1638, 300, 1682, 390), fill=(244, 196, 104))
    draw.polygon([(1642, 456), (1680, 456), (1690, 550), (1634, 550)], fill=(98, 80, 62))
    # Плетень, который к правому краю стал чугунной оградой
    for x in range(-20, 1920, 34):
        city = x > 1000
        color = (24, 22, 30) if city else (112, 80, 52)
        draw.line([(x, 720), (x + (0 if city else rnd.randint(-8, 8)), 800)], fill=color,
                  width=8 if city else 14)
        if city:
            draw.polygon([(x - 8, 722), (x, 700), (x + 8, 722)], fill=color)
    draw.line([(0, 744), (1000, 750)], fill=(134, 98, 62), width=12)
    draw.line([(0, 776), (1000, 780)], fill=(94, 68, 46), width=12)
    draw.line([(1000, 736), (1920, 736)], fill=(24, 22, 30), width=8)
    draw.line([(1000, 786), (1920, 786)], fill=(24, 22, 30), width=8)
    for i in range(70):
        x, y = rnd.randint(1000, 1900), rnd.randint(820, 1060)
        draw.rectangle((x, y, x + 60, y + 20), fill=rnd.choice(((104, 100, 112), (82, 80, 96))))
    image = glow(image, (538, 604), 190, (170, 80, 20), 0.7)
    image = glow(image, (1255, 555), 240, (120, 80, 26), 0.5)
    return glow(image, (960, 640), 520, (110, 60, 30), 0.4)


def barn(rnd: random.Random) -> Image.Image:
    """
    Хлев: солома, балки, щели, сквозь которые светит что-то слишком яркое
    """
    image = gradient((44, 40, 48), (30, 26, 30))
    draw = ImageDraw.Draw(image)
    for x in range(0, 1920, 96):
        draw.rectangle((x, 90, x + 86, 720), fill=dim((74, 58, 46), rnd.uniform(0.8, 1.15)))
        if rnd.random() < 0.45:
            draw.line([(x + 90, 100), (x + 90, 710)], fill=(140, 176, 170), width=7)
    draw.polygon([(0, 0), (1920, 0), (1920, 80), (960, 190), (0, 80)], fill=(38, 30, 32))
    for x in (360, 1500):
        draw.rectangle((x, 60, x + 52, 800), fill=(48, 36, 34))
    draw.rectangle((820, 260, 1100, 760), fill=(26, 40, 52))
    draw.polygon([(1100, 260), (1240, 230), (1240, 800), (1100, 760)], fill=(66, 50, 42))
    draw.rectangle((0, 740, 1920, 1080), fill=(70, 56, 38))
    for _ in range(420):
        x, y = rnd.randint(-40, 1900), rnd.randint(700, 1070)
        draw.line([(x, y), (x + rnd.randint(-70, 90), y + rnd.randint(-26, 26))],
                  fill=rnd.choice(((176, 142, 72), (136, 106, 56), (204, 170, 92))), width=5)
    return glow(image, (960, 480), 380, (60, 110, 110), 0.7)


def night_sky(rnd: random.Random) -> Image.Image:
    """
    Полёт: небо, облака под ногами и крошечные огни далеко внизу
    """
    image = gradient((18, 20, 52), (60, 78, 112))
    draw = ImageDraw.Draw(image)
    stars(draw, rnd, 640, 170)
    for _ in range(26):
        x, y, w = rnd.randint(-200, 1800), rnd.randint(520, 820), rnd.randint(260, 620)
        draw.ellipse((x, y, x + w, y + w * 0.2),
                     fill=rnd.choice(((86, 100, 140), (110, 124, 160), (64, 76, 116))))
    draw.polygon([(0, 860), (600, 820), (1300, 850), (1920, 810), (1920, 1080), (0, 1080)],
                 fill=(30, 48, 58))
    for _ in range(46):
        x, y = rnd.randint(40, 1880), rnd.randint(870, 1060)
        draw.rectangle((x, y, x + 12, y + 10), fill=(244, 186, 90))
    draw.line([(300, 1080), (640, 960), (900, 1000), (1300, 880)], fill=(120, 170, 180), width=14)
    return glow(image, (1300, 940), 460, (40, 100, 100), 0.6)


def church(rnd: random.Random) -> Image.Image:
    """
    Старая деревянная церковь изнутри: тёмные лики, свечи, гроб и меловой круг
    """
    image = gradient((34, 32, 40), (24, 20, 28))
    draw = ImageDraw.Draw(image)
    for y in range(0, 740, 74):
        draw.rectangle((0, y, 1920, y + 66), fill=dim((60, 48, 44), rnd.uniform(0.75, 1.1)))
    draw.polygon([(0, 0), (420, 0), (180, 240), (0, 420)], fill=(26, 22, 30))
    draw.polygon([(1920, 0), (1500, 0), (1740, 240), (1920, 420)], fill=(26, 22, 30))
    draw.rectangle((420, 120, 1500, 700), fill=(84, 62, 40))
    for i in range(6):
        for row in range(2):
            x, y = 450 + i * 176, 146 + row * 280
            draw.rectangle((x, y, x + 146, y + 240), fill=(120, 90, 46))
            draw.rectangle((x + 14, y + 14, x + 132, y + 226), fill=(48, 34, 34))
            draw.ellipse((x + 38, y + 36, x + 108, y + 106), fill=(140, 104, 50))
            draw.ellipse((x + 50, y + 48, x + 96, y + 104), fill=(72, 52, 44))
            draw.polygon([(x + 30, y + 220), (x + 50, y + 120), (x + 96, y + 120), (x + 116, y + 220)],
                         fill=rnd.choice(((92, 40, 38), (44, 56, 66), (76, 66, 44))))
    boards(draw, 720, (52, 40, 38))
    draw.polygon([(760, 690), (1160, 690), (1200, 760), (720, 760)], fill=(24, 20, 26))
    draw.polygon([(790, 660), (1130, 660), (1160, 692), (760, 692)], fill=(196, 196, 204))
    draw.ellipse((330, 860, 1010, 1040), outline=(232, 230, 220), width=13)
    candles = ((560, 610), (690, 640), (1230, 640), (1370, 610))
    for x, y in candles:
        draw.rectangle((x - 9, y, x + 9, 770), fill=(214, 200, 160))
        draw.ellipse((x - 12, y - 44, x + 12, y), fill=(255, 224, 150))
    for x, y in candles:
        image = glow(image, (x, y - 10), 220, (150, 96, 34), 0.6)
    return glow(image, (960, 660), 260, (50, 80, 84), 0.5)


def forge(rnd: random.Random) -> Image.Image:
    """
    Кузница: горн, наковальня, подковы на стене и открытая дверь в снежную ночь без месяца
    """
    image = gradient((52, 40, 42), (34, 26, 30))
    draw = ImageDraw.Draw(image)
    for y in range(0, 740, 80):
        draw.line([(0, y), (1920, y)], fill=(40, 30, 34), width=16)
    draw.polygon([(120, 300), (660, 300), (720, 760), (60, 760)], fill=(98, 80, 76))
    draw.polygon([(260, 0), (520, 0), (640, 310), (140, 310)], fill=(76, 62, 62))
    draw.rectangle((210, 460, 570, 640), fill=(38, 20, 20))
    for i in range(12):
        x = 230 + i * 28
        draw.polygon([(x, 640), (x + 16, 640 - rnd.randint(70, 150)), (x + 34, 640)],
                     fill=rnd.choice(((244, 140, 46), (255, 196, 90), (214, 80, 34))))
    draw.rectangle((1330, 190, 1680, 780), fill=(26, 30, 58))
    snow = [(1330, 640), (1500, 600), (1680, 650), (1680, 780), (1330, 780)]
    draw.polygon(snow, fill=(150, 164, 198))
    for _ in range(26):
        x, y = rnd.randint(1340, 1670), rnd.randint(200, 620)
        draw.ellipse((x, y, x + 8, y + 8), fill=(230, 234, 244))
    for i in range(10):
        x, y = 790 + i % 5 * 96, 210 + i // 5 * 120
        draw.arc((x, y, x + 58, y + 74), 130, 50, fill=(168, 172, 186), width=13)
    draw.rectangle((0, 760, 1920, 1080), fill=(46, 36, 38))
    draw.polygon([(880, 700), (1210, 700), (1280, 730), (1130, 760), (1120, 830), (1160, 880),
                  (920, 880), (960, 830), (950, 760)], fill=(108, 112, 128))
    draw.line([(1000, 690), (1160, 610)], fill=(120, 84, 56), width=18)
    draw.rectangle((960, 640, 1040, 696), fill=(140, 144, 158))
    image = glow(image, (390, 560), 460, (190, 84, 24), 0.75)
    return glow(image, (1500, 420), 260, (40, 50, 100), 0.5)


def hut(rnd: random.Random) -> Image.Image:
    """
    Расписная хата Вакулы: печь в цветах, рушники, стол на двоих
    """
    image = gradient((214, 196, 170), (176, 150, 124))
    draw = ImageDraw.Draw(image)
    draw.rectangle((0, 0, 1920, 90), fill=(98, 68, 50))
    for x in range(120, 1920, 300):
        draw.rectangle((x, 0, x + 44, 130), fill=(76, 52, 42))
    draw.polygon([(80, 220), (620, 220), (660, 780), (50, 780)], fill=(232, 222, 206))
    draw.pieslice((230, 470, 470, 710), 180, 360, fill=(46, 28, 28))
    draw.rectangle((230, 588, 470, 700), fill=(46, 28, 28))
    draw.ellipse((280, 620, 420, 700), fill=(244, 140, 50))
    for _ in range(34):
        x, y = rnd.randint(110, 590), rnd.choice((rnd.randint(250, 430), rnd.randint(720, 770)))
        color = rnd.choice(((190, 52, 46), (58, 110, 90), (218, 160, 60), (60, 84, 140)))
        for a in range(5):
            dx, dy = math.cos(a * 1.257) * 15, math.sin(a * 1.257) * 15
            draw.ellipse((x + dx - 10, y + dy - 10, x + dx + 10, y + dy + 10), fill=color)
        draw.ellipse((x - 7, y - 7, x + 7, y + 7), fill=(240, 210, 110))
    window(draw, (960, 220, 1220, 500), (36, 44, 84), (120, 66, 48))
    draw.polygon([(900, 190), (960, 190), (946, 560), (896, 560)], fill=(236, 230, 220))
    draw.polygon([(1220, 190), (1280, 190), (1284, 560), (1234, 560)], fill=(236, 230, 220))
    for y in (470, 500, 530):
        draw.line([(900, y), (944, y)], fill=(186, 48, 44), width=9)
        draw.line([(1238, y), (1282, y)], fill=(186, 48, 44), width=9)
    boards(draw, 780, (142, 104, 74))
    draw.polygon([(900, 690), (1620, 690), (1680, 740), (840, 740)], fill=(232, 226, 214))
    draw.rectangle((840, 740, 1680, 768), fill=(186, 60, 50))
    for x in (900, 1590):
        draw.rectangle((x, 768, x + 34, 960), fill=(96, 66, 48))
    for x in (1080, 1400):
        draw.rectangle((x, 634, x + 48, 700), fill=(150, 88, 52))
    draw.ellipse((1180, 650, 1340, 716), fill=(206, 144, 70))
    draw.rectangle((1500, 520, 1800, 700), fill=(120, 50, 44))
    draw.rectangle((1500, 580, 1800, 600), fill=(214, 164, 74))
    image = glow(image, (350, 640), 380, (110, 60, 16), 0.6)
    return glow(image, (1240, 640), 480, (70, 44, 14), 0.5)


def parlour(rnd: random.Random) -> Image.Image:
    """
    Помещичья гостиная: часы, кресла, картины и много мебели на все случаи
    """
    image = gradient((108, 128, 118), (84, 98, 94))
    draw = ImageDraw.Draw(image)
    for x in range(0, 1920, 90):
        draw.line([(x, 0), (x, 700)], fill=(92, 110, 104), width=22)
        for y in range(60, 700, 130):
            draw.ellipse((x + 30, y, x + 62, y + 40), fill=(150, 142, 96))
    window(draw, (180, 130, 460, 540), (204, 196, 160), (150, 126, 90))
    for i in range(9):
        draw.ellipse((196 + i * 28, 520, 222 + i * 28, 544), fill=(122, 120, 122))
    for x, w in ((640, 170), (860, 230), (1140, 170)):
        draw.rectangle((x, 140, x + w, 380), fill=(170, 132, 66))
        draw.rectangle((x + 18, 158, x + w - 18, 362), fill=(64, 56, 58))
        draw.ellipse((x + w / 2 - 34, 200, x + w / 2 + 34, 280), fill=(170, 138, 116))
        draw.polygon([(x + 34, 362), (x + w / 2, 280), (x + w - 34, 362)], fill=(96, 60, 54))
    draw.rectangle((1440, 130, 1600, 720), fill=(104, 68, 50))
    draw.ellipse((1462, 160, 1578, 276), fill=(226, 214, 180))
    draw.line([(1520, 218), (1520, 180)], fill=(30, 26, 32), width=7)
    draw.line([(1520, 218), (1550, 232)], fill=(30, 26, 32), width=7)
    draw.rectangle((1486, 330, 1554, 620), fill=(52, 38, 40))
    draw.ellipse((1500, 540, 1540, 580), fill=GOLD)
    boards(draw, 710, (126, 88, 62))
    draw.polygon([(620, 660), (1240, 660), (1300, 720), (560, 720)], fill=(134, 84, 54))
    for x in (610, 1220):
        draw.rectangle((x, 716, x + 30, 900), fill=(92, 58, 44))
    draw.polygon([(800, 648), (960, 640), (976, 668), (796, 676)], fill=(232, 224, 200))
    for x in (260, 1500):
        draw.rectangle((x, 560, x + 230, 760), fill=(128, 56, 52))
        draw.rectangle((x - 24, 700, x + 254, 800), fill=(152, 72, 62))
        for leg in (x, x + 206):
            draw.rectangle((leg, 800, leg + 22, 880), fill=(80, 52, 42))
    return glow(image, (320, 330), 480, (110, 92, 40), 0.6)


def inn(rnd: random.Random) -> Image.Image:
    """
    Номер в гостинице ночью: стол с бумагами, свеча, шкатулка и слишком много теней
    """
    image = gradient((62, 52, 50), (40, 32, 38))
    draw = ImageDraw.Draw(image)
    for x in range(0, 1920, 130):
        draw.line([(x, 0), (x + rnd.randint(-6, 6), 720)], fill=(52, 42, 44), width=34)
    window(draw, (1300, 150, 1540, 500), (34, 42, 72))
    for i in range(7):
        x = 130 + i * 160
        h = rnd.randint(330, 450)
        draw.polygon([(x - 66, 720), (x - 52, 720 - h * 0.7), (x + 52, 720 - h * 0.7), (x + 66, 720)],
                     fill=(34, 26, 32))
        draw.ellipse((x - 36, 720 - h, x + 36, 720 - h * 0.72), fill=(34, 26, 32))
    boards(draw, 720, (66, 48, 44))
    draw.polygon([(540, 680), (1340, 680), (1420, 750), (460, 750)], fill=(122, 82, 56))
    for x in (520, 1330):
        draw.rectangle((x, 748, x + 34, 960), fill=(78, 52, 42))
    for i in range(9):
        x, y = 600 + i * 62, 690 + rnd.randint(-6, 22)
        draw.polygon([(x, y), (x + 84, y - 6), (x + 96, y + 24), (x + 6, y + 30)], fill=(226, 214, 184))
    draw.rectangle((1130, 610, 1300, 696), fill=(118, 44, 40))
    draw.rectangle((1130, 640, 1300, 652), fill=GOLD)
    draw.rectangle((860, 570, 880, 690), fill=(226, 214, 184))
    draw.ellipse((856, 524, 884, 572), fill=(255, 226, 150))
    draw.polygon([(1560, 700), (1920, 680), (1920, 860), (1540, 880)], fill=(110, 98, 104))
    for _ in range(18):
        x, y = rnd.randint(20, 1880), rnd.randint(660, 1050)
        draw.ellipse((x, y, x + 18, y + 11), fill=(28, 18, 20))
    return glow(image, (870, 560), 430, (190, 122, 44), 0.75)


def road(rnd: random.Random) -> Image.Image:
    """
    Дорога в сумерках: одинаковые верстовые столбы уходят за край
    """
    image = gradient((92, 88, 118), (188, 150, 116))
    draw = ImageDraw.Draw(image)
    for _ in range(12):
        x, y, w = rnd.randint(-200, 1800), rnd.randint(60, 380), rnd.randint(300, 640)
        draw.ellipse((x, y, x + w, y + w * 0.13), fill=rnd.choice(((122, 108, 128), (150, 122, 122))))
    draw.polygon([(0, 600), (700, 560), (1300, 580), (1920, 550), (1920, 1080), (0, 1080)],
                 fill=(104, 98, 66))
    draw.polygon([(930, 566), (990, 566), (1560, 1080), (300, 1080)], fill=(140, 112, 86))
    for side in (-1, 1):
        draw.line([(960 + side * 12, 566), (960 + side * 330, 1080)], fill=(92, 72, 62), width=16)
    for i in range(7):
        k = 0.55 ** i
        x, y, h = 960 - 560 * k, 566 + 380 * k, 560 * k
        w = max(6, 46 * k)
        draw.rectangle((x - w / 2, y - h, x + w / 2, y), fill=(222, 214, 200))
        for band in range(4):
            top = y - h + band * h / 4
            draw.polygon([(x - w / 2, top), (x + w / 2, top + h / 9), (x + w / 2, top + h / 5),
                          (x - w / 2, top + h / 9)], fill=(38, 34, 42))
    draw.polygon([(1330, 640), (1560, 620), (1600, 740), (1340, 760)], fill=(66, 44, 44))
    draw.polygon([(1320, 640), (1360, 520), (1480, 510), (1500, 626)], fill=(46, 34, 38))
    for x in (1370, 1550):
        draw.ellipse((x - 62, 700, x + 62, 824), outline=(34, 26, 32), width=14)
        draw.line([(x, 706), (x, 818)], fill=(34, 26, 32), width=8)
        draw.line([(x - 56, 762), (x + 56, 762)], fill=(34, 26, 32), width=8)
    return glow(image, (960, 560), 460, (120, 80, 36), 0.6)


def avenue(rnd: random.Random) -> Image.Image:
    """
    Проспект утром: прямые фасады, вывески, карета и нарядные прохожие
    """
    image = gradient((186, 196, 208), (212, 194, 168))
    draw = ImageDraw.Draw(image)
    draw.line([(960, 150), (960, 420)], fill=(214, 170, 80), width=12)
    draw.rectangle((910, 330, 1010, 600), fill=(206, 180, 120))
    for side in (0, 1):
        for i in range(5):
            near = i * 176
            left = near if side == 0 else 1920 - near - 196
            top = 60 + i * 84
            color = ((206, 178, 126), (176, 150, 140), (196, 190, 168), (160, 168, 172),
                     (206, 168, 130))[i]
            draw.rectangle((left, top, left + 196, 690), fill=dim(color, 0.95 if side == 0 else 0.8))
            draw.rectangle((left, top, left + 196, top + 18), fill=(232, 224, 206))
            for row in range(5):
                for column in range(3):
                    x, y = left + 20 + column * 58, top + 46 + row * 100
                    if y < 590:
                        draw.rectangle((x, y, x + 32, y + 58), fill=(74, 82, 108))
            draw.rectangle((left + 14, 610, left + 182, 646),
                           fill=rnd.choice(((132, 46, 44), (44, 74, 70), (52, 56, 92))))
    draw.rectangle((0, 690, 1920, 1080), fill=(150, 146, 152))
    draw.polygon([(880, 690), (1040, 690), (1560, 1080), (360, 1080)], fill=(120, 118, 130))
    for _ in range(90):
        x, y = rnd.randint(380, 1500), rnd.randint(760, 1070)
        draw.rectangle((x, y, x + 54, y + 16), fill=rnd.choice(((108, 106, 120), (134, 132, 142))))
    draw.polygon([(1130, 600), (1400, 600), (1420, 740), (1110, 740)], fill=(34, 42, 66))
    draw.rectangle((1180, 622, 1270, 684), fill=(206, 210, 214))
    for x in (1160, 1370):
        draw.ellipse((x - 52, 700, x + 52, 804), outline=(168, 126, 58), width=14)
    for x, h in ((240, 200), (340, 180), (560, 150), (700, 130), (1600, 200), (1730, 180)):
        y = 720 + h * 0.5
        draw.polygon([(x - h * 0.2, y), (x - h * 0.12, y - h * 0.75), (x + h * 0.12, y - h * 0.75),
                      (x + h * 0.2, y)], fill=rnd.choice(((54, 44, 58), (88, 48, 50), (48, 62, 60))))
        draw.ellipse((x - h * 0.09, y - h * 0.98, x + h * 0.09, y - h * 0.74), fill=(204, 172, 150))
        draw.rectangle((x - h * 0.09, y - h * 1.14, x + h * 0.09, y - h * 0.92), fill=(30, 26, 36))
    return glow(image, (960, 330), 560, (70, 56, 24), 0.5)


def department(rnd: random.Random) -> Image.Image:
    """
    Департамент: столы рядами, кипы бумаг и вешалка с одной новой шинелью
    """
    image = gradient((132, 138, 118), (104, 104, 96))
    draw = ImageDraw.Draw(image)
    draw.rectangle((0, 420, 1920, 720), fill=(96, 100, 84))
    for i in range(4):
        window(draw, (130 + i * 330, 90, 310 + i * 330, 390), (176, 186, 200), (84, 76, 72))
    boards(draw, 700, (112, 92, 74))
    for row in range(3):
        for column in range(4):
            k = 0.62 + row * 0.24
            x, y = 90 + column * 330 * k + row * 20, 600 + row * 130
            w, h = 240 * k, 90 * k
            draw.polygon([(x + 14, y - 22 * k), (x + w - 14, y - 22 * k), (x + w, y), (x, y)],
                         fill=(150, 104, 66))
            draw.rectangle((x, y, x + w, y + h), fill=(98, 66, 50))
            for stack in range(3):
                top = y - rnd.randint(40, 84) * k
                left = x + 20 * k + stack * 74 * k
                draw.rectangle((left, top, left + 58 * k, y - 8), fill=(222, 214, 190))
    draw.rectangle((1590, 170, 1612, 860), fill=(72, 48, 42))
    draw.line([(1520, 190), (1690, 190)], fill=(72, 48, 42), width=18)
    draw.polygon([(1540, 236), (1662, 236), (1712, 300), (1740, 780), (1470, 780), (1494, 300)],
                 fill=(92, 74, 58))
    draw.polygon([(1530, 220), (1600, 300), (1674, 220), (1640, 200), (1560, 200)], fill=(176, 146, 104))
    draw.line([(1602, 300), (1602, 776)], fill=(58, 46, 42), width=9)
    for y in range(340, 740, 80):
        draw.ellipse((1616, y, 1638, y + 22), fill=GOLD)
    return glow(image, (1600, 460), 330, (90, 64, 26), 0.6)


def night_square(rnd: random.Random) -> Image.Image:
    """
    Пустая площадь зимней ночью: один фонарь, и дома на другом краю не ближе звёзд
    """
    image = gradient((22, 26, 54), (70, 78, 112))
    draw = ImageDraw.Draw(image)
    stars(draw, rnd, 330, 60)
    for i in range(16):
        x, h = i * 124 - 20, rnd.randint(60, 150)
        draw.rectangle((x, 560 - h, x + 116, 570), fill=(36, 38, 64))
        if rnd.random() < 0.4:
            draw.rectangle((x + 40, 520, x + 54, 538), fill=(226, 176, 90))
    snow_ground(draw, 560, rnd)
    draw.rectangle((590, 330, 606, 780), fill=(28, 26, 40))
    draw.polygon([(566, 330), (630, 330), (616, 262), (580, 262)], fill=(255, 220, 140))
    draw.polygon([(556, 262), (640, 262), (598, 226)], fill=(28, 26, 40))
    draw.polygon([(1080, 640), (1130, 640), (1146, 676), (1164, 800), (1046, 800), (1064, 676)],
                 fill=(66, 54, 50))
    draw.polygon([(1072, 640), (1106, 670), (1138, 640), (1120, 624), (1090, 624)], fill=(160, 134, 100))
    for i in range(12):
        x, y = 1080 - i * 44, 806 + i * 16
        draw.ellipse((x, y, x + 22, y + 10), fill=(96, 108, 146))
    draw.rectangle((1500, 230, 1920, 760), fill=(44, 42, 64))
    draw.pieslice((1580, 440, 1760, 620), 180, 360, fill=(18, 18, 32))
    draw.rectangle((1580, 528, 1760, 760), fill=(18, 18, 32))
    return glow(image, (598, 300), 420, (170, 120, 50), 0.65)


def studio(rnd: random.Random) -> Image.Image:
    """
    Мастерская Чарткова: модные портреты, мольберт, шкаф и старая рама в углу
    """
    image = gradient((92, 82, 100), (60, 52, 68))
    draw = ImageDraw.Draw(image)
    draw.polygon([(620, 0), (1240, 0), (1160, 330), (700, 330)], fill=(120, 134, 170))
    for x in (775, 930, 1085):
        draw.line([(x, 0), (930 + (x - 930) * 0.7, 330)], fill=(56, 50, 66), width=14)
    for i, (x, y, w, h) in enumerate(((60, 120, 180, 230), (280, 90, 200, 260), (90, 400, 170, 210),
                                      (300, 400, 180, 220), (520, 420, 150, 190))):
        draw.rectangle((x, y, x + w, y + h), fill=(196, 156, 76))
        draw.rectangle((x + 16, y + 16, x + w - 16, y + h - 16),
                       fill=((92, 60, 70), (60, 80, 96), (110, 90, 60), (70, 92, 80), (96, 70, 96))[i])
        draw.ellipse((x + w * 0.32, y + h * 0.2, x + w * 0.68, y + h * 0.56), fill=(240, 208, 190))
        draw.polygon([(x + 24, y + h - 16), (x + w / 2, y + h * 0.54), (x + w - 24, y + h - 16)],
                     fill=(210, 190, 200))
    boards(draw, 740, (84, 66, 62))
    for x0, x1 in ((900, 800), (900, 1000), (900, 910)):
        draw.line([(x0, 380), (x1, 920)], fill=(120, 84, 56), width=18)
    draw.rectangle((770, 430, 1030, 740), fill=(232, 226, 212))
    draw.rectangle((1140, 300, 1370, 800), fill=(94, 60, 46))
    draw.line([(1255, 310), (1255, 790)], fill=(54, 36, 36), width=10)
    draw.polygon([(1255, 310), (1290, 330), (1290, 780), (1255, 790)], fill=(26, 20, 26))
    draw.rectangle((1480, 170, 1850, 720), fill=(150, 108, 50))
    draw.rectangle((1510, 200, 1820, 690), fill=(40, 28, 30))
    draw.polygon([(1530, 690), (1580, 470), (1750, 470), (1800, 690)], fill=(116, 46, 42))
    draw.ellipse((1596, 280, 1734, 480), fill=(142, 104, 78))
    draw.pieslice((1580, 220, 1750, 390), 180, 360, fill=(186, 146, 84))
    for x in (1636, 1696):
        draw.ellipse((x - 17, 362, x + 17, 386), fill=(255, 232, 150))
        draw.ellipse((x - 7, 366, x + 7, 382), fill=(20, 14, 20))
    for _ in range(40):
        x, y = rnd.randint(680, 1120), rnd.randint(840, 1040)
        draw.ellipse((x, y, x + 24, y + 11),
                     fill=rnd.choice(((190, 60, 52), (60, 100, 150), (220, 180, 80), (80, 130, 96))))
    image = glow(image, (930, 300), 460, (60, 66, 96), 0.55)
    return glow(image, (1666, 374), 200, (150, 104, 30), 0.6)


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
        "street": street, "barn": barn, "night_sky": night_sky, "church": church, "forge": forge,
        "hut": hut, "parlour": parlour, "inn": inn, "road": road, "avenue": avenue,
        "department": department, "night_square": night_square, "studio": studio,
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
          "house", "izba", "manor", "cell", "dark_room", "dacha", "street", "barn", "night_sky",
          "church", "forge", "hut", "parlour", "inn", "road", "avenue", "department",
          "night_square", "studio")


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

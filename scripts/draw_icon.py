# /// script
# requires-python = ">=3.12"
# dependencies = ["numpy", "scipy", "pillow"]
# ///
"""
Рисует значок игры: золотое перо в той же мозаике, что портреты и фоны

Запуск: uv run scripts/draw_icon.py
"""

from pathlib import Path

import numpy as np
from draw_art import GOLD, mosaic, scatter
from PIL import Image, ImageDraw, ImageFilter

OUT = Path(__file__).resolve().parent.parent / "src" / "Game"
SIDE = 512
SIZES = (16, 24, 32, 48, 64, 128, 256)
NIB = [(256, 486), (222, 380), (150, 262), (168, 130), (206, 40), (306, 40), (344, 130), (362, 262), (290, 380)]


def picture() -> Image.Image:
    """
    Рисует гладкий набросок: перо над лиловым сиянием
    """
    image = Image.new("RGBA", (SIDE, SIDE), (22, 17, 34, 255))
    light = Image.new("RGBA", image.size, (0, 0, 0, 0))
    ImageDraw.Draw(light).ellipse((56, 40, 456, 440), fill=(118, 84, 178, 255))
    image.alpha_composite(light.filter(ImageFilter.GaussianBlur(70)))
    draw = ImageDraw.Draw(image)
    draw.polygon(NIB, fill=(*GOLD, 255))
    draw.polygon([*NIB[:5], (256, 40)], fill=(238, 206, 134, 255))
    draw.line((256, 470, 256, 250), fill=(28, 18, 34, 255), width=16)
    draw.ellipse((220, 196, 292, 268), fill=(28, 18, 34, 255))
    return image


def main() -> None:
    """
    Сохраняет значок для окна и для программы Windows
    """
    rng = np.random.default_rng(1866)
    points = scatter((SIDE, SIDE), np.ones((SIDE, SIDE)), 4200, rng)
    image = mosaic(picture(), points, rng)
    corners = Image.new("L", image.size, 0)
    ImageDraw.Draw(corners).rounded_rectangle((0, 0, SIDE - 1, SIDE - 1), 96, fill=255)
    image.putalpha(corners)
    image.resize((256, 256), Image.Resampling.LANCZOS).save(OUT / "icon.png")
    image.save(OUT / "icon.ico", sizes=[(size, size) for size in SIZES])


if __name__ == "__main__":
    main()

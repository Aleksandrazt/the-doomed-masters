# /// script
# requires-python = ">=3.12"
# dependencies = ["numpy", "scipy"]
# ///
"""
Синтезирует временные звуки демки: чужих записей в игре нет

Запуск: uv run scripts/make_sounds.py
"""

from collections.abc import Callable
from pathlib import Path

import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfilt

OUT = Path(__file__).resolve().parent.parent / "src" / "Game" / "assets" / "sound"
RATE = 22050
rng = np.random.default_rng(1866)


def time(seconds: float) -> np.ndarray:
    """
    Возвращает отсчёты времени
    """
    return np.arange(int(RATE * seconds)) / RATE


def tone(frequency: float, seconds: float, decay: float) -> np.ndarray:
    """
    Затухающий тон
    """
    t = time(seconds)
    return np.sin(2 * np.pi * frequency * t) * np.exp(-t * decay)


def noise(seconds: float, low: float, high: float, decay: float = 0) -> np.ndarray:
    """
    Шум в полосе частот
    """
    t = time(seconds)
    band = butter(2, [low, high], "band", fs=RATE, output="sos")
    return sosfilt(band, rng.normal(0, 1, t.size)) * np.exp(-t * decay)


def bell(frequency: float, seconds: float) -> np.ndarray:
    """
    Далёкий колокол: несколько нестройных обертонов
    """
    partials = ((0.5, 0.5, 0.9), (1, 1, 1.4), (1.19, 0.6, 2), (2.01, 0.5, 3), (2.74, 0.3, 4))
    return sum(tone(frequency * k, seconds, d) * a for k, a, d in partials)


def ambience() -> np.ndarray:
    """
    Сырой двор: дождь, низкий гул и капли. Концы сведены, чтобы звук зацикливался без щелчка
    """
    seconds, fade = 16.0, RATE
    t = time(seconds + 1)
    sound = noise(seconds + 1, 900, 5000) * 0.10
    for frequency in (55, 82.4, 110.3):
        sound += np.sin(2 * np.pi * frequency * t) * 0.05 * (1 + np.sin(2 * np.pi * t / 8))
    for start in rng.uniform(0.5, seconds - 1, 13):
        drop = tone(rng.uniform(700, 1500), 0.25, 26) * rng.uniform(0.1, 0.28)
        at = int(start * RATE)
        sound[at : at + drop.size] += drop
    toll = bell(146, 5) * 0.09
    sound[7 * RATE : 7 * RATE + toll.size] += toll
    ramp = np.linspace(0, 1, fade)
    body = sound[: int(seconds * RATE)].copy()
    body[:fade] = body[:fade] * ramp + sound[int(seconds * RATE) :][:fade] * (1 - ramp)
    return body


def surroundings(sound: np.ndarray, seconds: float) -> np.ndarray:
    """
    Сводит концы записи, чтобы она зацикливалась без щелчка
    """
    size = int(seconds * RATE)
    ramp = np.linspace(0, 1, RATE)
    body = sound[:size].copy()
    body[:RATE] = body[:RATE] * ramp + sound[size : size + RATE] * (1 - ramp)
    return body


def world(low: float, high: float, swell: float, hum: float, details: Callable[[], np.ndarray],
          count: int, loudness: float) -> Callable[[], np.ndarray]:
    """
    Шум одного мира: ветер или вода в полосе частот, низкий гул и редкие звуки места
    """
    def make() -> np.ndarray:
        """
        Собирает двенадцать секунд
        """
        seconds = 12.0
        t = time(seconds + 1)
        # Волна укладывается в запись целое число раз, иначе на стыке был бы слышен скачок
        wave = 0.55 + 0.45 * np.sin(2 * np.pi * t * round(seconds / swell) / seconds)
        sound = noise(seconds + 1, low, high) * 0.12 * wave
        sound += np.sin(2 * np.pi * hum * t) * 0.04
        for start in rng.uniform(1.2, seconds - 2, count):
            detail = details() * loudness * rng.uniform(0.5, 1)
            at = int(start * RATE)
            detail = detail[: sound.size - at]
            sound[at : at + detail.size] += detail
        return surroundings(sound, seconds)
    return make


def cricket() -> np.ndarray:
    """
    Стрекот сверчка
    """
    t = time(0.5)
    return np.sin(2 * np.pi * 4100 * t) * (np.sin(2 * np.pi * 22 * t) > 0) * np.exp(-t * 3)


def drop() -> np.ndarray:
    """
    Капля
    """
    return tone(rng.uniform(700, 1500), 0.25, 26)


def creak() -> np.ndarray:
    """
    Скрип доски
    """
    t = time(0.7)
    return np.sign(np.sin(2 * np.pi * (70 + 60 * t) * t)) * noise(0.7, 300, 1500) * np.exp(-t * 4)


def crackle() -> np.ndarray:
    """
    Треск костра или печи
    """
    return noise(0.05, 1200, 6000, 90)


def mix(*parts: np.ndarray) -> np.ndarray:
    """
    Складывает звуки разной длины
    """
    result = np.zeros(max(p.size for p in parts))
    for part in parts:
        result[: part.size] += part
    return result


SOUNDS = {
    "ambience": (ambience, 0.35),
    "tick": (lambda: noise(0.03, 1500, 4000, 160), 0.16),
    "choice": (lambda: mix(noise(0.16, 1200, 6000, 24), tone(330, 0.2, 22) * 0.3), 0.3),
    "strike": (lambda: mix(noise(0.2, 120, 1200, 26), tone(92, 0.3, 14) * 1.2), 0.6),
    "axe": (lambda: mix(noise(0.35, 200, 3500, 14), tone(58, 0.6, 7) * 1.6,
                        tone(1240, 0.5, 12) * 0.3), 0.8),
    "guard": (lambda: mix(tone(210, 0.35, 12), noise(0.12, 300, 1400, 34)), 0.45),
    "weakness": (lambda: mix(bell(392, 1.4), noise(0.2, 2500, 8000, 18) * 0.6), 0.5),
    "heal": (lambda: mix(tone(392, 1.4, 2.6), tone(587, 1.4, 2.2) * 0.7, tone(784, 1.4, 2) * 0.4),
             0.4),
    "bell": (lambda: bell(110, 4), 0.6),
    "wind": (lambda: noise(2.2, 180, 900, 1.6) * np.minimum(1, time(2.2) * 3), 0.4),
    "ambience_dostoevsky": (world(900, 5000, 6, 55, drop, 14, 0.25), 0.3),
    "ambience_gogol": (world(250, 900, 6, 49, cricket, 6, 0.08), 0.3),
    "ambience_tolstoy": (world(150, 500, 12, 65, lambda: bell(220, 2.5), 2, 0.08), 0.24),
    "ambience_gorky": (world(200, 1600, 4, 41, crackle, 24, 0.3), 0.34),
    "ambience_andreev": (world(90, 320, 12, 36.7, lambda: bell(98, 3), 2, 0.1), 0.3),
    "ambience_chekhov": (world(300, 1200, 12, 58, creak, 4, 0.25), 0.22),
    "ambience_pushkin": (world(350, 2200, 4, 73, drop, 5, 0.12), 0.28),
    "ambience_lermontov": (world(300, 1400, 3, 44, lambda: noise(1.6, 500, 1200, 2), 3, 0.2), 0.34),
    "ambience_goncharov": (world(200, 700, 12, 82, crackle, 18, 0.2), 0.22),
    "ambience_bulgakov": (world(180, 800, 6, 52, lambda: mix(tone(660, 0.12, 30), tone(990, 0.12, 34)), 5, 0.12), 0.26),
}


def main() -> None:
    """
    Записывает все звуки
    """
    OUT.mkdir(parents=True, exist_ok=True)
    for name, (make, peak) in SOUNDS.items():
        sound = make()
        sound = sound / np.abs(sound).max() * peak
        wavfile.write(OUT / f"{name}.wav", RATE, (sound * 32767).astype(np.int16))


if __name__ == "__main__":
    main()

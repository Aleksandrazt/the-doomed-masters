"""
Синтезирует музыку трейлера: хор, медь, струнные и барабаны нарастают вместе с роликом

Отдельно не запускается, её вызывает scripts/make_trailer.py
"""

from pathlib import Path

import make_sounds as sounds
import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, fftconvolve, sosfilt

RATE = 44100
BAR = 2.4
BEAT = BAR / 4

# Ре минор: по аккорду на два такта, ноты в полутонах от ре малой октавы
CHORDS = ((0, 7, 12, 15), (-4, 8, 12, 15), (3, 7, 10, 15), (-2, 5, 10, 14))
# Главная тема: полутон от ре первой октавы и длина в долях
THEME = ((12, 3), (10, 1), (7, 4), (15, 3), (14, 1), (12, 4), (10, 2), (12, 2), (15, 4), (17, 3), (15, 1), (14, 4))
# Сила удара большого барабана на каждой восьмой такта
CALM_DRUM = (1, 0, 0, 0, 0, 0, 0.5, 0)
WAR_DRUM = (1, 0, 0.45, 0.7, 0, 0.6, 0.8, 0.5)


def pitch(step: float) -> float:
    """
    Переводит полутоны от ре малой октавы в герцы
    """
    return 146.83 * 2 ** (step / 12)


def low(sound: np.ndarray, edge: float) -> np.ndarray:
    """
    Приглушает всё выше указанной частоты
    """
    return sosfilt(butter(3, edge, "low", fs=RATE, output="sos"), sound)


def saw(frequency: float, seconds: float, voices: int = 5, spread: float = 0.006) -> np.ndarray:
    """
    Несколько чуть расстроенных пил: так звучит не одна скрипка, а оркестр
    """
    t = sounds.time(seconds)
    detune = 1 + np.linspace(-spread, spread, voices)
    shift = sounds.rng.uniform(0, 1, voices)
    return sum(2 * ((frequency * d * t + p) % 1) - 1 for d, p in zip(detune, shift, strict=True)) / voices


def shape(sound: np.ndarray, attack: float, release: float) -> np.ndarray:
    """
    Плавно начинает и заканчивает ноту
    """
    t = np.arange(sound.size) / RATE
    return sound * np.clip(np.minimum(t / attack, (sound.size / RATE - t) / release), 0, 1)


def choir(frequency: float, seconds: float) -> np.ndarray:
    """
    Хор на «а»: дрожащие голоса сквозь две полосы, похожие на рот
    """
    t = sounds.time(seconds)
    voice = np.zeros(t.size)
    for detune in (0.995, 1, 1.006):
        speed = sounds.rng.uniform(4.6, 5.6)
        phase = frequency * detune * t + 0.004 * frequency / speed * np.sin(2 * np.pi * speed * t)
        voice += 2 * (phase % 1) - 1
    mouth = sum(sosfilt(butter(2, band, "band", fs=RATE, output="sos"), voice) * loud
                for band, loud in (((550, 950), 1), ((1000, 1500), 0.6), ((2500, 3200), 0.2)))
    return shape(mouth + low(voice, 350) * 0.4, 0.5, 0.7)


def brass(frequency: float, seconds: float) -> np.ndarray:
    """
    Низкая медь: сначала глухо, потом звук раскрывается и рычит
    """
    raw = saw(frequency, seconds, 7, 0.009) + 0.7 * saw(frequency / 2, seconds, 5, 0.008)
    opened = np.clip(sounds.time(seconds) / (seconds * 0.35), 0, 1)
    mixed = low(raw, 260) * (1 - opened) + low(raw, 1500) * opened
    return shape(np.tanh(mixed * 2.4), 0.06, seconds * 0.5)


def drum(strength: float) -> np.ndarray:
    """
    Большой барабан: падающий тон и щелчок кожи
    """
    t = sounds.time(1.1)
    body = np.sin(2 * np.pi * (48 * t + 3.2 * (1 - np.exp(-t * 22)))) * np.exp(-t * 5)
    return np.tanh((body * 1.8 + sounds.noise(1.1, 90, 1400, 26)) * strength)


def strike(seconds: float = 6) -> np.ndarray:
    """
    Удар, который слышно животом: на границах частей и в самом конце
    """
    t = sounds.time(seconds)
    boom = np.sin(2 * np.pi * (31 * t + 5 * (1 - np.exp(-t * 9)))) * np.exp(-t * 1.3)
    return np.tanh(boom * 2.2 + sounds.noise(seconds, 60, 2600, 6) * 0.9)


def rise(seconds: float) -> np.ndarray:
    """
    Нарастающий шум перед ударом
    """
    ramp = np.linspace(0, 1, int(seconds * RATE))
    return (sounds.noise(seconds, 400, 7000) + 0.5 * saw(pitch(24), seconds)) * ramp ** 3


def hall(track: np.ndarray, seed: int) -> np.ndarray:
    """
    Добавляет эхо большого зала. У левого и правого уха оно своё, поэтому звук становится широким
    """
    t = np.arange(int(2.8 * RATE)) / RATE
    echo = low(np.random.default_rng(seed).normal(0, 1, t.size) * np.exp(-t * 2.1), 4200)
    wet = fftconvolve(track, echo / np.sqrt((echo ** 2).sum()))[: track.size]
    return track + wet * 0.5


def compose(sections: list[tuple[float, int, int]], total: float, path: Path) -> None:
    """
    Пишет музыку. Часть — это начало в секундах, число тактов и накал: 0 тишина, 1 ожидание,
    2 поход, 3 битва, 4 вершина, 5 последний удар
    """
    sounds.RATE = RATE
    track = np.zeros(int(total * RATE))

    def put(sound: np.ndarray, at: float, volume: float) -> None:
        start = int(at * RATE)
        piece = sound[: max(0, track.size - start)]
        track[start: start + piece.size] += piece * volume

    theme = [(sum(n for _, n in THEME[:i]), step, beats) for i, (step, beats) in enumerate(THEME)]
    before = -1
    number = 0
    for start, bars, heat in sections:
        if heat == 5:
            put(strike(9), start, 1.5)
            put(sounds.bell(73.4, 9), start, 0.7)
            for step in (-12, 0, 7, 12, 15, 19):
                put(shape(saw(pitch(step), BAR * bars, 7), 0.02, BAR * bars * 0.8), start, 0.16)
                put(choir(pitch(step + 12), BAR * bars), start, 0.13)
            put(brass(pitch(-12), BAR * bars), start, 0.5)
            continue
        if heat != before and heat > 0:
            put(strike(), start, 0.45 + 0.2 * heat)
            put(brass(pitch(-12), BAR * 1.6), start, 0.18 * heat)
            if heat > 1:
                put(rise(BAR), start - BAR, 0.16 * heat)
        if heat == 0:
            put(sounds.bell(146.8, 7), start, 0.5)
            put(shape(low(saw(pitch(-12), BAR * bars), 180), 1, 2), start, 0.4)
            before = heat
            continue
        for bar in range(bars):
            at = start + bar * BAR
            chord = CHORDS[number // 2 % len(CHORDS)]
            if heat == 1 and bar % 2 == 0:
                put(sounds.bell(pitch(0), 6), at, 0.35)
            for step in chord:
                put(shape(low(saw(pitch(step), BAR + 0.6), 700 + 700 * heat), 0.35, 0.6), at, 0.1 + 0.02 * heat)
                if heat != 2:
                    put(choir(pitch(step + 12), BAR + 0.6), at, 0.05 + 0.035 * heat)
            put(shape(low(saw(pitch(chord[0] - 12), BAR + 0.2), 300), 0.05, 0.3), at, 0.32)
            pattern = CALM_DRUM if heat == 1 else WAR_DRUM
            for eighth, strength in enumerate(pattern):
                if strength:
                    put(drum(strength), at + eighth * BEAT / 2, 0.22 + 0.13 * heat)
            if heat > 1:
                for sixteenth in range(16):
                    step = chord[(0, 2, 1, 2, 3, 2, 1, 2)[sixteenth % 8]] + 12
                    bow = shape(low(saw(pitch(step), 0.17, 3), 3200), 0.006, 0.12)
                    put(bow, at + sixteenth * BEAT / 4, 0.22 if sixteenth % 4 == 0 else 0.14)
            if heat > 2:
                for offset, step, beats in theme:
                    if offset // 4 == number % 8:
                        note = at + (offset % 4) * BEAT
                        put(shape(np.tanh(low(saw(pitch(step), beats * BEAT + 0.2, 7), 2200) * 2), 0.04, 0.25), note, 0.2)
                        put(shape(low(saw(pitch(step + 12), beats * BEAT + 0.2), 4200), 0.08, 0.25), note, 0.09 * (heat - 1))
            number += 1
        before = heat
    left, right = hall(track, 1), hall(track, 2)
    both = np.stack([left, right], axis=1)
    both = np.tanh(both / np.percentile(np.abs(both), 99.7) * 1.1) * 0.85
    t = np.arange(track.size) / RATE
    both *= np.clip(np.minimum(t / 0.4, (total - t) / 2.5), 0, 1)[:, None]
    wavfile.write(path, RATE, (both * 32767).astype(np.int16))

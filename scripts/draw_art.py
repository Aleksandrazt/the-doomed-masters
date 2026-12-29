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
                  accent=(170, 70, 40), moustache=True, hat="wide", coal=True),
    "andreev": dict(skin=(190, 164, 156), hair=(28, 24, 32), coat=(58, 30, 38),
                    accent=(170, 36, 40), beard="goatee", hairline="messy"),
    "chekhov": dict(skin=(204, 184, 170), hair=(82, 64, 52), coat=(70, 74, 80),
                    accent=(150, 160, 150), beard="goatee", glasses=True, collar=True),
    "pushkin": dict(skin=(176, 142, 122), hair=(42, 30, 28), coat=(38, 56, 84),
                    accent=(200, 170, 90), hairline="curly", sideburns=True, collar=True),
    "lermontov": dict(skin=(198, 172, 160), hair=(36, 28, 34), coat=(52, 52, 86),
                      accent=(186, 186, 206), moustache=True, young=True, uniform=(150, 40, 48),
                      eyes=(74, 62, 84)),
    "goncharov": dict(skin=(206, 180, 162), hair=(120, 104, 90), coat=(88, 70, 56),
                      accent=(160, 130, 90), hairline="high", sideburns=True),
    "bulgakov": dict(skin=(208, 188, 172), hair=(120, 96, 64), coat=(36, 38, 46),
                     accent=(190, 190, 190), glasses=True, collar=True, cravat=True),
    # Граница Слоя: та, кого рассказывали, и тот, кто читает
    "yaga": dict(skin=(160, 138, 112), hair=(172, 170, 166), coat=(70, 58, 74),
                 accent=(176, 84, 48), hairline="shawl", woman=True, nose=1.9,
                 eyes=(214, 176, 72)),
    "reader": dict(skin=(92, 88, 112), hair=(48, 46, 66), coat=(40, 40, 60), accent=GOLD,
                   hairline="bob", mask="empty"),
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
    # Толстой: семьи четырёх книг и те, у кого вместо лица что-то другое
    "seryozha": dict(skin=(216, 192, 178), hair=(104, 78, 56), coat=(58, 68, 84),
                     accent=(150, 150, 140), young=True, collar=True, eyes=(110, 140, 170)),
    "anya": dict(skin=(226, 200, 184), hair=(48, 34, 34), coat=(176, 162, 150),
                 accent=(120, 70, 90), hairline="loose", woman=True, eyes=(110, 104, 110)),
    "anna": dict(skin=(226, 190, 172), hair=(34, 26, 32), coat=(40, 32, 44),
                 accent=(96, 70, 104), hairline="curly", woman=True, eyes=(122, 126, 132),
                 lips=(176, 92, 92)),
    "vronsky": dict(skin=(196, 170, 154), hair=(92, 84, 82), coat=(66, 62, 58),
                    accent=(120, 104, 80), hairline="high", moustache=True, collar=True),
    "levin": dict(skin=(208, 166, 138), hair=(126, 90, 56), coat=(186, 174, 146),
                  accent=(120, 130, 80), beard="full", hairline="curly"),
    "kitty": dict(skin=(230, 202, 184), hair=(196, 160, 104), coat=(150, 170, 160),
                  accent=(220, 210, 190), hairline="up", woman=True, eyes=(130, 150, 170)),
    "levin_son": dict(skin=(222, 182, 156), hair=(176, 138, 84), coat=(196, 186, 160),
                      accent=(110, 140, 80), hairline="messy", young=True, eyes=(120, 150, 170)),
    "molva": dict(skin=(196, 186, 186), hair=(48, 40, 52), coat=(66, 48, 72),
                  accent=(150, 120, 140), hairline="up", woman=True, collar=True, hat="wide",
                  mask="blank"),
    "nikolenka": dict(skin=(222, 196, 180), hair=(150, 116, 78), coat=(56, 82, 70),
                      accent=GOLD, hairline="curly", young=True, eyes=(120, 150, 180)),
    "pierre": dict(skin=(214, 178, 156), hair=(110, 88, 72), coat=(96, 78, 60),
                   accent=(150, 130, 90), hairline="curly", glasses=True, sideburns=True),
    "natasha": dict(skin=(222, 186, 166), hair=(44, 32, 32), coat=(170, 130, 112),
                    accent=(210, 190, 160), hairline="up", woman=True, eyes=(66, 50, 44)),
    "sasha": dict(skin=(218, 176, 150), hair=(156, 92, 52), coat=(92, 112, 76),
                  accent=(190, 150, 80), hairline="messy", woman=True, eyes=(100, 130, 90)),
    "father_shadow": dict(skin=(156, 186, 214), hair=(150, 146, 156), coat=(214, 216, 222),
                          accent=GOLD, hairline="curly", collar=True, mask="sky"),
    "nekhlyudov": dict(skin=(212, 182, 162), hair=(96, 72, 54), coat=(72, 56, 50),
                       accent=(150, 116, 76), beard="full", collar=True),
    "katyusha": dict(skin=(222, 188, 168), hair=(30, 24, 28), coat=(142, 70, 62),
                     accent=(206, 196, 180), hairline="up", woman=True, eyes=(38, 30, 32)),
    "katyusha_husband": dict(skin=(200, 168, 146), hair=(128, 104, 76), coat=(70, 82, 76),
                             accent=(130, 120, 90), beard="goatee", hairline="messy",
                             eyes=(110, 140, 160)),
    "official": dict(skin=(224, 176, 154), hair=(140, 132, 128), coat=(48, 72, 66),
                     accent=GOLD, hairline="high", sideburns=True, collar=True, nose=1.4),
    "past": dict(skin=(120, 122, 136), hair=(40, 38, 48), coat=(74, 84, 104),
                 accent=(130, 150, 176), hairline="shawl", woman=True, mask="empty"),
    "ivan_ilyich": dict(skin=(204, 188, 158), hair=(116, 104, 94), coat=(112, 104, 118),
                        accent=(160, 150, 130), beard="goatee", hairline="high",
                        eyes=(150, 150, 130)),
    "gerasim": dict(skin=(226, 178, 148), hair=(168, 118, 68), coat=(206, 198, 178),
                    accent=(150, 80, 56), hairline="bob", young=True, eyes=(120, 160, 180)),
    "vasya": dict(skin=(214, 194, 184), hair=(84, 66, 56), coat=(50, 58, 82),
                  accent=GOLD, young=True, eyes=(110, 110, 130)),
    "praskovya": dict(skin=(220, 190, 172), hair=(110, 78, 60), coat=(92, 62, 84),
                      accent=(200, 180, 150), hairline="up", woman=True, collar=True),
    "daughter": dict(skin=(230, 202, 186), hair=(140, 98, 62), coat=(204, 160, 164),
                     accent=(230, 214, 190), hairline="up", woman=True, lips=(184, 84, 90)),
    "colleague": dict(skin=(216, 186, 166), hair=(66, 58, 58), coat=(44, 46, 58),
                      accent=(150, 150, 150), hairline="high", moustache=True, collar=True,
                      cravat=True),
    "decorum": dict(skin=(226, 212, 200), hair=(52, 46, 56), coat=(40, 38, 50),
                    accent=(206, 180, 120), hairline="high", collar=True, cravat=True,
                    mask="smile"),
    # Горький: легенда, ночлежка, гавань и скала
    "izergil": dict(skin=(150, 106, 80), hair=(150, 146, 146), coat=(120, 44, 38),
                    accent=(210, 160, 70), hairline="shawl", woman=True, nose=1.6,
                    eyes=(60, 50, 46)),
    "larra": dict(skin=(112, 108, 134), hair=(30, 26, 42), coat=(44, 40, 62),
                  accent=(120, 110, 160), hairline="messy", young=True, nose=1.6,
                  eyes=(226, 190, 80), wings=True),
    "lad": dict(skin=(206, 164, 134), hair=(150, 108, 66), coat=(98, 88, 72),
                accent=(130, 90, 60), hairline="messy", young=True, ragged=True),
    "woman": dict(skin=(214, 178, 156), hair=(96, 70, 54), coat=(70, 86, 104),
                  accent=(150, 140, 120), hairline="shawl", woman=True, eyes=(110, 130, 140)),
    "lame": dict(skin=(186, 150, 126), hair=(120, 108, 92), coat=(104, 92, 70),
                 accent=(140, 110, 70), beard="full", hairline="messy", ragged=True,
                 eyes=(120, 140, 150)),
    "satin": dict(skin=(198, 164, 140), hair=(44, 36, 36), coat=(74, 46, 42),
                  accent=(150, 110, 60), beard="goatee", hairline="messy", ragged=True),
    "tatarin": dict(skin=(196, 152, 112), hair=(34, 28, 30), coat=(92, 100, 74),
                    accent=(180, 150, 90), moustache=True, hat="cap", young=True,
                    eyes=(56, 42, 36)),
    "bubnov": dict(skin=(188, 144, 120), hair=(98, 82, 70), coat=(60, 62, 68),
                   accent=(110, 100, 90), beard="full", hat="cap", ragged=True, nose=1.3),
    "luka": dict(skin=(222, 188, 160), hair=(214, 208, 198), coat=(150, 128, 96),
                 accent=(190, 170, 130), beard="huge", hairline="high", eyes=(140, 170, 186)),
    "chelkash": dict(skin=(166, 116, 86), hair=(110, 104, 100), coat=(86, 62, 52),
                     accent=(150, 60, 44), moustache=True, hairline="messy", nose=1.7,
                     ragged=True, bandage=True, eyes=(150, 150, 140)),
    "gavrila": dict(skin=(224, 178, 146), hair=(198, 156, 92), coat=(92, 116, 144),
                    accent=(200, 190, 160), hairline="bob", young=True, hat="cap",
                    eyes=(110, 160, 200)),
    # Андреев: театр, бал, палата и пир
    "auntie": dict(skin=(222, 192, 176), hair=(150, 140, 138), coat=(96, 74, 100),
                   accent=(190, 170, 150), hairline="up", woman=True, collar=True,
                   lips=(180, 90, 92)),
    "brother": dict(skin=(214, 190, 178), hair=(96, 74, 58), coat=(62, 68, 78),
                    accent=(200, 194, 180), hairline="messy", young=True, collar=True,
                    eyes=(120, 140, 160)),
    "ignaty": dict(skin=(196, 170, 152), hair=(170, 166, 164), coat=(28, 26, 34),
                   accent=(150, 126, 74), beard="full", hairline="high", nose=1.3,
                   eyes=(96, 104, 116)),
    "laughter": dict(skin=(170, 34, 38), hair=(74, 14, 22), coat=(112, 22, 30),
                     accent=(220, 80, 60), hairline="messy", mask="laugh"),
    "stillness": dict(skin=(96, 96, 112), hair=(18, 16, 24), coat=(22, 20, 30),
                      accent=(60, 60, 78), hairline="loose", woman=True, mask="hush"),
    "laugh_silence": dict(skin=(150, 40, 46), hair=(30, 14, 22), coat=(58, 18, 28),
                          accent=(120, 40, 50), hairline="messy", mask="split"),
    "lorenzo": dict(skin=(228, 200, 182), hair=(120, 84, 54), coat=(214, 208, 200),
                    accent=GOLD, hairline="bob", young=True, collar=True, eyes=(120, 160, 196)),
    "tower_lorenzo": dict(skin=(184, 160, 152), hair=(92, 66, 50), coat=(52, 48, 62),
                          accent=(110, 96, 70), hairline="bob", young=True, collar=True,
                          eyes=(90, 100, 120), cracks=True),
    "ecco": dict(skin=(210, 170, 146), hair=(150, 70, 40), coat=(150, 104, 42),
                 accent=(120, 36, 52), hairline="curly", nose=1.5, collar=True,
                 eyes=(110, 140, 90)),
    "francesca": dict(skin=(230, 202, 186), hair=(70, 44, 36), coat=(206, 200, 204),
                      accent=(160, 130, 160), hairline="loose", woman=True, lips=(180, 80, 86),
                      eyes=(100, 120, 110)),
    "black_mask": dict(skin=(20, 18, 28), hair=(14, 12, 20), coat=(24, 22, 32),
                       accent=(60, 54, 76), hairline="shawl", woman=True, mask="black"),
    "kerzhentsev": dict(skin=(206, 180, 164), hair=(70, 54, 46), coat=(118, 112, 116),
                        accent=(84, 80, 92), beard="goatee", hairline="high", collar=True,
                        glasses=True, eyes=(130, 150, 150)),
    "masha": dict(skin=(220, 186, 166), hair=(128, 100, 74), coat=(196, 198, 200),
                  accent=(150, 156, 166), hairline="shawl", woman=True, eyes=(110, 120, 110)),
    "prisoner": dict(skin=(232, 196, 178), hair=(224, 220, 216), coat=(122, 126, 132),
                     accent=(80, 84, 96), hairline="high", collar=True, sideburns=True,
                     eyes=(140, 176, 200)),
    # У Мысли лицо Андреева, только без сомнений
    "thought": dict(skin=(182, 178, 208), hair=(44, 38, 62), coat=(66, 58, 96),
                    accent=(206, 200, 226), beard="goatee", hairline="messy",
                    eyes=(232, 230, 244)),
    "vasily": dict(skin=(200, 168, 146), hair=(92, 76, 66), coat=(38, 34, 40),
                   accent=GOLD, beard="long", hairline="loose", nose=1.3, eyes=(236, 200, 120)),
    "eleazar": dict(skin=(112, 126, 150), hair=(34, 36, 48), coat=(150, 114, 52),
                    accent=(206, 164, 84), beard="full", hairline="messy", mask="gaze"),
    # Чехов: четыре дома, где собирались начать новую жизнь
    "nina": dict(skin=(216, 188, 174), hair=(128, 92, 62), coat=(76, 92, 116),
                 accent=(190, 196, 206), hairline="up", woman=True, collar=True, eyes=(110, 140, 170)),
    "kostik": dict(skin=(226, 196, 180), hair=(78, 58, 48), coat=(70, 82, 78),
                   accent=(150, 160, 150), hairline="messy", young=True, collar=True, eyes=(96, 120, 150)),
    "arkadina": dict(skin=(230, 200, 186), hair=(136, 74, 48), coat=(134, 42, 70),
                     accent=GOLD, hairline="up", woman=True, lips=(190, 60, 66), collar=True),
    "trigorin": dict(skin=(208, 184, 166), hair=(150, 134, 112), coat=(150, 140, 118),
                     accent=(110, 120, 100), beard="goatee", hairline="high", collar=True),
    "medvedenko": dict(skin=(204, 176, 158), hair=(112, 92, 74), coat=(92, 88, 76),
                       accent=(120, 110, 90), hairline="bob", moustache=True, ragged=True, glasses=True),
    "masha_black": dict(skin=(214, 192, 184), hair=(56, 44, 48), coat=(28, 26, 34),
                        accent=(70, 62, 82), hairline="up", woman=True, eyes=(110, 100, 120)),
    "vanya": dict(skin=(204, 172, 152), hair=(120, 104, 90), coat=(112, 90, 66),
                  accent=(160, 60, 58), beard="full", hairline="messy", collar=True, cravat=True),
    "nanny": dict(skin=(206, 178, 158), hair=(186, 182, 178), coat=(98, 78, 70),
                  accent=(150, 126, 100), hairline="shawl", woman=True),
    "sofya": dict(skin=(214, 184, 166), hair=(142, 106, 70), coat=(98, 108, 118),
                  accent=(170, 160, 140), hairline="loose", woman=True, collar=True),
    "astrov": dict(skin=(196, 164, 142), hair=(86, 64, 48), coat=(74, 92, 68),
                   accent=(150, 170, 110), hairline="bob", moustache=True, collar=True),
    "serebryakov": dict(skin=(214, 190, 176), hair=(196, 194, 192), coat=(48, 46, 58),
                        accent=(150, 140, 120), beard="goatee", hairline="high", glasses=True, collar=True),
    "natalya": dict(skin=(232, 198, 180), hair=(172, 120, 66), coat=(212, 134, 152),
                    accent=(96, 142, 88), hairline="up", woman=True, lips=(196, 76, 80), collar=True),
    "olga": dict(skin=(214, 186, 172), hair=(110, 82, 66), coat=(44, 58, 98),
                 accent=(120, 136, 176), hairline="up", woman=True, collar=True),
    "masha_prozorova": dict(skin=(218, 192, 182), hair=(44, 34, 40), coat=(26, 24, 32),
                            accent=(110, 40, 50), hairline="loose", woman=True, eyes=(90, 110, 120)),
    "irina": dict(skin=(228, 202, 188), hair=(166, 126, 82), coat=(214, 212, 212),
                  accent=(160, 176, 196), hairline="up", woman=True, eyes=(110, 150, 180)),
    "andrey": dict(skin=(218, 186, 168), hair=(120, 90, 66), coat=(88, 78, 92),
                   accent=(150, 130, 110), beard="goatee", hairline="bob", collar=True, glasses=True),
    "anya_grown": dict(skin=(222, 194, 178), hair=(150, 108, 66), coat=(166, 176, 150),
                       accent=(230, 226, 214), hairline="up", woman=True, collar=True, eyes=(100, 140, 130)),
    "dachnik": dict(skin=(230, 184, 158), hair=(150, 112, 74), coat=(222, 212, 184),
                    accent=(180, 80, 64), hat="wide", moustache=True, collar=True),
    "epikhodov": dict(skin=(216, 180, 160), hair=(108, 78, 52), coat=(72, 86, 122),
                      accent=(200, 180, 90), hairline="curly", moustache=True, collar=True, cravat=True),
    # Пушкин: бумажная набережная и герои четырёх книг
    "violinist": dict(skin=(196, 164, 142), hair=(170, 166, 162), coat=(74, 84, 104),
                      accent=(150, 96, 52), beard="goatee", hairline="loose", eyes=(214, 214, 220), collar=True),
    "album_lady": dict(skin=(236, 206, 192), hair=(150, 104, 66), coat=(118, 168, 206),
                       accent=(236, 214, 150), hairline="up", woman=True, collar=True, lips=(204, 96, 104)),
    "dandy": dict(skin=(230, 204, 190), hair=(110, 80, 54), coat=(52, 86, 132),
                  accent=(226, 200, 120), hairline="curly", young=True, collar=True, cravat=True),
    "nurse": dict(skin=(214, 182, 160), hair=(196, 190, 186), coat=(112, 140, 176),
                  accent=(224, 214, 190), hairline="shawl", woman=True),
    "baron": dict(skin=(198, 180, 160), hair=(190, 186, 176), coat=(58, 46, 40),
                  accent=GOLD, beard="full", hairline="high", nose=1.5, collar=True, eyes=(210, 170, 70)),
    "widow": dict(skin=(200, 178, 168), hair=(96, 78, 66), coat=(78, 86, 100),
                  accent=(110, 120, 140), hairline="shawl", woman=True),
    "mozart": dict(skin=(232, 202, 184), hair=(222, 216, 204), coat=(170, 48, 58),
                   accent=GOLD, hairline="curly", young=True, collar=True, cravat=True, eyes=(110, 150, 190)),
    "salieri": dict(skin=(196, 172, 156), hair=(46, 38, 40), coat=(34, 38, 50),
                    accent=(120, 108, 80), hairline="bob", collar=True, cravat=True, nose=1.2),
    "walsingham": dict(skin=(212, 190, 180), hair=(64, 48, 44), coat=(96, 28, 38),
                       accent=(190, 150, 80), hairline="messy", collar=True, eyes=(150, 160, 180)),
    "priest": dict(skin=(196, 170, 152), hair=(150, 142, 136), coat=(40, 38, 46),
                   accent=(206, 202, 194), beard="long", hairline="loose"),
    "grinev": dict(skin=(222, 186, 164), hair=(150, 128, 104), coat=(62, 92, 74),
                   accent=(196, 168, 96), hairline="high", sideburns=True, collar=True),
    "masha_mironova": dict(skin=(226, 198, 182), hair=(172, 136, 92), coat=(150, 128, 142),
                           accent=(214, 208, 212), hairline="up", woman=True, collar=True, eyes=(110, 134, 160)),
    "pugachev": dict(skin=(190, 146, 118), hair=(34, 28, 30), coat=(158, 36, 34),
                     accent=GOLD, beard="full", hairline="bob", hat="cap", eyes=(170, 130, 60)),
    "onegin": dict(skin=(212, 188, 174), hair=(58, 46, 44), coat=(30, 34, 46),
                   accent=(130, 140, 160), hairline="curly", sideburns=True, collar=True, cravat=True),
    "tatyana": dict(skin=(228, 204, 192), hair=(70, 50, 44), coat=(120, 30, 58),
                    accent=(230, 222, 226), hairline="up", woman=True, collar=True, eyes=(90, 96, 120)),
    "lensky": dict(skin=(238, 210, 194), hair=(52, 38, 34), coat=(70, 96, 140),
                   accent=(190, 206, 226), hairline="loose", young=True, collar=True, eyes=(120, 160, 200)),
    "chernomor": dict(skin=(184, 156, 134), hair=(222, 218, 226), coat=(92, 44, 104),
                      accent=GOLD, beard="huge", hat="turban", nose=1.6, eyes=(200, 150, 60)),
    # Лермонтов: горы, воды, развалины
    "old_monk": dict(skin=(206, 180, 162), hair=(214, 210, 212), coat=(44, 42, 54),
                     accent=(92, 88, 110), beard="long", hat="klobuk"),
    "jug_girl": dict(skin=(206, 164, 138), hair=(40, 30, 34), coat=(150, 52, 58),
                     accent=(226, 196, 120), hairline="shawl", woman=True),
    "mountain_sister": dict(skin=(190, 152, 130), hair=(84, 76, 82), coat=(58, 64, 92),
                            accent=(150, 150, 176), hairline="shawl", woman=True),
    "pechorin": dict(skin=(218, 192, 178), hair=(186, 158, 114), coat=(38, 58, 60),
                     accent=(190, 196, 206), hairline="curly", moustache=True, uniform=(66, 70, 84),
                     eyes=(120, 142, 156), brows=(40, 30, 30)),
    "azamat": dict(skin=(186, 144, 118), hair=(58, 50, 52), coat=(86, 74, 70),
                   accent=(150, 150, 160), beard="full", hat="papakha"),
    "mary": dict(skin=(234, 208, 196), hair=(98, 68, 52), coat=(168, 160, 196),
                 accent=(226, 222, 236), hairline="up", woman=True, collar=True, eyes=(66, 58, 66)),
    "maksim": dict(skin=(192, 150, 126), hair=(172, 166, 164), coat=(74, 82, 74),
                   accent=(196, 160, 90), hairline="high", moustache=True, sideburns=True, uniform=(120, 48, 44)),
    "demon": dict(skin=(156, 150, 184), hair=(24, 20, 40), coat=(58, 44, 104),
                  accent=(150, 120, 214), hairline="loose", wings=True, eyes=(226, 170, 255), young=True),
    "ruins_keeper": dict(skin=(214, 176, 150), hair=(110, 68, 44), coat=(112, 118, 84),
                         accent=(196, 180, 130), hairline="messy", woman=True, hat="wide", eyes=(96, 120, 84)),
    "guardian": dict(skin=(236, 220, 206), hair=(226, 206, 160), coat=(206, 210, 230),
                     accent=GOLD, hairline="loose", wings=True, eyes=(140, 176, 214)),
    # Гончаров: Выборгская сторона, Петербург, усадьба над Волгой и фрегат
    "oblomov": dict(skin=(232, 200, 180), hair=(150, 118, 88), coat=(150, 104, 150),
                    accent=GOLD, hairline="messy", eyes=(120, 128, 138)),
    "agafya": dict(skin=(234, 200, 180), hair=(128, 88, 62), coat=(120, 136, 168),
                   accent=(232, 226, 214), hairline="up", woman=True, eyes=(130, 134, 146)),
    "zakhar": dict(skin=(202, 164, 144), hair=(176, 168, 160), coat=(116, 112, 108),
                   accent=GOLD, hairline="high", sideburns=True, ragged=True, nose=1.4),
    "olga_ilyinskaya": dict(skin=(230, 206, 194), hair=(140, 104, 76), coat=(118, 124, 140),
                            accent=(178, 146, 208), hairline="up", woman=True, collar=True, eyes=(104, 126, 156)),
    "pyotr": dict(skin=(210, 188, 174), hair=(120, 114, 114), coat=(44, 50, 64),
                  accent=(200, 206, 214), hairline="high", sideburns=True, collar=True, cravat=True, eyes=(120, 134, 150)),
    "alexander": dict(skin=(228, 194, 172), hair=(176, 144, 96), coat=(70, 76, 92),
                      accent=(224, 196, 92), hairline="high", collar=True, cravat=True, eyes=(110, 140, 168)),
    "lizaveta_aduyeva": dict(skin=(232, 218, 212), hair=(98, 78, 72), coat=(176, 184, 204),
                             accent=(226, 230, 238), hairline="up", woman=True, collar=True, eyes=(140, 150, 166)),
    "bride": dict(skin=(238, 218, 208), hair=(110, 80, 58), coat=(240, 236, 232),
                  accent=(214, 220, 232), hairline="shawl", woman=True, young=True, eyes=(98, 110, 96)),
    "babushka": dict(skin=(220, 188, 170), hair=(224, 222, 226), coat=(74, 62, 84),
                     accent=(196, 160, 96), hairline="messy", woman=True, eyes=(84, 74, 70)),
    "vera": dict(skin=(230, 210, 202), hair=(46, 34, 40), coat=(44, 42, 60),
                 accent=(126, 116, 150), hairline="loose", woman=True, eyes=(48, 40, 52)),
    "marfenka": dict(skin=(242, 208, 190), hair=(204, 164, 104), coat=(236, 180, 186),
                     accent=(250, 236, 220), hairline="up", woman=True, young=True, eyes=(116, 150, 178)),
    "mark": dict(skin=(204, 172, 154), hair=(150, 122, 80), coat=(92, 86, 74),
                 accent=(120, 110, 90), hairline="messy", beard="goatee", ragged=True, eyes=(120, 134, 120)),
    "vasilisa": dict(skin=(210, 174, 152), hair=(120, 100, 88), coat=(96, 78, 74),
                     accent=(206, 180, 140), hairline="shawl", woman=True),
    "titus": dict(skin=(226, 200, 186), hair=(230, 228, 230), coat=(86, 78, 104),
                  accent=(240, 236, 228), hairline="curly", collar=True, cravat=True, eyes=(116, 134, 156)),
    "faddeev": dict(skin=(200, 154, 126), hair=(170, 128, 84), coat=(76, 98, 128),
                    accent=(230, 230, 232), hairline="bob", moustache=True, eyes=(104, 134, 160)),
    "helmsman": dict(skin=(214, 162, 132), hair=(188, 150, 98), coat=(62, 78, 108),
                     accent=(226, 228, 232), hat="cap", young=True, eyes=(110, 150, 178)),
    "ded": dict(skin=(200, 160, 138), hair=(222, 220, 220), coat=(118, 96, 74),
                accent=(196, 170, 120), beard="full", hairline="high", eyes=(110, 128, 144)),
    # Булгаков: больница, дом Турбиных, институт и квартира после бала
    "young_doctor": dict(skin=(216, 194, 180), hair=(150, 112, 70), coat=(214, 218, 222),
                         accent=(120, 140, 160), hairline="messy", young=True, collar=True, ragged=True, eyes=(110, 134, 160)),
    "mirror_doctor": dict(skin=(228, 226, 226), hair=(126, 96, 66), coat=(244, 248, 252),
                          accent=(150, 190, 214), hairline="high", young=True, collar=True, cravat=True, eyes=(190, 226, 240)),
    "demyan": dict(skin=(204, 170, 146), hair=(122, 104, 88), coat=(190, 190, 186),
                   accent=(140, 110, 80), hairline="high", moustache=True, eyes=(104, 96, 84)),
    "pelageya": dict(skin=(214, 180, 160), hair=(150, 144, 142), coat=(204, 206, 210),
                     accent=(150, 60, 56), hairline="shawl", woman=True, eyes=(96, 104, 116)),
    "anna_nikolaevna": dict(skin=(226, 196, 180), hair=(116, 80, 56), coat=(196, 204, 214),
                            accent=(236, 236, 236), hairline="up", woman=True, collar=True, eyes=(104, 128, 120)),
    "lariosik": dict(skin=(230, 206, 190), hair=(204, 176, 126), coat=(108, 98, 84),
                     accent=(190, 60, 60), hairline="messy", young=True, collar=True, cravat=True, eyes=(120, 160, 200)),
    "myshlaevsky": dict(skin=(208, 160, 138), hair=(70, 54, 46), coat=(96, 88, 78),
                        accent=(196, 180, 150), hairline="high", moustache=True, nose=1.2, eyes=(110, 110, 100)),
    "nikolka": dict(skin=(226, 196, 176), hair=(168, 136, 92), coat=(74, 82, 104),
                    accent=(206, 180, 110), hairline="curly", young=True, collar=True, eyes=(110, 146, 184)),
    "elena": dict(skin=(234, 210, 194), hair=(192, 116, 66), coat=(74, 62, 92),
                  accent=(232, 214, 176), hairline="up", woman=True, collar=True, lips=(178, 84, 80), eyes=(92, 122, 104)),
    "ivanov": dict(skin=(208, 188, 174), hair=(66, 60, 62), coat=(204, 204, 200),
                   accent=(90, 100, 120), beard="goatee", glasses=True, collar=True, cravat=True),
    "watchman": dict(skin=(198, 160, 134), hair=(200, 196, 190), coat=(108, 92, 70),
                     accent=(150, 124, 80), beard="full", hat="cap", eyes=(112, 126, 140)),
    "frida": dict(skin=(226, 208, 202), hair=(60, 42, 44), coat=(94, 46, 66),
                  accent=(140, 170, 214), hairline="loose", woman=True, eyes=(96, 90, 110)),
    "pilate": dict(skin=(206, 178, 156), hair=(150, 144, 138), coat=(238, 234, 226),
                   accent=(140, 32, 42), hairline="high", eyes=(96, 92, 88)),
    "woland": dict(skin=(196, 170, 150), hair=(34, 28, 32), coat=(44, 38, 52),
                   accent=(196, 160, 84), hairline="high", brows=True, eyes=(82, 150, 104), cravat=True),
}

# Те, у кого вместо одежды перья и чешуя
CREATURES = {
    "falcon": dict(body=(142, 100, 66), wing=(98, 68, 50), breast=(222, 196, 156),
                   beak=(226, 176, 70), eyes=(240, 190, 70)),
    "petrel": dict(body=(46, 48, 62), wing=(30, 32, 44), breast=(116, 122, 140),
                   beak=(150, 146, 140), eyes=(214, 226, 236)),
    "grass_snake": dict(paint="snake", body=(84, 100, 70), breast=(232, 190, 70), eyes=(220, 200, 110)),
    # Кот учёный и гости из сна Татьяны
    "cat": dict(paint="cat", body=(62, 58, 70), breast=(204, 194, 186), eyes=(150, 200, 90)),
    "dog_horned": dict(paint="horned", body=(118, 74, 58), breast=(168, 120, 92), eyes=(224, 120, 50)),
    "goat_witch": dict(paint="goat_witch", body=(96, 82, 104), breast=(178, 164, 150), eyes=(196, 200, 90)),
    "skeleton": dict(paint="skeleton", body=(212, 204, 188), breast=(52, 46, 58), eyes=(110, 170, 210)),
    "crab": dict(paint="crab", body=(176, 72, 52), breast=(46, 38, 48), eyes=(240, 200, 90)),
    "goose_skull": dict(paint="goose_skull", body=(222, 218, 210), breast=(192, 44, 46), eyes=(40, 34, 46)),
    "mill": dict(paint="mill", body=(130, 104, 78), breast=(198, 184, 156), eyes=(240, 190, 80)),
    # Барс и гости утёса
    "leopard": dict(paint="leopard", body=(206, 170, 112), breast=(236, 222, 194), eyes=(170, 214, 120)),
    "cloudlet": dict(paint="cloudlet", body=(238, 214, 226), breast=(196, 190, 224), eyes=(120, 150, 206)),
    "oak_leaf_guest": dict(paint="oak_leaf", body=(204, 150, 62), breast=(126, 82, 44), eyes=(226, 214, 170)),
    "lone_sail": dict(paint="sail", body=(236, 238, 246), breast=(72, 58, 66), eyes=(150, 176, 214)),
    # Халат Обломова встаёт без хозяина
    "living_robe": dict(paint="robe", body=(158, 104, 150), breast=(206, 160, 84), eyes=(0, 0, 0)),
    # Змея, которая по бумагам курица, и кот в чужой мантии
    "misprint": dict(paint="misprint", body=(112, 128, 84), breast=(232, 224, 200), eyes=(214, 60, 46)),
    "behemoth": dict(paint="robed_cat", body=(34, 30, 40), breast=(126, 34, 48), eyes=(236, 190, 70)),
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
    if name in CREATURES:
        return creature(name)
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

    # Сын орла: за плечами тень крыльев
    if look.get("wings"):
        for x in (-1, 1):
            draw.polygon([(450 + x * k, y) for k, y in (
                (150, 780), (330, 380), (430, 300), (410, 520), (440, 640), (390, 760),
                (430, 900), (340, 1000))], fill=dim(coat, 0.7))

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
    if uniform := look.get("uniform"):
        draw.polygon([(366, 640), (534, 640), (546, 742), (450, 790), (354, 742)], fill=uniform)
        draw.line([(450, 650), (450, 1200)], fill=dim(coat, 0.5), width=10)
        for x in (-1, 1):
            draw.polygon([(450 + x * k, y) for k, y in ((190, 800), (330, 830), (392, 960), (300, 930))], fill=GOLD)
            for i in range(6):
                draw.line([(450 + x * (296 + i * 18), 930 + i * 5), (450 + x * (300 + i * 20), 996 + i * 8)], fill=dim(GOLD, 0.8), width=9)
        for y in range(840, 1180, 74):
            draw.ellipse((420, y, 446, y + 26), fill=GOLD)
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
    if look.get("hat") == "klobuk":
        draw.polygon(curve(mirror([(450, 60), (350, 70), (316, 170), (308, 300), (450, 306)])), fill=dim(coat, 0.9))
        for x in (-1, 1):
            draw.polygon([(450 + x * k, y) for k, y in ((136, 180), (176, 360), (210, 700), (150, 760), (134, 420))],
                         fill=dim(coat, 0.7))
    if look.get("hat") == "papakha":
        draw.polygon(curve(mirror([(450, 80), (320, 92), (270, 190), (290, 310), (450, 316)])), fill=(52, 44, 50))
        for _ in range(70):
            x, y = rnd.randint(286, 614), rnd.randint(100, 306)
            draw.ellipse((x - 17, y - 17, x + 17, y + 17), fill=dim((66, 56, 62), rnd.uniform(0.7, 1.5)))
    if look.get("hat") == "cap":
        draw.polygon(curve(mirror([(450, 130), (330, 150), (270, 230), (320, 288), (450, 290)])),
                     fill=dim(coat, 0.8))
        draw.polygon([(330, 276), (570, 276), (600, 318), (300, 318)], fill=dim(coat, 0.5))

    if look.get("bandage"):
        draw.polygon([(304, 246), (596, 214), (604, 300), (300, 336)], fill=(206, 196, 180))
        draw.line([(306, 290), (600, 256)], fill=(168, 154, 140), width=8)
        draw.ellipse((516, 226, 572, 276), fill=(150, 48, 44))
    if look.get("coal"):
        draw.ellipse((372, 890, 528, 1056), fill=(176, 50, 26))
        draw.ellipse((400, 920, 500, 1026), fill=(244, 128, 40))
        draw.ellipse((426, 946, 474, 1000), fill=(255, 226, 150))

    if mask := look.get("mask"):
        wear_mask(draw, mask, skin)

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


def recalled(name: str) -> Image.Image:
    """
    Портрет в овальной раме: лицо или тот же силуэт под вуалью. Слои совпадают, игра их смешивает
    """
    veiled = name.endswith("_veil")
    figure = portrait(name.removesuffix("_veil"))
    rng = np.random.default_rng(zlib.crc32(b"recalled"))
    oval = (110, 60, 790, 966)
    base = gradient((120, 104, 98), (70, 58, 66)).resize(PORTRAIT).convert("RGBA")
    if veiled:
        # Вуаль темнее силуэта у краёв, а посередине сквозь неё виден только овал головы
        shade = Image.new("RGBA", PORTRAIT, (30, 26, 38, 255))
        base = Image.blend(base, Image.new("RGBA", PORTRAIT, (40, 34, 48, 255)), 0.45)
        base.paste(shade, (0, 0), figure.getchannel("A"))
        draw = ImageDraw.Draw(base)
        draw.ellipse((322, 240, 578, 650), fill=(58, 50, 66, 255))
        for i in range(-12, 24):
            draw.line([(i * 60, 0), (i * 60 + 620, 1200)], fill=(74, 64, 84, 255), width=4)
            draw.line([(i * 60 + 620, 0), (i * 60, 1200)], fill=(74, 64, 84, 255), width=4)
    base = mosaic(base, scatter(PORTRAIT, 0.2 + edges(base), 2200, rng), rng)
    if not veiled:
        base.alpha_composite(figure)
    window = Image.new("L", PORTRAIT, 0)
    ImageDraw.Draw(window).ellipse(oval, fill=255)
    image = Image.new("RGBA", PORTRAIT, (0, 0, 0, 0))
    image.paste(base, (0, 0), window)
    draw = ImageDraw.Draw(image)
    draw.ellipse(oval, outline=dim(GOLD, 0.55), width=26)
    draw.ellipse([v + d for v, d in zip(oval, (7, 7, -7, -7))], outline=GOLD, width=9)
    return image.crop((90, 40, 810, 1000))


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
    if look.get("mask"):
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
                  fill=look.get("brows", dim(look["hair"], 0.6)), width=7 if look.get("woman") else 12)
        if look.get("glasses"):
            draw.ellipse((cx - 50, 356, cx + 50, 444), outline=GOLD, width=5)
    if look.get("glasses"):
        draw.line([(438, 396), (462, 396)], fill=GOLD, width=5)
    if look.get("cracks"):
        for start in ((330, 300), (560, 470), (300, 800), (600, 860), (500, 1010), (250, 1000)):
            crack(draw, start, rnd)


def wear_mask(draw: ImageDraw.ImageDraw, mask: str, skin) -> None:
    """
    Закрывает черты тем, что у персонажа вместо лица: гладким местом, небом, пустотой, улыбкой
    """
    oval = curve(mirror([(450, 276), (384, 286), (336, 350), (328, 450), (350, 550), (400, 626),
                         (450, 648)]))
    fill = {"empty": (16, 14, 24), "sky": (122, 164, 208)}.get(mask, skin)
    draw.polygon(oval, fill=fill)
    if mask == "sky":
        for x, y, w in ((372, 400, 120), (430, 376, 110), (440, 416, 100), (380, 540, 90)):
            draw.ellipse((x, y, x + w, y + 46), fill=(240, 244, 250))
    if mask == "empty":
        for x in (300, 352, 548, 604):
            draw.polygon([(x, 700), (x + 12, 770), (x, 786), (x - 12, 770)], fill=(170, 200, 226))
    if mask == "smile":
        draw.polygon(curve([(338, 420), (450, 470), (562, 420), (540, 560), (450, 620), (360, 560)]),
                     fill=(158, 112, 108))
        draw.polygon(curve([(354, 442), (450, 488), (546, 442), (526, 536), (450, 584), (374, 536)]),
                     fill=(246, 242, 232))
        for x in range(384, 530, 33):
            draw.line([(x, 450), (450 + (x - 450) * 0.9, 578)], fill=(150, 140, 140), width=5)
    if mask in ("laugh", "split"):
        for x in (-1, 1):
            draw.polygon(curve([(450 + x * 24, 410), (450 + x * 66, 368), (450 + x * 108, 404),
                                (450 + x * 66, 392)]), fill=(24, 8, 14))
        draw.polygon(curve([(334, 446), (450, 496), (566, 446), (546, 570), (450, 646), (354, 570)]),
                     fill=(38, 6, 12))
        for top in (True, False):
            for i in range(8):
                x = 366 + i * 24
                bend = 24 * math.sin(i / 7 * math.pi)
                y = 466 + bend if top else 588 + bend * 1.2
                draw.polygon([(x - 11, y), (x + 11, y), (x, y + (44 if top else -40))],
                             fill=(236, 222, 200))
    if mask in ("hush", "split"):
        # У «Смеха и Молчания» правая половина лица молчит
        half = [p for p in oval if p[0] >= 450] if mask == "split" else oval
        draw.polygon(half, fill=(92, 92, 110))
        for x in (-1, 1) if mask == "hush" else (1,):
            draw.arc((450 + x * 62 - 42, 372, 450 + x * 62 + 42, 424), 20, 160,
                     fill=(24, 20, 32), width=9)
    if mask == "split":
        draw.line([(450, 270), (440, 380), (458, 500), (450, 650)], fill=(12, 8, 14), width=9)
    if mask == "black":
        draw.polygon(oval, fill=(34, 30, 44))
        draw.polygon([(450, 300), (560, 400), (540, 560), (450, 648)], fill=(20, 18, 28))
        for x in (-1, 1):
            draw.polygon(curve([(450 + x * 26, 416), (450 + x * 64, 388), (450 + x * 102, 398),
                                (450 + x * 62, 424)]), fill=GOLD)
        draw.line([(410, 560), (450, 570), (490, 560)], fill=(90, 80, 110), width=6)
    if mask == "gaze":
        draw.polygon([(442, 390), (462, 390), (480, 508), (430, 508)], fill=dim(skin, 0.7))
        draw.line([(408, 566), (450, 560), (492, 566)], fill=dim(skin, 0.4), width=12)
        for x in (-1, 1):
            draw.ellipse((450 + x * 62 - 50, 356, 450 + x * 62 + 50, 442), fill=dim(skin, 0.45))
            draw.ellipse((450 + x * 62 - 34, 372, 450 + x * 62 + 34, 426), fill=(6, 6, 12))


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


def creature(name: str) -> Image.Image:
    """
    Птицы, Уж, Кот и гости из сна: у них нет человеческого лица
    """
    look = CREATURES[name]
    rng, rnd = np.random.default_rng(zlib.crc32(name.encode())), random.Random(name)
    image = Image.new("RGBA", PORTRAIT, (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)
    eyes = CREATURE_PAINTERS[look.get("paint", "bird")](draw, look, rnd)
    base = image.filter(ImageFilter.GaussianBlur(3))
    result = mosaic(base, scatter(PORTRAIT, 0.12 + edges(base), 2600, rng), rng)
    draw = ImageDraw.Draw(result)
    for x, y in eyes:
        draw.ellipse((x - 27, y - 27, x + 27, y + 27), fill=look["eyes"], outline=(22, 16, 26), width=6)
        draw.ellipse((x - 12, y - 14, x + 12, y + 14), fill=(22, 16, 26))
        draw.ellipse((x - 14, y - 16, x - 4, y - 6), fill=(244, 238, 224))
    return result


def draw_bird(draw: ImageDraw.ImageDraw, look: dict, rnd: random.Random) -> list[tuple[int, int]]:
    """
    Птица грудью к зрителю, крылья сложены, клюв вниз. Возвращает, где глаза
    """
    body, wing, breast = look["body"], look["wing"], look["breast"]
    draw.polygon(curve(mirror([(450, 470), (300, 520), (230, 700), (250, 920), (350, 1130),
                               (450, 1160)])), fill=body)
    draw.polygon(curve(mirror([(450, 560), (366, 600), (330, 760), (370, 960), (450, 1050)])),
                 fill=breast)
    for x in (-1, 1):
        draw.polygon([(450 + x * k, y) for k, y in (
            (120, 520), (250, 590), (300, 800), (260, 1010), (190, 1190), (170, 940), (120, 760))],
                     fill=wing)
        for i in range(5):
            draw.line([(450 + x * (170 + i * 26), 640 + i * 30), (450 + x * (180 + i * 14), 1130 - i * 30)],
                      fill=dim(wing, 1.5), width=9)
        draw.line([(450 + x * 70, 1130), (450 + x * 76, 1190)], fill=look["beak"], width=26)
    for _ in range(26):
        x, y = rnd.randint(366, 534), rnd.randint(640, 960)
        draw.polygon([(x - 13, y), (x + 13, y), (x, y + 32)], fill=dim(body, 0.8))
    draw.polygon(curve(mirror([(450, 210), (350, 240), (302, 350), (330, 480), (450, 560)])), fill=body)
    draw.polygon(curve(mirror([(450, 372), (372, 390), (360, 460), (450, 530)])), fill=breast)
    draw.polygon([(404, 394), (496, 394), (486, 450), (450, 516), (424, 452)], fill=look["beak"])
    draw.polygon([(450, 398), (496, 394), (486, 450), (450, 516)], fill=dim(look["beak"], 0.6))
    return [(372, 348), (528, 348)]


def draw_snake(draw: ImageDraw.ImageDraw, look: dict, rnd: random.Random) -> list[tuple[int, int]]:
    """
    Уж кольцами на камне, голова поднята. Возвращает, где глаза
    """
    body, spot = look["body"], look["breast"]
    draw.polygon([(120, 1200), (170, 1060), (420, 1010), (700, 1040), (800, 1200)], fill=(92, 88, 96))
    for i, (w, y) in enumerate(((300, 1010), (250, 920), (190, 840))):
        draw.ellipse((450 - w, y - 74, 450 + w, y + 74), fill=dim(body, 0.75 + i * 0.16))
        for _ in range(9):
            x = rnd.randint(470 - w, 430 + w)
            draw.ellipse((x - 15, y + 6, x + 15, y + 34), fill=dim(body, 0.5))
    for i in range(40):
        y = 440 + i * 10
        x = 450 + math.sin((y - 440) / 400 * math.tau) * 46
        draw.ellipse((x - 58, y - 40, x + 58, y + 40), fill=dim(body, 1 if i % 6 < 4 else 0.8))
    draw.polygon(curve(mirror([(450, 260), (360, 290), (318, 380), (372, 470), (450, 500)])), fill=body)
    for x in (-1, 1):
        draw.ellipse((450 + x * 104 - 34, 420, 450 + x * 104 + 34, 484), fill=spot)
    draw.line([(450, 494), (450, 556)], fill=(170, 48, 48), width=10)
    for x in (-1, 1):
        draw.line([(450, 552), (450 + x * 22, 586)], fill=(170, 48, 48), width=8)
    return [(392, 366), (508, 366)]


def draw_cat(draw: ImageDraw.ImageDraw, look: dict, rnd: random.Random) -> list[tuple[int, int]]:
    """
    Кот учёный сидит, на шее золотая цепь. Возвращает, где глаза
    """
    body, light = look["body"], look["breast"]
    draw.polygon(curve([(640, 1130), (790, 1040), (800, 860), (730, 760), (770, 730), (860, 840),
                        (870, 1060), (700, 1190)]), fill=dim(body, 0.8))
    draw.polygon(curve(mirror([(450, 540), (300, 640), (220, 860), (200, 1190), (450, 1200)])), fill=body)
    draw.polygon(curve(mirror([(450, 640), (386, 700), (366, 860), (400, 1010), (450, 1040)])), fill=light)
    for x in (-1, 1):
        draw.polygon([(450 + x * 60, 250), (450 + x * 190, 110), (450 + x * 196, 340)], fill=body)
        draw.polygon([(450 + x * 94, 240), (450 + x * 170, 160), (450 + x * 172, 300)], fill=(150, 104, 104))
        draw.ellipse((450 + x * 110 - 70, 1110, 450 + x * 110 + 70, 1200), fill=dim(light, 0.95))
    draw.polygon(curve(mirror([(450, 210), (320, 240), (240, 360), (270, 490), (360, 580), (450, 600)])), fill=body)
    draw.polygon(curve(mirror([(450, 430), (384, 450), (366, 520), (410, 570), (450, 574)])), fill=light)
    draw.polygon([(424, 440), (476, 440), (450, 474)], fill=(196, 110, 110))
    for x in (-1, 1):
        draw.line([(450, 474), (450 + x * 40, 512)], fill=(40, 34, 44), width=8)
        for y in (470, 496, 522):
            draw.line([(450 + x * 60, y), (450 + x * 240, y - 30 + (y - 496) * 1.4)], fill=(230, 224, 214), width=6)
    for i in range(13):
        a = math.pi * i / 12
        x, y = 450 - math.cos(a) * 190, 590 + math.sin(a) * 96
        draw.ellipse((x - 25, y - 18, x + 25, y + 18), outline=GOLD, width=11)
    for i in range(9):
        draw.ellipse((590 + i * 34, 690 + i * 56, 640 + i * 34, 726 + i * 56), outline=GOLD, width=11)
    return [(372, 372), (528, 372)]


def draw_horned(draw: ImageDraw.ImageDraw, look: dict, rnd: random.Random) -> list[tuple[int, int]]:
    """
    В рогах, с собачьей мордой
    """
    body, light = look["body"], look["breast"]
    draw.polygon(curve(mirror([(450, 620), (250, 700), (140, 900), (110, 1210), (450, 1210)])), fill=dim(body, 0.7))
    for x in (-1, 1):
        draw.polygon(curve([(450 + x * k, y) for k, y in (
            (90, 270), (230, 220), (300, 90), (250, 40), (340, 80), (330, 240), (180, 350))]), fill=(214, 196, 160))
        draw.polygon([(450 + x * 140, 330), (450 + x * 250, 420), (450 + x * 210, 590), (450 + x * 130, 480)],
                     fill=dim(body, 0.8))
    draw.polygon(curve(mirror([(450, 230), (330, 270), (290, 400), (350, 600), (400, 720), (450, 730)])), fill=body)
    draw.polygon(curve(mirror([(450, 440), (380, 480), (366, 620), (410, 690), (450, 700)])), fill=light)
    draw.ellipse((404, 480, 496, 548), fill=(30, 24, 30))
    draw.polygon([(376, 620), (524, 620), (500, 668), (400, 668)], fill=(70, 20, 26))
    for x in range(386, 520, 24):
        draw.polygon([(x, 620), (x + 20, 620), (x + 10, 652)], fill=(240, 232, 214))
    return [(376, 396), (524, 396)]


def draw_goat_witch(draw: ImageDraw.ImageDraw, look: dict, rnd: random.Random) -> list[tuple[int, int]]:
    """
    Ведьма с козьей бородой
    """
    body, light = look["body"], look["breast"]
    draw.polygon(curve(mirror([(450, 580), (270, 700), (170, 900), (130, 1210), (450, 1210)])), fill=body)
    draw.polygon(mirror([(450, 150), (300, 220), (230, 460), (200, 720), (330, 660), (450, 660)]), fill=dim(body, 0.7))
    draw.polygon(curve(mirror([(450, 250), (350, 280), (322, 400), (380, 560), (450, 620)])), fill=light)
    draw.polygon([(436, 390), (468, 390), (520, 520), (440, 510)], fill=dim(light, 0.7))
    draw.polygon([(392, 548), (510, 540), (450, 572)], fill=(80, 40, 50))
    draw.polygon([(396, 580), (504, 580), (478, 760), (436, 900), (424, 740)], fill=(224, 220, 212))
    for x in (-1, 1):
        draw.polygon([(450 + x * 50, 250), (450 + x * 100, 120), (450 + x * 124, 270)], fill=(120, 104, 92))
        draw.polygon([(450 + x * 200, 900), (450 + x * 80, 1010), (450 + x * 60, 1070), (450 + x * 220, 1000)],
                     fill=light)
    return [(388, 386), (514, 386)]


def draw_skeleton(draw: ImageDraw.ImageDraw, look: dict, rnd: random.Random) -> list[tuple[int, int]]:
    """
    Остов, чопорный и гордый: мундир на рёбрах
    """
    bone, dark = look["body"], look["breast"]
    draw.polygon(mirror([(450, 640), (230, 700), (180, 1210), (450, 1210)]), fill=dark)
    draw.polygon([(396, 660), (504, 660), (560, 1210), (340, 1210)], fill=dim(dark, 0.6))
    draw.rectangle((432, 560, 468, 1200), fill=bone)
    for i in range(6):
        y = 740 + i * 72
        draw.arc((330, y - 50, 570, y + 50), 180, 360, fill=bone, width=20)
    for x in (-1, 1):
        draw.ellipse((450 + x * 220 - 62, 690, 450 + x * 220 + 62, 760), fill=GOLD)
    draw.polygon(curve(mirror([(450, 180), (330, 220), (300, 350), (350, 460), (370, 570), (450, 590)])), fill=bone)
    for x in (-1, 1):
        draw.ellipse((450 + x * 66 - 46, 340, 450 + x * 66 + 46, 432), fill=(28, 22, 34))
    draw.polygon([(450, 430), (474, 484), (426, 484)], fill=(28, 22, 34))
    for x in range(384, 520, 22):
        draw.line([(x, 520), (x, 566)], fill=(60, 50, 60), width=7)
    return [(384, 386), (516, 386)]


def draw_crab(draw: ImageDraw.ImageDraw, look: dict, rnd: random.Random) -> list[tuple[int, int]]:
    """
    Рак верхом на пауке
    """
    shell, spider = look["body"], look["breast"]
    for x in (-1, 1):
        for i in range(4):
            draw.line([(450 + x * 110, 900 + i * 30), (450 + x * (290 + i * 26), 740 + i * 70),
                       (450 + x * (330 + i * 26), 1190)], fill=spider, width=26)
    draw.ellipse((230, 800, 670, 1130), fill=spider)
    for x in (-1, 1):
        draw.line([(450 + x * 130, 640), (450 + x * 280, 560), (450 + x * 290, 400)], fill=dim(shell, 0.8), width=44)
        draw.polygon(curve([(450 + x * k, y) for k, y in (
            (250, 420), (200, 260), (280, 170), (300, 290), (350, 190), (390, 300), (340, 430))]), fill=shell)
        draw.line([(450 + x * 40, 410), (450 + x * 60, 330)], fill=shell, width=22)
    draw.polygon(curve(mirror([(450, 390), (330, 430), (290, 600), (350, 800), (450, 880)])), fill=shell)
    for y in (560, 640, 720):
        draw.arc((320, y - 60, 580, y + 60), 20, 160, fill=dim(shell, 0.55), width=14)
    for x in (-1, 1):
        draw.ellipse((450 + x * 70 - 18, 880, 450 + x * 70 + 18, 916), fill=(200, 60, 50))
    return [(390, 320), (510, 320)]


def draw_goose_skull(draw: ImageDraw.ImageDraw, look: dict, rnd: random.Random) -> list[tuple[int, int]]:
    """
    Череп на гусиной шее, в красном колпаке
    """
    bone, red = look["body"], look["breast"]
    draw.polygon(curve(mirror([(450, 820), (280, 880), (180, 1060), (190, 1210), (450, 1210)])), fill=dim(bone, 0.85))
    for i in range(46):
        y = 520 + i * 10
        x = 450 + math.sin(i / 45 * math.tau) * 90
        draw.ellipse((x - 48, y - 30, x + 48, y + 30), fill=dim(bone, 1 if i % 7 < 5 else 0.82))
    draw.polygon(curve(mirror([(450, 250), (336, 280), (310, 390), (360, 480), (380, 560), (450, 570)])), fill=bone)
    draw.polygon([(318, 320), (582, 320), (560, 210), (640, 90), (700, 150), (600, 70), (470, 90), (350, 200)], fill=red)
    draw.ellipse((666, 120, 736, 190), fill=(240, 236, 226))
    draw.rectangle((306, 300, 594, 348), fill=(236, 230, 220))
    for x in (-1, 1):
        draw.ellipse((450 + x * 62 - 44, 376, 450 + x * 62 + 44, 460), fill=(226, 190, 90))
    for x in range(392, 512, 22):
        draw.line([(x, 508), (x, 552)], fill=(70, 60, 66), width=7)
    return [(388, 418), (512, 418)]


def draw_mill(draw: ImageDraw.ImageDraw, look: dict, rnd: random.Random) -> list[tuple[int, int]]:
    """
    Мельница вприсядку: крылья вразлёт, ноги согнуты
    """
    wood, sail = look["body"], look["breast"]
    for x in (-1, 1):
        draw.line([(450 + x * 100, 990), (450 + x * 260, 1060), (450 + x * 150, 1190)], fill=dim(wood, 0.6), width=54)
        draw.ellipse((450 + x * 190 - 76, 1150, 450 + x * 190 + 76, 1200), fill=(50, 40, 44))
    draw.polygon([(320, 480), (580, 480), (640, 1030), (260, 1030)], fill=wood)
    for y in range(540, 1020, 60):
        draw.line([(300, y), (600, y)], fill=dim(wood, 0.7), width=9)
    draw.polygon([(290, 490), (450, 330), (610, 490)], fill=dim(wood, 0.6))
    for i in range(4):
        a = 0.6 + i * math.pi / 2
        dx, dy = math.cos(a), math.sin(a)
        tip = (450 + dx * 400, 520 + dy * 400)
        draw.line([(450, 520), tip], fill=dim(wood, 0.5), width=22)
        draw.polygon([(450 + dx * 90, 520 + dy * 90), tip, (tip[0] - dy * 90, tip[1] + dx * 90),
                      (450 + dx * 90 - dy * 90, 520 + dy * 90 + dx * 90)], fill=sail)
    draw.polygon([(390, 800), (510, 800), (480, 850), (420, 850)], fill=(60, 26, 30))
    return [(390, 710), (510, 710)]


def draw_leopard(draw: ImageDraw.ImageDraw, look: dict, rnd: random.Random) -> list[tuple[int, int]]:
    """
    Барс сидит, припав на передние лапы. Возвращает, где глаза
    """
    body, light, dark = look["body"], look["breast"], (52, 40, 42)
    draw.line(curve([(640, 1100), (820, 1060), (860, 900), (780, 780), (840, 700)]), fill=body, width=54)
    draw.polygon(curve(mirror([(450, 500), (260, 600), (150, 840), (160, 1190), (450, 1200)])), fill=body)
    draw.polygon(curve(mirror([(450, 640), (380, 720), (350, 900), (390, 1060), (450, 1080)])), fill=light)
    for x in (-1, 1):
        draw.polygon([(450 + x * k, y) for k, y in ((70, 800), (190, 780), (210, 1190), (70, 1190))], fill=dim(body, 1.1))
        draw.ellipse((450 + x * 130 - 86, 1120, 450 + x * 130 + 86, 1200), fill=light)
        for i in range(3):
            left = 450 + x * 130 - 50 + i * 40
            draw.polygon([(left, 1176), (left + 22, 1176), (left + 11, 1200)], fill=dark)
        draw.ellipse((450 + x * 160 - 62, 176, 450 + x * 160 + 62, 300), fill=body)
        draw.ellipse((450 + x * 160 - 34, 204, 450 + x * 160 + 34, 272), fill=(120, 82, 78))
    draw.polygon(curve(mirror([(450, 200), (300, 226), (224, 360), (256, 500), (350, 610), (450, 630)])), fill=body)
    draw.polygon(curve(mirror([(450, 440), (356, 456), (334, 540), (396, 614), (450, 620)])), fill=light)
    draw.polygon([(406, 444), (494, 444), (450, 496)], fill=(150, 88, 88))
    draw.polygon([(376, 540), (524, 540), (490, 606), (410, 606)], fill=(70, 28, 36))
    for x in (396, 484):
        draw.polygon([(x, 540), (x + 24, 540), (x + 12, 588)], fill=(244, 238, 222))
    for _ in range(80):
        x, y = rnd.randint(190, 710), rnd.randint(640, 1100)
        if abs(x - 450) > 90:
            draw.ellipse((x - 20, y - 15, x + 20, y + 15), outline=dark, width=9)
    for x, y in ((340, 270), (400, 246), (450, 280), (500, 246), (560, 270), (300, 450), (600, 450), (450, 330)):
        draw.ellipse((x - 14, y - 11, x + 14, y + 11), fill=dark)
    return [(360, 378), (540, 378)]


def draw_cloudlet(draw: ImageDraw.ImageDraw, look: dict, rnd: random.Random) -> list[tuple[int, int]]:
    """
    Тучка: пухлая, снизу сиреневая, капает. Возвращает, где глаза
    """
    for x, y, r in ((250, 760, 140), (640, 770, 150), (450, 800, 180), (330, 620, 160), (570, 610, 170), (450, 530, 160)):
        draw.ellipse((x - r, y - r, x + r, y + r), fill=dim(look["body"], rnd.uniform(0.94, 1.06)))
    for x, y, r in ((270, 870, 80), (450, 920, 110), (630, 880, 84)):
        draw.ellipse((x - r, y - r * 0.6, x + r, y + r * 0.6), fill=look["breast"])
    for x in (300, 420, 520, 640):
        y = rnd.randint(1000, 1100)
        draw.polygon([(x, y - 46), (x + 18, y), (x, y + 20), (x - 18, y)], fill=(130, 166, 220))
    for x in (330, 570):
        draw.ellipse((x - 44, 740, x + 44, 790), fill=(244, 168, 176))
    draw.arc((390, 700, 510, 800), 15, 165, fill=(120, 76, 100), width=13)
    return [(380, 660), (520, 660)]


def draw_oak_leaf(draw: ImageDraw.ImageDraw, look: dict, rnd: random.Random) -> list[tuple[int, int]]:
    """
    Дубовый листок стоит на черешке, за которым спрятан жёлудь. Возвращает, где глаза
    """
    body, vein = look["body"], look["breast"]
    edge = [(450, 170), (380, 220), (330, 330), (370, 390), (240, 420), (200, 540), (320, 610), (190, 680),
            (220, 810), (340, 830), (330, 930), (420, 980), (450, 1010)]
    draw.polygon(curve(mirror(edge)), fill=body)
    draw.polygon(curve([(450, 170), *[(900 - x, y) for x, y in edge[1:-1]], (450, 1010)]), fill=dim(body, 0.78))
    draw.line([(450, 220), (450, 1010), (420, 1180)], fill=vein, width=20)
    for y, x in ((430, 250), (640, 240), (820, 270)):
        for side in (x, 900 - x):
            draw.line([(450, y + 110), (side, y)], fill=vein, width=11)
    for _ in range(12):
        x, y = rnd.randint(280, 620), rnd.randint(300, 940)
        draw.ellipse((x - 14, y - 11, x + 14, y + 11), fill=dim(vein, 1.2))
    draw.ellipse((468, 1070, 552, 1180), fill=(150, 160, 84))
    draw.polygon([(456, 1086), (564, 1086), (540, 1046), (480, 1046)], fill=(112, 78, 52))
    draw.line([(404, 690), (450, 676), (500, 694)], fill=(84, 48, 34), width=13)
    return [(376, 560), (524, 560)]


def draw_sail(draw: ImageDraw.ImageDraw, look: dict, rnd: random.Random) -> list[tuple[int, int]]:
    """
    Парус с лодкой, накренился и смотрит вбок. Возвращает, где глаза
    """
    body, hull = look["body"], look["breast"]
    draw.line([(430, 90), (500, 980)], fill=hull, width=24)
    draw.polygon(curve([(450, 110), (620, 360), (770, 640), (800, 850), (640, 880), (500, 880)]), fill=body)
    draw.polygon(curve([(420, 190), (330, 470), (170, 790), (300, 850), (480, 870)]), fill=dim(body, 0.8))
    for i in range(4):
        draw.line([(470 + i * 8, 320 + i * 140), (580 + i * 60, 380 + i * 132)], fill=dim(body, 0.7), width=8)
    draw.polygon(curve([(140, 930), (450, 980), (820, 900), (720, 1090), (500, 1130), (260, 1090)]), fill=hull)
    draw.line([(150, 946), (450, 994), (806, 920)], fill=GOLD, width=11)
    for i in range(6):
        draw.arc((40 + i * 140, 1080 + i % 2 * 24, 230 + i * 140, 1190), 180, 360, fill=(120, 156, 204), width=17)
    draw.line([(566, 720), (650, 706)], fill=(110, 116, 144), width=12)
    return [(560, 600), (670, 590)]


def draw_robe(draw: ImageDraw.ImageDraw, look: dict, rnd: random.Random) -> list[tuple[int, int]]:
    """
    Халат стоит сам, рукава раскрыты для объятия. Внутри никого, поэтому и глаз нет
    """
    body, trim = look["body"], look["breast"]
    draw.polygon(curve([(330, 300), (180, 400), (60, 640), (30, 860), (170, 900), (270, 700), (340, 560)]), fill=dim(body, 0.86))
    draw.polygon(curve([(570, 300), (720, 400), (840, 640), (870, 860), (730, 900), (630, 700), (560, 560)]), fill=dim(body, 0.8))
    draw.polygon(curve([(330, 270), (240, 520), (210, 860), (150, 1190), (750, 1190), (690, 860), (660, 520), (570, 270)]), fill=body)
    draw.polygon(curve([(380, 250), (350, 380), (430, 640), (450, 660), (470, 640), (550, 380), (520, 250), (450, 290)]), fill=(44, 30, 48))
    draw.line(curve([(360, 236), (330, 380), (420, 640), (470, 860), (440, 1190)]), fill=trim, width=40)
    draw.line(curve([(540, 236), (570, 380), (480, 640), (460, 720)]), fill=trim, width=40)
    draw.line([(30, 866), (172, 904)], fill=trim, width=38)
    draw.line([(870, 866), (728, 904)], fill=trim, width=38)
    draw.polygon([(240, 720), (670, 700), (674, 770), (236, 790)], fill=dim(trim, 0.8))
    draw.line(curve([(450, 760), (410, 900), (440, 1010)]), fill=trim, width=26)
    for i in range(34):
        x, y = rnd.randint(200, 700), rnd.randint(420, 1160)
        if 380 < x < 520 and y < 680:
            continue
        r = rnd.randint(12, 24)
        draw.polygon([(x, y - r), (x + r * 0.7, y), (x, y + r), (x - r * 0.7, y)], fill=rnd.choice((trim, (214, 130, 110), dim(body, 1.3))))
    # Шов у ворота, мелкие стежки
    for i in range(6):
        draw.line([(610 + i * 14, 400 + i * 26), (632 + i * 14, 394 + i * 26)], fill=(244, 236, 222), width=7)
    return []


def draw_misprint(draw: ImageDraw.ImageDraw, look: dict, rnd: random.Random) -> list[tuple[int, int]]:
    """
    Длинная шея без ног, гребешок по приказу и буквы вместо чешуи. Возвращает, где глаза
    """
    body, paper = look["body"], look["breast"]
    for i, (w, y) in enumerate(((330, 1090), (280, 980), (220, 890))):
        draw.ellipse((450 - w, y - 90, 450 + w, y + 90), fill=dim(body, 0.7 + i * 0.16))
    for i in range(52):
        y = 330 + i * 11
        x = 450 + math.sin((y - 330) / 560 * math.tau) * 96
        draw.ellipse((x - 84, y - 48, x + 84, y + 48), fill=dim(body, 1.05 if i % 8 < 5 else 0.82))
        if i % 4 == 0:
            draw.rectangle((x - 34, y - 13, x + 34, y + 13), fill=paper)
            draw.line([(x - 24, y), (x + rnd.randint(2, 24), y)], fill=(40, 34, 44), width=7)
    for i in range(3):
        draw.ellipse((376 + i * 52, 108 - (i % 2) * 26, 438 + i * 52, 200), fill=(200, 52, 48))
    draw.polygon(curve(mirror([(450, 160), (326, 196), (280, 300), (346, 400), (450, 440)])), fill=body)
    draw.polygon([(404, 330), (496, 330), (450, 420)], fill=(222, 170, 70))
    draw.line([(450, 416), (450, 490)], fill=(180, 40, 48), width=11)
    for x in (-1, 1):
        draw.line([(450, 486), (450 + x * 30, 528)], fill=(180, 40, 48), width=9)
    return [(364, 276), (536, 276)]


def draw_robed_cat(draw: ImageDraw.ImageDraw, look: dict, rnd: random.Random) -> list[tuple[int, int]]:
    """
    Громадный чёрный кот в судейской мантии не по росту. Возвращает, где глаза
    """
    fur, robe = look["body"], look["breast"]
    draw.polygon(curve([(690, 1120), (850, 1010), (880, 820), (800, 700), (850, 690), (900, 860), (890, 1080), (760, 1190)]), fill=dim(fur, 1.4))
    draw.polygon(curve(mirror([(450, 520), (250, 600), (130, 860), (60, 1200), (450, 1200)])), fill=robe)
    for x in (-1, 1):
        draw.line(curve([(450 + x * 60, 560), (450 + x * 130, 800), (450 + x * 170, 1200)]), fill=dim(robe, 0.6), width=20)
        draw.polygon([(450 + x * 10, 560), (450 + x * 110, 560), (450 + x * 70, 720)], fill=(236, 228, 214))
        draw.polygon([(450 + x * 70, 210), (450 + x * 216, 60), (450 + x * 236, 330)], fill=fur)
        draw.polygon([(450 + x * 116, 200), (450 + x * 196, 120), (450 + x * 206, 280)], fill=(120, 74, 84))
    draw.polygon(curve(mirror([(450, 180), (290, 210), (190, 350), (226, 500), (340, 600), (450, 620)])), fill=fur)
    draw.polygon(curve(mirror([(450, 440), (366, 456), (344, 530), (400, 588), (450, 590)])), fill=dim(fur, 1.9))
    draw.polygon([(420, 444), (480, 444), (450, 482)], fill=(190, 104, 110))
    draw.arc((372, 456, 450, 540), 20, 160, fill=(236, 228, 214), width=8)
    draw.arc((450, 456, 528, 540), 20, 160, fill=(236, 228, 214), width=8)
    for x in (-1, 1):
        for y in (476, 504, 532):
            draw.line([(450 + x * 70, y), (450 + x * 290, y - 34 + (y - 504) * 1.5)], fill=(240, 236, 226), width=6)
    # Лапа держит карту, вторая уже в чужом кармане
    draw.ellipse((196, 800, 318, 914), fill=fur)
    draw.polygon([(176, 690), (270, 660), (310, 790), (216, 822)], fill=(240, 234, 220))
    draw.polygon([(236, 716), (258, 742), (246, 772), (222, 744)], fill=(190, 48, 52))
    return [(352, 350), (548, 350)]


CREATURE_PAINTERS = {
    "robe": draw_robe, "misprint": draw_misprint, "robed_cat": draw_robed_cat,
    "leopard": draw_leopard, "cloudlet": draw_cloudlet, "oak_leaf": draw_oak_leaf, "sail": draw_sail,
    "bird": draw_bird, "snake": draw_snake, "cat": draw_cat, "horned": draw_horned, "goat_witch": draw_goat_witch,
    "skeleton": draw_skeleton, "crab": draw_crab, "goose_skull": draw_goose_skull, "mill": draw_mill,
}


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


def real_street(rnd: random.Random) -> Image.Image:
    """
    Улица людей: дома, лавка и мостовая. Окна, фонарь и прохожих рисует игра
    """
    image = gradient((20, 22, 46), (74, 62, 82))
    draw = ImageDraw.Draw(image)
    for x, w, top in ((-20, 330, 380), (300, 420, 330), (1080, 300, 410), (1300, 700, 340)):
        draw.rectangle((x, top, x + w, 820), fill=(36, 34, 52))
    for x, w, wall in ((60, 520, (72, 58, 66)), (1360, 520, (62, 58, 76))):
        draw.rectangle((x, 280, x + w, 806), fill=wall)
        draw.polygon([(x - 26, 286), (x + w / 2, 190), (x + w + 26, 286)], fill=(44, 34, 44))
        draw.rectangle((x + 90, 170, x + 134, 260), fill=(52, 40, 48))
        for column in range(3):
            for row in range(3):
                left = x + 70 + column * 160
                draw.rectangle((left - 9, 327 + row * 140, left + 83, 433 + row * 140), fill=(34, 28, 38))
    draw.rectangle((640, 510, 1100, 806), fill=(94, 70, 62))
    draw.polygon([(610, 516), (690, 420), (1050, 420), (1130, 516)], fill=(56, 38, 44))
    draw.rectangle((846, 556, 1072, 618), fill=(38, 28, 34))
    draw.rectangle((892, 626, 1016, 806), fill=(40, 28, 32))
    draw.rectangle((672, 640, 846, 760), fill=(46, 42, 58))
    draw.rectangle((0, 806, 1920, 836), fill=(98, 90, 100))
    draw.rectangle((0, 836, 1920, 1080), fill=(52, 48, 62))
    for _ in range(260):
        x, y = rnd.randint(0, 1900), rnd.randint(844, 1070)
        draw.ellipse((x, y, x + 46, y + 16), fill=rnd.choice(((60, 56, 72), (46, 42, 56), (70, 64, 78))))
    return glow(image, (960, 760), 640, (70, 44, 26), 0.5)


def culture_layer(rnd: random.Random) -> Image.Image:
    """
    Слой: море исписанных страниц, над ним десять островов со своими огнями, а внизу спящий город
    """
    image = gradient((16, 12, 40), (58, 40, 88))
    draw = ImageDraw.Draw(image)
    stars(draw, rnd, 420, 150)
    for row in range(9):
        y = 610 + row * 44
        for x in range(-80, 1960, 118):
            lift = 26 * math.sin(x * 0.006 + row * 0.9)
            page = dim((150, 132, 116), 0.42 + row * 0.055 + rnd.uniform(-0.06, 0.06))
            left = x + row % 2 * 58
            draw.polygon([(left, y + lift), (left + 104, y - 16 + lift), (left + 116, y + 34 + lift),
                          (left + 10, y + 52 + lift)], fill=page)
            for line in range(3):
                draw.line([(left + 16, y + 10 + line * 11 + lift), (left + 96, y - 3 + line * 11 + lift)],
                          fill=dim(page, 0.6), width=3)
    lights = []
    for i in range(10):
        x = 150 + i * 180
        y = 430 - 150 * math.sin(math.pi * (i + 0.5) / 10) + rnd.randint(-24, 24)
        draw.polygon([(x - 78, y), (x + 78, y), (x + 30, y + 58), (x - 6, y + 96), (x - 40, y + 50)], fill=(48, 38, 66))
        draw.polygon([(x - 34, y), (x - 34, y - 42), (x, y - 74), (x + 34, y - 42), (x + 34, y)], fill=(30, 24, 44))
        draw.rectangle((x - 11, y - 34, x + 11, y - 8), fill=(255, 224, 150))
        lights.append((x, y - 20))
    colors = ((150, 96, 150), (170, 140, 40), (180, 170, 140), (200, 80, 30), (170, 30, 40),
              (140, 160, 140), (90, 130, 200), (110, 110, 190), (190, 150, 90), (190, 190, 200))
    for place, color in zip(lights, colors, strict=True):
        image = glow(image, place, 90, color, 0.8)
    return glow(image, (960, 640), 760, (80, 50, 20), 0.5)


def yaga_hut(rnd: random.Random) -> Image.Image:
    """
    Избушка на курьих ногах: тёмный лес, черепа с огнём на заборе и дверь, за которой светло
    """
    image = gradient((14, 24, 34), (34, 46, 44))
    draw = ImageDraw.Draw(image)
    for depth, tone in ((0, (24, 38, 44)), (1, (18, 28, 32))):
        for x in range(-40, 1960, 120 - depth * 20):
            left, width = x + rnd.randint(-30, 30), rnd.randint(24, 46) + depth * 14
            draw.polygon([(left, 0), (left + width, 0), (left + width + 12, 840), (left - 12, 840)], fill=tone)
    draw.rectangle((0, 800, 1920, 1080), fill=(34, 42, 34))
    for x in (850, 1050):
        draw.line([(x, 640), (x - 30, 740), (x + 10, 836)], fill=(168, 122, 58), width=30)
        for toe in (-64, 0, 60):
            draw.line([(x + 10, 832), (x + 10 + toe, 872)], fill=(168, 122, 58), width=16)
    for row in range(6):
        draw.rectangle((700, 370 + row * 48, 1210, 412 + row * 48), fill=dim((92, 66, 48), rnd.uniform(0.85, 1.15)))
    draw.polygon([(640, 384), (955, 170), (1270, 384)], fill=(58, 48, 44))
    draw.rectangle((890, 440, 1020, 656), fill=(255, 214, 130))
    draw.rectangle((740, 450, 840, 540), fill=(214, 150, 66))
    draw.rectangle((1070, 450, 1170, 540), fill=(214, 150, 66))
    skulls = [80, 270, 460, 1440, 1630, 1820]
    for x in skulls:
        draw.rectangle((x - 9, 640, x + 9, 880), fill=(70, 58, 50))
        draw.ellipse((x - 34, 584, x + 34, 652), fill=(206, 198, 176))
        for eye in (-14, 14):
            draw.ellipse((x + eye - 8, 610, x + eye + 8, 628), fill=(240, 120, 40))
    for _ in range(160):
        x, y = rnd.randint(0, 1900), rnd.randint(850, 1070)
        draw.line([(x, y), (x + rnd.randint(-14, 14), y - rnd.randint(14, 34))], fill=(56, 74, 50), width=6)
    for x in skulls:
        image = glow(image, (x, 620), 110, (170, 80, 24), 0.7)
    return glow(image, (955, 560), 330, (190, 120, 40), 0.7)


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


def person(draw: ImageDraw.ImageDraw, x: float, y: float, h: float, coat, head=(204, 172, 150)):
    """
    Маленькая фигура вдали: ноги в точке (x, y), рост h
    """
    draw.polygon([(x - h * 0.2, y), (x - h * 0.13, y - h * 0.76), (x + h * 0.13, y - h * 0.76),
                  (x + h * 0.2, y)], fill=coat)
    draw.ellipse((x - h * 0.1, y - h, x + h * 0.1, y - h * 0.74), fill=head)


def hall(rnd: random.Random) -> Image.Image:
    """
    Белый зал Толстого: четыре двери, крыльцо посередине и светлые пятна от картин
    """
    image = gradient((206, 200, 186), (186, 178, 162))
    draw = ImageDraw.Draw(image)
    draw.polygon([(0, 0), (1920, 0), (1500, 150), (420, 150)], fill=(222, 218, 206))
    draw.polygon([(0, 0), (420, 150), (420, 640), (0, 800)], fill=(182, 174, 158))
    draw.polygon([(1920, 0), (1500, 150), (1500, 640), (1920, 800)], fill=(166, 158, 146))
    draw.polygon([(420, 640), (1500, 640), (1920, 800), (1920, 1080), (0, 1080), (0, 800)],
                 fill=(156, 120, 82))
    for i in range(-9, 12):
        draw.line([(960 + i * 100, 640), (960 + i * 330, 1080)], fill=(124, 92, 64), width=7)
    # Там, где висели картины, стена светлее
    for box in ((710, 220, 830, 380), (1090, 210, 1200, 330)):
        draw.rectangle(box, fill=(232, 228, 216))
    for x, color in ((470, (120, 150, 96)), (1250, (110, 78, 56))):
        draw.rectangle((x - 18, 232, x + 198, 640), fill=(232, 226, 210))
        draw.rectangle((x, 250, x + 180, 640), fill=color)
    draw.rectangle((490, 270, 630, 430), fill=(178, 206, 190))
    draw.line([(560, 270), (560, 430)], fill=(232, 226, 210), width=10)
    for y in (280, 470):
        draw.rectangle((1276, y, 1404, y + 140), fill=(88, 60, 46))
    draw.polygon([(96, 230), (330, 262), (330, 676), (96, 764)], fill=(232, 226, 210))
    draw.polygon([(114, 254), (312, 282), (312, 682), (114, 758)], fill=(120, 150, 170))
    draw.polygon([(1590, 262), (1824, 230), (1824, 764), (1590, 676)], fill=(214, 206, 190))
    draw.polygon([(1608, 282), (1806, 254), (1806, 758), (1608, 682)], fill=(136, 98, 64))
    for i in range(1, 4):
        x = 1608 + i * 50
        draw.line([(x, 280), (x, 700)], fill=(100, 70, 48), width=7)
    # Дверь на крыльцо открыта, за нею поле
    draw.rectangle((862, 220, 1058, 640), fill=(232, 226, 210))
    draw.rectangle((880, 238, 1040, 640), fill=(190, 208, 222))
    draw.rectangle((880, 470, 1040, 640), fill=(168, 164, 96))
    draw.polygon([(944, 470), (976, 470), (1010, 640), (910, 640)], fill=(200, 176, 128))
    draw.polygon([(880, 640), (1040, 640), (1200, 960), (760, 960)], fill=(196, 160, 112))
    draw.polygon([(620, 860), (930, 850), (960, 960), (570, 972)], fill=(204, 176, 134))
    return glow(image, (960, 480), 460, (80, 70, 44), 0.5)


def estate(rnd: random.Random) -> Image.Image:
    """
    Нижняя комната запертой усадьбы: диван, мольберт под холстиной, за окном железная дорога
    """
    image = gradient((92, 88, 94), (66, 60, 68))
    draw = ImageDraw.Draw(image)
    window(draw, (700, 120, 1220, 520), (156, 164, 176), (52, 44, 46))
    draw.rectangle((700, 420, 1220, 446), fill=(70, 66, 74))
    for x in range(710, 1220, 40):
        draw.line([(x, 446), (x - 8, 474)], fill=(88, 74, 68), width=9)
    boards(draw, 720, (84, 68, 62))
    draw.rectangle((150, 520, 610, 700), fill=(104, 62, 60))
    draw.rectangle((120, 660, 640, 790), fill=(124, 76, 70))
    for x in (140, 596):
        draw.rectangle((x, 790, x + 26, 850), fill=(54, 40, 40))
    for x0, x1 in ((1500, 1400), (1500, 1610)):
        draw.line([(x0, 300), (x1, 900)], fill=(92, 66, 50), width=20)
    draw.polygon([(1370, 330), (1640, 310), (1670, 730), (1350, 750)], fill=(176, 170, 160))
    draw.polygon([(1430, 330), (1470, 326), (1450, 744), (1410, 746)], fill=(144, 138, 134))
    draw.polygon([(840, 680), (1130, 680), (1160, 730), (810, 730)], fill=(114, 80, 58))
    draw.rectangle((970, 728, 1000, 880), fill=(80, 56, 46))
    draw.rectangle((930, 640, 1050, 690), fill=(196, 166, 120))
    draw.line([(990, 640), (990, 690)], fill=(120, 60, 50), width=7)
    return glow(image, (960, 320), 460, (80, 84, 92), 0.55)


def meadow(rnd: random.Random) -> Image.Image:
    """
    Покос: ряды скошенной травы, косцы, копна и дальний лес
    """
    image = gradient((150, 190, 214), (232, 214, 160))
    draw = ImageDraw.Draw(image)
    for _ in range(26):
        x, w = rnd.randint(-80, 1900), rnd.randint(120, 260)
        draw.ellipse((x, 400, x + w, 400 + w * 0.8), fill=dim((78, 112, 78), rnd.uniform(0.8, 1.2)))
    draw.rectangle((0, 500, 1920, 1080), fill=(138, 160, 74))
    for i in range(-5, 7):
        draw.polygon([(960 + i * 110, 500), (1000 + i * 110, 500), (1130 + i * 420, 1080),
                      (960 + i * 420, 1080)], fill=(186, 184, 96))
    for i in range(5):
        x, y, h = 700 + i * 140, 620 + i * 26, 170 + i * 18
        person(draw, x, y, h, (222, 214, 196))
        draw.line([(x + h * 0.1, y - h * 0.55), (x + h * 0.55, y - 6)], fill=(110, 80, 54), width=8)
        draw.line([(x + h * 0.55, y - 6), (x + h * 0.15, y + 6)], fill=(210, 220, 224), width=9)
    draw.pieslice((90, 460, 560, 1000), 180, 360, fill=(206, 176, 92))
    for _ in range(60):
        x, y = rnd.randint(130, 520), rnd.randint(560, 726)
        draw.line([(x, y), (x + rnd.randint(-26, 26), y + 34)], fill=(168, 138, 66), width=5)
    for _ in range(90):
        x, y = rnd.randint(0, 1920), rnd.randint(960, 1080)
        draw.line([(x, 1080), (x + rnd.randint(-18, 18), y - 40)], fill=(92, 128, 56), width=8)
    return glow(image, (1500, 160), 420, (110, 90, 36), 0.6)


def station(rnd: random.Random) -> Image.Image:
    """
    Зал ожидания: высокие окна, скамьи и прямые фигуры без лиц
    """
    image = gradient((96, 88, 104), (70, 60, 72))
    draw = ImageDraw.Draw(image)
    for x in (180, 640, 1100, 1560):
        window(draw, (x, 90, x + 210, 480), (150, 158, 178), (58, 48, 56))
        draw.pieslice((x - 16, 0, x + 226, 180), 180, 360, fill=(150, 158, 178))
    draw.ellipse((880, 60, 1040, 220), fill=(226, 218, 196))
    draw.line([(960, 140), (960, 84)], fill=(34, 28, 36), width=9)
    draw.line([(960, 140), (1000, 160)], fill=(34, 28, 36), width=9)
    draw.rectangle((0, 700, 1920, 1080), fill=(98, 88, 96))
    for i in range(-7, 9):
        draw.line([(960 + i * 160, 700), (960 + i * 380, 1080)], fill=(78, 68, 80), width=8)
    for i in range(11):
        x = 90 + i * 174
        coat = rnd.choice(((58, 44, 66), (74, 46, 52), (44, 52, 70), (62, 58, 54)))
        person(draw, x, 760, rnd.randint(290, 340), coat, (172, 160, 164))
    draw.rectangle((0, 660, 1920, 706), fill=(112, 76, 56))
    for x in range(60, 1920, 300):
        draw.rectangle((x, 700, x + 26, 840), fill=(78, 54, 46))
    for x in (250, 960, 1560):
        draw.rectangle((x, 780, x + 130, 880), fill=(120, 72, 50))
        draw.rectangle((x + 48, 760, x + 82, 782), fill=(70, 46, 40))
    return glow(image, (960, 300), 560, (70, 66, 84), 0.5)


def grave(rnd: random.Random) -> Image.Image:
    """
    Простой крест в траве, ограда и ветер
    """
    image = gradient((164, 182, 200), (206, 200, 176))
    draw = ImageDraw.Draw(image)
    for _ in range(9):
        x, y, w = rnd.randint(-200, 1800), rnd.randint(40, 330), rnd.randint(260, 560)
        draw.ellipse((x, y, x + w, y + w * 0.16), fill=(214, 218, 220))
    draw.polygon([(0, 620), (900, 560), (1920, 610), (1920, 1080), (0, 1080)], fill=(112, 132, 76))
    draw.polygon([(120, 660), (190, 180), (240, 660)], fill=(150, 146, 132))
    for i in range(24):
        x = 70 + i * 9 + rnd.randint(-70, 90)
        y = 150 + rnd.randint(0, 330)
        draw.ellipse((x, y, x + 120, y + 74), fill=dim((104, 134, 82), rnd.uniform(0.8, 1.25)))
    draw.ellipse((760, 730, 1220, 850), fill=(96, 112, 62))
    draw.rectangle((968, 300, 1004, 790), fill=(92, 72, 58))
    draw.rectangle((872, 420, 1100, 454), fill=(104, 82, 66))
    for side in (0, 1):
        for i in range(8):
            x = 560 + i * 26 if side == 0 else 1230 + i * 26
            y = 700 + (7 - i if side == 0 else i) * 12
            draw.rectangle((x, y, x + 10, y + 130), fill=(70, 76, 80))
    for _ in range(240):
        x, y = rnd.randint(0, 1920), rnd.randint(780, 1080)
        draw.line([(x, y), (x + rnd.randint(16, 50), y - rnd.randint(40, 90))],
                  fill=dim((126, 146, 78), rnd.uniform(0.7, 1.25)), width=6)
    return glow(image, (1360, 240), 460, (80, 74, 50), 0.5)


def field(rnd: random.Random) -> Image.Image:
    """
    Поле сражения: дым до пояса, древко на холме и высокое небо над всем
    """
    image = gradient((126, 156, 190), (196, 192, 186))
    draw = ImageDraw.Draw(image)
    for _ in range(12):
        x, y, w = rnd.randint(-200, 1800), rnd.randint(30, 380), rnd.randint(280, 620)
        draw.ellipse((x, y, x + w, y + w * 0.14), fill=(196, 206, 218))
    draw.polygon([(0, 680), (560, 640), (1140, 520), (1560, 600), (1920, 640), (1920, 1080),
                  (0, 1080)], fill=(98, 96, 72))
    draw.line([(1150, 540), (1210, 250)], fill=(84, 62, 50), width=14)
    draw.polygon([(1208, 256), (1400, 290), (1350, 340), (1390, 400), (1184, 370)],
                 fill=(206, 196, 178))
    for _ in range(26):
        x, y = rnd.randint(30, 1890), rnd.randint(690, 900)
        person(draw, x, y, rnd.randint(90, 170), rnd.choice(((62, 74, 72), (72, 66, 80))))
    for _ in range(44):
        x, y, w = rnd.randint(-160, 1860), rnd.randint(680, 960), rnd.randint(180, 420)
        draw.ellipse((x, y, x + w, y + w * 0.4), fill=dim((186, 182, 180), rnd.uniform(0.8, 1.15)))
    return glow(image, (300, 640), 300, (150, 80, 30), 0.4)


def oak_road(rnd: random.Random) -> Image.Image:
    """
    Весенняя роща: корявый дуб с первыми листьями, лужи и колея
    """
    image = gradient((170, 200, 216), (214, 220, 180))
    draw = ImageDraw.Draw(image)
    for i in range(17):
        x = 30 + i * 116 + rnd.randint(-24, 24)
        draw.rectangle((x, 160, x + 20, 640), fill=(224, 222, 212))
        for _ in range(5):
            y = rnd.randint(170, 610)
            draw.rectangle((x, y, x + 13, y + 10), fill=(60, 54, 58))
        for _ in range(4):
            cx, cy = x + rnd.randint(-90, 40), rnd.randint(60, 330)
            draw.ellipse((cx, cy, cx + 110, cy + 80), fill=dim((146, 186, 96), rnd.uniform(0.8, 1.2)))
    draw.rectangle((0, 620, 1920, 1080), fill=(126, 140, 78))
    draw.polygon([(1080, 620), (1200, 620), (1500, 1080), (420, 1080)], fill=(128, 98, 74))
    for _ in range(9):
        x, y = rnd.randint(600, 1240), rnd.randint(760, 1040)
        draw.ellipse((x, y, x + 170, y + 28), fill=(160, 190, 214))
    bark = (84, 66, 56)
    draw.polygon([(250, 880), (340, 700), (350, 380), (500, 380), (520, 700), (620, 880)], fill=bark)

    def branch(x: float, y: float, angle: float, length: float, width: float) -> None:
        nx, ny = x + math.cos(angle) * length, y + math.sin(angle) * length
        draw.line([(x, y), (nx, ny)], fill=bark, width=int(width))
        if width < 12:
            if x > 440:
                draw.ellipse((nx - 15, ny - 11, nx + 15, ny + 11), fill=(112, 168, 62))
            return
        for turn in (-0.62, 0.48):
            branch(nx, ny, angle + turn + rnd.uniform(-0.2, 0.2), length * 0.74, width * 0.62)

    for angle in (-2.4, -1.8, -1.2, -0.6):
        branch(425, 420, angle, 190, 62)
    return glow(image, (1300, 220), 460, (90, 84, 40), 0.5)


def sasha_house(rnd: random.Random) -> Image.Image:
    """
    Дом с протекающей крышей: дыра в потолке, вёдра на полу, стол и новые доски
    """
    image = gradient((176, 142, 100), (142, 106, 78))
    draw = ImageDraw.Draw(image)
    for y in range(0, 720, 96):
        draw.line([(0, y), (1920, y)], fill=(136, 102, 72), width=14)
    draw.polygon([(620, 0), (1010, 0), (950, 120), (680, 100)], fill=(150, 178, 204))
    for x in (720, 830, 930):
        draw.line([(x, 0), (x - 10, 110)], fill=(96, 70, 54), width=16)
    window(draw, (1330, 160, 1620, 500), (178, 200, 206), (220, 206, 176))
    boards(draw, 720, (128, 92, 66))
    draw.polygon([(1080, 640), (1720, 640), (1800, 720), (1020, 720)], fill=(226, 212, 184))
    for x in (1060, 1730):
        draw.rectangle((x, 718, x + 30, 900), fill=(96, 66, 50))
    for x in (1180, 1370, 1560):
        draw.ellipse((x, 654, x + 110, 692), fill=(188, 104, 64))
    for x, y, w in ((560, 800, 150), (780, 870, 170), (330, 890, 130)):
        draw.polygon([(x, y), (x + w, y), (x + w * 0.84, y + 120), (x + w * 0.16, y + 120)],
                     fill=(126, 134, 142))
        draw.ellipse((x, y - 16, x + w, y + 18), fill=(170, 200, 220))
    for x in (640, 860, 740, 400):
        for y in range(rnd.randint(150, 230), 760, 150):
            draw.polygon([(x, y), (x + 9, y + 34), (x, y + 44), (x - 9, y + 34)], fill=(196, 220, 236))
    for i in range(5):
        draw.polygon([(60 + i * 40, 860), (96 + i * 40, 860), (190 + i * 26, 250), (160 + i * 26, 250)],
                     fill=dim((206, 166, 108), 1 - i * 0.05))
    return glow(image, (1480, 460), 520, (110, 78, 30), 0.6)


def post(rnd: random.Random) -> Image.Image:
    """
    Почтовая станция зимой: самовар, расписание, лавка и дорога за окном
    """
    image = gradient((120, 90, 66), (84, 62, 54))
    draw = ImageDraw.Draw(image)
    for y in range(0, 740, 96):
        draw.line([(0, y), (1920, y)], fill=(90, 66, 52), width=14)
    window(draw, (760, 130, 1240, 520), (164, 182, 212), (92, 66, 50))
    draw.rectangle((760, 400, 1240, 520), fill=(214, 222, 236))
    draw.polygon([(960, 400), (1000, 400), (1130, 520), (860, 520)], fill=(164, 172, 196))
    person(draw, 984, 470, 74, (50, 48, 66), (40, 38, 54))
    draw.rectangle((180, 150, 520, 520), fill=(222, 210, 180))
    for y in range(190, 500, 40):
        draw.line([(210, y), (490, y)], fill=(110, 92, 80), width=8)
    boards(draw, 740, (96, 70, 56))
    draw.polygon([(1320, 660), (1840, 660), (1890, 730), (1270, 730)], fill=(140, 98, 66))
    for x in (1310, 1810):
        draw.rectangle((x, 728, x + 30, 910), fill=(84, 58, 46))
    draw.ellipse((1480, 460, 1640, 640), fill=(206, 160, 76))
    draw.rectangle((1530, 420, 1590, 470), fill=(180, 134, 62))
    draw.rectangle((1510, 630, 1610, 672), fill=(160, 116, 56))
    draw.line([(1640, 580), (1680, 600)], fill=(160, 116, 56), width=16)
    draw.rectangle((90, 700, 700, 736), fill=(128, 90, 62))
    for x in (120, 640):
        draw.rectangle((x, 734, x + 28, 880), fill=(80, 56, 46))
    draw.rectangle((230, 600, 430, 702), fill=(112, 60, 48))
    draw.polygon([(450, 690), (640, 680), (650, 702), (450, 704)], fill=(176, 46, 48))
    return glow(image, (1560, 560), 420, (150, 94, 34), 0.6)


def office(rnd: random.Random) -> Image.Image:
    """
    Кабинет уездного начальника: печь, шкаф с делами, стол и чернильница-медведь
    """
    image = gradient((92, 116, 104), (74, 88, 84))
    draw = ImageDraw.Draw(image)
    draw.rectangle((0, 520, 1920, 560), fill=(150, 126, 84))
    window(draw, (820, 100, 1090, 460), (190, 204, 224), (150, 126, 84))
    draw.rectangle((1420, 80, 1840, 740), fill=(98, 66, 50))
    for y in range(110, 700, 122):
        draw.rectangle((1444, y, 1816, y + 104), fill=(54, 40, 40))
        for x in range(1450, 1800, 34):
            draw.rectangle((x, y + rnd.randint(8, 30), x + 27, y + 104),
                           fill=rnd.choice(((206, 192, 156), (150, 84, 60), (110, 126, 116))))
    draw.rectangle((90, 60, 400, 740), fill=(214, 210, 204))
    for y in range(60, 740, 86):
        draw.line([(90, y), (400, y)], fill=(170, 172, 180), width=7)
    draw.rectangle((180, 540, 310, 680), fill=(48, 34, 36))
    draw.ellipse((204, 590, 290, 680), fill=(236, 132, 48))
    boards(draw, 740, (112, 82, 62))
    draw.polygon([(560, 640), (1300, 640), (1380, 730), (480, 730)], fill=(132, 60, 50))
    draw.polygon([(480, 730), (1380, 730), (1370, 900), (490, 900)], fill=(96, 62, 48))
    for i in range(6):
        x = 640 + i * 62
        draw.polygon([(x, 668), (x + 90, 660), (x + 102, 700), (x + 6, 706)], fill=(232, 224, 204))
    draw.ellipse((1110, 580, 1190, 680), fill=(70, 50, 42))
    draw.ellipse((1120, 536, 1182, 596), fill=(82, 60, 48))
    draw.line([(1200, 670), (1250, 560)], fill=(236, 232, 222), width=12)
    return glow(image, (250, 620), 380, (160, 86, 30), 0.55)


def village(rnd: random.Random) -> Image.Image:
    """
    Зимнее село вечером: синий снег, жёлтое окно с тремя тарелками, поленница
    """
    image = gradient((44, 54, 96), (120, 116, 150))
    draw = ImageDraw.Draw(image)
    stars(draw, rnd, 330, 50)
    snow_ground(draw, 640, rnd)
    for x, k in ((40, 0.5), (420, 0.42), (720, 0.36)):
        draw.rectangle((x, 640 - 220 * k, x + 420 * k, 660), fill=(66, 54, 66))
        draw.polygon([(x - 30, 640 - 220 * k), (x + 210 * k, 640 - 440 * k),
                      (x + 420 * k + 30, 640 - 220 * k)], fill=(196, 206, 226))
        draw.rectangle((x + 160 * k, 590, x + 250 * k, 624), fill=(240, 190, 96))
    draw.rectangle((1040, 380, 1800, 800), fill=(92, 66, 58))
    for y in range(400, 800, 52):
        draw.line([(1040, y), (1800, y)], fill=(68, 48, 48), width=10)
    draw.polygon([(960, 400), (1420, 150), (1880, 400)], fill=(204, 212, 230))
    window(draw, (1120, 480, 1400, 670), (248, 204, 112), (214, 200, 176))
    for x in (1150, 1230, 1310):
        draw.ellipse((x, 634, x + 60, 654), fill=(250, 244, 230))
    draw.rectangle((1530, 500, 1680, 800), fill=(66, 46, 44))
    draw.rectangle((1490, 796, 1720, 826), fill=(150, 146, 160))
    for row in range(4):
        for i in range(6 - row):
            x, y = 780 + i * 44 + row * 22, 790 - row * 38
            draw.ellipse((x, y, x + 42, y + 40), fill=(166, 122, 82), outline=(96, 66, 54), width=5)
    draw.polygon([(1130, 800), (1400, 800), (1330, 1000), (980, 1000)], fill=(226, 200, 150))
    return glow(image, (1260, 580), 380, (170, 110, 36), 0.65)


def salon(rnd: random.Random) -> Image.Image:
    """
    Гостиная Ивана Ильича: новая мебель, безупречные гардины и дверь в дальнюю комнату
    """
    image = gradient((150, 104, 104), (118, 80, 86))
    draw = ImageDraw.Draw(image)
    for x in range(0, 1920, 76):
        draw.line([(x, 0), (x, 700)], fill=(134, 90, 94), width=22)
    window(draw, (300, 90, 640, 560), (206, 212, 214), (214, 190, 140))
    for side in (0, 1):
        x = 210 if side == 0 else 730
        way = 1 if side == 0 else -1
        draw.polygon([(x, 50), (x + way * 200, 50), (x + way * 150, 330), (x + way * 60, 460),
                      (x + way * 90, 700), (x - way * 20, 700)], fill=(178, 142, 74))
        for i in range(4):
            draw.line([(x + way * (20 + i * 44), 60), (x + way * (10 + i * 18), 690)],
                      fill=(140, 106, 58), width=9)
    draw.rectangle((190, 34, 750, 66), fill=(210, 172, 92))
    draw.rectangle((1420, 160, 1660, 710), fill=(214, 200, 180))
    draw.rectangle((1444, 184, 1636, 710), fill=(74, 52, 58))
    draw.rectangle((1444, 184, 1462, 710), fill=(226, 190, 120))
    boards(draw, 710, (118, 76, 60))
    draw.polygon([(420, 860), (1500, 860), (1700, 1040), (220, 1040)], fill=(140, 58, 62))
    draw.polygon([(820, 640), (1240, 640), (1290, 710), (770, 710)], fill=(228, 218, 206))
    draw.polygon([(770, 710), (1290, 710), (1270, 800), (790, 800)], fill=(206, 194, 186))
    for x in (860, 980, 1110):
        draw.ellipse((x, 652, x + 74, 684), fill=(120, 150, 176))
    for x in (560, 1330):
        draw.rectangle((x, 580, x + 160, 760), fill=(86, 112, 104))
        draw.rectangle((x - 16, 700, x + 176, 780), fill=(104, 132, 122))
    draw.rectangle((900, 160, 1240, 400), fill=(206, 168, 88))
    draw.rectangle((922, 182, 1218, 378), fill=(92, 116, 122))
    return glow(image, (470, 320), 460, (90, 76, 50), 0.5)


def study(rnd: random.Random) -> Image.Image:
    """
    Кабинет Ивана Ильича: зелёное сукно, лампа и одна раскрытая папка
    """
    image = gradient((66, 74, 70), (44, 46, 52))
    draw = ImageDraw.Draw(image)
    draw.rectangle((80, 90, 560, 740), fill=(82, 56, 46))
    for y in range(116, 700, 126):
        draw.rectangle((104, y, 536, y + 106), fill=(40, 32, 36))
        for x in range(110, 520, 30):
            draw.rectangle((x, y + rnd.randint(6, 26), x + 24, y + 106),
                           fill=rnd.choice(((130, 60, 52), (70, 92, 84), (166, 136, 82))))
    window(draw, (1430, 120, 1700, 520), (56, 66, 102), (90, 66, 52))
    boards(draw, 740, (74, 54, 50))
    draw.rectangle((880, 380, 1120, 660), fill=(104, 52, 46))
    draw.polygon([(620, 640), (1400, 640), (1500, 740), (520, 740)], fill=(54, 104, 78))
    draw.polygon([(520, 740), (1500, 740), (1480, 930), (540, 930)], fill=(94, 60, 46))
    draw.polygon([(860, 660), (1000, 656), (1006, 722), (844, 726)], fill=(236, 226, 202))
    draw.polygon([(1000, 656), (1140, 660), (1160, 726), (1006, 722)], fill=(222, 210, 184))
    for y in (674, 690, 706):
        draw.line([(880, y), (980, y - 2)], fill=(110, 96, 92), width=5)
    draw.rectangle((1258, 560, 1274, 670), fill=GOLD)
    draw.polygon([(1190, 560), (1230, 480), (1302, 480), (1342, 560)], fill=(90, 160, 110))
    return glow(image, (1240, 590), 440, (170, 140, 60), 0.65)


def sickroom(rnd: random.Random) -> Image.Image:
    """
    Комната больного: почти пусто, ширма, край кровати, свеча и полоса света из двери
    """
    image = gradient((92, 88, 96), (62, 56, 68))
    draw = ImageDraw.Draw(image)
    # Следы вынесенной мебели
    for box in ((180, 300, 420, 700), (620, 220, 860, 420)):
        draw.rectangle(box, fill=(112, 106, 112))
    boards(draw, 720, (84, 68, 66))
    draw.polygon([(1500, 640), (1920, 620), (1920, 860), (1500, 840)], fill=(196, 192, 196))
    draw.rectangle((1480, 520, 1506, 900), fill=(74, 56, 52))
    for i in range(4):
        x, lift = 980 + i * 140, 0 if i % 2 == 0 else 36
        draw.polygon([(x, 260 + lift), (x + 140, 296 - lift), (x + 140, 850 - lift), (x, 814 + lift)],
                     fill=(206, 186, 146) if i % 2 == 0 else (172, 152, 122))
        draw.line([(x + 30, 700), (x + 96, 420)], fill=(92, 84, 76), width=8)
        draw.ellipse((x + 74, 396, x + 124, 436), fill=(176, 70, 66))
    draw.rectangle((96, 180, 150, 720), fill=(250, 220, 150))
    draw.polygon([(96, 720), (150, 720), (560, 1080), (120, 1080)], fill=(196, 160, 112))
    draw.rectangle((770, 640, 890, 660), fill=(110, 78, 60))
    for x in (780, 866):
        draw.rectangle((x, 658, x + 14, 850), fill=(84, 60, 50))
    draw.rectangle((820, 560, 838, 642), fill=(232, 224, 204))
    draw.ellipse((814, 512, 844, 562), fill=(255, 222, 140))
    image = glow(image, (828, 540), 340, (170, 110, 40), 0.7)
    return glow(image, (124, 460), 260, (110, 84, 40), 0.5)


def flame(draw: ImageDraw.ImageDraw, x: float, y: float, size: float) -> None:
    """
    Огонь: красный снаружи, светлый внутри
    """
    for k, color in ((1, (206, 74, 32)), (0.64, (246, 150, 50)), (0.32, (255, 232, 160))):
        draw.polygon([(x - size * 0.42 * k, y), (x - size * 0.5 * k, y - size * 0.4 * k),
                      (x + size * 0.08 * k, y - size * 1.25 * k), (x + size * 0.48 * k, y - size * 0.36 * k),
                      (x + size * 0.4 * k, y)], fill=color)


def sitting(draw: ImageDraw.ImageDraw, x: float, y: float, h: float, coat) -> None:
    """
    Согнутая фигура на земле, лица не видно
    """
    draw.polygon([(x - h * 0.5, y), (x - h * 0.42, y - h * 0.5), (x - h * 0.05, y - h * 0.8),
                  (x + h * 0.25, y - h * 0.62), (x + h * 0.55, y - h * 0.42), (x + h * 0.62, y)], fill=coat)
    draw.ellipse((x + h * 0.02, y - h * 0.98, x + h * 0.38, y - h * 0.6), fill=dim(coat, 1.5))


def sea(draw: ImageDraw.ImageDraw, rnd: random.Random, top: int, bottom: int, color) -> None:
    """
    Вода полосами: чем ближе, тем крупнее волна
    """
    draw.rectangle((0, top, 1920, bottom), fill=color)
    for _ in range(110):
        y = rnd.randint(top + 4, bottom - 4)
        k = (y - top) / (bottom - top)
        x, w = rnd.randint(-100, 1900), 60 + 260 * k
        draw.line([(x, y), (x + w, y + rnd.randint(-4, 4))],
                  fill=dim(color, rnd.uniform(0.7, 1.6)), width=int(4 + 9 * k))


def shore(rnd: random.Random) -> Image.Image:
    """
    Ночной берег: слева степь, справа скала, между ними четыре огня и человек на песке
    """
    image = gradient((18, 22, 46), (52, 50, 84))
    draw = ImageDraw.Draw(image)
    stars(draw, rnd, 420, 110)
    sea(draw, rnd, 440, 640, (30, 44, 74))
    draw.polygon([(0, 470), (330, 500), (620, 560), (900, 640), (0, 700)], fill=(44, 46, 48))
    draw.polygon([(0, 640), (760, 620), (1920, 640), (1920, 1080), (0, 1080)], fill=(92, 80, 78))
    draw.polygon([(1430, 660), (1500, 420), (1600, 300), (1740, 210), (1920, 190), (1920, 700)],
                 fill=(50, 46, 60))
    draw.polygon([(1600, 300), (1740, 210), (1700, 420), (1620, 520)], fill=(72, 62, 74))
    # Ночлежка почти ушла в землю, видно одно окно
    draw.polygon([(470, 640), (500, 520), (640, 470), (790, 530), (810, 650)], fill=(40, 34, 42))
    draw.rectangle((590, 580, 690, 640), fill=(226, 158, 70))
    draw.line([(640, 580), (640, 640)], fill=(40, 34, 42), width=9)
    draw.polygon([(1080, 640), (1370, 632), (1320, 700), (1120, 704)], fill=(42, 34, 42))
    draw.line([(1300, 636), (1300, 540)], fill=(42, 34, 42), width=10)
    draw.ellipse((1280, 540, 1320, 588), fill=(255, 214, 130))
    flame(draw, 262, 660, 70)
    sitting(draw, 350, 676, 92, (36, 30, 40))
    flame(draw, 1690, 350, 44)
    for _ in range(90):
        x, y = rnd.randint(0, 420), rnd.randint(650, 760)
        draw.line([(x, y), (x + rnd.randint(-14, 20), y - rnd.randint(24, 60))], fill=(66, 70, 62), width=5)
    sitting(draw, 950, 700, 110, (54, 46, 58))
    image = glow(image, (262, 620), 260, (170, 78, 24), 0.8)
    image = glow(image, (640, 610), 190, (150, 88, 26), 0.6)
    image = glow(image, (1300, 565), 190, (160, 110, 40), 0.6)
    return glow(image, (1690, 320), 230, (170, 70, 30), 0.7)


def steppe(rnd: random.Random) -> Image.Image:
    """
    Степь ночью: костёр, полынь, туча с моря и голубые искры вдали
    """
    image = gradient((24, 28, 58), (78, 62, 84))
    draw = ImageDraw.Draw(image)
    stars(draw, rnd, 460, 120)
    for _ in range(9):
        x, y, w = rnd.randint(1000, 1800), rnd.randint(150, 420), rnd.randint(320, 620)
        draw.ellipse((x, y, x + w, y + w * 0.24), fill=(38, 38, 62))
    draw.polygon([(0, 600), (800, 580), (1920, 610), (1920, 1080), (0, 1080)], fill=(56, 54, 52))
    for _ in range(9):
        x, y = rnd.randint(60, 1860), rnd.randint(560, 660)
        draw.ellipse((x - 9, y - 9, x + 9, y + 9), fill=(130, 200, 255))
    draw.ellipse((640, 770, 1280, 900), fill=(112, 78, 52))
    for i in range(6):
        draw.line([(860 + i * 32, 850), (1080 - i * 34, 800 + i * 9)], fill=(62, 40, 34), width=22)
    flame(draw, 960, 830, 190)
    for _ in range(300):
        x, y = rnd.randint(0, 1920), rnd.randint(720, 1080)
        if abs(x - 960) > 330 or y > 930:
            draw.line([(x, y), (x + rnd.randint(-18, 30), y - rnd.randint(40, 100))],
                      fill=dim((84, 84, 70), rnd.uniform(0.6, 1.3)), width=6)
    return glow(image, (960, 760), 520, (190, 88, 28), 0.85)


def doss_house(rnd: random.Random) -> Image.Image:
    """
    Подвал-ночлежка: тяжёлые своды, нары, окно под потолком и лестница наверх
    """
    image = gradient((74, 64, 60), (48, 42, 46))
    draw = ImageDraw.Draw(image)
    for x in (-160, 480, 1120):
        draw.pieslice((x, -260, x + 800, 560), 180, 360, fill=(60, 52, 52))
        draw.arc((x, -260, x + 800, 560), 0, 180, fill=(92, 80, 72), width=30)
    for x in (470, 1110):
        draw.rectangle((x, 150, x + 70, 760), fill=(88, 76, 70))
    window(draw, (720, 90, 940, 220), (150, 160, 176), (60, 50, 50))
    draw.polygon([(720, 220), (940, 220), (1130, 800), (620, 800)], fill=(94, 84, 80))
    boards(draw, 780, (62, 50, 48))
    for y in (450, 620):
        draw.rectangle((40, y, 450, y + 34), fill=(112, 82, 60))
        for x in (60, 410):
            draw.rectangle((x, y, x + 22, 800), fill=(76, 54, 44))
    draw.polygon([(80, 450), (380, 450), (350, 396), (130, 390)], fill=(86, 66, 62))
    draw.polygon([(80, 620), (400, 620), (380, 570), (110, 560)], fill=(74, 78, 74))
    for i in range(9):
        draw.rectangle((1330 + i * 56, 760 - i * 74, 1920, 800 - i * 74),
                       fill=dim((126, 108, 94), 0.6 + i * 0.09))
    draw.rectangle((1790, 40, 1900, 170), fill=(196, 206, 214))
    draw.polygon([(640, 690), (960, 690), (1000, 740), (600, 740)], fill=(122, 90, 64))
    for x in (630, 940):
        draw.rectangle((x, 738, x + 24, 880), fill=(80, 58, 46))
    draw.rectangle((780, 620, 798, 692), fill=(226, 214, 184))
    draw.ellipse((774, 572, 804, 622), fill=(255, 220, 140))
    image = glow(image, (790, 600), 380, (160, 96, 36), 0.6)
    return glow(image, (1840, 100), 340, (70, 80, 96), 0.6)


def harbour(rnd: random.Random) -> Image.Image:
    """
    Гавань ночью: борта, мачты, сходни с фонарём и маслянистая вода
    """
    image = gradient((28, 32, 54), (74, 66, 82))
    draw = ImageDraw.Draw(image)
    for x, w, h in ((-80, 560, 210), (420, 480, 150), (1180, 640, 240)):
        draw.polygon([(x, 560 - h), (x + w, 590 - h), (x + w - 70, 610), (x + 60, 610)], fill=(36, 32, 42))
        for i in range(3):
            mast = x + w * (0.25 + i * 0.25)
            draw.line([(mast, 560 - h), (mast, 60 + i * 40)], fill=(30, 26, 36), width=13)
            draw.line([(mast - 90, 200 + i * 30), (mast + 90, 200 + i * 30)], fill=(30, 26, 36), width=8)
    sea(draw, rnd, 600, 800, (36, 46, 66))
    draw.polygon([(0, 790), (1920, 760), (1920, 1080), (0, 1080)], fill=(96, 84, 80))
    for i in range(14):
        draw.line([(i * 150, 790 - i * 2), (i * 170 - 120, 1080)], fill=(70, 60, 62), width=9)
    draw.polygon([(1080, 520), (1180, 520), (980, 830), (820, 830)], fill=(126, 94, 66))
    for i in range(6):
        for row in range(3 - i // 2):
            x, y = 90 + i * 104, 850 - row * 74
            draw.ellipse((x, y, x + 124, y + 84), fill=dim((176, 158, 130), rnd.uniform(0.8, 1.1)))
    draw.ellipse((1500, 830, 1790, 940), outline=(140, 112, 80), width=30)
    draw.rectangle((1330, 700, 1390, 860), fill=(62, 52, 54))
    draw.line([(1360, 700), (1360, 560)], fill=(46, 40, 46), width=14)
    draw.ellipse((1326, 510, 1394, 590), fill=(255, 216, 130))
    return glow(image, (1360, 550), 440, (180, 120, 44), 0.75)


def ploughland(rnd: random.Random) -> Image.Image:
    """
    Вспаханная земля, ветла и новая жёлтая крыша за полем
    """
    image = gradient((146, 162, 182), (214, 196, 160))
    draw = ImageDraw.Draw(image)
    draw.polygon([(0, 540), (1920, 500), (1920, 620), (0, 640)], fill=(126, 138, 86))
    draw.rectangle((1240, 430, 1480, 560), fill=(140, 104, 70))
    draw.polygon([(1200, 440), (1360, 320), (1520, 440)], fill=(232, 192, 96))
    for x in (1290, 1390):
        draw.rectangle((x, 470, x + 40, 514), fill=(74, 58, 50))
    draw.rectangle((380, 330, 420, 580), fill=(84, 70, 58))
    for _ in range(50):
        x, y = rnd.randint(230, 560), rnd.randint(210, 400)
        draw.line([(x, y), (x + rnd.randint(-24, 24), y + 90)],
                  fill=dim((124, 142, 88), rnd.uniform(0.8, 1.2)), width=8)
    draw.polygon([(0, 620), (1920, 590), (1920, 1080), (0, 1080)], fill=(76, 54, 46))
    for i in range(-9, 11):
        draw.line([(960 + i * 100, 606), (960 + i * 380, 1080)], fill=(104, 76, 60), width=22)
        draw.line([(985 + i * 100, 606), (1050 + i * 380, 1080)], fill=(52, 36, 36), width=16)
    return glow(image, (1500, 300), 480, (110, 84, 34), 0.5)


def cliff(rnd: random.Random) -> Image.Image:
    """
    Скала над утренним морем: верхний камень на ветру и сырая щель внизу
    """
    image = gradient((120, 156, 196), (226, 196, 170))
    draw = ImageDraw.Draw(image)
    for _ in range(8):
        x, y, w = rnd.randint(500, 1800), rnd.randint(60, 330), rnd.randint(260, 520)
        draw.ellipse((x, y, x + w, y + w * 0.14), fill=(236, 220, 212))
    sea(draw, rnd, 520, 1080, (74, 120, 150))
    rocks(draw, rnd, (112, 98, 100))
    return glow(image, (1300, 480), 460, (110, 74, 40), 0.55)


def storm(rnd: random.Random) -> Image.Image:
    """
    Та же скала в бурю: тучи до воды, молния и волны выше камней
    """
    image = gradient((26, 28, 44), (72, 80, 100))
    draw = ImageDraw.Draw(image)
    for _ in range(26):
        x, y, w = rnd.randint(-200, 1800), rnd.randint(-40, 380), rnd.randint(300, 700)
        draw.ellipse((x, y, x + w, y + w * 0.26), fill=dim((48, 50, 70), rnd.uniform(0.7, 1.3)))
    sea(draw, rnd, 560, 1080, (36, 56, 76))
    draw.line([(1480, 40), (1420, 200), (1490, 230), (1390, 420), (1450, 440), (1370, 600)],
              fill=(232, 236, 255), width=14)
    for i in range(7):
        x, y, h = 640 + i * 200, 690 + (i % 3) * 110, rnd.randint(110, 210)
        draw.polygon(curve([(x - 190, y + 80), (x - 40, y - h * 0.6), (x + 70, y - h),
                            (x + 50, y - h * 0.4), (x + 170, y + 80)]), fill=(58, 86, 108))
        draw.line(curve([(x - 60, y - h * 0.5), (x + 70, y - h), (x + 80, y - h * 0.6),
                         (x + 40, y - h * 0.4)])[:30], fill=(214, 226, 236), width=16)
    rocks(draw, rnd, (62, 58, 72))
    return glow(image, (1420, 260), 420, (80, 86, 120), 0.6)


def rocks(draw: ImageDraw.ImageDraw, rnd: random.Random, color) -> None:
    """
    Скала слева: уступы, верхний камень и тёмная щель у подножия
    """
    draw.polygon([(0, 180), (190, 130), (420, 150), (560, 240), (520, 400), (640, 560),
                  (600, 760), (760, 1080), (0, 1080)], fill=color)
    for _ in range(26):
        x, y = rnd.randint(0, 520), rnd.randint(220, 1000)
        draw.polygon([(x, y), (x + 110, y - 30), (x + 140, y + 50), (x + 30, y + 90)],
                     fill=dim(color, rnd.uniform(0.72, 1.25)))
    draw.polygon([(180, 134), (420, 112), (470, 170), (230, 196)], fill=dim(color, 1.4))
    draw.polygon([(150, 830), (420, 770), (520, 850), (440, 930), (190, 930)], fill=dim(color, 0.3))


def abyss_study(rnd: random.Random) -> Image.Image:
    """
    Кабинет Андреева: стол, камин, чулан и окно по краям, посередине провал и узкая доска
    """
    image = gradient((64, 46, 58), (42, 32, 46))
    draw = ImageDraw.Draw(image)
    for x in range(0, 1920, 96):
        draw.line([(x, 0), (x, 640)], fill=(72, 52, 64), width=26)
    draw.rectangle((0, 610, 1920, 650), fill=(38, 26, 34))
    boards(draw, 650, (92, 62, 52))
    # Письменный стол с листом и пустой клеткой
    draw.rectangle((40, 560, 400, 596), fill=(112, 74, 50))
    draw.rectangle((60, 596, 130, 740), fill=(78, 50, 40))
    draw.rectangle((320, 596, 380, 740), fill=(78, 50, 40))
    draw.polygon([(150, 536), (260, 530), (276, 560), (146, 562)], fill=(214, 206, 190))
    for i in range(7):
        draw.line([(312 + i * 11, 430), (312 + i * 11, 556)], fill=(170, 140, 80), width=4)
    draw.arc((308, 396, 384, 466), 180, 360, fill=(170, 140, 80), width=6)
    draw.rectangle((86, 440, 100, 560), fill=(120, 90, 50))
    draw.polygon([(52, 440), (134, 440), (116, 380), (70, 380)], fill=(224, 178, 96))
    # Камин и лишние кресла
    draw.rectangle((440, 330, 700, 660), fill=(112, 98, 104))
    draw.rectangle((420, 310, 720, 344), fill=(136, 120, 122))
    draw.rectangle((482, 420, 658, 660), fill=(24, 14, 18))
    for x, size in ((530, 90), (574, 130), (616, 84)):
        flame(draw, x, 650, size)
    for x in (446, 640):
        draw.rectangle((x, 600, x + 80, 730), fill=(84, 34, 42))
        draw.rectangle((x - 12, 660, x + 92, 730), fill=(104, 44, 50))
    # Чулан заперт изнутри
    draw.rectangle((1250, 220, 1474, 660), fill=(50, 34, 36))
    draw.rectangle((1268, 238, 1456, 660), fill=(104, 72, 52))
    for y in (268, 470):
        draw.rectangle((1296, y, 1428, y + 160), fill=(82, 56, 44))
    draw.rectangle((1420, 440, 1470, 458), fill=(190, 160, 90))
    # За окном метель, хотя на дворе лето
    window(draw, (1580, 170, 1830, 560), (150, 170, 200), (54, 38, 40))
    for _ in range(90):
        x, y, r = rnd.randint(1584, 1826), rnd.randint(176, 554), rnd.randint(3, 7)
        draw.ellipse((x - r, y - r, x + r, y + r), fill=(232, 238, 246))
    draw.rectangle((1560, 580, 1850, 606), fill=(120, 92, 74))
    # Провал: доски обломаны, глубина темнеет
    edge = [(520, 800), (640, 740), (790, 716), (960, 704), (1130, 718), (1290, 744), (1400, 806),
            (1500, 930), (1560, 1080), (360, 1080), (430, 920)]
    draw.polygon([(x + rnd.randint(-14, 14), y - 14) for x, y in edge], fill=(50, 32, 32))
    draw.polygon(edge, fill=(14, 10, 20))
    draw.polygon([(700, 850), (960, 780), (1220, 850), (1330, 1080), (590, 1080)], fill=(6, 4, 10))
    draw.polygon([(930, 700), (990, 700), (1024, 1080), (896, 1080)], fill=(126, 88, 60))
    draw.line([(960, 700), (960, 1080)], fill=(90, 62, 46), width=6)
    # Чайный стол: одна ножка висит над пустотой, под ней салфетка
    draw.ellipse((1090, 596, 1330, 650), fill=(196, 186, 176))
    for x, bottom in ((1112, 742), (1196, 730), (1306, 736)):
        draw.line([(x, 630), (x, bottom)], fill=(70, 46, 40), width=13)
    draw.polygon([(1084, 742), (1140, 738), (1146, 752), (1088, 756)], fill=(232, 228, 222))
    draw.ellipse((1150, 584, 1190, 612), fill=(222, 214, 206))
    draw.ellipse((1232, 588, 1272, 616), fill=(222, 214, 206))
    image = glow(image, (92, 410), 300, (190, 130, 50), 0.75)
    image = glow(image, (570, 590), 260, (170, 70, 20), 0.6)
    return glow(image, (1700, 360), 240, (50, 70, 110), 0.5)


def theatre(rnd: random.Random) -> Image.Image:
    """
    Полный театр: ряды одинаковых лиц до потолка, и у каждого тёмный рот
    """
    image = gradient((58, 14, 20), (26, 10, 18))
    draw = ImageDraw.Draw(image)
    for tier in range(4):
        y = 90 + tier * 150
        draw.polygon([(0, y + 70), (960, y + 110), (1920, y + 70), (1920, y + 120), (960, y + 160), (0, y + 120)],
                     fill=(134, 92, 44))
        for i in range(34):
            x = 20 + i * 58 + rnd.randint(-8, 8)
            top = y + 24 + 40 * math.sin(i / 33 * math.pi) + rnd.randint(-6, 6)
            draw.ellipse((x - 19, top - 24, x + 19, top + 24), fill=dim((214, 190, 178), rnd.uniform(0.7, 1)))
            draw.ellipse((x - 9, top + 2, x + 9, top + 17), fill=(70, 10, 18))
    draw.rectangle((0, 700, 1920, 1080), fill=(34, 12, 20))
    for row in range(3):
        for i in range(15 - row * 2):
            size = 46 + row * 20
            x = 60 + i * (134 + row * 22) + rnd.randint(-14, 14)
            y = 760 + row * 110
            draw.ellipse((x - size, y - size, x + size, y + size), fill=dim((62, 34, 40), rnd.uniform(0.7, 1.2)))
    for x in (0, 1920):
        way = 1 if x == 0 else -1
        draw.polygon([(x, 0), (x + way * 260, 0), (x + way * 150, 400), (x + way * 210, 760), (x, 820)],
                     fill=(120, 22, 30))
        for i in range(4):
            draw.line([(x + way * (30 + i * 52), 0), (x + way * (20 + i * 38), 780)], fill=(84, 14, 22), width=14)
    return glow(image, (960, 330), 620, (110, 40, 26), 0.55)


def graveside(rnd: random.Random) -> Image.Image:
    """
    Кладбище в полдень: белый зной, чёрные кресты, осевшая земля
    """
    image = gradient((226, 214, 184), (238, 226, 192))
    draw = ImageDraw.Draw(image)
    draw.polygon([(0, 560), (700, 530), (1920, 570), (1920, 1080), (0, 1080)], fill=(196, 178, 134))
    for _ in range(26):
        x, y = rnd.randint(0, 1920), rnd.randint(540, 760)
        h = (y - 440) * 0.62
        ink = dim((62, 52, 56), rnd.uniform(0.8, 1.3))
        draw.rectangle((x - h * 0.05, y - h, x + h * 0.05, y), fill=ink)
        draw.rectangle((x - h * 0.27, y - h * 0.76, x + h * 0.27, y - h * 0.66), fill=ink)
        draw.polygon([(x, y), (x + h * 0.5, y + h * 0.12), (x + h * 0.4, y + h * 0.18)], fill=(156, 138, 106))
    draw.ellipse((560, 790, 1360, 990), fill=(134, 106, 82))
    draw.ellipse((620, 780, 1300, 930), fill=(160, 128, 96))
    draw.rectangle((1330, 380, 1372, 880), fill=(236, 232, 226))
    draw.rectangle((1220, 490, 1482, 530), fill=(236, 232, 226))
    for i in range(130):
        x, y = rnd.randint(0, 1920), rnd.randint(720, 1080)
        draw.line([(x, y), (x + rnd.randint(-18, 18), y - rnd.randint(20, 60))], fill=(172, 150, 96), width=5)
    return glow(image, (960, 120), 700, (60, 50, 20), 0.6)


def dark_house(rnd: random.Random) -> Image.Image:
    """
    Дом Игнатия: пустая клетка, открытая спальня, красное за окнами
    """
    image = gradient((34, 30, 40), (18, 16, 24))
    draw = ImageDraw.Draw(image)
    for left in (110, 1480):
        window(draw, (left, 170, left + 320, 560), (150, 26, 30), (16, 12, 18))
        for i in range(9):
            x, y = left + 30 + (i % 5) * 64, 260 + (i // 5) * 170 + rnd.randint(-24, 24)
            draw.ellipse((x - 28, y - 36, x + 28, y + 36), fill=(216, 96, 82))
            draw.ellipse((x - 14, y + 4, x + 14, y + 24), fill=(70, 6, 14))
    boards(draw, 700, (40, 32, 36))
    # Порог посередине, за ним постель и открытые глаза
    draw.rectangle((740, 150, 1180, 720), fill=(12, 10, 16))
    draw.polygon([(800, 560), (1130, 540), (1150, 640), (790, 660)], fill=(120, 120, 134))
    draw.ellipse((1050, 500, 1126, 570), fill=(156, 150, 156))
    draw.rectangle((722, 134, 744, 730), fill=(62, 48, 48))
    draw.rectangle((1176, 134, 1198, 730), fill=(62, 48, 48))
    draw.rectangle((700, 720, 1220, 752), fill=(112, 88, 70))
    # Клетка с открытой дверцей
    draw.line([(590, 0), (590, 220)], fill=(120, 104, 70), width=5)
    draw.arc((510, 210, 670, 370), 180, 360, fill=(170, 146, 90), width=8)
    for i in range(9):
        draw.line([(510 + i * 20, 288), (510 + i * 20, 440)], fill=(170, 146, 90), width=5)
    draw.rectangle((504, 436, 676, 452), fill=(140, 116, 70))
    draw.polygon([(676, 330), (716, 318), (716, 420), (676, 410)], outline=(200, 176, 110), width=6)
    draw.polygon([(110, 700), (430, 700), (760, 1080), (200, 1080)], fill=(82, 24, 30))
    draw.polygon([(1480, 700), (1800, 700), (1700, 1080), (1160, 1080)], fill=(82, 24, 30))
    image = glow(image, (270, 370), 300, (130, 20, 16), 0.6)
    return glow(image, (1640, 370), 300, (130, 20, 16), 0.6)


def ball(rnd: random.Random, lit: bool) -> Image.Image:
    """
    Зал Лоренцо: пока масок узнают, горят люстры, а когда гонят, прибавляется тьмы и чёрных фигур
    """
    wall = (166, 126, 76) if lit else (62, 50, 58)
    image = gradient(wall, dim(wall, 0.7))
    draw = ImageDraw.Draw(image)
    for x in range(60, 1920, 300):
        draw.rectangle((x, 120, x + 70, 700), fill=dim(wall, 1.3))
        draw.rectangle((x - 16, 96, x + 86, 130), fill=dim(wall, 1.45))
        draw.pieslice((x + 100, 200, x + 270, 480), 180, 360, fill=dim(wall, 0.42))
        draw.rectangle((x + 100, 340, x + 270, 700), fill=dim(wall, 0.42))
    boards(draw, 690, (128, 88, 58) if lit else (48, 38, 44))
    draw.rectangle((520, 740, 1400, 770), fill=(214, 206, 192) if lit else (108, 102, 110))
    draw.rectangle((540, 770, 1380, 860), fill=(176, 166, 154) if lit else (80, 74, 84))
    lamps = [(420, 170), (960, 130), (1500, 170)]
    for x, y in lamps:
        draw.line([(x, 0), (x, y)], fill=(60, 44, 36), width=7)
        draw.arc((x - 130, y - 60, x + 130, y + 70), 0, 180, fill=GOLD, width=10)
        for i in range(-3, 4):
            top = y + 30 - abs(i) * 14
            draw.rectangle((x + i * 38 - 6, top - 34, x + i * 38 + 6, top), fill=(236, 226, 200))
            if lit:
                draw.ellipse((x + i * 38 - 9, top - 62, x + i * 38 + 9, top - 34), fill=(255, 220, 140))
    colours = ((160, 60, 66), (70, 96, 130), (196, 160, 90), (110, 70, 120), (220, 210, 196))
    for i in range(12):
        person(draw, 90 + i * 158 + rnd.randint(-20, 20), 740 + rnd.randint(0, 40), 250,
               dim(rnd.choice(colours), 1 if lit else 0.5), (226, 214, 196))
    for i in range(4 if lit else 13):
        x = 640 + i * 210 if lit else 40 + i * 152
        y = 760 if lit else 900 + rnd.randint(-40, 80)
        person(draw, x, y, 230 if lit else 390, (16, 14, 22), (26, 22, 34))
    if lit:
        for x, y in lamps:
            image = glow(image, (x, y), 330, (120, 84, 34), 0.6)
        return image
    return glow(image, (960, 160), 230, (110, 70, 30), 0.6)


def tower(rnd: random.Random) -> Image.Image:
    """
    Круглая башня: одна лампа, стол со старыми бумагами, узкое окно
    """
    image = gradient((56, 52, 66), (30, 28, 40))
    draw = ImageDraw.Draw(image)
    for row in range(8):
        for column in range(13):
            x = column * 164 - (row % 2) * 82
            bend = 30 * math.sin(column / 12 * math.pi)
            draw.rectangle((x + 4, row * 92 + bend, x + 158, row * 92 + 84 + bend),
                           fill=dim((64, 60, 76), rnd.uniform(0.75, 1.2)))
    draw.rectangle((880, 120, 1040, 460), fill=(16, 14, 24))
    draw.pieslice((880, 40, 1040, 200), 180, 360, fill=(16, 14, 24))
    draw.line([(960, 50), (960, 460)], fill=(70, 64, 78), width=10)
    boards(draw, 740, (58, 46, 48))
    draw.polygon([(560, 640), (1360, 640), (1430, 710), (490, 710)], fill=(108, 74, 52))
    draw.rectangle((520, 710, 556, 960), fill=(70, 46, 38))
    draw.rectangle((1364, 710, 1400, 960), fill=(70, 46, 38))
    for i in range(22):
        x, y = rnd.randint(600, 1250), rnd.randint(610, 690)
        draw.polygon([(x, y), (x + 90, y - 8), (x + 98, y + 24), (x + 6, y + 32)],
                     fill=dim((206, 190, 156), rnd.uniform(0.7, 1.05)))
    draw.rectangle((1262, 540, 1290, 660), fill=(130, 100, 54))
    draw.ellipse((1240, 460, 1312, 552), fill=(255, 208, 120))
    draw.polygon([(0, 260), (230, 320), (230, 860), (0, 980)], fill=(18, 14, 22))
    for i in range(5):
        draw.polygon([(0, 700 + i * 60), (230 - i * 10, 660 + i * 50), (230, 690 + i * 50), (0, 740 + i * 60)],
                     fill=dim((80, 72, 86), 1 - i * 0.1))
    return glow(image, (1276, 510), 440, (180, 110, 40), 0.75)


def manor_fire(rnd: random.Random) -> Image.Image:
    """
    Замок горит, а за дверями на снегу стоят чёрные маски
    """
    image = gradient((92, 30, 22), (150, 64, 30))
    draw = ImageDraw.Draw(image)
    for x in range(0, 1920, 320):
        draw.rectangle((x + 20, 60, x + 100, 760), fill=(92, 52, 42))
    for _ in range(16):
        flame(draw, rnd.randint(0, 1920), rnd.randint(560, 760), rnd.randint(180, 420))
    # Двери открыты: снаружи синий снег и те, кого не впустили
    draw.rectangle((640, 120, 1280, 780), fill=(44, 26, 26))
    draw.rectangle((680, 160, 1240, 780), fill=(52, 66, 104))
    draw.rectangle((680, 590, 1240, 780), fill=(150, 164, 196))
    for i in range(5):
        person(draw, 740 + i * 110, 750 + (i % 2) * 20, 250 + (i % 3) * 24, (12, 10, 18), (24, 20, 32))
    boards(draw, 780, (84, 46, 36))
    for i in range(4):
        draw.rectangle((420 - i * 40, 830 + i * 62, 1500 + i * 40, 892 + i * 62), fill=dim((120, 70, 50), 1 - i * 0.13))
    for x in (120, 380, 1560, 1800):
        flame(draw, x, 960, 330)
    image = glow(image, (240, 560), 460, (170, 70, 10), 0.55)
    return glow(image, (1680, 560), 460, (170, 70, 10), 0.55)


def ward(rnd: random.Random) -> Image.Image:
    """
    Чистая палата: высокое окно, койка, стол с ровной стопкой бумаги
    """
    image = gradient((176, 180, 180), (150, 154, 158))
    draw = ImageDraw.Draw(image)
    draw.rectangle((0, 420, 1920, 720), fill=(122, 138, 138))
    draw.rectangle((0, 408, 1920, 424), fill=(96, 110, 112))
    window(draw, (800, 90, 1120, 580), (206, 218, 226), (228, 228, 224))
    boards(draw, 710, (134, 116, 98))
    draw.polygon([(90, 640), (660, 640), (700, 730), (60, 730)], fill=(224, 224, 222))
    draw.polygon([(100, 600), (260, 596), (280, 650), (96, 652)], fill=(240, 240, 238))
    for x in (76, 672):
        draw.rectangle((x, 540, x + 18, 880), fill=(92, 96, 104))
    draw.polygon([(1230, 640), (1740, 640), (1790, 700), (1200, 700)], fill=(150, 112, 78))
    for x in (1220, 1750):
        draw.rectangle((x, 700, x + 24, 900), fill=(104, 76, 56))
    for i in range(6):
        draw.rectangle((1380, 622 - i * 9, 1540, 630 - i * 9), fill=dim((240, 236, 226), 1 - (i % 2) * 0.1))
    draw.rectangle((960, 800, 1100, 826), fill=(136, 98, 68))
    for x in (970, 1074):
        draw.rectangle((x, 826, x + 16, 930), fill=(104, 74, 54))
    draw.polygon([(800, 720), (1120, 720), (1300, 1080), (620, 1080)], fill=(170, 154, 134))
    return glow(image, (960, 330), 480, (60, 62, 60), 0.6)


def neat_cell(rnd: random.Random, own: bool) -> Image.Image:
    """
    Камера, где всё удобно: у старика решётка делит небо на квадраты, у Андреева исписаны стены
    """
    wall = (72, 66, 88) if own else (150, 142, 130)
    image = gradient(wall, dim(wall, 0.8))
    draw = ImageDraw.Draw(image)
    draw.polygon([(0, 0), (420, 130), (420, 690), (0, 880)], fill=dim(wall, 0.8))
    draw.polygon([(1920, 0), (1500, 130), (1500, 690), (1920, 880)], fill=dim(wall, 0.68))
    draw.rectangle((740, 170, 1180, 520), fill=dim(wall, 0.4))
    sky = (92, 104, 160) if own else (150, 190, 224)
    draw.rectangle((760, 190, 1160, 500), fill=sky)
    draw.ellipse((800, 250, 980, 330), fill=dim(sky, 1.25))
    draw.ellipse((880, 230, 1060, 320), fill=dim(sky, 1.25))
    for i in range(1, 4):
        draw.rectangle((760 + i * 100 - 7, 190, 760 + i * 100 + 7, 500), fill=dim(wall, 0.35))
    for i in range(1, 3):
        draw.rectangle((760, 190 + i * 103 - 7, 1160, 190 + i * 103 + 7), fill=dim(wall, 0.35))
    draw.polygon([(420, 690), (1500, 690), (1920, 880), (1920, 1080), (0, 1080), (0, 880)], fill=dim(wall, 0.55))
    if own:
        for row in range(17):
            y = 60 + row * 38
            for left, right in ((440, 720), (1200, 1480)):
                x = left
                while x < right:
                    width = rnd.randint(16, 60)
                    draw.line([(x, y), (x + width, y + rnd.randint(-5, 5))], fill=(22, 18, 34), width=8)
                    x += width + 18
    # Кресло, столик и лампа
    draw.rectangle((540, 520, 760, 800), fill=(96, 44, 54) if own else (112, 104, 88))
    draw.rectangle((510, 660, 790, 810), fill=(116, 56, 64) if own else (134, 124, 104))
    draw.polygon([(1080, 700), (1420, 700), (1460, 750), (1050, 750)], fill=(122, 88, 62))
    for x in (1080, 1410):
        draw.rectangle((x, 750, x + 20, 920), fill=(84, 60, 46))
    draw.rectangle((1240, 620, 1254, 704), fill=(150, 124, 70))
    draw.polygon([(1186, 624), (1308, 624), (1284, 560), (1210, 560)],
                 fill=(70, 150, 96) if own else (222, 206, 170))
    # Дверь приоткрыта
    draw.polygon([(1620, 230), (1800, 190), (1800, 840), (1620, 760)], fill=(16, 14, 22))
    draw.polygon([(1620, 230), (1700, 270), (1700, 830), (1620, 760)], fill=dim((120, 100, 90), 0.8))
    return glow(image, (1246, 610), 330, (90, 110, 50) if own else (120, 96, 50), 0.6)


def blizzard_house(rnd: random.Random) -> Image.Image:
    """
    Дом Василия в метель: лампа, книга, белое окно и коробочки под лавкой
    """
    image = gradient((62, 52, 54), (38, 34, 42))
    draw = ImageDraw.Draw(image)
    for y in range(0, 700, 78):
        draw.rectangle((0, y, 1920, y + 68), fill=dim((92, 72, 58), rnd.uniform(0.7, 1.05)))
    for left in (260, 1300):
        window(draw, (left, 170, left + 320, 500), (176, 192, 216), (58, 44, 40))
        for _ in range(70):
            x, y = rnd.randint(left, left + 300), rnd.randint(176, 480)
            draw.line([(x, y), (x + 26, y + 10)], fill=(238, 242, 250), width=6)
        draw.polygon([(left, 500), (left, 440), (left + 160, 470), (left + 320, 410), (left + 320, 500)],
                     fill=(226, 232, 242))
    boards(draw, 700, (76, 56, 46))
    draw.polygon([(700, 610), (1220, 610), (1270, 680), (650, 680)], fill=(130, 90, 60))
    for x in (690, 1210):
        draw.rectangle((x, 680, x + 26, 900), fill=(84, 58, 44))
    draw.polygon([(860, 600), (960, 580), (1060, 600), (1060, 632), (960, 612), (860, 632)], fill=(222, 212, 188))
    draw.rectangle((1120, 520, 1140, 620), fill=(150, 120, 70))
    draw.ellipse((1098, 450, 1162, 530), fill=(255, 214, 130))
    draw.rectangle((60, 800, 560, 836), fill=(112, 80, 56))
    for i in range(7):
        x, y = 80 + i * 66, 900 + (i % 2) * 34
        draw.rectangle((x, y - 44, x + 54, y), fill=dim((190, 156, 104), rnd.uniform(0.8, 1.15)))
        draw.line([(x, y - 30), (x + 54, y - 34)], fill=(120, 94, 62), width=5)
    return glow(image, (1130, 490), 460, (180, 120, 46), 0.7)


def dead_feast(rnd: random.Random) -> Image.Image:
    """
    Остывший пир: золото, пустые места рядом с тем, кто сидит во главе
    """
    image = gradient((70, 56, 74), (40, 38, 56))
    draw = ImageDraw.Draw(image)
    for x in range(40, 1920, 370):
        draw.rectangle((x, 60, x + 96, 640), fill=(120, 104, 112))
        draw.rectangle((x - 22, 40, x + 118, 76), fill=(144, 126, 126))
    draw.rectangle((560, 150, 1360, 560), fill=(92, 40, 58))
    for i in range(9):
        draw.line([(580 + i * 95, 150), (580 + i * 95 + rnd.randint(-16, 16), 560)], fill=(70, 28, 46), width=18)
    draw.rectangle((0, 640, 1920, 1080), fill=(54, 48, 66))
    # Он сидит посередине, гости сбились к краям
    draw.rectangle((860, 230, 1060, 640), fill=(38, 30, 44))
    person(draw, 960, 680, 400, (176, 138, 62), (98, 116, 146))
    for i in range(10):
        x = 60 + i * 74 if i < 5 else 1500 + (i - 5) * 84
        person(draw, x, 690, 270 + rnd.randint(-20, 20),
               rnd.choice(((130, 70, 66), (92, 108, 120), (150, 130, 96))), (204, 178, 160))
    draw.polygon([(120, 700), (1800, 700), (1900, 810), (20, 810)], fill=(206, 198, 196))
    draw.rectangle((20, 810, 1900, 900), fill=(150, 142, 150))
    for i in range(13):
        x = 170 + i * 128
        draw.ellipse((x - 44, 730, x + 44, 768), fill=(156, 128, 74))
        draw.polygon([(x - 18, 690), (x + 18, 690), (x + 8, 742), (x - 8, 742)], fill=GOLD)
    for x in (420, 1500):
        draw.rectangle((x - 8, 560, x + 8, 720), fill=(150, 120, 70))
        draw.ellipse((x - 13, 512, x + 13, 562), fill=(190, 206, 226))
        image = glow(image, (x, 530), 230, (70, 80, 110), 0.55)
    return image


def coffin_church(rnd: random.Random) -> Image.Image:
    """
    Отпевание: пустая белая церковь, прямые свечи, приоткрытый гроб и двери, за которыми снег
    """
    image = gradient((138, 142, 156), (104, 106, 124))
    draw = ImageDraw.Draw(image)
    draw.pieslice((360, -300, 1560, 760), 180, 360, fill=(158, 160, 172))
    draw.rectangle((560, 120, 1360, 660), fill=(128, 96, 56))
    for i in range(5):
        x = 590 + i * 152
        draw.rectangle((x, 160, x + 126, 600), fill=(176, 138, 70))
        draw.rectangle((x + 14, 176, x + 112, 586), fill=(66, 52, 60))
        draw.ellipse((x + 28, 230, x + 98, 310), fill=(190, 152, 80))
        draw.ellipse((x + 42, 246, x + 84, 306), fill=(150, 116, 92))
        draw.polygon([(x + 22, 560), (x + 38, 320), (x + 88, 320), (x + 104, 560)],
                     fill=((110, 54, 50), (64, 82, 104), (120, 104, 66))[i % 3])
    boards(draw, 700, (112, 100, 102))
    # Двери сбоку, за ними метёт
    draw.polygon([(1640, 210), (1880, 150), (1880, 860), (1640, 760)], fill=(66, 50, 46))
    draw.polygon([(1690, 230), (1880, 190), (1880, 840), (1690, 760)], fill=(206, 216, 232))
    # Гроб с приоткрытой крышкой
    draw.polygon([(640, 720), (1280, 720), (1350, 800), (570, 800)], fill=(54, 40, 40))
    draw.polygon([(570, 800), (1350, 800), (1320, 890), (600, 890)], fill=(38, 28, 32))
    draw.polygon([(690, 700), (1240, 700), (1276, 744), (650, 744)], fill=(228, 228, 234))
    draw.ellipse((1140, 660, 1220, 726), fill=(150, 152, 160))
    draw.polygon([(540, 850), (660, 690), (690, 700), (580, 880)], fill=(82, 60, 52))
    candles = ((470, 560), (540, 600), (1390, 600), (1460, 560))
    for x, y in candles:
        draw.rectangle((x - 8, y, x + 8, 800), fill=(226, 212, 172))
        draw.ellipse((x - 11, y - 42, x + 11, y), fill=(255, 226, 150))
    for x, y in candles:
        image = glow(image, (x, y - 14), 170, (120, 84, 30), 0.6)
    return image


def canvas_set(draw: ImageDraw.ImageDraw, x: int, y: int, back, floor) -> None:
    """
    Декорация: холст на рейках, сбоку видны подпорки
    """
    for side in (-1, 1):
        draw.line([(x + side * 150, y - 250), (x + side * 190, y + 110)], fill=(74, 52, 42), width=13)
    draw.rectangle((x - 162, y - 262, x + 162, y + 92), fill=(98, 70, 52))
    draw.rectangle((x - 148, y - 248, x + 148, y + 4), fill=back)
    draw.polygon([(x - 148, y + 4), (x + 148, y + 4), (x + 162, y + 92), (x - 162, y + 92)], fill=floor)


def empty_stage(rnd: random.Random) -> Image.Image:
    """
    Сцена после спектакля: четыре декорации, стол с чаем, ружьё под полотенцем и тёмный зал
    """
    image = gradient((44, 34, 46), (58, 42, 44))
    draw = ImageDraw.Draw(image)
    for x in range(40, 1920, 150):
        draw.line([(x, 0), (x, 610)], fill=(36, 27, 38), width=30)
    draw.rectangle((0, 0, 1920, 70), fill=(88, 26, 34))
    for x in range(0, 1920, 120):
        draw.pieslice((x, 10, x + 120, 130), 0, 180, fill=(112, 34, 40))
    boards(draw, 610, (104, 74, 54))
    # Озеро и луна, контора, гостиная с колоннами, белый сад
    canvas_set(draw, 230, 560, (62, 82, 118), (124, 98, 72))
    draw.ellipse((300, 336, 346, 382), fill=(236, 226, 186))
    draw.rectangle((82, 474, 378, 540), fill=(96, 124, 156))
    draw.line([(312, 482), (330, 536)], fill=(226, 218, 186), width=9)
    canvas_set(draw, 590, 540, (150, 130, 102), (112, 84, 64))
    for x in (470, 690):
        draw.rectangle((x - 18, 440, x + 26, 478), fill=(186, 170, 138))
    canvas_set(draw, 1330, 540, (176, 184, 186), (146, 126, 104))
    for x in (1200, 1264, 1396, 1460):
        draw.rectangle((x - 13, 306, x + 13, 546), fill=(228, 226, 220))
        draw.rectangle((x - 21, 294, x + 21, 312), fill=(240, 238, 230))
    canvas_set(draw, 1690, 560, (150, 184, 176), (122, 142, 98))
    for _ in range(90):
        x, y = rnd.randint(1556, 1824), rnd.randint(326, 520)
        r = rnd.randint(9, 20)
        draw.ellipse((x - r, y - r, x + r, y + r), fill=rnd.choice(((240, 236, 234), (246, 222, 228), (222, 230, 224))))
    # Ружьё между озером и конторой, на нём полотенце
    draw.polygon([(340, 208), (352, 236), (418, 212), (510, 178), (506, 166), (404, 192)], fill=(98, 62, 42))
    draw.line([(420, 200), (548, 156)], fill=(120, 118, 128), width=9)
    draw.polygon([(444, 184), (484, 170), (492, 262), (452, 274)], fill=(224, 216, 202))
    draw.line([(451, 250), (490, 238)], fill=(170, 60, 56), width=6)
    # Стол с чаем
    draw.rectangle((790, 640, 1130, 664), fill=(214, 206, 196))
    draw.polygon([(790, 664), (1130, 664), (1116, 744), (1010, 726), (900, 748), (804, 728)], fill=(178, 170, 168))
    for x in (816, 1080):
        draw.rectangle((x, 730, x + 24, 850), fill=(80, 54, 44))
    # Самовар серебряный: медный на снимках превращался в костёр
    draw.rectangle((924, 520, 996, 622), fill=(138, 138, 156))
    draw.rectangle((912, 510, 1008, 530), fill=(100, 100, 120))
    draw.rectangle((944, 470, 976, 512), fill=(100, 100, 120))
    draw.rectangle((936, 622, 984, 642), fill=(84, 84, 104))
    draw.rectangle((892, 590, 926, 600), fill=(100, 100, 120))
    for x in (830, 1036, 1080):
        draw.rectangle((x, 600, x + 28, 642), fill=(206, 126, 62))
        draw.rectangle((x - 2, 622, x + 30, 642), fill=(166, 166, 176))
    # Рампа: свечи погасили не все, а дальше спинки пустых кресел
    draw.rectangle((0, 968, 1920, 1000), fill=(64, 44, 40))
    for x in range(110, 1920, 340):
        draw.rectangle((x - 9, 930, x + 9, 970), fill=(216, 204, 180))
        if x != 790:
            flame(draw, x, 932, 26)
    for i in range(16):
        draw.ellipse((i * 124 - 20, 1010, i * 124 + 90, 1130), fill=(74, 22, 32))
    image = glow(image, (960, 560), 520, (84, 58, 30), 0.6)
    return glow(image, (960, 980), 620, (70, 40, 14), 0.5)


def backstage(rnd: random.Random) -> Image.Image:
    """
    За кулисами провинциального театра: треснувшее зеркало, картонный трон и упавшая крепость
    """
    image = gradient((70, 52, 58), (54, 40, 46))
    draw = ImageDraw.Draw(image)
    for x in (120, 420, 1500, 1790):
        draw.line([(x, 0), (x, 760)], fill=(92, 72, 58), width=12)
    for i in range(7):
        x = 470 + i * 60
        draw.rectangle((x, 150, x + 46, 470 + rnd.randint(-40, 60)),
                       fill=rnd.choice(((132, 42, 52), (62, 74, 116), (128, 104, 56), (72, 92, 76))))
    draw.line([(440, 146), (910, 146)], fill=(120, 100, 80), width=12)
    boards(draw, 730, (90, 66, 54))
    draw.rectangle((90, 300, 400, 640), fill=(142, 108, 60))
    draw.rectangle((116, 326, 374, 614), fill=(134, 150, 164))
    draw.line([(150, 326), (226, 450), (200, 520), (290, 614)], fill=(230, 236, 240), width=7)
    draw.rectangle((60, 660, 440, 700), fill=(112, 78, 56))
    for x in (74, 402):
        draw.rectangle((x, 700, x + 26, 860), fill=(78, 54, 44))
    for x in (150, 210, 330):
        draw.rectangle((x, 620, x + 22, 662), fill=rnd.choice(((180, 90, 90), (206, 190, 150))))
    # Трон
    draw.polygon([(1000, 380), (1070, 300), (1140, 380), (1140, 700), (1000, 700)], fill=(196, 154, 62))
    draw.rectangle((1020, 420, 1120, 620), fill=(134, 34, 46))
    draw.rectangle((976, 640, 1164, 720), fill=(196, 154, 62))
    draw.rectangle((986, 720, 1154, 850), fill=(150, 112, 48))
    # Крепость лежит на боку, видно, что она из картона
    draw.polygon([(1290, 860), (1330, 560), (1880, 640), (1860, 900)], fill=(128, 122, 126))
    for i in range(5):
        draw.polygon([(1330 + i * 110, 560 + i * 16), (1390 + i * 110, 568 + i * 16),
                      (1396 + i * 110, 510 + i * 16), (1338 + i * 110, 502 + i * 16)], fill=(128, 122, 126))
    draw.line([(1320, 700), (1868, 780)], fill=(94, 88, 96), width=9)
    image = glow(image, (250, 470), 330, (150, 104, 48), 0.6)
    return glow(image, (1070, 500), 300, (80, 50, 20), 0.5)


def lotto_room(rnd: random.Random) -> Image.Image:
    """
    Гостиная с лото: круглый стол под лампой, открытый шкаф и тёмный сад за стеклянной дверью
    """
    image = gradient((88, 74, 62), (72, 56, 52))
    draw = ImageDraw.Draw(image)
    for x in range(0, 1920, 110):
        draw.line([(x, 0), (x, 720)], fill=(78, 64, 56), width=26)
    window(draw, (170, 150, 520, 720), (40, 52, 76), (110, 86, 66))
    for _ in range(14):
        x, y = rnd.randint(190, 500), rnd.randint(180, 420)
        draw.ellipse((x - 26, y - 20, x + 26, y + 20), fill=(48, 68, 74))
    boards(draw, 720, (98, 70, 54))
    draw.rectangle((1420, 170, 1780, 800), fill=(92, 58, 42))
    draw.rectangle((1446, 200, 1754, 780), fill=(38, 26, 28))
    for y in (380, 570):
        draw.rectangle((1446, y, 1754, y + 18), fill=(92, 58, 42))
    draw.polygon([(1420, 170), (1330, 130), (1330, 840), (1420, 800)], fill=(112, 72, 50))
    # Чучело стоит на верхней полке
    draw.polygon([(1550, 380), (1540, 310), (1590, 262), (1620, 262), (1640, 320), (1624, 380)], fill=(232, 228, 222))
    draw.polygon([(1616, 270), (1652, 280), (1616, 290)], fill=(214, 164, 70))
    draw.line([(960, 0), (960, 270)], fill=(50, 38, 38), width=9)
    draw.polygon([(820, 390), (1100, 390), (1030, 270), (890, 270)], fill=(226, 178, 92))
    draw.ellipse((560, 740, 1360, 960), fill=(66, 104, 84))
    draw.ellipse((560, 720, 1360, 936), fill=(86, 128, 100))
    for _ in range(26):
        x, y = 960 + rnd.randint(-320, 320), 828 + rnd.randint(-74, 74)
        draw.rectangle((x, y, x + 40, y + 24), fill=(226, 214, 184))
        draw.line([(x + 8, y + 12), (x + 32, y + 12)], fill=(150, 60, 50), width=5)
    draw.ellipse((1090, 776, 1190, 850), fill=(150, 112, 70))
    return glow(image, (960, 600), 430, (170, 116, 46), 0.75)


def old_stage(rnd: random.Random) -> Image.Image:
    """
    Старый помост в саду над озером: рваная занавеска, луна и стулья в ряд
    """
    image = gradient((34, 42, 74), (92, 98, 122))
    draw = ImageDraw.Draw(image)
    stars(draw, rnd, 300, 40)
    draw.ellipse((1240, 110, 1370, 240), fill=(240, 232, 200))
    draw.rectangle((0, 520, 1920, 700), fill=(78, 98, 130))
    for i in range(16):
        x, y = 1305 + rnd.randint(-60, 60), 540 + i * 10
        draw.line([(x - 40, y), (x + 40, y)], fill=(210, 208, 188), width=6)
    draw.rectangle((0, 690, 1920, 1080), fill=(46, 62, 56))
    for x, h in ((70, 560), (250, 480), (1700, 540), (1870, 600)):
        draw.rectangle((x - 16, 700 - h * 0.6, x + 16, 760), fill=(38, 34, 42))
        for _ in range(14):
            a, b = x + rnd.randint(-130, 130), 700 - h + rnd.randint(-60, 190)
            draw.ellipse((a - 66, b - 50, a + 66, b + 50), fill=rnd.choice(((38, 56, 58), (48, 68, 66))))
    draw.rectangle((560, 640, 1360, 700), fill=(122, 98, 82))
    draw.rectangle((580, 700, 1340, 780), fill=(80, 62, 58))
    for x in (580, 1316):
        draw.rectangle((x, 230, x + 24, 640), fill=(98, 78, 68))
    draw.rectangle((560, 214, 1360, 244), fill=(110, 88, 74))
    draw.polygon([(604, 244), (860, 244), (820, 420), (872, 560), (800, 634), (604, 620)], fill=(206, 200, 196))
    for x in (660, 720, 780):
        draw.line([(x, 250), (x + 12, 616)], fill=(166, 160, 166), width=9)
    for i in range(9):
        x = 520 + i * 104
        k = 1.25 if i == 4 else 1
        draw.rectangle((x - 30 * k, 940 - 120 * k, x + 30 * k, 950 - 70 * k), fill=(96, 66, 50))
        draw.rectangle((x - 34 * k, 940, x + 34 * k, 962), fill=(168, 60, 62) if i == 4 else (112, 78, 58))
        for side in (-26, 20):
            draw.rectangle((x + side * k, 960, x + side * k + 9, 1040), fill=(74, 50, 42))
    return glow(image, (1300, 180), 330, (100, 100, 84), 0.7)


def vanya_office(rnd: random.Random) -> Image.Image:
    """
    Контора имения: стол со счетами, карта Африки, клетка со скворцом и ясное утро
    """
    image = gradient((176, 156, 124), (140, 116, 92))
    draw = ImageDraw.Draw(image)
    for y in range(80, 700, 88):
        draw.line([(0, y), (1920, y)], fill=(150, 128, 100), width=12)
    window(draw, (170, 150, 470, 560), (206, 222, 226), (112, 82, 62))
    for x in (230, 330, 420):
        draw.ellipse((x - 56, 400, x + 56, 556), fill=(150, 176, 128))
    boards(draw, 700, (120, 88, 64))
    # Африка, никому здесь не нужная
    draw.rectangle((1120, 120, 1500, 520), fill=(222, 208, 168))
    draw.polygon([(1200, 190), (1330, 170), (1380, 250), (1440, 280), (1370, 350), (1340, 460), (1300, 470),
                  (1270, 350), (1180, 310)], fill=(128, 146, 90))
    draw.rectangle((1108, 108, 1512, 128), fill=(96, 68, 52))
    draw.line([(1690, 0), (1690, 180)], fill=(70, 52, 46), width=8)
    draw.ellipse((1610, 170, 1770, 390), fill=(188, 158, 96))
    draw.ellipse((1624, 184, 1756, 376), fill=(168, 146, 114))
    for x in range(1630, 1770, 24):
        draw.line([(x, 200), (x, 370)], fill=(120, 94, 54), width=5)
    draw.ellipse((1668, 270, 1716, 330), fill=(44, 40, 52))
    # Стол
    draw.polygon([(380, 680), (1480, 680), (1600, 790), (260, 790)], fill=(116, 74, 50))
    draw.rectangle((280, 790, 1580, 840), fill=(88, 56, 42))
    for x in (320, 1490):
        draw.rectangle((x, 840, x + 46, 1050), fill=(74, 48, 40))
    draw.rectangle((800, 640, 1080, 768), fill=(70, 46, 38))
    draw.rectangle((820, 656, 1060, 752), fill=(196, 172, 132))
    for row in range(4):
        y = 668 + row * 24
        for i in range(8):
            x = 836 + i * 20 + (54 if i > 4 else 0)
            draw.ellipse((x - 9, y - 9, x + 9, y + 9), fill=(150, 62, 46) if i not in (3, 4) else (40, 32, 34))
    for i in range(6):
        draw.rectangle((470, 660 - i * 17, 690, 674 - i * 17), fill=rnd.choice(((130, 60, 54), (72, 88, 82), (172, 146, 104))))
    draw.polygon([(1140, 700), (1330, 694), (1370, 764), (1130, 770)], fill=(232, 226, 210))
    for i in range(4):
        draw.line([(1160, 714 + i * 13), (1330, 710 + i * 13)], fill=(120, 116, 126), width=4)
    draw.rectangle((1400, 600, 1424, 700), fill=(130, 84, 48))
    return glow(image, (320, 350), 480, (90, 84, 60), 0.6)


def forestry(rnd: random.Random) -> Image.Image:
    """
    Лесничество Астрова: молодые берёзы рядами, изба и стол с картой уезда
    """
    image = gradient((164, 190, 196), (206, 210, 180))
    draw = ImageDraw.Draw(image)
    for i in range(20):
        x = i * 104 + rnd.randint(-20, 20)
        draw.polygon([(x - 90, 540), (x, 230 + rnd.randint(-40, 90)), (x + 90, 540)],
                     fill=rnd.choice(((84, 116, 98), (72, 102, 90), (98, 130, 102))))
    draw.rectangle((0, 530, 1920, 1080), fill=(126, 146, 92))
    draw.polygon([(1240, 420), (1480, 270), (1740, 420)], fill=(92, 72, 62))
    draw.rectangle((1280, 420, 1700, 700), fill=(140, 104, 74))
    for y in range(450, 700, 42):
        draw.line([(1280, y), (1700, y)], fill=(108, 78, 58), width=7)
    window(draw, (1360, 490, 1460, 590), (222, 206, 150), (232, 226, 210))
    draw.rectangle((1550, 500, 1640, 700), fill=(86, 58, 46))
    for row in range(3):
        for i in range(8):
            x, y = 90 + i * 150 + row * 50, 640 + row * 110
            h = 180 + row * 60
            if 640 < x < 1240 and row == 2:
                continue
            draw.line([(x, y), (x, y - h)], fill=(236, 234, 226), width=10 + row * 3)
            for k in range(3):
                draw.line([(x - 6, y - h * (0.25 + k * 0.2)), (x + 6, y - h * (0.27 + k * 0.2))], fill=(50, 46, 52), width=6)
            for _ in range(6):
                a, b = x + rnd.randint(-36, 36), y - h + rnd.randint(-30, 50)
                draw.ellipse((a - 26, b - 20, a + 26, b + 20), fill=rnd.choice(((130, 172, 84), (152, 190, 100))))
    draw.polygon([(700, 800), (1180, 800), (1250, 880), (640, 880)], fill=(142, 100, 68))
    for x in (690, 1180):
        draw.rectangle((x, 880, x + 24, 1040), fill=(96, 66, 52))
    draw.polygon([(780, 806), (1060, 806), (1084, 866), (752, 866)], fill=(226, 216, 184))
    draw.polygon([(800, 814), (900, 814), (880, 856), (784, 850)], fill=(98, 138, 86))
    draw.ellipse((950, 820, 1030, 856), fill=(180, 170, 110))
    draw.rectangle((1110, 760, 1136, 836), fill=(156, 60, 56))
    return glow(image, (900, 260), 620, (70, 64, 36), 0.5)


def country_station(rnd: random.Random) -> Image.Image:
    """
    Маленькая станция вечером: платформа, скамья, часы и рельсы в обе стороны
    """
    image = gradient((74, 78, 116), (222, 158, 118))
    draw = ImageDraw.Draw(image)
    draw.rectangle((0, 560, 1920, 1080), fill=(88, 88, 82))
    for i in range(24):
        x = i * 88 + rnd.randint(-20, 20)
        draw.ellipse((x - 70, 480, x + 70, 620), fill=rnd.choice(((58, 66, 76), (68, 76, 82))))
    draw.polygon([(180, 300), (900, 300), (980, 390), (100, 390)], fill=(96, 56, 50))
    draw.rectangle((180, 390, 900, 720), fill=(186, 152, 104))
    for x in (250, 700):
        window(draw, (x, 450, x + 120, 610), (246, 210, 132), (112, 78, 58))
    draw.rectangle((470, 440, 610, 720), fill=(104, 66, 52))
    draw.rectangle((1030, 330, 1050, 730), fill=(70, 58, 62))
    draw.ellipse((976, 240, 1104, 368), fill=(232, 226, 206))
    draw.line([(1040, 304), (1040, 258)], fill=(40, 34, 42), width=8)
    draw.line([(1040, 304), (1072, 320)], fill=(40, 34, 42), width=8)
    draw.polygon([(0, 720), (1920, 720), (1920, 830), (0, 830)], fill=(154, 134, 118))
    draw.rectangle((0, 830, 1920, 862), fill=(104, 88, 84))
    draw.rectangle((1240, 620, 1660, 652), fill=(120, 80, 58))
    draw.rectangle((1240, 690, 1660, 712), fill=(132, 90, 64))
    for x in (1266, 1620):
        draw.rectangle((x, 620, x + 18, 770), fill=(66, 48, 46))
    draw.rectangle((1490, 640, 1590, 692), fill=(96, 62, 46))
    draw.rectangle((1526, 626, 1556, 642), fill=(60, 42, 40))
    for x in range(-40, 1960, 90):
        draw.polygon([(x, 900), (x + 44, 900), (x + 30, 1040), (x - 24, 1040)], fill=(74, 56, 52))
    for y in (920, 1000):
        draw.rectangle((0, y, 1920, y + 13), fill=(178, 176, 184))
    image = glow(image, (1700, 480), 420, (150, 80, 40), 0.6)
    return glow(image, (540, 540), 320, (90, 60, 20), 0.5)


def sisters_parlour(rnd: random.Random) -> Image.Image:
    """
    Гостиная Прозоровых: белые колонны, рояль, большой стол и лишняя зелень на окнах
    """
    image = gradient((186, 192, 198), (160, 156, 158))
    draw = ImageDraw.Draw(image)
    for x in (120, 1480):
        window(draw, (x, 130, x + 300, 560), (214, 226, 226), (236, 234, 228))
        for i in range(5):
            a = x + 30 + i * 60
            draw.rectangle((a - 20, 540, a + 20, 580), fill=(168, 90, 62))
            for _ in range(5):
                b, c = a + rnd.randint(-26, 26), 510 + rnd.randint(-36, 24)
                draw.ellipse((b - 17, c - 17, b + 17, c + 17),
                             fill=rnd.choice(((226, 140, 164), (106, 146, 92), (236, 186, 196))))
    boards(draw, 700, (146, 110, 80))
    for x in (520, 760, 1160, 1400):
        draw.rectangle((x - 34, 60, x + 34, 720), fill=(232, 230, 224))
        draw.rectangle((x + 10, 60, x + 34, 720), fill=(204, 202, 202))
        draw.rectangle((x - 52, 30, x + 52, 66), fill=(242, 240, 234))
        draw.rectangle((x - 48, 706, x + 48, 740), fill=(242, 240, 234))
    # Место, где висели часы, светлее обоев
    draw.ellipse((886, 180, 1034, 328), fill=(210, 214, 216))
    draw.polygon([(590, 560), (700, 540), (712, 700), (590, 700)], fill=(40, 34, 42))
    draw.polygon([(610, 800), (1310, 800), (1440, 910), (480, 910)], fill=(236, 230, 220))
    draw.polygon([(480, 910), (1440, 910), (1420, 970), (500, 970)], fill=(200, 192, 188))
    for x in (640, 800, 960, 1120, 1280):
        draw.ellipse((x - 46, 838, x + 46, 872), fill=(150, 164, 186))
    draw.ellipse((924, 760, 996, 850), fill=(192, 150, 78))
    draw.line([(1330, 830), (1420, 800)], fill=(190, 194, 204), width=10)
    return glow(image, (960, 380), 620, (60, 54, 40), 0.5)


def nursery(rnd: random.Random) -> Image.Image:
    """
    Бывшая комната Ирины, теперь детская: кроватка под пологом, пелёнки и чужие обои
    """
    image = gradient((216, 178, 184), (188, 150, 156))
    draw = ImageDraw.Draw(image)
    for x in range(40, 1920, 130):
        for y in range(50, 680, 120):
            draw.ellipse((x - 13, y - 13, x + 13, y + 13), fill=(232, 208, 208))
            draw.ellipse((x + 4, y + 2, x + 20, y + 18), fill=(140, 164, 120))
    window(draw, (170, 160, 450, 560), (206, 220, 226), (240, 232, 224))
    boards(draw, 700, (150, 112, 88))
    # Полог и кроватка
    draw.polygon([(960, 90), (700, 640), (1220, 640)], fill=(244, 236, 230))
    draw.polygon([(960, 90), (1040, 640), (1220, 640)], fill=(222, 210, 210))
    draw.rectangle((720, 610, 1200, 640), fill=(240, 234, 226))
    for x in range(730, 1200, 46):
        draw.rectangle((x, 640, x + 13, 780), fill=(240, 234, 226))
    draw.rectangle((720, 770, 1200, 804), fill=(226, 218, 212))
    draw.arc((740, 760, 1180, 880), 0, 180, fill=(200, 184, 178), width=18)
    draw.rectangle((746, 660, 1174, 760), fill=(232, 190, 196))
    draw.line([(1290, 260), (1880, 300)], fill=(130, 106, 96), width=7)
    for i in range(5):
        x, y = 1316 + i * 112, 264 + i * 8
        draw.polygon([(x, y), (x + 82, y + 6), (x + 86, y + 150), (x - 4, y + 140)], fill=(244, 240, 236))
    # Книжная полка Ирины загорожена комодом
    draw.rectangle((1430, 520, 1830, 800), fill=(168, 122, 88))
    for y in (590, 680):
        draw.rectangle((1450, y, 1810, y + 9), fill=(120, 84, 66))
    for i in range(6):
        draw.rectangle((1500 + i * 30, 474 - i % 3 * 10, 1524 + i * 30, 522),
                       fill=rnd.choice(((72, 84, 120), (116, 52, 58), (80, 98, 82))))
    return glow(image, (310, 350), 420, (60, 56, 46), 0.6)


def fir_avenue(rnd: random.Random) -> Image.Image:
    """
    Еловая аллея и старый клён, за ними река; на скамье кто-то забыл вилку
    """
    image = gradient((176, 186, 204), (220, 206, 184))
    draw = ImageDraw.Draw(image)
    draw.rectangle((0, 500, 1920, 580), fill=(142, 164, 184))
    draw.rectangle((0, 570, 1920, 1080), fill=(122, 116, 82))
    draw.polygon([(880, 570), (1040, 570), (1500, 1080), (420, 1080)], fill=(186, 164, 128))
    for step in range(5):
        k = 0.4 + step * 0.32
        for side in (-1, 1):
            x, y = 960 + side * (150 + step * 170), 600 + step * 74
            draw.rectangle((x - 12 * k, y - 60 * k, x + 12 * k, y + 20 * k), fill=(74, 54, 50))
            for tier in range(4):
                w, top = (150 - tier * 30) * k, y - (60 + tier * 100) * k
                draw.polygon([(x - w, top), (x, top - 170 * k), (x + w, top)],
                             fill=dim((58, 88, 78), 0.85 + tier * 0.12))
    # Клён, который Наташа хочет срубить
    draw.polygon([(1560, 860), (1620, 860), (1606, 420), (1576, 420)], fill=(96, 72, 62))
    for _ in range(26):
        x, y = 1590 + rnd.randint(-210, 210), 330 + rnd.randint(-190, 150)
        draw.ellipse((x - 54, y - 44, x + 54, y + 44),
                     fill=rnd.choice(((206, 130, 56), (222, 160, 70), (186, 92, 52))))
    draw.rectangle((180, 800, 620, 830), fill=(150, 108, 76))
    draw.rectangle((180, 730, 620, 756), fill=(136, 96, 70))
    for x in (210, 570):
        draw.rectangle((x, 730, x + 20, 920), fill=(80, 58, 50))
    draw.line([(390, 796), (470, 784)], fill=(220, 222, 230), width=8)
    return glow(image, (960, 440), 460, (80, 62, 34), 0.6)


def dacha_veranda(rnd: random.Random) -> Image.Image:
    """
    Дачная веранда на месте сада: самовар, гирлянда фонариков и ряды одинаковых дач
    """
    image = gradient((150, 190, 206), (222, 218, 184))
    draw = ImageDraw.Draw(image)
    draw.rectangle((0, 520, 1920, 760), fill=(136, 166, 100))
    for i in range(7):
        x = 60 + i * 280
        draw.polygon([(x - 20, 400), (x + 90, 320), (x + 200, 400)], fill=(170, 74, 62))
        draw.rectangle((x, 400, x + 180, 530), fill=rnd.choice(((224, 206, 158), (206, 216, 200), (228, 196, 172))))
        draw.rectangle((x + 60, 430, x + 110, 484), fill=(110, 130, 146))
    # Пни от сада стоят между дачами
    for x in (250, 540, 820, 1100, 1390, 1660):
        draw.rectangle((x - 30, 590, x + 30, 640), fill=(104, 78, 66))
        draw.ellipse((x - 32, 576, x + 32, 604), fill=(196, 164, 124))
    boards(draw, 740, (184, 152, 110))
    for x in (90, 660, 1240, 1810):
        draw.rectangle((x - 20, 0, x + 20, 780), fill=(236, 232, 218))
    draw.rectangle((0, 660, 1920, 684), fill=(236, 232, 218))
    for x in range(20, 1920, 56):
        draw.rectangle((x, 684, x + 13, 770), fill=(224, 218, 204))
    draw.rectangle((0, 0, 1920, 70), fill=(214, 204, 184))
    for i in range(15):
        x, y = 40 + i * 132, 110 + 34 * math.sin(i * 1.4)
        draw.ellipse((x - 25, y - 30, x + 25, y + 30), fill=((222, 92, 76), (238, 188, 84), (98, 156, 172))[i % 3])
    draw.ellipse((640, 820, 1280, 970), fill=(238, 232, 220))
    draw.ellipse((900, 730, 1010, 880), fill=(200, 150, 70))
    draw.rectangle((934, 700, 976, 736), fill=(170, 122, 56))
    for x in (740, 1090, 1180):
        draw.ellipse((x - 38, 866, x + 38, 894), fill=(170, 190, 206))
    return glow(image, (960, 300), 620, (54, 46, 26), 0.5)


def croquet_lawn(rnd: random.Random) -> Image.Image:
    """
    Крокетная площадка: воротца, шары и один след в траве, который никуда не сворачивает
    """
    image = gradient((186, 196, 204), (232, 206, 160))
    draw = ImageDraw.Draw(image)
    for i in range(18):
        x = i * 116
        draw.ellipse((x - 90, 400, x + 90, 560), fill=rnd.choice(((112, 142, 98), (98, 128, 92), (128, 154, 102))))
    draw.rectangle((0, 510, 1920, 1080), fill=(120, 156, 90))
    for i in range(9):
        draw.polygon([(i * 240 - 60, 510), (i * 240 + 40, 510), (i * 330 - 300, 1080), (i * 330 - 480, 1080)],
                     fill=(130, 166, 98))
    for x in (300, 1500):
        draw.polygon([(x - 30, 440), (x + 100, 350), (x + 230, 440)], fill=(170, 74, 62))
        draw.rectangle((x, 440, x + 200, 560), fill=(228, 208, 164))
    # Кто-то много лет ходит здесь одной дорогой
    draw.polygon([(930, 520), (980, 520), (1080, 1080), (830, 1080)], fill=(168, 158, 108))
    for x, y, k in ((640, 660, 0.7), (1240, 700, 0.8), (460, 860, 1.1), (1420, 900, 1.2), (960, 780, 0.9)):
        draw.arc((x - 50 * k, y - 80 * k, x + 50 * k, y + 60 * k), 180, 360, fill=(240, 238, 230), width=int(12 * k))
        for side in (-1, 1):
            draw.line([(x + side * 46 * k, y - 14 * k), (x + side * 46 * k, y + 50 * k)], fill=(240, 238, 230), width=int(12 * k))
    for x, y, color in ((700, 740, (196, 64, 58)), (1190, 830, (70, 96, 160)), (540, 960, (228, 186, 74))):
        draw.ellipse((x - 26, y - 26, x + 26, y + 26), fill=color)
    draw.line([(1330, 620), (1290, 860)], fill=(150, 106, 72), width=13)
    draw.rectangle((1240, 850, 1340, 890), fill=(170, 120, 78))
    return glow(image, (960, 460), 520, (90, 70, 30), 0.6)


def white_orchard(rnd: random.Random) -> Image.Image:
    """
    Вишнёвый сад, каким его помнит Фирс: весь белый, и дом в конце дорожки
    """
    image = gradient((126, 160, 190), (234, 224, 214))
    draw = ImageDraw.Draw(image)
    draw.rectangle((0, 580, 1920, 1080), fill=(150, 170, 128))
    draw.polygon([(900, 580), (1020, 580), (1300, 1080), (620, 1080)], fill=(214, 198, 168))
    draw.polygon([(800, 420), (960, 330), (1120, 420)], fill=(110, 92, 88))
    draw.rectangle((820, 420, 1100, 590), fill=(228, 220, 206))
    for x in (850, 1030):
        draw.rectangle((x, 460, x + 40, 520), fill=(98, 110, 128))
    draw.rectangle((935, 490, 985, 590), fill=(100, 74, 62))
    for step in range(5):
        k = 0.5 + step * 0.3
        for side in (-1, 1):
            x, y = 960 + side * (210 + step * 180), 610 + step * 80
            draw.polygon([(x - 13 * k, y), (x + 13 * k, y), (x + 5 * k, y - 210 * k), (x - 5 * k, y - 210 * k)], fill=(70, 56, 60))
            for _ in range(26):
                a, b, r = x + rnd.gauss(0, 80) * k, y - 250 * k + rnd.gauss(0, 56) * k, rnd.randint(22, 44) * k
                draw.ellipse((a - r, b - r, a + r, b + r),
                             fill=rnd.choice(((248, 244, 242), (250, 230, 234), (226, 226, 234), (240, 236, 232))))
    for _ in range(90):
        x, y = rnd.randint(0, 1920), rnd.randint(600, 1070)
        draw.ellipse((x - 7, y - 4, x + 7, y + 4), fill=(248, 242, 242))
    return glow(image, (960, 480), 520, (70, 60, 50), 0.6)


def boarded_house(rnd: random.Random) -> Image.Image:
    """
    Запертый дом изнутри: ставни закрыты, мебель под чехлами, на диване никого
    """
    image = gradient((48, 48, 60), (36, 34, 44))
    draw = ImageDraw.Draw(image)
    for x in (230, 1390):
        draw.rectangle((x, 130, x + 300, 600), fill=(84, 66, 58))
        for i in range(8):
            draw.rectangle((x + 14, 146 + i * 56, x + 286, 192 + i * 56), fill=(66, 52, 50))
        draw.rectangle((x + 144, 146, x + 154, 590), fill=(250, 230, 176))
    boards(draw, 700, (66, 54, 54))
    draw.rectangle((840, 180, 1080, 700), fill=(78, 58, 52))
    draw.rectangle((862, 202, 1058, 700), fill=(104, 78, 64))
    draw.polygon([(800, 320), (1120, 280), (1124, 326), (804, 366)], fill=(138, 108, 80))
    draw.polygon([(800, 520), (1120, 560), (1116, 606), (796, 566)], fill=(130, 100, 76))
    sheet = (168, 164, 172)
    draw.polygon([(120, 900), (150, 690), (260, 620), (520, 640), (620, 700), (640, 900)], fill=sheet)
    draw.polygon([(260, 620), (300, 900), (420, 900), (400, 630)], fill=dim(sheet, 0.8))
    draw.polygon([(1500, 900), (1540, 640), (1700, 600), (1800, 660), (1830, 900)], fill=dim(sheet, 0.9))
    # Диван Фирса и плед
    draw.rectangle((760, 760, 1330, 860), fill=(98, 62, 56))
    draw.rectangle((730, 820, 1360, 930), fill=(112, 72, 62))
    draw.polygon([(900, 800), (1180, 790), (1210, 910), (880, 916)], fill=(86, 100, 92))
    for x in (756, 1310):
        draw.rectangle((x, 930, x + 24, 976), fill=(48, 36, 38))
    for x in (380, 1540):
        draw.polygon([(x - 8, 600), (x + 8, 600), (x + 260, 1040), (x + 150, 1040)], fill=(92, 84, 80))
    image = glow(image, (380, 370), 230, (130, 108, 58), 0.7)
    return glow(image, (1540, 370), 230, (130, 108, 58), 0.7)


def paper_house(draw: ImageDraw.ImageDraw, points, color) -> None:
    """
    Дом из бумаги: ровная заливка и белый обрез по краю
    """
    draw.polygon(points, fill=color)
    draw.line([*points, points[0]], fill=(250, 248, 242), width=12, joint="curve")


def table(draw: ImageDraw.ImageDraw, x0: int, y: int, x1: int, cloth) -> None:
    """
    Стол под скатертью, видно спереди
    """
    draw.polygon([(x0 + 50, y), (x1 - 50, y), (x1, y + 56), (x0, y + 56)], fill=dim(cloth, 1.12))
    draw.polygon([(x0, y + 56), (x1, y + 56), (x1 - 20, y + 210), (x0 + 20, y + 210)], fill=dim(cloth, 0.8))
    for x in range(x0 + 60, x1 - 40, 130):
        draw.line([(x, y + 60), (x - 14, y + 206)], fill=dim(cloth, 0.62), width=9)


def glass(draw: ImageDraw.ImageDraw, x: float, y: float, wine=(150, 34, 50)) -> None:
    """
    Бокал с вином, ножка в точке (x, y)
    """
    draw.line([(x, y), (x, y - 40)], fill=(216, 210, 200), width=6)
    draw.polygon([(x - 20, y - 84), (x + 20, y - 84), (x + 10, y - 38), (x - 10, y - 38)], fill=wine)
    draw.line([(x - 14, y), (x + 14, y)], fill=(216, 210, 200), width=6)


def tree(draw: ImageDraw.ImageDraw, x: float, y: float, h: float, bark, leaves, rnd: random.Random) -> None:
    """
    Дерево: ствол в точке (x, y), высота h, листва из одного или нескольких цветов
    """
    draw.polygon([(x - h * 0.06, y), (x + h * 0.06, y), (x + h * 0.025, y - h * 0.65), (x - h * 0.025, y - h * 0.65)],
                 fill=bark)
    for _ in range(24):
        a, b, r = x + rnd.gauss(0, h * 0.17), y - h * 0.72 + rnd.gauss(0, h * 0.12), h * rnd.uniform(0.06, 0.12)
        draw.ellipse((a - r, b - r, a + r, b + r), fill=rnd.choice(leaves))


def pine(draw: ImageDraw.ImageDraw, x: float, y: float, h: float) -> None:
    """
    Сосна: голый ствол и тёмная шапка наверху
    """
    draw.polygon([(x - h * 0.03, y), (x + h * 0.03, y), (x + h * 0.015, y - h), (x - h * 0.015, y - h)], fill=(120, 78, 58))
    for i in range(4):
        w, top = h * (0.26 - i * 0.045), y - h * (0.58 + i * 0.13)
        draw.ellipse((x - w, top - h * 0.09, x + w, top + h * 0.05), fill=dim((52, 82, 74), 0.85 + i * 0.12))


def writing_desk(rnd: random.Random) -> Image.Image:
    """
    Стол у окна, лист без помарок и лазурная набережная за стеклом
    """
    image = gradient((92, 112, 146), (56, 58, 84))
    draw = ImageDraw.Draw(image)
    window(draw, (590, 110, 1330, 640), (142, 196, 226), (226, 218, 198))
    draw.rectangle((590, 470, 1330, 640), fill=(74, 140, 188))
    for i, color in enumerate(((236, 206, 150), (226, 168, 140), (206, 216, 196), (240, 224, 176))):
        paper_house(draw, [(620 + i * 180, 490), (620 + i * 180, 330 - i % 2 * 40), (700 + i * 180, 280 - i % 2 * 40),
                           (770 + i * 180, 330 - i % 2 * 40), (770 + i * 180, 490)], color)
    draw.rectangle((952, 110, 968, 640), fill=(226, 218, 198))
    for x in (-1, 1):
        draw.polygon([(960 + x * 390, 60), (960 + x * 560, 60), (960 + x * 520, 760), (960 + x * 430, 700)], fill=(62, 90, 142))
    draw.polygon([(260, 760), (1660, 760), (1860, 1080), (60, 1080)], fill=(126, 84, 58))
    draw.polygon([(800, 790), (1120, 790), (1190, 1000), (740, 1000)], fill=(248, 244, 232))
    for i in range(6):
        draw.line([(810 - i * 8, 820 + i * 26), (1080 + i * 8, 820 + i * 26)], fill=(90, 92, 120), width=5)
    draw.ellipse((1290, 780, 1370, 850), fill=(36, 36, 56))
    draw.polygon([(1326, 800), (1440, 560), (1480, 600), (1350, 800)], fill=(240, 236, 226))
    return glow(image, (960, 380), 560, (70, 70, 50), 0.7)


def paper_embankment(rnd: random.Random) -> Image.Image:
    """
    Хаб Пушкина: четыре фасада из бумаги, лазурная вода, а посередине обрез листа
    """
    image = gradient((118, 184, 226), (222, 236, 240))
    draw = ImageDraw.Draw(image)
    for x, y, w in ((180, 90, 260), (780, 60, 330), (1380, 110, 280)):
        for k in range(4):
            draw.ellipse((x + k * w * 0.2, y - (k % 2) * 34, x + k * w * 0.2 + w * 0.42, y + 76), fill=(250, 250, 248))
    sea(draw, rnd, 500, 800, (74, 150, 200))
    # Дальше листа ничего не написано
    draw.polygon([(800, 0), (1120, 0), (1090, 800), (850, 800)], fill=(252, 251, 247))
    for y in range(40, 780, 46):
        draw.line([(826 + y * 0.05, y), (1094 - y * 0.04, y)], fill=(234, 232, 226), width=4)
    # Трактир с яркой вывеской
    paper_house(draw, [(40, 770), (40, 330), (210, 230), (380, 330), (380, 770)], (232, 172, 112))
    paper_house(draw, [(92, 372), (328, 372), (328, 440), (92, 440)], (178, 52, 50))
    draw.ellipse((180, 380, 240, 434), fill=GOLD)
    for x in (92, 266):
        window(draw, (x, 490, x + 62, 580), (250, 220, 140), (120, 70, 50))
    # Дом в снегу, горит одно окно
    paper_house(draw, [(440, 740), (440, 460), (590, 330), (740, 460), (740, 740)], (128, 104, 104))
    draw.polygon([(410, 478), (590, 310), (770, 478), (740, 490), (590, 360), (440, 490)], fill=(248, 250, 252))
    window(draw, (480, 520, 540, 600), (58, 62, 86), (86, 66, 66))
    window(draw, (640, 520, 700, 600), (255, 206, 104), (86, 66, 66))
    draw.ellipse((400, 712, 790, 800), fill=(240, 244, 250))
    # Усадьба с колоннами
    paper_house(draw, [(1160, 740), (1160, 420), (1330, 300), (1500, 420), (1500, 740)], (240, 222, 164))
    for x in range(1190, 1490, 72):
        paper_house(draw, [(x, 740), (x, 440), (x + 34, 440), (x + 34, 740)], (250, 248, 240))
    # Дуб на бумажном холме
    paper_house(draw, [(1530, 800), (1570, 690), (1720, 630), (1880, 690), (1960, 800)], (132, 176, 112))
    tree(draw, 1730, 690, 480, (104, 76, 58), ((72, 128, 78), (96, 152, 88), (56, 108, 74)), rnd)
    for i in range(7):
        draw.ellipse((1660 + i * 22, 566 + (i % 2) * 8, 1688 + i * 22, 586 + (i % 2) * 8), outline=GOLD, width=6)
    draw.rectangle((0, 770, 1920, 1080), fill=(224, 214, 192))
    for i in range(-8, 18):
        draw.line([(960 + (i - 5) * 150, 776), (960 + (i - 5) * 360, 1080)], fill=(204, 192, 168), width=6)
    draw.line([(0, 772), (1920, 772)], fill=(252, 250, 244), width=14)
    return glow(image, (960, 300), 700, (40, 40, 30), 0.5)


def baron_vault(rnd: random.Random) -> Image.Image:
    """
    Подвал Барона: шесть сундуков, перед каждым свеча
    """
    image = gradient((26, 22, 32), (58, 42, 38))
    draw = ImageDraw.Draw(image)
    for x in (120, 700, 1280):
        draw.pieslice((x, 60, x + 540, 860), 180, 360, fill=(74, 60, 62))
        draw.pieslice((x + 46, 116, x + 494, 860), 180, 360, fill=(36, 28, 38))
    boards(draw, 700, (70, 56, 54))
    lights = []
    for i in range(6):
        x, y = 150 + i * 290, 720 + abs(i - 2.5) * 22
        draw.rectangle((x, y - 100, x + 210, y + 40), fill=(108, 72, 46))
        draw.polygon([(x - 8, y - 96), (x + 30, y - 162), (x + 180, y - 162), (x + 218, y - 96)], fill=(136, 92, 56))
        for k in (20, 95, 170):
            draw.rectangle((x + k, y - 160, x + k + 18, y + 40), fill=(44, 36, 42))
        draw.rectangle((x + 92, y - 90, x + 122, y - 56), fill=GOLD)
        draw.rectangle((x + 96, y + 50, x + 114, y + 116), fill=(230, 220, 196))
        flame(draw, x + 105, y + 52, 44)
        lights.append((x + 105, y))
    for place in lights:
        image = glow(image, place, 190, (130, 86, 34), 0.62)
    return image


def mozart_tavern(rnd: random.Random) -> Image.Image:
    """
    Комната в трактире: накрытый стол, клавикорды, снег с дождём за окном
    """
    image = gradient((86, 54, 50), (122, 82, 62))
    draw = ImageDraw.Draw(image)
    for x in range(0, 1920, 120):
        draw.line([(x, 0), (x, 700)], fill=(100, 64, 56), width=12)
    window(draw, (200, 170, 480, 520), (58, 74, 104), (72, 46, 40))
    draw.rectangle((1480, 240, 1720, 740), fill=(152, 142, 132))
    draw.pieslice((1530, 480, 1670, 760), 180, 360, fill=(40, 24, 26))
    flame(draw, 1600, 640, 100)
    boards(draw, 700, (106, 72, 54))
    draw.rectangle((560, 470, 900, 540), fill=(64, 38, 34))
    draw.rectangle((560, 540, 900, 566), fill=(240, 236, 224))
    for x in range(576, 900, 26):
        draw.line([(x, 540), (x, 556)], fill=(30, 24, 28), width=9)
    for x in (590, 850):
        draw.rectangle((x, 566, x + 24, 740), fill=(64, 38, 34))
    draw.polygon([(640, 470), (660, 370), (820, 370), (830, 470)], fill=(236, 228, 206))
    table(draw, 860, 700, 1440, (224, 212, 196))
    glass(draw, 1010, 724)
    glass(draw, 1270, 724)
    draw.rectangle((1130, 620, 1166, 724), fill=(44, 70, 54))
    image = glow(image, (1600, 580), 420, (150, 80, 24), 0.7)
    return glow(image, (1140, 520), 340, (110, 84, 40), 0.5)


def plague_feast(rnd: random.Random) -> Image.Image:
    """
    Стол посреди чумной улицы, окна заколочены, вдали телега
    """
    image = gradient((58, 44, 66), (124, 72, 64))
    draw = ImageDraw.Draw(image)
    for i, x in enumerate((-40, 260, 1240, 1560)):
        top = 180 + (i % 2) * 80
        draw.rectangle((x, top, x + 380, 760), fill=(74 + i * 6, 58, 70))
        draw.polygon([(x - 20, top), (x + 190, top - 130), (x + 400, top)], fill=(48, 36, 50))
        for k in (70, 230):
            draw.rectangle((x + k, top + 130, x + k + 90, top + 260), fill=(30, 26, 40))
            draw.line([(x + k - 16, top + 150), (x + k + 106, top + 240)], fill=(128, 98, 74), width=22)
            draw.line([(x + k - 16, top + 240), (x + k + 106, top + 150)], fill=(112, 84, 66), width=22)
    draw.polygon([(700, 600), (1200, 600), (1920, 1080), (0, 1080)], fill=(104, 88, 90))
    draw.rectangle((0, 760, 1920, 1080), fill=(96, 80, 84))
    draw.rectangle((880, 520, 1080, 586), fill=(66, 48, 44))
    for x in (912, 1044):
        draw.ellipse((x - 34, 560, x + 34, 628), outline=(44, 32, 36), width=11)
    draw.polygon([(890, 524), (940, 480), (1040, 486), (1074, 524)], fill=(170, 164, 160))
    table(draw, 300, 760, 1620, (232, 222, 212))
    for x in range(410, 1560, 145):
        glass(draw, x, 786)
    draw.rectangle((914, 640, 1006, 764), fill=(130, 36, 44))
    for x in (520, 1390):
        draw.rectangle((x - 7, 700, x + 7, 772), fill=(236, 226, 204))
        flame(draw, x, 704, 44)
        image = glow(image, (x, 700), 300, (150, 90, 34), 0.62)
        draw = ImageDraw.Draw(image)
    return image


def warm_room(draw: ImageDraw.ImageDraw, wall) -> None:
    """
    Комната Гринёвых: печь, сундук и рамка на стене
    """
    for y in range(40, 700, 66):
        draw.line([(0, y), (1920, y)], fill=dim(wall, 0.82), width=10)
    boards(draw, 720, (132, 94, 66))
    draw.rectangle((60, 260, 380, 780), fill=(226, 218, 206))
    draw.pieslice((130, 520, 310, 860), 180, 360, fill=(48, 28, 28))
    flame(draw, 220, 730, 110)
    draw.rectangle((880, 190, 1100, 350), fill=GOLD)
    draw.rectangle((900, 208, 1080, 332), fill=(244, 238, 222))
    for y in range(230, 320, 22):
        draw.line([(920, y), (1060, y)], fill=(110, 104, 120), width=5)
    draw.rectangle((800, 690, 1160, 830), fill=(112, 70, 46))
    draw.polygon([(790, 696), (830, 630), (1130, 630), (1170, 696)], fill=(140, 90, 56))
    for x in (830, 970, 1110):
        draw.rectangle((x, 632, x + 18, 830), fill=(60, 44, 44))


def happy_house(rnd: random.Random) -> Image.Image:
    """
    Счастливый дом: печь, свечи, снег за окном
    """
    image = gradient((132, 92, 64), (166, 120, 80))
    draw = ImageDraw.Draw(image)
    warm_room(draw, (142, 100, 70))
    window(draw, (1330, 210, 1610, 520), (92, 116, 160), (110, 76, 54))
    for _ in range(40):
        x, y = rnd.randint(1340, 1600), rnd.randint(220, 510)
        draw.ellipse((x - 6, y - 6, x + 6, y + 6), fill=(236, 240, 248))
    table(draw, 1240, 680, 1760, (236, 226, 206))
    draw.ellipse((1440, 640, 1580, 700), fill=(206, 140, 72))
    image = glow(image, (220, 640), 460, (150, 84, 26), 0.7)
    return glow(image, (1500, 620), 300, (100, 80, 40), 0.5)


def happy_fortress(rnd: random.Random) -> Image.Image:
    """
    Та же комната, но у стены вырос частокол, а под крыльцом что-то накрыто рогожей
    """
    image = gradient((78, 78, 110), (150, 116, 96))
    draw = ImageDraw.Draw(image)
    warm_room(draw, (112, 90, 82))
    draw.rectangle((1220, 120, 1920, 760), fill=(116, 132, 166))
    for x in range(1220, 1920, 62):
        draw.polygon([(x, 700), (x, 330), (x + 27, 280), (x + 54, 330), (x + 54, 700)], fill=(92, 70, 60))
    draw.rectangle((1220, 690, 1920, 800), fill=(214, 222, 234))
    draw.polygon([(1400, 430), (1600, 330), (1800, 430)], fill=(72, 54, 52))
    draw.rectangle((1430, 430, 1770, 640), fill=(120, 92, 72))
    draw.rectangle((1550, 480, 1650, 640), fill=(48, 36, 42))
    for i in range(3):
        draw.rectangle((1470 - i * 24, 640 + i * 24, 1730 + i * 24, 664 + i * 24), fill=dim((140, 108, 84), 1 - i * 0.1))
    draw.polygon(curve([(1290, 780), (1330, 726), (1440, 716), (1540, 744), (1580, 790), (1430, 806)]), fill=(150, 134, 96))
    return glow(image, (220, 640), 430, (150, 84, 26), 0.6)


def maiden_room(rnd: random.Random) -> Image.Image:
    """
    Светлица, где держали Машу: солома, кувшин, дверь сорвана с петель
    """
    image = gradient((62, 56, 74), (112, 90, 82))
    draw = ImageDraw.Draw(image)
    for y in range(20, 740, 74):
        draw.rectangle((0, y, 1920, y + 64), fill=dim((104, 82, 70), rnd.uniform(0.85, 1.1)))
    boards(draw, 740, (96, 74, 64))
    draw.rectangle((820, 200, 1120, 760), fill=(196, 208, 230))
    draw.rectangle((820, 660, 1120, 760), fill=(236, 240, 246))
    for box in ((790, 180, 826, 760), (1114, 180, 1150, 760), (790, 164, 1150, 206)):
        draw.rectangle(box, fill=(66, 48, 46))
    draw.polygon([(730, 860), (1150, 800), (1310, 920), (860, 1010)], fill=(120, 84, 60))
    draw.line([(790, 880), (1220, 852)], fill=(76, 54, 46), width=14)
    window(draw, (270, 230, 410, 350), (120, 142, 178), (58, 44, 46))
    for _ in range(90):
        x, y = rnd.gauss(330, 130), rnd.gauss(850, 34)
        draw.line([(x, y), (x + rnd.randint(-70, 70), y + rnd.randint(-16, 16))], fill=(206, 176, 100), width=7)
    draw.ellipse((520, 720, 600, 830), fill=(150, 96, 70))
    draw.rectangle((540, 690, 580, 740), fill=(150, 96, 70))
    draw.ellipse((620, 790, 720, 830), fill=(116, 78, 54))
    return glow(image, (970, 450), 440, (80, 88, 110), 0.7)


def tatyana_room(rnd: random.Random) -> Image.Image:
    """
    Комната Татьяны: две двери, за одной шпоры, за другой чистая страница
    """
    image = gradient((96, 48, 66), (136, 80, 84))
    draw = ImageDraw.Draw(image)
    for x in range(30, 1920, 110):
        for y in range(40, 680, 110):
            draw.polygon([(x, y - 20), (x + 14, y), (x, y + 20), (x - 14, y)], fill=(122, 66, 80))
    boards(draw, 720, (112, 74, 60))
    for x, inside in ((150, (52, 34, 44)), (1470, (252, 250, 246))):
        draw.rectangle((x - 26, 190, x + 326, 760), fill=(226, 208, 170))
        draw.rectangle((x, 216, x + 300, 760), fill=inside)
    draw.rectangle((150, 216, 390, 760), fill=(152, 104, 74))
    draw.ellipse((346, 480, 374, 508), fill=GOLD)
    window(draw, (800, 170, 1120, 540), (70, 84, 128), (214, 196, 160))
    for x in (-1, 1):
        draw.polygon([(960 + x * 170, 130), (960 + x * 290, 130), (960 + x * 260, 700), (960 + x * 200, 640)], fill=(220, 206, 210))
    table(draw, 640, 720, 1280, (120, 78, 58))
    draw.polygon([(900, 720), (1010, 716), (1030, 752), (896, 756)], fill=(246, 236, 206))
    draw.polygon([(1080, 740), (1150, 620), (1174, 640), (1100, 744)], fill=(244, 240, 232))
    draw.rectangle((752, 640, 768, 740), fill=(236, 226, 204))
    flame(draw, 760, 644, 46)
    image = glow(image, (760, 610), 330, (140, 90, 36), 0.6)
    return glow(image, (1620, 480), 360, (90, 90, 100), 0.6)


def dream_hut(rnd: random.Random) -> Image.Image:
    """
    Избушка из сна: стол, свет из очага, на стенах рогатые тени
    """
    image = gradient((34, 36, 70), (86, 58, 66))
    draw = ImageDraw.Draw(image)
    for y in range(0, 720, 80):
        draw.rectangle((0, y, 1920, y + 70), fill=dim((78, 62, 76), rnd.uniform(0.8, 1.15)))
    dark = (30, 24, 44)
    for x, k in ((330, 1.0), (700, 0.8), (1240, 0.85), (1610, 1.1)):
        draw.ellipse((x - 90 * k, 330, x + 90 * k, 330 + 210 * k), fill=dark)
        draw.polygon([(x - 190 * k, 730), (x - 90 * k, 480), (x + 90 * k, 480), (x + 190 * k, 730)], fill=dark)
        for side in (-1, 1):
            draw.line([(x + side * 56 * k, 350), (x + side * 120 * k, 270), (x + side * 96 * k, 200)], fill=dark, width=24)
    for i in range(4):
        a = 0.5 + i * math.pi / 2
        draw.line([(960, 330), (960 + math.cos(a) * 230, 330 + math.sin(a) * 230)], fill=(44, 36, 58), width=44)
    boards(draw, 720, (76, 58, 62))
    draw.rectangle((0, 1000, 1920, 1080), fill=(196, 206, 228))
    table(draw, 480, 730, 1440, (150, 60, 58))
    for x in (610, 780, 1150, 1320):
        glass(draw, x, 756, (206, 150, 60))
    draw.polygon([(880, 756), (1060, 738), (1080, 750), (890, 770)], fill=(214, 220, 230))
    draw.rectangle((840, 744, 884, 768), fill=(66, 44, 40))
    return glow(image, (960, 660), 560, (150, 78, 40), 0.66)


def mill_field(rnd: random.Random) -> Image.Image:
    """
    Утро дуэли: снег, мельница, двое
    """
    image = gradient((150, 162, 196), (240, 206, 190))
    draw = ImageDraw.Draw(image)
    snow_ground(draw, 640, rnd)
    draw.polygon([(1330, 660), (1370, 330), (1530, 330), (1580, 660)], fill=(96, 74, 68))
    draw.polygon([(1346, 340), (1450, 230), (1554, 340)], fill=(66, 50, 54))
    for i in range(4):
        a = 0.5 + i * math.pi / 2
        dx, dy = math.cos(a), math.sin(a)
        draw.line([(1450, 350), (1450 + dx * 270, 350 + dy * 270)], fill=(74, 56, 56), width=16)
        draw.polygon([(1450 + dx * 60, 350 + dy * 60), (1450 + dx * 270, 350 + dy * 270),
                      (1450 + dx * 270 - dy * 58, 350 + dy * 270 + dx * 58),
                      (1450 + dx * 60 - dy * 58, 350 + dy * 60 + dx * 58)], fill=(176, 158, 144))
    for x in (90, 190, 330):
        tree(draw, x, 660, 330, (84, 68, 76), ((150, 152, 176), (176, 178, 198)), rnd)
    person(draw, 640, 780, 190, (38, 42, 60))
    person(draw, 1120, 780, 180, (70, 92, 134))
    for x in (720, 1040):
        draw.polygon([(x - 70, 850), (x + 70, 846), (x + 30, 880), (x - 40, 882)], fill=(56, 46, 60))
    return glow(image, (960, 560), 460, (70, 44, 30), 0.6)


def lensky_grave(rnd: random.Random) -> Image.Image:
    """
    Две сосны, ручей, камень и заросшая тропа
    """
    image = gradient((138, 164, 178), (222, 204, 160))
    draw = ImageDraw.Draw(image)
    draw.polygon([(0, 560), (500, 500), (1200, 540), (1920, 490), (1920, 1080), (0, 1080)], fill=(116, 134, 90))
    draw.polygon(curve([(1920, 660), (1500, 700), (1280, 790), (1180, 920), (1120, 1080), (1420, 1080), (1480, 900),
                        (1640, 790), (1920, 750)]), fill=(112, 158, 184))
    pine(draw, 760, 780, 700)
    pine(draw, 1090, 760, 650)
    draw.polygon([(840, 800), (850, 610), (900, 574), (970, 576), (1010, 616), (1014, 800)], fill=(168, 166, 170))
    for y in (650, 684, 718):
        draw.line([(876, y), (984, y)], fill=(108, 106, 116), width=7)
    for _ in range(170):
        x, y = rnd.randint(0, 1160), rnd.randint(780, 1070)
        h = rnd.randint(24, 70)
        draw.line([(x, y), (x + rnd.randint(-16, 16), y - h)], fill=rnd.choice(((92, 116, 70), (142, 156, 96), (168, 160, 104))), width=7)
    sitting(draw, 420, 800, 130, (140, 116, 92))
    return glow(image, (1200, 420), 560, (70, 56, 20), 0.6)


def happy_end(rnd: random.Random) -> Image.Image:
    """
    Счастливый конец: сад, самовар, четыре одинаковых стула
    """
    image = gradient((148, 208, 236), (250, 236, 200))
    draw = ImageDraw.Draw(image)
    draw.rectangle((0, 580, 1920, 1080), fill=(150, 196, 116))
    paper_house(draw, [(640, 590), (640, 330), (960, 190), (1280, 330), (1280, 590)], (250, 230, 176))
    for x in range(690, 1260, 104):
        paper_house(draw, [(x, 590), (x, 350), (x + 40, 350), (x + 40, 590)], (254, 252, 246))
    # Деревья одинаковые: их поставили, а не посадили
    for x in (160, 430, 1490, 1760):
        draw.rectangle((x - 16, 420, x + 16, 660), fill=(130, 96, 72))
        draw.ellipse((x - 120, 220, x + 120, 470), fill=(104, 172, 98))
        for k in range(8):
            a = k * math.tau / 8
            draw.ellipse((x + math.cos(a) * 80 - 14, 345 + math.sin(a) * 84 - 14, x + math.cos(a) * 80 + 14, 345 + math.sin(a) * 84 + 14),
                         fill=(240, 120, 124))
    for x in (520, 740, 1120, 1340):
        draw.rectangle((x, 620, x + 70, 800), fill=(250, 248, 240))
    table(draw, 560, 730, 1360, (252, 246, 236))
    draw.ellipse((900, 610, 1020, 740), fill=GOLD)
    draw.rectangle((930, 580, 990, 620), fill=GOLD)
    for x in (680, 800, 1110, 1230):
        draw.ellipse((x - 30, 730, x + 30, 758), fill=(236, 120, 130))
    return glow(image, (960, 300), 700, (50, 44, 20), 0.6)


def chernomor_garden(rnd: random.Random) -> Image.Image:
    """
    Вечная весна среди снегов: фонтан, мостик, накрытый стол
    """
    image = gradient((96, 130, 190), (246, 206, 206))
    draw = ImageDraw.Draw(image)
    for i, x in enumerate((-160, 260, 720, 1180, 1560)):
        top = 160 + (i % 2) * 90
        draw.polygon([(x, 560), (x + 300, top), (x + 600, 560)], fill=(168, 186, 218))
        draw.polygon([(x + 190, top + 146), (x + 300, top), (x + 410, top + 146), (x + 300, top + 110)], fill=(248, 250, 254))
    draw.rectangle((0, 540, 1920, 1080), fill=(112, 172, 104))
    draw.polygon(curve([(1920, 700), (1500, 740), (1300, 860), (1240, 1080), (1700, 1080), (1920, 920)]), fill=(48, 74, 110))
    draw.arc((1260, 690, 1800, 1010), 190, 350, fill=(236, 226, 206), width=40)
    for x in (1330, 1440, 1540, 1640, 1730):
        draw.line([(x, 650), (x, 750)], fill=(236, 226, 206), width=15)
    draw.line([(1300, 672), (1760, 672)], fill=(236, 226, 206), width=17)
    draw.ellipse((800, 640, 1120, 730), fill=(214, 218, 226))
    for i in range(9):
        a = (i - 4) * 0.22
        draw.line(curve([(960, 660), (960 + math.sin(a) * 100, 470), (960 + math.sin(a) * 230, 660)]), fill=(206, 234, 248), width=9)
    pink = ((250, 206, 220), (244, 170, 196), (255, 232, 236))
    for x, y in ((130, 720), (400, 650), (640, 610), (1240, 610), (1850, 640)):
        tree(draw, x, y, 420, (112, 80, 76), pink, rnd)
    table(draw, 190, 800, 700, (250, 240, 226))
    for x in range(270, 660, 78):
        draw.ellipse((x - 26, 780, x + 26, 826), fill=rnd.choice(((240, 160, 90), (214, 70, 80), (236, 206, 96))))
    for _ in range(80):
        x, y = rnd.randint(0, 1200), rnd.randint(900, 1070)
        draw.ellipse((x - 9, y - 7, x + 9, y + 7), fill=rnd.choice((*pink, (250, 230, 120))))
    return glow(image, (900, 520), 600, (70, 50, 30), 0.5)


def dadon_capital(rnd: random.Random) -> Image.Image:
    """
    Столица Дадона: пряничные терема и пустая спица
    """
    image = gradient((92, 146, 200), (250, 220, 160))
    draw = ImageDraw.Draw(image)
    colors = ((214, 96, 72), (236, 180, 84), (104, 158, 136), (204, 120, 150), (120, 128, 188))
    for i in range(9):
        x, top = -40 + i * 220, 430 + (i * 37) % 120
        color = colors[i % 5]
        draw.rectangle((x, top, x + 200, 760), fill=color)
        draw.polygon([(x - 20, top), (x + 100, top - 130), (x + 220, top)], fill=dim(color, 0.7))
        for k in (36, 120):
            window(draw, (x + k, top + 80, x + k + 44, top + 150), (252, 226, 150), (250, 244, 230))
    draw.rectangle((860, 330, 1060, 760), fill=(244, 236, 220))
    draw.polygon(curve([(840, 340), (870, 250), (940, 200), (960, 130), (980, 200), (1050, 250), (1080, 340)]), fill=GOLD)
    draw.line([(960, 150), (960, 14)], fill=(236, 206, 120), width=12)
    draw.rectangle((0, 750, 1920, 1080), fill=(210, 178, 130))
    for _ in range(60):
        x, y = rnd.randint(0, 1900), rnd.randint(770, 1060)
        draw.ellipse((x, y, x + 90, y + 26), fill=dim((210, 178, 130), rnd.uniform(0.85, 1.1)))
    for x, coat in ((330, (150, 60, 60)), (430, (60, 96, 130)), (1420, (90, 120, 80)), (1560, (150, 100, 60))):
        person(draw, x, 860, 170, coat)
    return glow(image, (960, 240), 460, (70, 56, 20), 0.6)


def silk_tent(rnd: random.Random) -> Image.Image:
    """
    Шёлковый шатёр в ущелье. Перед входом трава выше
    """
    image = gradient((78, 88, 132), (206, 160, 150))
    draw = ImageDraw.Draw(image)
    draw.polygon([(0, 0), (520, 0), (430, 330), (610, 700), (0, 860)], fill=(84, 74, 96))
    draw.polygon([(1920, 0), (1400, 0), (1500, 340), (1310, 700), (1920, 860)], fill=(74, 66, 90))
    draw.rectangle((0, 690, 1920, 1080), fill=(110, 124, 84))
    draw.polygon([(960, 170), (560, 460), (620, 780), (1300, 780), (1360, 460)], fill=(206, 70, 92))
    for i, x in enumerate(range(560, 1360, 100)):
        draw.polygon([(960, 170), (x, 460), (x + 50, 470)], fill=(240, 204, 120) if i % 2 else (230, 110, 120))
        draw.pieslice((x, 420, x + 100, 510), 0, 180, fill=(240, 204, 120))
    draw.polygon([(960, 430), (850, 780), (1070, 780)], fill=(56, 26, 48))
    draw.line([(960, 170), (960, 90)], fill=GOLD, width=11)
    for _ in range(210):
        x, y = rnd.gauss(960, 230), rnd.randint(820, 960)
        draw.line([(x, y), (x + rnd.randint(-20, 20), y - rnd.randint(60, 120))], fill=rnd.choice(((74, 104, 62), (134, 152, 84), (92, 122, 74))), width=9)
    return glow(image, (960, 560), 440, (120, 60, 40), 0.55)


def lukomorye(rnd: random.Random) -> Image.Image:
    """
    Дуб у моря, цепь в четыре ряда, из воды выходят витязи
    """
    image = gradient((30, 54, 104), (130, 150, 176))
    draw = ImageDraw.Draw(image)
    stars(draw, rnd, 380, 50)
    draw.ellipse((1480, 90, 1620, 230), fill=(248, 238, 204))
    sea(draw, rnd, 520, 800, (52, 98, 142))
    for i in range(9):
        x, y = 1180 + i * 72, 720 + (i % 3) * 16
        person(draw, x, y, 130, (150, 160, 176), (214, 196, 170))
        draw.polygon([(x - 18, y - 112), (x, y - 160), (x + 18, y - 112)], fill=(206, 180, 96))
    draw.polygon(curve([(0, 740), (500, 700), (1100, 780), (1920, 800), (1920, 1080), (0, 1080)]), fill=(204, 186, 146))
    draw.polygon(curve([(470, 900), (560, 700), (540, 420), (470, 250), (760, 250), (740, 440), (740, 700), (860, 900)]), fill=(92, 68, 58))
    draw.line([(600, 420), (380, 280)], fill=(92, 68, 58), width=46)
    draw.line([(700, 400), (930, 270)], fill=(92, 68, 58), width=46)
    for _ in range(90):
        x, y, r = rnd.gauss(650, 260), rnd.gauss(170, 80), rnd.randint(40, 84)
        draw.ellipse((x - r, y - r, x + r, y + r), fill=rnd.choice(((44, 88, 70), (62, 112, 80), (36, 74, 66))))
    for row in range(4):
        for i in range(8):
            x, y = 540 + i * 28, 560 + row * 74 + math.sin(i / 7 * math.pi) * 24
            draw.ellipse((x - 18, y - 12, x + 18, y + 12), outline=GOLD, width=9)
    return glow(image, (1550, 160), 420, (70, 70, 50), 0.6)


def peak(draw: ImageDraw.ImageDraw, x: float, top: float, w: float, foot: float, color, snow: float = 0.3) -> None:
    """
    Вершина: светлый склон слева, тёмный справа и снежная шапка
    """
    mid, h = x + w * 0.06, foot - top
    draw.polygon([(x - w, foot), (x - w * 0.42, top + h * 0.5), (x, top), (mid, foot)], fill=color)
    draw.polygon([(x, top), (x + w * 0.36, top + h * 0.42), (x + w, foot), (mid, foot)], fill=dim(color, 0.66))
    if snow:
        cap = h * snow
        draw.polygon([(x, top), (x - w * 0.8 * snow, top + cap), (x - w * 0.2 * snow, top + cap * 0.74),
                      (x + w * 0.1, top + cap * 1.1), (x + w * 0.3 * snow, top + cap * 0.7),
                      (x + w * 0.8 * snow, top + cap)], fill=(232, 236, 250))


def ridge(draw: ImageDraw.ImageDraw, rnd: random.Random, foot: int, color, top: int = 220, amount: int = 8) -> None:
    """
    Дальняя цепь гор во всю ширину
    """
    for i in range(amount):
        x = (i + rnd.uniform(0.1, 0.9)) * 1920 / amount
        peak(draw, x, rnd.randint(top, top + 150), rnd.randint(220, 380), foot, dim(color, rnd.uniform(0.86, 1.14)))


def slope(draw: ImageDraw.ImageDraw, rnd: random.Random, points, color, amount: int = 40) -> None:
    """
    Каменистая земля на переднем плане: заливка и редкие грани
    """
    draw.polygon([*points, (1920, 1080), (0, 1080)], fill=color)
    top = max(y for _, y in points)
    for _ in range(amount):
        x, y, w = rnd.randint(-40, 1900), rnd.randint(top + 10, 1070), rnd.randint(50, 150)
        draw.polygon([(x, y), (x + w, y - 14), (x + w * 0.8, y + 26), (x + 14, y + 34)], fill=dim(color, rnd.uniform(0.74, 1.26)))


def stone_wall(draw: ImageDraw.ImageDraw, rnd: random.Random, box, color) -> None:
    """
    Кладка из неровных камней
    """
    x0, y0, x1, y1 = box
    draw.rectangle(box, fill=dim(color, 0.7))
    for row, y in enumerate(range(y0, y1 - 8, 44)):
        x = x0 - (row % 2) * 40
        while x < x1 - 8:
            w = rnd.randint(62, 116)
            draw.rectangle((max(x0, x + 4), y + 4, min(x1, x + w - 4), min(y1, y + 38)), fill=dim(color, rnd.uniform(0.82, 1.2)))
            x += w


def hut_stone(draw: ImageDraw.ImageDraw, x: int, y: int, w: int, h: int, color, lit: bool = False) -> None:
    """
    Сакля: каменный ящик с плоской крышей, угол стоит в (x, y)
    """
    draw.rectangle((x, y - h, x + w, y), fill=color)
    draw.polygon([(x + w, y - h), (x + w * 1.24, y - h * 1.12), (x + w * 1.24, y - h * 0.12), (x + w, y)], fill=dim(color, 0.66))
    draw.polygon([(x - 16, y - h), (x + w * 0.2, y - h * 1.16), (x + w * 1.28, y - h * 1.16), (x + w + 10, y - h)], fill=dim(color, 1.3))
    draw.rectangle((x + w * 0.36, y - h * 0.66, x + w * 0.6, y), fill=(250, 196, 100) if lit else dim(color, 0.4))


def chapel(draw: ImageDraw.ImageDraw, x: int, y: int, h: int, color) -> None:
    """
    Горная церковь: куб, барабан и острый шатёр
    """
    draw.rectangle((x - h * 0.3, y - h * 0.46, x + h * 0.3, y), fill=color)
    draw.polygon([(x - h * 0.34, y - h * 0.46), (x, y - h * 0.62), (x + h * 0.34, y - h * 0.46)], fill=dim(color, 0.7))
    draw.rectangle((x - h * 0.12, y - h * 0.8, x + h * 0.12, y - h * 0.54), fill=dim(color, 1.1))
    draw.polygon([(x - h * 0.16, y - h * 0.8), (x, y - h * 1.06), (x + h * 0.16, y - h * 0.8)], fill=dim(color, 0.62))
    draw.line([(x, y - h * 1.06), (x, y - h * 1.18)], fill=GOLD, width=6)
    draw.rectangle((x - h * 0.07, y - h * 0.24, x + h * 0.07, y), fill=dim(color, 0.35))


def pass_night(rnd: random.Random) -> Image.Image:
    """
    Привал: луна, костёр, на снегу тень с двумя крыльями, левое сломано
    """
    image = gradient((20, 20, 52), (70, 72, 122))
    draw = ImageDraw.Draw(image)
    stars(draw, rnd, 420, 70)
    draw.ellipse((1330, 80, 1500, 250), fill=(240, 240, 226))
    ridge(draw, rnd, 640, (72, 76, 122), 240)
    draw.rectangle((0, 610, 1920, 1080), fill=(134, 144, 186))
    for _ in range(24):
        x, y, w = rnd.randint(-100, 1800), rnd.randint(620, 1050), rnd.randint(200, 460)
        draw.ellipse((x, y, x + w, y + w * 0.14), fill=rnd.choice(((158, 168, 206), (112, 122, 170), (176, 184, 216))))
    shade = (48, 48, 94)
    draw.polygon([(1250, 760), (1290, 760), (1080, 960), (960, 1000), (980, 940)], fill=shade)
    draw.polygon([(1180, 800), (1330, 900), (1560, 900), (1440, 940), (1600, 990), (1380, 990), (1420, 1050), (1100, 940)], fill=shade)
    draw.polygon([(1120, 860), (960, 800), (830, 850), (880, 870), (740, 960), (860, 940), (820, 1020), (1040, 920)], fill=shade)
    person(draw, 1270, 764, 210, (40, 38, 72))
    for x, coat in ((330, (86, 66, 72)), (500, (62, 76, 94)), (800, (96, 84, 76)), (930, (70, 62, 92))):
        sitting(draw, x, 800, 130, coat)
    flame(draw, 660, 800, 110)
    return glow(image, (660, 740), 300, (190, 96, 30), 0.9)


PASS_PLACES = (230, 610, 1200, 1580)
PASS_STONE = ((116, 112, 158), (104, 104, 150), (112, 104, 154), (90, 100, 146))


def mtsyri_place(draw: ImageDraw.ImageDraw) -> None:
    """
    Монастырь с угловой башней
    """
    draw.rectangle((160, 336, 300, 392), fill=(214, 200, 206))
    draw.rectangle((268, 284, 306, 392), fill=(190, 176, 190))
    draw.polygon([(260, 288), (287, 246), (314, 288)], fill=(112, 92, 128))
    chapel(draw, 208, 350, 110, (226, 214, 214))


def hero_place(draw: ImageDraw.ImageDraw) -> None:
    """
    Постоялый двор и коляска
    """
    draw.rectangle((540, 328, 670, 390), fill=(164, 122, 98))
    draw.polygon([(526, 330), (606, 284), (684, 330)], fill=(98, 74, 86))
    for x in (556, 594, 632):
        draw.rectangle((x, 344, x + 20, 368), fill=(252, 214, 130))
    draw.ellipse((688, 368, 714, 394), outline=(60, 48, 66), width=6)


def ruins_place(draw: ImageDraw.ImageDraw) -> None:
    """
    Развалины: зубцы и большая птица
    """
    draw.polygon([(1120, 392), (1126, 300), (1150, 320), (1170, 280), (1192, 330), (1216, 310), (1232, 344), (1262, 330), (1280, 392)],
                 fill=(158, 142, 164))
    draw.line([(1130, 214), (1164, 190), (1190, 206), (1216, 188), (1250, 216)], fill=(52, 44, 84), width=10)


def rock_place(draw: ImageDraw.ImageDraw) -> None:
    """
    Голый утёс и туман внизу
    """
    draw.polygon([(1520, 400), (1530, 300), (1580, 268), (1640, 300), (1646, 400)], fill=(126, 132, 168))
    for i in range(6):
        draw.ellipse((1440 + i * 60, 400 + i % 2 * 24, 1620 + i * 60, 450 + i % 2 * 24), fill=(206, 206, 230))


def pass_peaks(rnd: random.Random) -> Image.Image:
    """
    Хаб Лермонтова: четыре вершины с пропастями, на вершинах монастырь, двор, развалины и утёс
    """
    image = gradient((96, 116, 190), (232, 206, 222))
    draw = ImageDraw.Draw(image)
    ridge(draw, rnd, 640, (150, 156, 206), 130, 10)
    draw.rectangle((0, 560, 1920, 1080), fill=(86, 84, 134))
    for i, x in enumerate(PASS_PLACES):
        peak(draw, x, 336, 210, 620, PASS_STONE[i], 0)
        draw.polygon([(x - 104, 600), (x + 104, 600), (x + 50, 960), (x - 60, 960)], fill=(36, 34, 72))
    for place in (mtsyri_place, hero_place, ruins_place, rock_place):
        place(draw)
    # Уступы, между которыми висят мосты
    for x0, x1 in ((0, 126), (334, 506), (714, 1096), (1304, 1476), (1684, 1920)):
        draw.polygon([(x0, 596), (x1, 596), (x1 - (30 if x1 < 1920 else 0), 1080), (x0 + (30 if x0 else 0), 1080)], fill=(134, 130, 172))
        draw.polygon([(x0, 590), (x1, 590), (x1 - 12, 634), (x0 + 12, 626)], fill=(236, 238, 250))
        for _ in range(9):
            x, y = rnd.randint(x0 + 10, max(x0 + 12, x1 - 90)), rnd.randint(650, 1040)
            draw.polygon([(x, y), (x + 60, y - 16), (x + 74, y + 40), (x + 12, y + 56)], fill=dim((134, 130, 172), rnd.uniform(0.74, 1.2)))
    return glow(image, (960, 240), 620, (70, 46, 40), 0.7)


def acacias(draw: ImageDraw.ImageDraw) -> None:
    """
    Монастырь утонул в белых акациях
    """
    mtsyri_place(draw)
    for x, y in ((134, 392), (232, 408), (322, 396)):
        draw.line([(x, y + 44), (x + 4, y)], fill=(70, 54, 60), width=9)
        for i in range(7):
            cx, cy = x + math.cos(i * 0.9) * 26, y - 10 + math.sin(i * 0.9) * 18
            draw.ellipse((cx - 19, cy - 16, cx + 19, cy + 16), fill=((250, 246, 244), (222, 226, 236))[i % 2])


def storm_place(draw: ImageDraw.ImageDraw) -> None:
    """
    Утёса больше не видно: вершину опоясала туча
    """
    for i, (x, y, r) in enumerate(((1440, 334, 44), (1500, 306, 54), (1580, 296, 58), (1660, 306, 54), (1716, 334, 44), (1580, 344, 58))):
        draw.ellipse((x - r * 1.2, y - r * 0.8, x + r * 1.2, y + r * 0.8), fill=((40, 44, 82), (54, 60, 104), (34, 38, 72))[i % 3])


# Вершины перевала после тёмного исхода: что стоит на каждой
GROWN = {"peak_mtsyri": acacias, "peak_hero_of_our_time": hero_place, "peak_demon": ruins_place, "peak_poems": storm_place}


def grown_peak(name: str) -> Image.Image:
    """
    Выросшая вершина: та же гора и то же место на ней, но выше, острее и в снегу. Игра кладёт её поверх хаба
    """
    i = list(GROWN).index(name)
    image = Image.new("RGBA", SCENE, (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)
    x = PASS_PLACES[i]
    peak(draw, x, 130, 214, 600, dim(PASS_STONE[i], 1.08), 0.42)
    GROWN[name](draw)
    image = image.crop((x - 230, 100, x + 230, 604)).filter(ImageFilter.GaussianBlur(2))
    rng = np.random.default_rng(zlib.crc32(name.encode()))
    return mosaic(image, scatter(image.size, 0.16 + edges(image), 1000, rng), rng)


def monastery_garden(rnd: random.Random) -> Image.Image:
    """
    Сад: два куста белых акаций, между ними могила, вдали горы
    """
    image = gradient((120, 160, 220), (240, 226, 214))
    draw = ImageDraw.Draw(image)
    ridge(draw, rnd, 560, (146, 156, 200), 190)
    stone_wall(draw, rnd, (0, 520, 1920, 660), (172, 156, 150))
    draw.rectangle((0, 650, 1920, 1080), fill=(108, 140, 92))
    for _ in range(140):
        x, y = rnd.randint(0, 1900), rnd.randint(680, 1070)
        draw.line([(x, y), (x + rnd.randint(-10, 10), y - rnd.randint(16, 44))], fill=rnd.choice(((86, 118, 76), (146, 172, 108))), width=7)
    white = ((244, 242, 236), (226, 230, 222), (118, 158, 104), (250, 248, 240))
    tree(draw, 480, 860, 700, (96, 78, 70), white, rnd)
    tree(draw, 1430, 860, 700, (96, 78, 70), white, rnd)
    draw.polygon([(780, 820), (1130, 820), (1190, 940), (720, 940)], fill=(204, 200, 206))
    draw.polygon([(720, 940), (1190, 940), (1190, 976), (720, 976)], fill=(140, 134, 146))
    for _ in range(60):
        x, y = rnd.randint(600, 1320), rnd.randint(780, 1040)
        draw.ellipse((x - 9, y - 6, x + 9, y + 6), fill=(250, 248, 242))
    return glow(image, (960, 420), 560, (60, 50, 30), 0.6)


def storm_slope(rnd: random.Random) -> Image.Image:
    """
    Спуск в грозу: горящая сосна, двое с носилками
    """
    image = gradient((22, 24, 48), (74, 78, 112))
    draw = ImageDraw.Draw(image)
    for _ in range(24):
        x, y, w = rnd.randint(-200, 1800), rnd.randint(-40, 260), rnd.randint(300, 640)
        draw.ellipse((x, y, x + w, y + w * 0.24), fill=dim((50, 52, 84), rnd.uniform(0.7, 1.3)))
    ridge(draw, rnd, 640, (58, 62, 98), 330)
    slope(draw, rnd, [(0, 460), (600, 640), (1200, 790), (1920, 880)], (62, 66, 80), 50)
    draw.line([(1330, 0), (1280, 150), (1350, 190), (1270, 360), (1320, 380), (1290, 470)], fill=(232, 236, 255), width=14)
    pine(draw, 1290, 830, 440)
    flame(draw, 1290, 560, 150)
    for x, y in ((150, 560), (330, 610), (1660, 880)):
        pine(draw, x, y, 340)
    draw.polygon([(620, 670), (900, 740), (890, 762), (610, 692)], fill=(206, 200, 196))
    person(draw, 600, 720, 170, (44, 44, 78))
    person(draw, 910, 800, 160, (36, 34, 44))
    return glow(image, (1300, 440), 380, (190, 100, 40), 0.8)


def two_huts(rnd: random.Random) -> Image.Image:
    """
    Две сакли у скалы, над одной дым, внизу поток
    """
    image = gradient((146, 180, 214), (240, 218, 190))
    draw = ImageDraw.Draw(image)
    ridge(draw, rnd, 600, (142, 150, 190), 170)
    draw.polygon([(1180, 0), (1920, 0), (1920, 760), (1060, 700), (1120, 380)], fill=(124, 110, 122))
    for _ in range(28):
        x, y = rnd.randint(1160, 1840), rnd.randint(40, 620)
        draw.polygon([(x, y), (x + 100, y - 24), (x + 120, y + 60), (x + 20, y + 80)], fill=dim((124, 110, 122), rnd.uniform(0.76, 1.2)))
    slope(draw, rnd, [(0, 640), (700, 600), (1300, 640), (1920, 700)], (130, 140, 96), 24)
    hut_stone(draw, 760, 720, 260, 180, (180, 150, 126))
    hut_stone(draw, 1200, 760, 290, 200, (168, 140, 122), True)
    for i in range(8):
        draw.ellipse((1370 + i * 16 - i * 5, 460 - i * 52, 1420 + i * 24, 510 - i * 52), fill=(206, 204, 212))
    draw.polygon(curve([(0, 800), (500, 830), (980, 900), (1920, 860), (1920, 1040), (900, 1060), (0, 960)]), fill=(92, 150, 184))
    for _ in range(50):
        x, y = rnd.randint(0, 1840), rnd.randint(860, 1010)
        draw.line([(x, y), (x + rnd.randint(50, 130), y + 8)], fill=rnd.choice(((222, 236, 242), (126, 180, 206), (70, 120, 160))), width=8)
    return glow(image, (1330, 680), 260, (90, 60, 20), 0.6)


def moon_glade(rnd: random.Random) -> Image.Image:
    """
    Поляна ночью: луна прямо над ней, трава белая, вокруг чёрный лес
    """
    image = gradient((18, 24, 54), (58, 78, 110))
    draw = ImageDraw.Draw(image)
    stars(draw, rnd, 380, 50)
    draw.ellipse((860, 60, 1060, 260), fill=(242, 242, 224))
    for i in range(34):
        x, h = rnd.randint(-40, 1960), rnd.randint(420, 680)
        if 620 < x < 1300:
            h *= 0.55
        draw.polygon([(x - h * 0.17, 690), (x, 690 - h), (x + h * 0.17, 690)], fill=dim((28, 44, 62), rnd.uniform(0.7, 1.3)))
    draw.rectangle((0, 660, 1920, 1080), fill=(108, 134, 144))
    draw.ellipse((260, 690, 1660, 1040), fill=(160, 184, 186))
    for _ in range(260):
        x, y = rnd.randint(0, 1920), rnd.randint(690, 1070)
        draw.line([(x, y), (x + rnd.randint(-14, 14), y - rnd.randint(20, 54))],
                  fill=rnd.choice(((196, 214, 210), (126, 154, 160), (76, 102, 118))), width=6)
    draw.polygon([(210, 860), (520, 830), (540, 862), (230, 894)], fill=(214, 208, 200))
    sitting(draw, 170, 900, 140, (30, 28, 42))
    return glow(image, (960, 170), 520, (90, 100, 90), 0.7)


def mountain_road(rnd: random.Random) -> Image.Image:
    """
    Подъём: тропа по голому камню, внизу долина и крошечный монастырь
    """
    image = gradient((112, 150, 212), (238, 220, 206))
    draw = ImageDraw.Draw(image)
    ridge(draw, rnd, 700, (140, 150, 200), 120)
    draw.polygon([(0, 640), (700, 690), (1200, 660), (1200, 1080), (0, 1080)], fill=(122, 146, 122))
    chapel(draw, 260, 760, 70, (230, 220, 214))
    draw.line(curve([(280, 770), (420, 820), (380, 900), (640, 960), (820, 1080)]), fill=(196, 184, 160), width=12)
    draw.polygon([(1920, 180), (1500, 420), (1180, 640), (900, 1080), (1920, 1080)], fill=(138, 126, 138))
    for _ in range(30):
        x, y = rnd.randint(1180, 1860), rnd.randint(560, 1040)
        draw.polygon([(x, y), (x + 110, y - 24), (x + 120, y + 44), (x + 24, y + 60)], fill=dim((138, 126, 138), rnd.uniform(0.76, 1.22)))
    draw.line([(1000, 1080), (1260, 860), (1400, 700), (1700, 480), (1920, 360)], fill=(206, 192, 180), width=54)
    draw.polygon([(1290, 772), (1470, 640), (1480, 660), (1304, 796)], fill=(222, 216, 208))
    person(draw, 1500, 690, 130, (52, 52, 90))
    person(draw, 1270, 850, 124, (40, 38, 48))
    return glow(image, (700, 300), 560, (60, 50, 30), 0.5)


def home_village(rnd: random.Random) -> Image.Image:
    """
    Аул под горой: сакли лесенкой, дым, вечерний свет
    """
    image = gradient((120, 126, 190), (250, 196, 150))
    draw = ImageDraw.Draw(image)
    ridge(draw, rnd, 620, (138, 132, 180), 110)
    peak(draw, 1350, 60, 760, 760, (128, 116, 158), 0.24)
    slope(draw, rnd, [(0, 720), (800, 660), (1920, 600)], (146, 130, 106), 30)
    for i, (x, y) in enumerate(((1040, 560), (1330, 540), (1620, 520), (900, 690), (1220, 680), (1530, 670), (1060, 830), (1430, 820))):
        hut_stone(draw, x, y, 190, 120, dim((190, 156, 130), 0.86 + i * 0.03), i % 3 == 1)
    for x in (1120, 1690):
        for i in range(7):
            draw.ellipse((x + i * 12, 400 - i * 48, x + 46 + i * 20, 446 - i * 48), fill=(222, 204, 206))
    for x, coat in ((330, (60, 62, 84)), (430, (96, 70, 62)), (540, (72, 78, 74))):
        person(draw, x, 900, 190, coat)
    draw.polygon([(640, 930), (900, 912), (912, 946), (656, 964)], fill=(222, 214, 204))
    return glow(image, (900, 560), 560, (100, 60, 24), 0.7)


def fort_room(rnd: random.Random) -> Image.Image:
    """
    Пустая комната в крепости: лавка, ковёр и сундук с шелками
    """
    image = gradient((132, 116, 112), (84, 70, 78))
    draw = ImageDraw.Draw(image)
    window(draw, (320, 170, 640, 520), (170, 200, 226), (86, 66, 60))
    draw.polygon([(320, 460), (420, 360), (500, 430), (580, 330), (640, 420), (640, 520), (320, 520)], fill=(130, 140, 180))
    draw.rectangle((840, 150, 1330, 560), fill=(132, 44, 52))
    for i in range(5):
        for k in range(4):
            x, y = 890 + i * 98, 200 + k * 100
            draw.polygon([(x, y - 36), (x + 34, y), (x, y + 36), (x - 34, y)], fill=rnd.choice((GOLD, (50, 66, 110), (214, 190, 160))))
    boards(draw, 720, (116, 86, 68))
    draw.rectangle((200, 660, 760, 706), fill=(100, 72, 58))
    for x in (230, 700):
        draw.rectangle((x, 706, x + 30, 830), fill=(76, 54, 48))
    draw.polygon([(1140, 640), (1640, 640), (1690, 520), (1190, 520)], fill=(92, 62, 48))
    draw.rectangle((1140, 700, 1640, 910), fill=(118, 80, 58))
    for x in (1140, 1370, 1610):
        draw.rectangle((x, 700, x + 30, 910), fill=(70, 56, 60))
    for i, color in enumerate(((196, 60, 74), (232, 200, 120), (92, 130, 176), (150, 86, 150), (228, 218, 206))):
        draw.polygon(curve([(1160 + i * 92, 710), (1180 + i * 92, 630), (1260 + i * 92, 640), (1290 + i * 92, 720),
                            (1240 + i * 92, 800 + i % 2 * 60), (1190 + i * 92, 750)]), fill=color)
    return glow(image, (480, 380), 460, (80, 76, 60), 0.7)


def spa_waters(rnd: random.Random) -> Image.Image:
    """
    Воды: беседка у источника, музыканты, гуляющие со стаканами, вдали Машук
    """
    image = gradient((130, 178, 226), (240, 230, 214))
    draw = ImageDraw.Draw(image)
    peak(draw, 1450, 170, 620, 640, (126, 156, 146), 0)
    peak(draw, 300, 260, 480, 640, (148, 168, 176), 0.2)
    draw.rectangle((0, 610, 1920, 1080), fill=(206, 190, 160))
    for x in (60, 250, 1660, 1850):
        tree(draw, x, 720, 440, (96, 76, 64), ((98, 144, 90), (126, 168, 98), (80, 124, 82)), rnd)
    draw.polygon([(620, 340), (960, 190), (1300, 340)], fill=(222, 212, 204))
    draw.rectangle((640, 340, 1280, 380), fill=(240, 234, 226))
    for x in range(660, 1270, 116):
        draw.rectangle((x, 380, x + 36, 700), fill=(244, 240, 232))
    draw.rectangle((620, 700, 1300, 734), fill=(210, 200, 192))
    draw.ellipse((880, 620, 1040, 700), fill=(120, 180, 206))
    for i, coat in enumerate(((68, 84, 78), (186, 150, 180), (90, 72, 78), (150, 178, 200), (60, 66, 96), (206, 176, 150))):
        x = 330 + i * 250
        person(draw, x, 900 + i % 2 * 40, 190, coat)
        glass(draw, x + 46, 820 + i % 2 * 40, (170, 214, 226))
    return glow(image, (960, 460), 600, (50, 46, 30), 0.5)


def duel_ledge(rnd: random.Random) -> Image.Image:
    """
    Площадка треугольником на краю обрыва, за ней воздух и горы
    """
    image = gradient((94, 118, 186), (244, 202, 186))
    draw = ImageDraw.Draw(image)
    ridge(draw, rnd, 760, (132, 132, 184), 260)
    for i in range(9):
        x = rnd.randint(-200, 1200)
        draw.ellipse((x, 640 + i * 18, x + rnd.randint(500, 1000), 720 + i * 22), fill=dim((206, 196, 214), rnd.uniform(0.86, 1.08)))
    draw.polygon([(0, 1080), (0, 760), (520, 700), (1420, 690), (1120, 1080)], fill=(120, 108, 122))
    draw.polygon([(1420, 690), (1120, 1080), (1230, 1080), (1450, 770)], fill=(66, 58, 78))
    for _ in range(26):
        x, y = rnd.randint(0, 1100), rnd.randint(760, 1040)
        draw.polygon([(x, y), (x + 90, y - 16), (x + 110, y + 26), (x + 20, y + 36)], fill=dim((120, 108, 122), rnd.uniform(0.8, 1.22)))
    draw.polygon([(0, 0), (260, 0), (340, 260), (220, 520), (260, 760), (0, 800)], fill=(96, 84, 102))
    draw.line([(520, 900), (980, 880)], fill=(214, 206, 200), width=9)
    for x, y in ((520, 900), (980, 880)):
        draw.line([(x, y + 10), (x + 14, y - 74)], fill=(224, 224, 236), width=9)
    return glow(image, (1300, 420), 520, (90, 54, 36), 0.6)


def inn_gate(rnd: random.Random) -> Image.Image:
    """
    Постоялый двор: ворота, лавка, щегольская коляска
    """
    image = gradient((128, 146, 196), (242, 212, 180))
    draw = ImageDraw.Draw(image)
    ridge(draw, rnd, 560, (146, 148, 190), 180)
    draw.rectangle((0, 560, 1920, 1080), fill=(176, 152, 126))
    draw.rectangle((90, 330, 760, 760), fill=(170, 130, 106))
    draw.polygon([(50, 340), (200, 210), (660, 210), (800, 340)], fill=(104, 78, 82))
    for x in (160, 350, 540):
        window(draw, (x, 430, x + 110, 570), (250, 214, 140), (92, 66, 58))
    for x in (860, 1240):
        draw.rectangle((x, 300, x + 46, 770), fill=(112, 82, 68))
    draw.rectangle((830, 270, 1320, 316), fill=(96, 70, 62))
    draw.rectangle((180, 790, 640, 826), fill=(128, 92, 70))
    for x in (210, 590):
        draw.rectangle((x, 826, x + 24, 900), fill=(88, 64, 56))
    draw.ellipse((470, 744, 580, 796), fill=(222, 214, 204))
    # Коляска: кузов, откинутый верх и два колеса
    draw.polygon(curve([(1380, 620), (1760, 620), (1800, 700), (1720, 790), (1460, 790), (1380, 720)]), fill=(38, 62, 78))
    draw.polygon(curve([(1640, 620), (1660, 470), (1800, 480), (1840, 620)]), fill=(34, 38, 54))
    draw.line([(1390, 690), (1780, 690)], fill=GOLD, width=8)
    for x, r in ((1450, 70), (1740, 92)):
        draw.ellipse((x - r, 900 - r * 2, x + r, 900), outline=(56, 42, 46), width=14)
        for i in range(8):
            a = i * math.pi / 4
            draw.line([(x, 900 - r), (x + math.cos(a) * r, 900 - r + math.sin(a) * r)], fill=(86, 62, 56), width=7)
    return glow(image, (420, 520), 460, (90, 60, 30), 0.6)


def castle_ruins(rnd: random.Random) -> Image.Image:
    """
    Развалины: зубцы, башня, крыльцо со змеёй и калитка
    """
    image = gradient((92, 82, 156), (246, 190, 160))
    draw = ImageDraw.Draw(image)
    ridge(draw, rnd, 640, (128, 116, 172), 260)
    stone_wall(draw, rnd, (1180, 120, 1500, 780), (150, 132, 142))
    draw.polygon([(1170, 130), (1180, 50), (1240, 90), (1270, 30), (1330, 100), (1390, 60), (1420, 120), (1510, 90), (1510, 140)], fill=(142, 124, 138))
    draw.rectangle((1300, 260, 1370, 380), fill=(52, 42, 78))
    stone_wall(draw, rnd, (300, 430, 1180, 780), (162, 142, 146))
    for i in range(6):
        x = 300 + i * 150
        draw.polygon([(x, 440), (x + 14, 350 + i % 3 * 24), (x + 80, 344 + i % 2 * 50), (x + 100, 440)], fill=(156, 136, 142))
    draw.polygon([(560, 780), (560, 580), (650, 500), (740, 580), (740, 780)], fill=(58, 46, 78))
    slope(draw, rnd, [(0, 740), (600, 780), (1920, 760)], (136, 124, 98), 30)
    for i in range(3):
        draw.polygon([(520 - i * 40, 800 + i * 50), (790 + i * 40, 800 + i * 50), (800 + i * 40, 846 + i * 50), (510 - i * 40, 846 + i * 50)],
                     fill=dim((176, 158, 156), 1 - i * 0.08))
    draw.line(curve([(560, 826), (620, 800), (670, 832), (730, 804), (770, 822)]), fill=(70, 96, 62), width=20)
    for _ in range(40):
        x, y = rnd.randint(280, 1500), rnd.randint(720, 790)
        draw.ellipse((x - 24, y - 20, x + 24, y + 20), fill=rnd.choice(((84, 116, 82), (108, 138, 90))))
    return glow(image, (300, 360), 560, (110, 60, 40), 0.7)


def convent_wall(rnd: random.Random) -> Image.Image:
    """
    Монастырская стена: прожжённый камень светится насквозь, на гвозде доска сторожа
    """
    image = gradient((50, 46, 104), (150, 130, 176))
    draw = ImageDraw.Draw(image)
    stars(draw, rnd, 260, 44)
    ridge(draw, rnd, 520, (92, 88, 146), 170)
    stone_wall(draw, rnd, (0, 380, 1920, 850), (146, 136, 158))
    for i in range(12):
        x = i * 170 + rnd.randint(-20, 20)
        draw.polygon([(x, 390), (x + 10, 330 + rnd.randint(0, 40)), (x + 110, 340 + rnd.randint(0, 30)), (x + 130, 390)], fill=(136, 126, 150))
    draw.polygon(curve([(960, 520), (1030, 560), (1040, 640), (980, 700), (910, 660), (900, 570), (960, 520)]), fill=(38, 28, 60))
    draw.polygon(curve([(966, 556), (1006, 590), (1006, 640), (966, 664), (936, 630), (934, 580), (966, 556)]), fill=(255, 196, 130))
    draw.line([(500, 470), (500, 500)], fill=(52, 46, 56), width=10)
    draw.rectangle((420, 500, 580, 590), fill=(62, 46, 48))
    draw.rectangle((0, 840, 1920, 1080), fill=(74, 88, 96))
    for _ in range(170):
        x, y = rnd.randint(0, 1920), rnd.randint(850, 1070)
        draw.line([(x, y), (x + rnd.randint(-12, 12), y - rnd.randint(26, 80))], fill=rnd.choice(((92, 116, 104), (58, 80, 88), (120, 136, 112))), width=8)
    for _ in range(16):
        x, y = rnd.randint(840, 1090), rnd.randint(846, 890)
        draw.ellipse((x - 11, y - 6, x + 11, y + 6), fill=GOLD)
    return glow(image, (966, 610), 260, (170, 90, 50), 0.8)


def kazbek_church(rnd: random.Random) -> Image.Image:
    """
    Церковь у самой вершины, чёрные камни как стража, плита под снегом
    """
    image = gradient((70, 84, 148), (190, 196, 226))
    draw = ImageDraw.Draw(image)
    ridge(draw, rnd, 700, (130, 142, 192), 330)
    peak(draw, 1100, 20, 900, 800, (140, 146, 190), 0.5)
    snow_ground(draw, 700, rnd)
    chapel(draw, 1080, 780, 480, (150, 140, 160))
    for x, h in ((760, 230), (880, 180), (1300, 190), (1430, 250)):
        draw.polygon([(x - 44, 820), (x - 34, 820 - h * 0.8), (x, 820 - h), (x + 32, 820 - h * 0.76), (x + 46, 820)], fill=(34, 32, 48))
        draw.polygon([(x - 40, 820 - h * 0.74), (x, 820 - h - 12), (x + 38, 820 - h * 0.7), (x + 6, 820 - h * 0.76)], fill=(236, 240, 250))
    draw.polygon([(330, 900), (640, 880), (690, 960), (350, 986)], fill=(136, 134, 156))
    draw.polygon([(330, 900), (480, 890), (440, 976), (350, 986)], fill=(236, 240, 250))
    draw.line([(690, 700), (650, 960)], fill=(126, 92, 72), width=14)
    draw.polygon([(622, 930), (682, 940), (668, 1010), (620, 1000)], fill=(110, 112, 130))
    return glow(image, (1080, 330), 480, (60, 60, 70), 0.6)


def keepers_well(rnd: random.Random) -> Image.Image:
    """
    Колодец у сторожки: утро, крыша с дырой, лестница приставлена
    """
    image = gradient((150, 186, 222), (250, 226, 190))
    draw = ImageDraw.Draw(image)
    ridge(draw, rnd, 580, (158, 164, 204), 200)
    slope(draw, rnd, [(0, 600), (900, 570), (1920, 610)], (142, 160, 106), 18)
    stone_wall(draw, rnd, (1130, 420, 1650, 770), (190, 168, 150))
    draw.polygon([(1080, 430), (1220, 270), (1570, 270), (1700, 430)], fill=(160, 96, 74))
    draw.polygon([(1290, 330), (1400, 310), (1430, 380), (1320, 396)], fill=(58, 46, 58))
    window(draw, (1200, 510, 1310, 630), (250, 220, 150), (112, 80, 62))
    draw.rectangle((1430, 520, 1540, 770), fill=(110, 76, 60))
    for x in (1560, 1630):
        draw.line([(x + 60, 810), (x - 60, 330)], fill=(134, 100, 74), width=14)
    for i in range(7):
        draw.line([(1610 - i * 16, 770 - i * 62), (1680 - i * 16, 770 - i * 62)], fill=(134, 100, 74), width=11)
    stone_wall(draw, rnd, (430, 730, 780, 900), (170, 162, 170))
    draw.ellipse((420, 690, 790, 770), fill=(196, 188, 194))
    draw.ellipse((464, 704, 746, 756), fill=(50, 70, 96))
    for x in (440, 750):
        draw.rectangle((x, 460, x + 24, 730), fill=(116, 84, 64))
    draw.polygon([(400, 470), (607, 370), (814, 470)], fill=(140, 92, 70))
    draw.line([(607, 480), (607, 610)], fill=(90, 78, 72), width=7)
    draw.polygon([(570, 610), (644, 610), (632, 684), (582, 684)], fill=(126, 98, 76))
    return glow(image, (960, 360), 600, (70, 50, 24), 0.6)


def lone_rock(draw: ImageDraw.ImageDraw, rnd: random.Random, color) -> None:
    """
    Утёс посреди моря: в нём угадываются плечи и голова, через грудь идёт трещина
    """
    draw.polygon([(560, 1080), (620, 820), (600, 620), (690, 500), (840, 450), (860, 340), (930, 270), (1020, 290),
                  (1060, 380), (1050, 450), (1200, 510), (1280, 640), (1270, 840), (1350, 1080)], fill=color)
    draw.polygon([(1020, 290), (1060, 380), (1050, 450), (1200, 510), (1280, 640), (1270, 840), (1350, 1080), (1060, 1080), (1000, 640)],
                 fill=dim(color, 0.68))
    for _ in range(34):
        x, y = rnd.randint(640, 1180), rnd.randint(540, 1040)
        draw.polygon([(x, y), (x + 76, y - 20), (x + 90, y + 34), (x + 14, y + 52)], fill=dim(color, rnd.uniform(0.66, 1.2)))
    draw.line([(900, 470), (940, 560), (900, 650), (960, 740), (930, 840)], fill=(28, 26, 44), width=17)


def sea_cliff(rnd: random.Random) -> Image.Image:
    """
    Одинокий утёс на закате
    """
    image = gradient((96, 92, 168), (252, 190, 160))
    draw = ImageDraw.Draw(image)
    for _ in range(9):
        x, y, w = rnd.randint(-100, 1700), rnd.randint(60, 420), rnd.randint(260, 560)
        draw.ellipse((x, y, x + w, y + w * 0.1), fill=(246, 196, 190))
    draw.ellipse((1440, 450, 1590, 600), fill=(255, 226, 170))
    sea(draw, rnd, 560, 1080, (92, 106, 164))
    lone_rock(draw, rnd, (124, 120, 154))
    for x in range(520, 1400, 96):
        draw.ellipse((x, 1000 + x % 5 * 6, x + 130, 1050 + x % 5 * 6), fill=(226, 226, 240))
    return glow(image, (1510, 530), 460, (130, 70, 30), 0.7)


def sea_cliff_night(rnd: random.Random) -> Image.Image:
    """
    Тот же утёс ночью, море как пол, звёзды в воде
    """
    image = gradient((14, 18, 48), (56, 72, 122))
    draw = ImageDraw.Draw(image)
    stars(draw, rnd, 540, 150)
    draw.rectangle((0, 580, 1920, 1080), fill=(36, 50, 96))
    for _ in range(60):
        x, y = rnd.randint(0, 1920), rnd.randint(600, 1070)
        draw.line([(x, y), (x + rnd.randint(20, 90), y)], fill=rnd.choice(((90, 112, 170), (206, 206, 200), (52, 68, 120))), width=5)
    lone_rock(draw, rnd, (84, 90, 132))
    draw.polygon(curve([(890, 610), (930, 560), (1000, 556), (980, 610), (930, 640), (890, 610)]), fill=(222, 164, 70))
    return glow(image, (960, 240), 620, (40, 46, 70), 0.6)


def cliff_oak(rnd: random.Random) -> Image.Image:
    """
    Утёс оброс травой, на нём дуб, под дубом кто-то спит, на ветке тучка
    """
    image = gradient((132, 176, 224), (250, 232, 204))
    draw = ImageDraw.Draw(image)
    sea(draw, rnd, 560, 900, (104, 156, 196))
    slope(draw, rnd, [(0, 860), (300, 730), (900, 660), (1500, 720), (1920, 820)], (122, 156, 98), 10)
    draw.polygon(curve([(860, 880), (930, 700), (910, 470), (850, 320), (1110, 320), (1080, 480), (1090, 700), (1210, 880)]), fill=(98, 74, 62))
    draw.line([(960, 460), (680, 300)], fill=(98, 74, 62), width=50)
    draw.line([(1060, 440), (1340, 290)], fill=(98, 74, 62), width=50)
    for _ in range(120):
        x, y, r = rnd.gauss(1000, 330), rnd.gauss(210, 90), rnd.randint(44, 92)
        draw.ellipse((x - r, y - r, x + r, y + r), fill=rnd.choice(((58, 104, 72), (78, 130, 82), (46, 86, 66), (196, 168, 84))))
    for x, y, r in ((1390, 330, 60), (1460, 300, 74), (1530, 334, 58)):
        draw.ellipse((x - r, y - r, x + r, y + r), fill=(246, 226, 234))
    draw.polygon(curve([(560, 880), (640, 820), (840, 830), (880, 880), (720, 910), (560, 880)]), fill=(56, 56, 96))
    draw.ellipse((840, 806, 906, 872), fill=(206, 176, 158))
    draw.polygon([(858, 800), (920, 812), (912, 846), (854, 836)], fill=(52, 60, 70))
    for _ in range(120):
        x, y = rnd.randint(0, 1900), rnd.randint(860, 1070)
        draw.line([(x, y), (x + rnd.randint(-12, 12), y - rnd.randint(20, 56))], fill=rnd.choice(((98, 134, 84), (156, 182, 112))), width=7)
    return glow(image, (420, 330), 620, (70, 56, 30), 0.6)


def endless_storm(rnd: random.Random) -> Image.Image:
    """
    Вечная буря: волны выше гор, молнии, утёс оторвался, рядом парус
    """
    image = gradient((20, 18, 50), (86, 84, 140))
    draw = ImageDraw.Draw(image)
    for _ in range(34):
        x, y, w = rnd.randint(-200, 1800), rnd.randint(-60, 380), rnd.randint(300, 720)
        draw.ellipse((x, y, x + w, y + w * 0.25), fill=dim((54, 50, 98), rnd.uniform(0.6, 1.4)))
    for x in (330, 1500):
        draw.line([(x, 0), (x - 50, 170), (x + 24, 210), (x - 70, 400), (x, 430), (x - 60, 620)], fill=(236, 238, 255), width=15)
    sea(draw, rnd, 600, 1080, (44, 54, 104))
    draw.polygon([(700, 900), (740, 620), (690, 470), (800, 330), (960, 300), (1080, 420), (1110, 600), (1230, 900)], fill=(92, 90, 128))
    draw.polygon([(960, 300), (1080, 420), (1110, 600), (1230, 900), (980, 900), (930, 600)], fill=(58, 56, 92))
    draw.line([(1470, 800), (1400, 470)], fill=(60, 46, 56), width=13)
    draw.polygon([(1404, 480), (1560, 660), (1590, 760), (1470, 780)], fill=(246, 246, 252))
    draw.polygon([(1360, 800), (1620, 770), (1580, 840), (1420, 856)], fill=(60, 46, 56))
    for i in range(9):
        x, y, h = i * 230 + rnd.randint(-40, 40), 860 + (i % 3) * 80, rnd.randint(190, 330)
        draw.polygon(curve([(x - 240, y + 180), (x - 60, y - h * 0.5), (x + 90, y - h), (x + 60, y - h * 0.4), (x + 220, y + 180)]),
                     fill=dim((58, 74, 132), rnd.uniform(0.8, 1.2)))
        draw.line(curve([(x - 70, y - h * 0.45), (x + 90, y - h), (x + 100, y - h * 0.6), (x + 50, y - h * 0.36)])[:30], fill=(226, 232, 248), width=17)
    return glow(image, (1460, 260), 420, (90, 90, 130), 0.6)


def garden_view(draw: ImageDraw.ImageDraw, rnd: random.Random, box) -> None:
    """
    Открытая дверь в сад: дорожка, сирень и калитка в самом конце
    """
    x0, y0, x1, y1 = box
    w, h = x1 - x0, y1 - y0
    draw.rectangle((x0 - 20, y0 - 20, x1 + 20, y1), fill=(236, 224, 202))
    draw.rectangle(box, fill=(176, 212, 236))
    draw.rectangle((x0, y0 + h * 0.52, x1, y1), fill=(126, 162, 92))
    draw.polygon([(x0 + w * 0.46, y0 + h * 0.54), (x0 + w * 0.54, y0 + h * 0.54), (x0 + w * 0.82, y1), (x0 + w * 0.18, y1)],
                 fill=(224, 200, 156))
    for x in (0.41, 0.59):
        draw.line([(x0 + w * x, y0 + h * 0.56), (x0 + w * x, y0 + h * 0.38)], fill=(110, 80, 64), width=8)
    draw.line([(x0 + w * 0.43, y0 + h * 0.42), (x0 + w * 0.5, y0 + h * 0.46)], fill=(130, 96, 74), width=9)
    for side in (0.1, 0.9):
        for _ in range(26):
            a, b = x0 + w * (side + rnd.uniform(-0.1, 0.14 if side < 0.5 else 0.1)), y0 + h * rnd.uniform(0.2, 0.7)
            a = min(max(a, x0 + 12), x1 - 12)
            draw.ellipse((a - 13, b - 13, a + 13, b + 13), fill=rnd.choice(((168, 136, 204), (200, 172, 226), (104, 144, 92))))


def divan(draw: ImageDraw.ImageDraw, x: int, y: int, w: int, color) -> None:
    """
    Диван спинкой к стене; середина сиденья в точке (x, y)
    """
    h = w // 2
    draw.polygon(curve([(x - h, y + 20), (x - h - 10, y - 90), (x - h * 0.6, y - 132), (x, y - 118),
                        (x + h * 0.6, y - 132), (x + h + 10, y - 90), (x + h, y + 20)]), fill=dim(color, 0.8))
    for i in range(-3, 4):
        draw.ellipse((x + i * w * 0.125 - 8, y - 70, x + i * w * 0.125 + 8, y - 54), fill=dim(color, 0.55))
    draw.rectangle((x - h, y, x + h, y + 74), fill=color)
    draw.rectangle((x - h, y + 58, x + h, y + 82), fill=dim(color, 0.66))
    for side in (-1, 1):
        a = x + side * h
        draw.ellipse((a - 46, y - 56, a + 46, y + 40), fill=dim(color, 1.14))
        draw.rectangle((a - 30, y, a + 30, y + 88), fill=dim(color, 0.92))
        draw.rectangle((a - 12, y + 84, a + 12, y + 108), fill=(74, 50, 42))


def cushion(draw: ImageDraw.ImageDraw, x: int, y: int, color) -> None:
    """
    Пухлая подушка
    """
    draw.polygon(curve([(x - 66, y + 34), (x - 54, y - 34), (x, y - 26), (x + 54, y - 36), (x + 66, y + 32), (x, y + 24)]), fill=color)


def noon_room(rnd: random.Random) -> Image.Image:
    """
    Хаб Гончарова: диван посреди комнаты, четыре окна и открытая дверь в сад
    """
    image = gradient((232, 200, 146), (214, 170, 116))
    draw = ImageDraw.Draw(image)
    for x in range(0, 1920, 64):
        draw.rectangle((x, 0, x + 28, 590), fill=(224, 190, 136))
    for x in (230, 590, 1330, 1690):
        draw.rectangle((x - 152, 166, x + 152, 566), fill=(238, 226, 204))
        draw.rectangle((x - 122, 198, x + 122, 534), fill=(204, 222, 226))
        for side in (-1, 1):
            draw.polygon(curve([(x + side * 176, 130), (x + side * 128, 140), (x + side * 142, 330), (x + side * 122, 420),
                                (x + side * 158, 590), (x + side * 190, 590)]), fill=(248, 238, 214))
        draw.rectangle((x - 184, 120, x + 184, 142), fill=(150, 104, 66))
    garden_view(draw, rnd, (856, 190, 1064, 560))
    boards(draw, 590, (176, 124, 78))
    draw.ellipse((420, 720, 1500, 1060), fill=(150, 72, 66))
    draw.ellipse((480, 746, 1440, 1036), fill=(196, 128, 88))
    draw.ellipse((560, 780, 1360, 1010), fill=(150, 72, 66))
    divan(draw, 960, 706, 560, (122, 96, 132))
    cushion(draw, 760, 676, (232, 206, 156))
    cushion(draw, 1160, 678, (206, 130, 104))
    draw.rectangle((90, 740, 330, 762), fill=(120, 78, 52))
    draw.rectangle((196, 760, 224, 900), fill=(104, 66, 46))
    draw.ellipse((150, 676, 240, 744), fill=(206, 156, 78))
    draw.rectangle((180, 650, 210, 682), fill=(206, 156, 78))
    for x in (1560, 1600):
        draw.ellipse((x - 20, 826, x + 26, 850), fill=(150, 60, 62))
    for x in (230, 590, 1330, 1690):
        draw.polygon([(x - 90, 600), (x + 90, 600), (x + 10, 780), (x - 210, 780)], fill=(228, 184, 118))
    return glow(image, (960, 420), 760, (70, 54, 20), 0.6)


def garden_gate(rnd: random.Random, is_night: bool = False) -> Image.Image:
    """
    Калитка в конце сада распахнута наружу, за ней дорога
    """
    image = gradient((150, 196, 232), (232, 232, 208))
    draw = ImageDraw.Draw(image)
    draw.polygon([(0, 560), (700, 470), (1300, 490), (1920, 540), (1920, 1080), (0, 1080)], fill=(124, 158, 90))
    draw.polygon(curve([(900, 480), (930, 560), (820, 700), (900, 860), (760, 1080), (1260, 1080), (1110, 860), (1080, 700), (1010, 560), (950, 480)]),
                 fill=(226, 204, 164))
    for x in range(-20, 1960, 62):
        if 770 < x < 1130:
            continue
        draw.polygon([(x, 760), (x, 566), (x + 20, 536), (x + 40, 566), (x + 40, 760)], fill=(206, 190, 164))
    draw.rectangle((0, 610, 770, 632), fill=(178, 160, 134))
    draw.rectangle((1140, 610, 1920, 632), fill=(178, 160, 134))
    for x in (760, 1136):
        draw.rectangle((x, 500, x + 40, 790), fill=(120, 92, 72))
    # Створка открыта от нас
    draw.polygon([(800, 556), (890, 580), (890, 716), (800, 762)], fill=(170, 138, 106))
    draw.line([(804, 570), (886, 706)], fill=(112, 84, 66), width=12)
    draw.ellipse((1140, 470, 1170, 506), fill=GOLD)
    for x0 in (110, 420, 1500, 1800):
        for _ in range(60):
            a, b, r = x0 + rnd.gauss(0, 120), 400 + rnd.gauss(0, 120), rnd.randint(18, 40)
            draw.ellipse((a - r, b - r, a + r, b + r), fill=rnd.choice(((164, 130, 204), (202, 172, 228), (98, 140, 88), (132, 100, 176))))
        draw.line([(x0, 480), (x0 + 16, 820)], fill=(96, 74, 62), width=24)
    if not is_night:
        return glow(image, (960, 480), 460, (60, 56, 34), 0.6)

    image = Image.merge("RGB", [band.point(lambda v, k=k: int(v * k)) for band, k in zip(image.convert("RGB").split(), (0.26, 0.3, 0.5))]).convert("RGBA")
    # У звёзд свой случай: сад и забор должны остаться на тех же местах, что и днём
    stars(ImageDraw.Draw(image), random.Random(4), 300, 60)
    return glow(image, (960, 560), 420, (70, 74, 96), 0.7)


def agafya_wall(draw: ImageDraw.ImageDraw, wall, floor) -> None:
    """
    Комнаты в доме на Выборгской: обои в цветочек и дощатый пол
    """
    for x in range(40, 1920, 116):
        for y in range(50, 660, 104):
            a = x + (y // 104 % 2) * 58
            draw.ellipse((a - 13, y - 13, a + 13, y + 13), fill=dim(wall, 0.84))
            draw.ellipse((a - 5, y - 5, a + 5, y + 5), fill=(206, 120, 96))
    boards(draw, 690, floor)


def agafya_room(rnd: random.Random) -> Image.Image:
    """
    Комната Обломова: диван, письмо на столе и солнце на полу
    """
    image = gradient((226, 202, 160), (204, 172, 128))
    draw = ImageDraw.Draw(image)
    agafya_wall(draw, (218, 192, 150), (164, 116, 76))
    window(draw, (300, 140, 620, 500), (196, 222, 226), (240, 228, 206))
    for x in (370, 550):
        draw.rectangle((x - 30, 470, x + 30, 516), fill=(172, 92, 62))
        for _ in range(8):
            a, b = x + rnd.randint(-36, 36), 440 + rnd.randint(-40, 24)
            draw.ellipse((a - 18, b - 18, a + 18, b + 18), fill=rnd.choice(((206, 80, 84), (106, 146, 88))))
    # Дверь на кухню приоткрыта, оттуда свет
    draw.rectangle((1500, 190, 1740, 720), fill=(134, 94, 66))
    draw.rectangle((1500, 190, 1590, 720), fill=(252, 220, 150))
    draw.rectangle((1690, 430, 1714, 470), fill=GOLD)
    divan(draw, 930, 760, 760, (110, 132, 112))
    cushion(draw, 640, 720, (240, 230, 214))
    cushion(draw, 1200, 726, (240, 230, 214))
    draw.polygon([(150, 780), (470, 780), (500, 830), (120, 830)], fill=(138, 90, 60))
    for x in (150, 450):
        draw.rectangle((x, 830, x + 22, 1010), fill=(108, 70, 50))
    draw.polygon([(230, 790), (330, 784), (346, 812), (240, 818)], fill=(250, 246, 236))
    draw.rectangle((386, 750, 420, 800), fill=(54, 50, 72))
    draw.polygon([(560, 860), (980, 860), (820, 1070), (330, 1070)], fill=(232, 186, 118))
    return glow(image, (470, 320), 640, (80, 62, 26), 0.7)


def feast(draw: ImageDraw.ImageDraw, rnd: random.Random) -> None:
    """
    Именинный стол: пирог во всю скатерть, самовар, гости по краям
    """
    for x, coat in ((250, (110, 74, 70)), (470, (78, 92, 112)), (1450, (120, 104, 70)), (1670, (96, 70, 100))):
        person(draw, x, 860, 430, coat)
    draw.rectangle((180, 740, 1740, 1000), fill=(222, 214, 198))
    draw.polygon([(300, 690), (1620, 690), (1780, 780), (140, 780)], fill=(250, 244, 232))
    draw.polygon(curve([(560, 760), (580, 666), (760, 620), (980, 612), (1200, 624), (1360, 668), (1380, 760)]), fill=(222, 156, 76))
    for i in range(7):
        a = 650 + i * 100
        draw.line([(a - 36, 742), (a + 36, 640)], fill=(172, 104, 50), width=14)
    draw.ellipse((1440, 566, 1590, 730), fill=(214, 164, 78))
    draw.rectangle((1484, 530, 1546, 576), fill=(190, 136, 62))
    for x in (380, 480, 1660):
        glass(draw, x, 770, (110, 30, 66))
    for _ in range(12):
        a, b = rnd.randint(260, 1700), rnd.randint(752, 774)
        draw.ellipse((a - 34, b - 10, a + 34, b + 10), fill=(214, 220, 228))


def agafya_table(rnd: random.Random) -> Image.Image:
    """
    Именины: пирог, гости, самовар и карета за окном
    """
    image = gradient((224, 196, 150), (196, 158, 114))
    draw = ImageDraw.Draw(image)
    agafya_wall(draw, (216, 186, 140), (156, 108, 72))
    window(draw, (780, 120, 1140, 470), (188, 216, 226), (240, 228, 206))
    draw.rectangle((840, 330, 1010, 430), fill=(52, 48, 70))
    draw.rectangle((880, 350, 940, 392), fill=(150, 170, 190))
    for x in (870, 980):
        draw.ellipse((x - 28, 410, x + 28, 466), fill=(84, 62, 54))
    feast(draw, rnd)
    return glow(image, (960, 520), 760, (70, 50, 18), 0.6)


def golden_noon(rnd: random.Random) -> Image.Image:
    """
    Тёмный исход «Обломова»: те же именины в золотой раме, полдень не проходит
    """
    image = gradient((250, 214, 122), (226, 160, 66))
    draw = ImageDraw.Draw(image)
    agafya_wall(draw, (244, 204, 116), (196, 130, 58))
    window(draw, (780, 120, 1140, 470), (255, 246, 196), (250, 226, 160))
    feast(draw, rnd)
    for k, color in ((0, (150, 100, 38)), (22, (226, 180, 82)), (52, (176, 124, 48))):
        draw.rectangle((k, k, 1920 - k, 1080 - k), outline=color, width=26)
    for x in (70, 1850):
        for y in (70, 1010):
            draw.ellipse((x - 66, y - 66, x + 66, y + 66), fill=(236, 194, 98))
            draw.ellipse((x - 30, y - 30, x + 30, y + 30), fill=(160, 108, 42))
    return glow(image, (960, 420), 900, (90, 64, 8), 0.8)


def agafya_kitchen(rnd: random.Random) -> Image.Image:
    """
    Кухня ночью: печь, свеча, спящая под халатом
    """
    image = gradient((54, 42, 54), (36, 28, 40))
    draw = ImageDraw.Draw(image)
    boards(draw, 760, (74, 54, 50))
    draw.rectangle((1080, 90, 1640, 860), fill=(176, 164, 158))
    draw.rectangle((1050, 70, 1670, 116), fill=(146, 132, 128))
    draw.pieslice((1210, 480, 1510, 900), 180, 360, fill=(48, 28, 28))
    draw.rectangle((1210, 690, 1510, 800), fill=(48, 28, 28))
    flame(draw, 1360, 796, 190)
    window(draw, (180, 150, 440, 450), (38, 48, 88), (92, 72, 66))
    draw.rectangle((560, 250, 940, 272), fill=(104, 74, 58))
    for i in range(5):
        x = 600 + i * 76
        draw.ellipse((x - 28, 194, x + 28, 250), fill=(166, 150, 140))
    draw.rectangle((420, 760, 1010, 800), fill=(116, 80, 58))
    draw.ellipse((800, 566, 890, 660), fill=(204, 164, 140))
    draw.polygon(curve([(520, 830), (540, 700), (640, 640), (800, 640), (930, 700), (990, 840), (1000, 930), (500, 930)]), fill=(150, 104, 150))
    draw.line(curve([(700, 660), (660, 760), (690, 900)]), fill=GOLD, width=12)
    sitting(draw, 1130, 960, 210, (108, 84, 72))
    for x in (1560, 1600, 1640):
        draw.rectangle((x - 60, 900 - (x - 1560) // 2, x + 70, 930 - (x - 1560) // 2), fill=(122, 84, 58))
    return glow(glow(image, (1360, 740), 560, (180, 96, 34), 0.9), (840, 620), 300, (70, 40, 14), 0.8)


def uncle_study(rnd: random.Random) -> Image.Image:
    """
    Кабинет Адуева: строгие шкафы, часы, стол по линейке и жёсткий стул
    """
    image = gradient((122, 134, 146), (92, 100, 114))
    draw = ImageDraw.Draw(image)
    boards(draw, 720, (108, 92, 84))
    for x0 in (60, 1420):
        draw.rectangle((x0, 110, x0 + 440, 740), fill=(74, 56, 52))
        for y in range(140, 720, 116):
            draw.rectangle((x0 + 24, y, x0 + 416, y + 96), fill=(48, 38, 42))
            for x in range(x0 + 34, x0 + 400, 34):
                draw.rectangle((x, y + 14, x + 26, y + 96), fill=rnd.choice(((132, 86, 66), (84, 98, 110), (150, 132, 98), (92, 72, 78))))
    window(draw, (640, 130, 860, 520), (208, 218, 224), (62, 58, 70))
    draw.rectangle((1050, 110, 1230, 560), fill=(92, 66, 54))
    draw.ellipse((1070, 130, 1210, 270), fill=(240, 236, 224))
    draw.line([(1140, 200), (1140, 150)], fill=(40, 36, 46), width=11)
    draw.line([(1140, 200), (1176, 214)], fill=(40, 36, 46), width=11)
    draw.line([(1140, 290), (1160, 470)], fill=GOLD, width=9)
    draw.ellipse((1132, 450, 1190, 508), fill=GOLD)
    draw.polygon([(520, 730), (1400, 730), (1480, 810), (440, 810)], fill=(96, 118, 104))
    draw.rectangle((440, 810, 1480, 980), fill=(94, 64, 52))
    for x in (640, 780, 920):
        draw.polygon([(x, 746), (x + 108, 746), (x + 116, 792), (x - 6, 792)], fill=(244, 242, 234))
        for y in (758, 770, 782):
            draw.line([(x + 14, y), (x + 92, y)], fill=(130, 130, 146), width=5)
    draw.rectangle((1240, 640, 1262, 770), fill=GOLD)
    draw.rectangle((1212, 766, 1290, 782), fill=GOLD)
    for x, y in ((1226, 760), (1262, 764), (1300, 776)):
        draw.ellipse((x - 11, y - 7, x + 11, y + 7), fill=(58, 54, 62))
    draw.rectangle((230, 780, 390, 806), fill=(120, 84, 62))
    draw.rectangle((230, 560, 252, 1000), fill=(100, 68, 52))
    draw.rectangle((368, 780, 390, 1000), fill=(100, 68, 52))
    return glow(image, (750, 330), 520, (56, 60, 66), 0.6)


def drawing_room(draw: ImageDraw.ImageDraw, rnd: random.Random, wall, sky) -> None:
    """
    Гостиная Адуевых: высокие окна, портьеры, два кресла и столик
    """
    for x in (190, 1370):
        window(draw, (x, 110, x + 340, 600), sky, (230, 226, 220))
        for a, b in ((x - 60, 1), (x + 400, -1)):
            draw.polygon(curve([(a - 40 * b, 60), (a + 110 * b, 70), (a + 50 * b, 330), (a + 16 * b, 480), (a + 60 * b, 720), (a - 46 * b, 720)]),
                         fill=dim(wall, 0.62))
    boards(draw, 730, (142, 112, 92))
    draw.ellipse((420, 790, 1500, 1060), fill=dim(wall, 0.74))
    draw.rectangle((820, 150, 1100, 430), fill=GOLD)
    draw.rectangle((844, 174, 1076, 406), fill=dim(wall, 0.9))
    for x, side in ((620, 1), (1300, -1)):
        draw.polygon(curve([(x - 130, 920), (x - 140, 610), (x - 60, 540), (x + 60, 540), (x + 140, 610), (x + 130, 920)]), fill=dim(wall, 0.8))
        draw.rectangle((x - 104, 760, x + 104, 840), fill=dim(wall, 1.14))
    draw.ellipse((840, 730, 1080, 790), fill=(122, 80, 58))
    draw.rectangle((948, 780, 972, 950), fill=(104, 68, 50))


def aduev_parlour(rnd: random.Random) -> Image.Image:
    """
    Гостиная днём: всё прекрасно и никем не тронуто
    """
    image = gradient((186, 196, 206), (156, 164, 178))
    draw = ImageDraw.Draw(image)
    drawing_room(draw, rnd, (170, 180, 198), (214, 224, 230))
    draw.polygon([(880, 738), (1000, 734), (1010, 764), (884, 768)], fill=(240, 236, 226))
    draw.ellipse((1012, 712, 1052, 752), fill=(238, 240, 244))
    return glow(image, (360, 340), 520, (44, 46, 50), 0.5)


def parlour_evening(rnd: random.Random) -> Image.Image:
    """
    Светлый исход «Обыкновенной истории»: одна лампа и двое рядом
    """
    image = gradient((74, 70, 100), (56, 50, 74))
    draw = ImageDraw.Draw(image)
    drawing_room(draw, rnd, (112, 98, 132), (86, 92, 134))
    person(draw, 800, 930, 390, (62, 60, 78))
    person(draw, 1120, 930, 360, (156, 100, 134))
    draw.polygon([(850, 660), (930, 650), (936, 716), (860, 724)], fill=(250, 244, 226))
    draw.rectangle((952, 650, 968, 740), fill=GOLD)
    draw.polygon([(904, 660), (1016, 660), (990, 580), (930, 580)], fill=(255, 224, 150))
    draw.ellipse((1020, 716, 1056, 750), fill=(76, 110, 176))
    return glow(image, (960, 640), 620, (180, 116, 48), 0.9)


def wedding_hall(rnd: random.Random) -> Image.Image:
    """
    Блестящая свадьба: люстра, пары в ряд и одно удобное кресло
    """
    image = gradient((244, 224, 186), (222, 192, 150))
    draw = ImageDraw.Draw(image)
    for x in range(100, 1920, 286):
        draw.rectangle((x - 34, 60, x + 34, 740), fill=(250, 244, 230))
        draw.rectangle((x + 10, 60, x + 34, 740), fill=(222, 206, 182))
        draw.rectangle((x - 54, 40, x + 54, 74), fill=GOLD)
    boards(draw, 740, (196, 148, 98))
    for i in range(9):
        a = 720 + i * 60
        draw.line([(960, 60), (a, 250)], fill=GOLD, width=9)
        flame(draw, a, 250, 40)
    for i, coat in enumerate(((60, 56, 72), (140, 96, 120), (70, 78, 98), (168, 128, 92), (64, 58, 70), (120, 104, 140))):
        person(draw, 170 + i * 108 + (820 if i > 2 else 0), 830, 330, coat)
    person(draw, 850, 910, 430, (44, 42, 58))
    person(draw, 1030, 910, 400, (252, 250, 246))
    draw.polygon(curve([(1000, 520), (1070, 520), (1150, 760), (1190, 930), (1090, 930)]), fill=(240, 240, 248))
    draw.polygon(curve([(430, 1040), (420, 790), (500, 730), (610, 730), (690, 790), (680, 1040)]), fill=(150, 52, 62))
    draw.rectangle((456, 900, 654, 970), fill=(190, 84, 86))
    return glow(image, (960, 260), 760, (76, 60, 24), 0.7)


def blossom(draw: ImageDraw.ImageDraw, x: float, y: float, r: float, color) -> None:
    """
    Цветок добрых неправд: пять лепестков и жёлтая середина
    """
    draw.line([(x, y), (x + r * 0.3, y + r * 3)], fill=(92, 134, 76), width=max(4, int(r * 0.3)))
    for i in range(5):
        a, b = x + math.cos(i * 1.257) * r * 0.8, y + math.sin(i * 1.257) * r * 0.8
        draw.ellipse((a - r * 0.62, b - r * 0.62, a + r * 0.62, b + r * 0.62), fill=color)
    draw.ellipse((x - r * 0.4, y - r * 0.4, x + r * 0.4, y + r * 0.4), fill=(250, 214, 96))


PETALS = ((240, 140, 172), (250, 222, 232), (236, 104, 128), (252, 200, 120))


def malinovka_yard(rnd: random.Random, flowers: int) -> Image.Image:
    """
    Двор усадьбы: крыльцо с самоваром слева, справа сад обрывается. По цветам на краю видно, сколько раз солгали
    """
    image = gradient((150, 200, 236), (240, 232, 200))
    draw = ImageDraw.Draw(image)
    draw.rectangle((0, 520, 1920, 700), fill=(116, 160, 190))
    draw.rectangle((0, 640, 1920, 1080), fill=(146, 174, 98))
    draw.polygon([(1180, 640), (1920, 600), (1920, 1080), (1290, 1080), (1250, 900), (1300, 780)], fill=(62, 52, 62))
    draw.polygon([(1430, 700), (1920, 660), (1920, 1080), (1520, 1080)], fill=(38, 34, 48))
    draw.line(curve([(1180, 640), (1300, 780), (1250, 900), (1290, 1080)]), fill=(176, 128, 88), width=40)
    draw.rectangle((90, 300, 760, 740), fill=(222, 196, 152))
    draw.polygon([(40, 310), (420, 120), (810, 310)], fill=(130, 84, 70))
    for x in (160, 340, 600):
        window(draw, (x, 400, x + 90, 540), (170, 200, 214), (246, 238, 222))
    draw.rectangle((440, 420, 570, 740), fill=(120, 84, 66))
    draw.polygon([(380, 740), (820, 740), (880, 830), (340, 830)], fill=(178, 140, 100))
    for x in (400, 780):
        draw.rectangle((x, 440, x + 24, 760), fill=(240, 230, 210))
    draw.ellipse((640, 640, 730, 746), fill=(218, 168, 82))
    draw.rectangle((668, 614, 702, 650), fill=(190, 140, 66))
    for i in range(3):
        draw.ellipse((676 - i * 12, 566 - i * 44, 716 + i * 8, 600 - i * 44), fill=(244, 244, 240))
    for x, y in ((520, 880), (250, 900), (900, 850)):
        draw.ellipse((x - 30, y - 22, x + 30, y + 18), fill=(238, 228, 210))
        draw.ellipse((x + 18, y - 44, x + 44, y - 16), fill=(238, 228, 210))
        draw.ellipse((x + 26, y - 54, x + 42, y - 38), fill=(200, 60, 54))
    tree(draw, 1010, 740, 520, (104, 82, 68), ((112, 152, 84), (90, 130, 74), (146, 178, 96)), rnd)
    places = [(1240, 730), (1230, 850)] if flowers == 1 else \
        [(1190 + i * 31 % 260 + (i // 9) * 90, 670 + i * 67 % 380) for i in range(46)] if flowers else []
    for i, (x, y) in enumerate(places):
        blossom(draw, x, y, 34 if flowers == 1 else 28 + i % 3 * 8, PETALS[i % 4])
    return glow(image, (700, 260), 620, (56, 50, 24), 0.5)


def ravine_bottom(rnd: random.Random) -> Image.Image:
    """
    Дно обрыва: гнилая беседка, холмик без креста, за кустами Волга
    """
    image = gradient((104, 122, 130), (74, 86, 80))
    draw = ImageDraw.Draw(image)
    draw.rectangle((0, 430, 1920, 640), fill=(136, 160, 176))
    for _ in range(26):
        x, y = rnd.randint(500, 1500), rnd.randint(450, 620)
        draw.line([(x, y), (x + 120, y)], fill=(176, 194, 202), width=6)
    draw.polygon([(0, 0), (420, 0), (560, 420), (640, 700), (0, 800)], fill=(84, 70, 64))
    draw.polygon([(1920, 0), (1560, 0), (1440, 400), (1330, 700), (1920, 800)], fill=(76, 64, 62))
    draw.rectangle((0, 660, 1920, 1080), fill=(78, 92, 66))
    # Беседка накренилась
    for x, lean in ((1010, 26), (1120, 40), (1240, 20), (1350, 48)):
        draw.line([(x, 860), (x + lean, 540)], fill=(108, 92, 80), width=24)
    draw.polygon([(980, 560), (1220, 380), (1450, 580), (1390, 610), (1210, 460), (1040, 600)], fill=(90, 78, 74))
    draw.line([(1000, 760), (1290, 790)], fill=(116, 98, 84), width=18)
    draw.polygon(curve([(420, 900), (520, 800), (640, 778), (770, 806), (860, 900)]), fill=(104, 112, 76))
    for _ in range(110):
        x = rnd.choice((rnd.randint(0, 480), rnd.randint(1400, 1920), rnd.randint(0, 1920)))
        y = rnd.randint(700, 1070)
        draw.line([(x, y), (x + rnd.randint(-30, 30), y - rnd.randint(40, 130))], fill=rnd.choice(((58, 78, 54), (104, 120, 78), (72, 64, 58))), width=10)
    return glow(image, (900, 520), 460, (44, 50, 52), 0.6)


def old_hall(rnd: random.Random, lit: bool) -> Image.Image:
    """
    Старый дом: большая тёмная зала. В светлом исходе за открытой дверью свеча и двое спят
    """
    image = gradient((58, 58, 84), (42, 38, 58))
    draw = ImageDraw.Draw(image)
    boards(draw, 740, (70, 58, 66))
    for x in (120, 1500):
        window(draw, (x, 100, x + 300, 620), (92, 108, 152), (36, 34, 50))
        draw.polygon([(x + 20, 760), (x + 300, 760), (x + 420, 1000), (x + 60, 1000)], fill=(94, 92, 122))
    for x in (520, 640, 1290, 1400):
        draw.polygon([(x - 44, 880), (x - 44, 700), (x - 30, 540), (x + 30, 540), (x + 44, 700), (x + 44, 880)], fill=(116, 110, 130))
        draw.line([(x - 40, 880), (x - 40, 960)], fill=(66, 56, 66), width=12)
        draw.line([(x + 40, 880), (x + 40, 960)], fill=(66, 56, 66), width=12)
    draw.rectangle((790, 170, 1130, 800), fill=(34, 30, 44))
    if not lit:
        draw.polygon([(800, 180), (960, 180), (960, 790), (800, 790)], fill=(82, 64, 66))
        draw.polygon([(960, 180), (1120, 180), (1120, 790), (960, 790)], fill=(72, 56, 60))
        for x in (936, 984):
            draw.ellipse((x - 9, 480, x + 9, 506), fill=GOLD)
        return glow(image, (280, 360), 520, (30, 40, 80), 0.6)
    draw.rectangle((806, 186, 1114, 800), fill=(126, 88, 70))
    draw.rectangle((820, 610, 1110, 780), fill=(232, 224, 218))
    draw.polygon(curve([(850, 660), (930, 600), (1040, 604), (1110, 670), (1110, 740), (840, 740)]), fill=(110, 96, 150))
    draw.ellipse((830, 590, 888, 650), fill=(222, 190, 172))
    draw.ellipse((896, 580, 954, 640), fill=(232, 204, 190))
    draw.ellipse((890, 570, 940, 602), fill=(216, 214, 222))
    draw.rectangle((1050, 470, 1072, 560), fill=(248, 240, 220))
    flame(draw, 1061, 470, 48)
    draw.ellipse((1150, 780, 1200, 830), outline=GOLD, width=10)
    draw.line([(1190, 820), (1240, 860)], fill=GOLD, width=12)
    return glow(image, (1030, 500), 520, (190, 118, 50), 0.9)


def flower_slope(rnd: random.Random) -> Image.Image:
    """
    Тёмный исход «Обрыва»: цветы до самой воды, края не видно
    """
    image = gradient((160, 212, 244), (255, 240, 206))
    draw = ImageDraw.Draw(image)
    draw.rectangle((0, 430, 1920, 640), fill=(118, 176, 212))
    draw.polygon(curve([(0, 420), (360, 470), (800, 580), (1300, 640), (1920, 620), (1920, 1080), (0, 1080)]), fill=(136, 176, 98))
    for i in range(330):
        x = rnd.randint(0, 1920)
        top = 450 + min(x, 1300) * 0.15
        y = top + (1080 - top) * rnd.random() ** 0.8
        blossom(draw, x, y, 10 + (y - 400) / 26, PETALS[i % 4])
    draw.rectangle((90, 700, 560, 730), fill=(248, 244, 234))
    for x in (110, 530):
        draw.rectangle((x, 730, x + 20, 850), fill=(230, 222, 208))
    for x in (190, 300, 420):
        draw.ellipse((x - 26, 664, x + 26, 702), fill=(252, 252, 250))
    return glow(image, (1200, 300), 820, (70, 56, 34), 0.7)


def frigate_cabin(rnd: random.Random) -> Image.Image:
    """
    Каюта: подвешенная койка, книги под верёвкой, сундук и кувшин
    """
    image = gradient((150, 108, 76), (106, 74, 58))
    draw = ImageDraw.Draw(image)
    for y in range(40, 740, 88):
        draw.line([(0, y), (1920, y)], fill=(112, 78, 58), width=10)
    draw.ellipse((820, 130, 1130, 440), fill=(196, 154, 80))
    draw.ellipse((850, 160, 1100, 410), fill=(248, 176, 110))
    draw.rectangle((866, 316, 1084, 340), fill=(220, 120, 96))
    draw.chord((850, 160, 1100, 410), 12, 168, fill=(74, 100, 140))
    boards(draw, 740, (120, 84, 62))
    draw.rectangle((110, 170, 560, 520), fill=(86, 58, 48))
    for y in (190, 360):
        for x in range(130, 540, 42):
            draw.rectangle((x, y + 12, x + 34, y + 144), fill=rnd.choice(((158, 76, 62), (76, 98, 116), (188, 156, 98), (92, 112, 80))))
        draw.line([(116, y + 84), (554, y + 70)], fill=(226, 204, 158), width=12)
    draw.polygon(curve([(1220, 470), (1300, 580), (1500, 630), (1700, 580), (1790, 470), (1770, 640), (1500, 740), (1240, 640)]), fill=(222, 206, 172))
    cushion(draw, 1330, 540, (250, 246, 236))
    for x, y in ((1220, 470), (1790, 470)):
        draw.line([(x, y), (x + (40 if x < 1500 else -40), 0)], fill=(226, 204, 158), width=11)
    draw.rectangle((620, 790, 1130, 960), fill=(92, 62, 50))
    draw.rectangle((610, 760, 1140, 806), fill=(124, 84, 60))
    draw.rectangle((850, 800, 900, 850), fill=GOLD)
    draw.polygon(curve([(1230, 960), (1210, 860), (1250, 800), (1244, 750), (1330, 750), (1324, 800), (1364, 860), (1344, 960)]), fill=(226, 230, 236))
    draw.arc((1330, 790, 1410, 890), 270, 90, fill=(206, 212, 220), width=17)
    draw.rectangle((420, 600, 436, 640), fill=(70, 52, 46))
    draw.ellipse((394, 640, 462, 700), fill=(170, 176, 186))
    return glow(image, (975, 290), 560, (110, 70, 30), 0.7)


def frigate_deck(draw: ImageDraw.ImageDraw, wood, rope) -> None:
    """
    Палуба: борт, мачта со снастями и штурвал с рулевым спиной к нам
    """
    draw.polygon([(0, 760), (1920, 760), (1920, 1080), (0, 1080)], fill=wood)
    for i in range(-9, 20):
        draw.line([(960 + (i - 5) * 110, 760), (960 + (i - 5) * 280, 1080)], fill=dim(wood, 0.72), width=8)
    draw.rectangle((0, 690, 1920, 720), fill=dim(wood, 1.25))
    for x in range(20, 1920, 118):
        draw.rectangle((x, 716, x + 26, 780), fill=dim(wood, 0.9))
    draw.polygon([(330, 0), (400, 0), (416, 800), (310, 800)], fill=dim(wood, 0.8))
    for x in (40, 130, 220, 540, 640, 740):
        draw.line([(366, 30), (x, 700)], fill=rope, width=7)
    for y in range(180, 700, 80):
        k = (y - 30) / 670
        draw.line([(366 - 326 * k, y), (366 - 146 * k, y)], fill=rope, width=5)
        draw.line([(366 + 174 * k, y), (366 + 374 * k, y)], fill=rope, width=5)
    x, y = 1180, 800
    for i in range(8):
        a = i * math.pi / 4 + 0.2
        draw.line([(x, y), (x + math.cos(a) * 150, y + math.sin(a) * 150)], fill=dim(wood, 0.6), width=15)
    draw.ellipse((x - 116, y - 116, x + 116, y + 116), outline=dim(wood, 1.4), width=22)
    draw.ellipse((x - 26, y - 26, x + 26, y + 26), fill=GOLD)
    draw.rectangle((x - 40, 900, x + 40, 1060), fill=dim(wood, 0.66))


def open_sea(top, bottom, water, tilt: int, rnd: random.Random, lights: int) -> Image.Image:
    """
    Небо и море; tilt наклоняет горизонт, когда корабль сбился с курса
    """
    image = gradient(top, bottom)
    draw = ImageDraw.Draw(image)
    if lights:
        stars(draw, rnd, 560, lights)
    draw.polygon([(0, 600 - tilt), (1920, 600 + tilt), (1920, 1080), (0, 1080)], fill=water)
    for _ in range(80):
        x, k = rnd.randint(-60, 1900), rnd.random()
        y = 612 + 160 * k + tilt * (x - 960) / 960
        draw.line([(x, y), (x + 60 + 130 * k, y + tilt * 0.08)], fill=dim(water, rnd.uniform(0.75, 1.6)), width=int(4 + 6 * k))
    return image


def frigate_sunset(rnd: random.Random) -> Image.Image:
    """
    Вечерняя вахта: вода как масло
    """
    image = open_sea((104, 88, 150), (252, 178, 112), (168, 112, 124), 0, rnd, 0)
    draw = ImageDraw.Draw(image)
    draw.chord((760, 470, 1020, 730), 180, 360, fill=(255, 226, 150))
    for i in range(6):
        draw.line([(800 + i * 8, 620 + i * 14), (980 - i * 8, 620 + i * 14)], fill=(255, 208, 138), width=8)
    frigate_deck(draw, (118, 80, 66), (84, 62, 66))
    return glow(image, (890, 590), 560, (110, 60, 24), 0.7)


def frigate_night(rnd: random.Random, tilt: int) -> Image.Image:
    """
    Глухая полночь: берега нет ни с одной стороны
    """
    image = open_sea((10, 14, 38), (34, 46, 88), (22, 34, 66), tilt, rnd, 110)
    draw = ImageDraw.Draw(image)
    # Созвездие, по которому правят: при сбитом курсе оно уезжает
    for x, y in ((900, 160), (980, 210), (1060, 200), (1130, 270), (1240, 260), (1250, 350), (1140, 360)):
        x, y = x + tilt * 5, y + tilt * (x - 960) / 700
        draw.ellipse((x - 11, y - 11, x + 11, y + 11), fill=(255, 246, 210))
    frigate_deck(draw, (54, 46, 62), (34, 32, 50))
    draw.rectangle((1424, 560, 1480, 650), fill=(255, 214, 130))
    draw.rectangle((1410, 546, 1494, 562), fill=(62, 50, 56))
    return glow(image, (1452, 610), 400, (170, 110, 40), 0.8)


def frigate_dark(rnd: random.Random, tilt: int) -> Image.Image:
    """
    Перед рассветом: серое небо и одна меловая черта
    """
    image = open_sea((62, 70, 94), (128, 134, 148), (78, 90, 112), tilt, rnd, 14)
    draw = ImageDraw.Draw(image)
    draw.line([(300, 584 - tilt * 0.7), (1700, 584 + tilt * 0.76)], fill=(226, 218, 206), width=13)
    frigate_deck(draw, (80, 70, 74), (54, 52, 64))
    return image


def frigate_dawn(rnd: random.Random) -> Image.Image:
    """
    Рассвет: солнце вышло целиком, мокрое
    """
    image = open_sea((130, 170, 216), (254, 208, 170), (116, 142, 176), 0, rnd, 0)
    draw = ImageDraw.Draw(image)
    draw.ellipse((800, 390, 1010, 600), fill=(255, 238, 176))
    for i in range(9):
        draw.line([(810 + i * 7, 616 + i * 9), (1000 - i * 7, 616 + i * 9)], fill=(255, 230, 176), width=7)
    frigate_deck(draw, (156, 116, 86), (112, 86, 76))
    draw.polygon([(1500, 780), (1720, 780), (1700, 980), (1520, 980)], fill=(128, 86, 60))
    for y in (820, 930):
        draw.rectangle((1496, y, 1722, y + 20), fill=(92, 84, 92))
    return glow(image, (905, 490), 640, (100, 70, 36), 0.7)


def cradle_sea(rnd: random.Random) -> Image.Image:
    """
    Тёмный исход «Паллады»: вечный полдень, море одинаковое со всех сторон
    """
    image = open_sea((92, 176, 236), (236, 244, 226), (62, 146, 190), 0, rnd, 0)
    draw = ImageDraw.Draw(image)
    draw.ellipse((880, 70, 1040, 230), fill=(255, 248, 206))
    frigate_deck(draw, (206, 164, 110), (166, 132, 96))
    draw.polygon(curve([(1430, 560), (1520, 680), (1660, 720), (1800, 680), (1890, 560), (1870, 730), (1660, 820), (1450, 730)]), fill=(250, 240, 214))
    for x in (1430, 1890):
        draw.line([(x, 560), (1660, 120)], fill=(226, 204, 158), width=9)
    return glow(image, (960, 150), 900, (76, 64, 24), 0.7)


# Какая картинка — вид того же места
def tile_stove(draw: ImageDraw.ImageDraw, x: int, foot: int, w: int, h: int, color, lines: int = 0, fire: bool = False) -> None:
    """
    Изразцовая печь: левый край x, низ foot. На изразцах может быть сколько угодно надписей
    """
    draw.rectangle((x - 20, foot - h, x + w + 20, foot - h + 44), fill=dim(color, 0.8))
    draw.rectangle((x, foot - h + 44, x + w, foot), fill=color)
    for a in range(x, x + w + 1, w // 4):
        draw.line([(a, foot - h + 44), (a, foot - 20)], fill=dim(color, 0.78), width=7)
    for b in range(foot - h + 44, foot, w // 4):
        draw.line([(x, b), (x + w, b)], fill=dim(color, 0.78), width=7)
    draw.rectangle((x - 20, foot - 26, x + w + 20, foot), fill=dim(color, 0.66))
    for i in range(lines):
        a, b = x + 24 + (i * 97) % (w // 2), foot - h + 80 + i * 46
        points = [(a + k * 15, b + (9 if k % 2 else -7)) for k in range(9 + i % 4)]
        draw.line(points, fill=(58, 62, 108), width=8)
    mid = x + w // 2
    draw.rectangle((mid - 66, foot - 176, mid + 66, foot - 46), fill=(44, 32, 38))
    if fire:
        flame(draw, mid, foot - 50, 96)


def writer_room(rnd: random.Random, is_night: bool) -> Image.Image:
    """
    Комната Булгакова: печь, стол, рукопись. Ночью горит огонь, утром рукопись цела
    """
    image = gradient((54, 48, 66), (38, 32, 46)) if is_night else gradient((178, 178, 176), (146, 140, 142))
    draw = ImageDraw.Draw(image)
    wall = (60, 52, 72) if is_night else (164, 162, 164)
    for x in range(30, 1920, 130):
        draw.rectangle((x, 0, x + 46, 720), fill=dim(wall, 0.92))
    boards(draw, 720, (78, 58, 54) if is_night else (150, 116, 92))
    window(draw, (780, 130, 1080, 520), (30, 36, 66) if is_night else (222, 228, 232), (92, 74, 70))
    tile_stove(draw, 180, 860, 360, 740, (150, 150, 158) if is_night else (232, 232, 230), fire=is_night)
    for x0 in (1240, 1500):
        draw.rectangle((x0, 150, x0 + 230, 540), fill=(86, 60, 52))
        for y in (170, 292, 414):
            for x in range(x0 + 14, x0 + 206, 30):
                draw.rectangle((x, y + rnd.randint(0, 22), x + 24, y + 104), fill=rnd.choice(((132, 70, 62), (74, 92, 98), (166, 140, 92), (96, 78, 104))))
    draw.polygon([(960, 690), (1680, 690), (1760, 780), (900, 780)], fill=(122, 84, 62))
    draw.rectangle((930, 780, 970, 1010), fill=(92, 62, 50))
    draw.rectangle((1690, 780, 1730, 1010), fill=(92, 62, 50))
    draw.rectangle((1530, 600, 1550, 716), fill=GOLD)
    draw.polygon([(1470, 612), (1610, 612), (1580, 540), (1500, 540)], fill=(66, 122, 92))
    if is_night:
        return glow(image, (360, 780), 640, (200, 104, 36), 0.9)

    for i in range(6):
        draw.polygon([(1150 - i * 2, 716 - i * 9), (1370 - i * 2, 712 - i * 9), (1390 - i * 2, 748 - i * 9), (1140 - i * 2, 752 - i * 9)], fill=(250 - i % 2 * 26, 246 - i % 2 * 26, 232 - i % 2 * 26))
    draw.line([(1262, 662), (1254, 750)], fill=(150, 60, 56), width=8)
    return glow(image, (930, 330), 560, (60, 56, 44), 0.7)


def night_city(draw: ImageDraw.ImageDraw, rnd: random.Random, foot: int) -> None:
    """
    Тёмные дома на краю площади, кое-где горит окно
    """
    x = -20
    while x < 1920:
        w, h = rnd.randint(130, 230), rnd.randint(190, 400)
        draw.rectangle((x, foot - h, x + w, foot), fill=rnd.choice(((34, 34, 58), (42, 38, 64), (30, 32, 52))))
        for a in range(x + 24, x + w - 30, 48):
            for b in range(foot - h + 28, foot - 40, 66):
                draw.rectangle((a, b, a + 22, b + 34), fill=(222, 176, 92) if rnd.random() < 0.1 else (54, 54, 82))
        x += w + rnd.randint(4, 24)


POSTERS = (470, 790, 1130, 1450)


def poster_square(rnd: random.Random) -> Image.Image:
    """
    Хаб Булгакова: полночь, площадь и афишная тумба, а справа начинается лунная дорожка
    """
    image = gradient((18, 20, 48), (52, 50, 88))
    draw = ImageDraw.Draw(image)
    stars(draw, rnd, 260, 46)
    night_city(draw, rnd, 640)
    draw.rectangle((0, 640, 1920, 1080), fill=(62, 60, 92))
    for y in range(650, 1080, 44):
        for x in range(-60 + (y // 44 % 2) * 60, 1920, 120):
            draw.ellipse((x, y, x + 108, y + 36), fill=dim((78, 74, 110), rnd.uniform(0.82, 1.1)))
    draw.polygon([(1600, 1080), (1920, 1080), (1920, 700), (1846, 240), (1814, 240), (1730, 640)], fill=(196, 202, 226))
    draw.ellipse((1742, 60, 1890, 208), fill=(246, 240, 214))
    draw.ellipse((280, 760, 1640, 880), fill=(34, 32, 56))
    draw.rectangle((310, 180, 1610, 810), fill=(58, 92, 84))
    for k in range(9):
        draw.rectangle((310 + k * 14, 180, 324 + k * 14, 810), fill=dim((58, 92, 84), 0.55 + k * 0.05))
        draw.rectangle((1596 - k * 14, 180, 1610 - k * 14, 810), fill=dim((58, 92, 84), 0.5 + k * 0.05))
    draw.rectangle((280, 170, 1640, 206), fill=(178, 142, 78))
    draw.rectangle((280, 790, 1640, 830), fill=(44, 66, 64))
    draw.polygon(curve([(262, 172), (420, 96), (760, 50), (960, 26), (1160, 50), (1500, 96), (1658, 172)]), fill=(44, 72, 70))
    draw.ellipse((930, 0, 990, 48), fill=GOLD)
    for x in POSTERS:
        draw.rectangle((x - 138, 217, x + 138, 583), fill=(38, 60, 58))
    draw.rectangle((120, 380, 134, 780), fill=(28, 26, 42))
    draw.polygon([(92, 380), (162, 380), (150, 300), (104, 300)], fill=(255, 226, 150))
    return glow(glow(image, (128, 340), 260, (150, 104, 40), 0.8), (1816, 136), 420, (70, 74, 90), 0.8)


def moon_way(draw: ImageDraw.ImageDraw, narrow: int, wide: int) -> None:
    """
    Дорога из лунного света: у горизонта узкая, у ног широкая
    """
    for k, color in ((1.25, (112, 120, 168)), (1, (190, 198, 226)), (0.6, (228, 232, 244))):
        draw.polygon(curve([(960 - narrow * k, 300), (930 - wide * 0.3 * k, 620), (960 - wide * k, 1080), (960 + wide * k, 1080),
                            (1010 + wide * 0.3 * k, 620), (960 + narrow * k, 300)]), fill=color)


def moon_path(rnd: random.Random) -> Image.Image:
    """
    Лунная дорожка к другим писателям висит в пустоте, тучи уже близко
    """
    image = gradient((14, 16, 42), (36, 36, 72))
    draw = ImageDraw.Draw(image)
    stars(draw, rnd, 900, 80)
    moon_way(draw, 16, 330)
    draw.ellipse((840, 60, 1080, 300), fill=(248, 242, 218))
    for _ in range(40):
        x, y, r = rnd.gauss(1290, 170), rnd.gauss(210, 60), rnd.randint(50, 110)
        draw.ellipse((x - r, y - r * 0.6, x + r, y + r * 0.6), fill=rnd.choice(((44, 44, 74), (56, 54, 88), (36, 36, 62))))
    return glow(image, (960, 180), 520, (84, 86, 100), 0.9)


def moon_road(rnd: random.Random) -> Image.Image:
    """
    Светлый исход «Мастера»: двое идут и спорят, впереди собака
    """
    image = gradient((26, 32, 74), (80, 84, 132))
    draw = ImageDraw.Draw(image)
    stars(draw, rnd, 420, 60)
    draw.polygon([(0, 700), (420, 560), (800, 640), (1200, 600), (1560, 540), (1920, 660), (1920, 1080), (0, 1080)], fill=(50, 52, 92))
    moon_way(draw, 24, 420)
    draw.ellipse((800, 40, 1120, 360), fill=(250, 246, 226))
    person(draw, 890, 880, 290, (150, 66, 84))
    person(draw, 1030, 886, 276, (76, 84, 140))
    draw.polygon(curve([(916, 540), (930, 506), (984, 500), (1004, 530), (996, 566), (924, 566)]), fill=(58, 50, 62))
    draw.polygon([(976, 512), (988, 462), (1014, 506)], fill=(58, 50, 62))
    for x in (0, 1600):
        draw.rectangle((x, 780, x + 320, 1080), fill=(196, 188, 178))
        draw.rectangle((x + 120, 200, x + 210, 800), fill=(214, 206, 196))
        draw.rectangle((x + 92, 170, x + 238, 220), fill=(228, 220, 208))
    return glow(image, (960, 200), 640, (90, 90, 96), 1.0)


def blizzard_gate(rnd: random.Random) -> Image.Image:
    """
    Ворота больницы в метель, качается один фонарь
    """
    image = gradient((46, 54, 88), (108, 120, 156))
    draw = ImageDraw.Draw(image)
    draw.rectangle((1080, 280, 1800, 800), fill=(72, 72, 98))
    draw.polygon([(1040, 290), (1440, 130), (1840, 290)], fill=(196, 206, 226))
    for i, x in enumerate((1150, 1330, 1510, 1690)):
        draw.rectangle((x, 420, x + 84, 560), fill=(246, 206, 120) if i in (0, 2) else (54, 58, 86))
        draw.line([(x + 42, 420), (x + 42, 560)], fill=(50, 48, 66), width=9)
    snow_ground(draw, 760, rnd)
    for x in (520, 900):
        draw.rectangle((x, 380, x + 44, 850), fill=(70, 54, 56))
        draw.ellipse((x - 14, 346, x + 58, 402), fill=(222, 230, 242))
    draw.line([(540, 400), (920, 400)], fill=(70, 54, 56), width=26)
    draw.line([(732, 408), (760, 480)], fill=(40, 34, 44), width=8)
    draw.polygon([(724, 480), (798, 480), (812, 580), (712, 580)], fill=(255, 224, 140))
    for _ in range(160):
        x, y, w = rnd.randint(0, 1900), rnd.randint(0, 1060), rnd.randint(30, 120)
        draw.line([(x, y), (x + w, y - w * 0.24)], fill=(214, 222, 238), width=rnd.randint(4, 8))
    return glow(image, (762, 530), 340, (170, 120, 44), 1.0)


def hospital(draw: ImageDraw.ImageDraw, wall, floor) -> None:
    """
    Стены больницы: снизу крашеная панель, сверху побелка
    """
    draw.rectangle((0, 420, 1920, 740), fill=wall)
    draw.rectangle((0, 408, 1920, 428), fill=dim(wall, 0.7))
    boards(draw, 740, floor)


def doctor_hall(rnd: random.Random) -> Image.Image:
    """
    Коридор: больные сидят на узлах до самой печки
    """
    image = gradient((196, 194, 182), (170, 166, 156))
    draw = ImageDraw.Draw(image)
    hospital(draw, (110, 134, 130), (132, 104, 84))
    draw.rectangle((820, 170, 1100, 740), fill=(228, 226, 214))
    draw.rectangle((844, 194, 1076, 740), fill=(246, 240, 222))
    draw.rectangle((1040, 460, 1060, 500), fill=GOLD)
    window(draw, (180, 130, 440, 380), (60, 70, 110), (214, 208, 196))
    window(draw, (1480, 130, 1740, 380), (60, 70, 110), (214, 208, 196))
    for i in range(16):
        x = 60 + i * 122
        if 780 < x < 1130:
            continue
        coat = rnd.choice(((112, 78, 62), (86, 84, 100), (132, 104, 70), (92, 64, 72), (74, 90, 84)))
        sitting(draw, x, 850 + (i % 2) * 90, 190, coat)
        if i % 3 == 0:
            draw.ellipse((x + 60, 850 + (i % 2) * 90, x + 170, 940 + (i % 2) * 90), fill=(176, 148, 112))
    draw.polygon([(944, 40), (976, 40), (1010, 110), (910, 110)], fill=(255, 232, 170))
    return glow(image, (960, 120), 620, (80, 62, 28), 0.7)


def doctor_room(rnd: random.Random) -> Image.Image:
    """
    Кабинет врача: стол с журналом, умывальник, а над ним зеркало
    """
    image = gradient((168, 170, 166), (132, 134, 138))
    draw = ImageDraw.Draw(image)
    hospital(draw, (92, 118, 118), (116, 90, 76))
    window(draw, (160, 120, 460, 480), (46, 56, 94), (206, 200, 190))
    draw.rectangle((620, 130, 1010, 700), fill=(214, 212, 204))
    for y in (170, 300, 430, 560):
        draw.rectangle((640, y, 990, y + 108), fill=(128, 146, 150))
        for x in range(660, 970, 44):
            draw.rectangle((x, y + 38, x + 28, y + 104), fill=rnd.choice(((92, 60, 40), (196, 190, 160), (70, 96, 84), (176, 200, 206))))
    draw.rectangle((1230, 110, 1560, 560), fill=(150, 116, 74))
    draw.rectangle((1256, 136, 1534, 534), fill=(186, 208, 216))
    draw.polygon([(1290, 136), (1400, 136), (1270, 420), (1256, 420)], fill=(222, 236, 240))
    draw.ellipse((1250, 640, 1540, 720), fill=(240, 240, 236))
    draw.rectangle((1370, 690, 1420, 900), fill=(224, 224, 220))
    draw.polygon([(140, 800), (980, 800), (1060, 890), (80, 890)], fill=(120, 82, 60))
    for x in (110, 1000):
        draw.rectangle((x, 890, x + 34, 1070), fill=(92, 62, 48))
    draw.polygon([(420, 806), (560, 818), (560, 868), (400, 858)], fill=(250, 246, 230))
    draw.polygon([(560, 818), (706, 806), (726, 858), (560, 868)], fill=(242, 236, 216))
    for k in range(4):
        draw.line([(430, 822 + k * 9), (544, 832 + k * 9)], fill=(120, 120, 140), width=4)
    draw.rectangle((236, 700, 252, 820), fill=(96, 74, 54))
    draw.polygon([(176, 712), (312, 712), (284, 640), (204, 640)], fill=(80, 140, 104))
    return glow(image, (246, 740), 420, (150, 118, 50), 0.9)


def surgery_room(rnd: random.Random) -> Image.Image:
    """
    Операционная: один круг света над столом, остальное темно
    """
    image = gradient((40, 46, 60), (26, 28, 40))
    draw = ImageDraw.Draw(image)
    for x in range(0, 1920, 96):
        draw.line([(x, 0), (x, 720)], fill=(52, 60, 74), width=6)
    for y in range(0, 720, 96):
        draw.line([(0, y), (1920, y)], fill=(52, 60, 74), width=6)
    draw.rectangle((0, 720, 1920, 1080), fill=(48, 48, 60))
    draw.polygon([(880, 170), (1040, 170), (1500, 860), (420, 860)], fill=(92, 98, 104))
    draw.polygon([(860, 120), (1060, 120), (1110, 200), (810, 200)], fill=(196, 200, 200))
    draw.line([(960, 0), (960, 124)], fill=(120, 124, 130), width=14)
    draw.polygon([(560, 700), (1360, 700), (1420, 790), (500, 790)], fill=(238, 240, 240))
    draw.rectangle((560, 790, 1360, 850), fill=(206, 210, 214))
    for x in (640, 1240):
        draw.rectangle((x, 850, x + 40, 1040), fill=(130, 136, 146))
    for x, h in ((420, 470), (1500, 450), (1640, 430)):
        person(draw, x, 940, h, (196, 200, 206))
    draw.rectangle((1470, 740, 1720, 766), fill=(176, 182, 190))
    for i in range(5):
        draw.line([(1500 + i * 44, 734), (1524 + i * 44, 708)], fill=(236, 240, 244), width=9)
    return glow(image, (960, 560), 460, (150, 146, 116), 0.9)


def doctor_bed(rnd: random.Random) -> Image.Image:
    """
    Светлый исход «Записок»: врач лежит, под головой полотенце с петухом, лампа не погашена
    """
    image = gradient((92, 84, 96), (66, 58, 72))
    draw = ImageDraw.Draw(image)
    hospital(draw, (84, 96, 100), (96, 74, 64))
    window(draw, (260, 120, 560, 470), (52, 60, 104), (176, 168, 160))
    draw.rectangle((700, 740, 1660, 880), fill=(232, 230, 226))
    for x in (690, 1640):
        draw.rectangle((x, 520, x + 26, 980), fill=(150, 146, 150))
    draw.polygon(curve([(1000, 760), (1080, 660), (1340, 640), (1560, 690), (1650, 790), (1650, 900), (980, 900)]), fill=(134, 104, 86))
    draw.polygon([(720, 690), (1000, 676), (1010, 780), (724, 790)], fill=(250, 246, 236))
    draw.polygon(curve([(760, 740), (780, 706), (806, 724), (836, 700), (846, 736), (812, 764), (774, 762)]), fill=(196, 48, 46))
    draw.polygon([(836, 702), (858, 690), (852, 716)], fill=(196, 48, 46))
    draw.ellipse((890, 610, 1004, 730), fill=(222, 196, 180))
    draw.pieslice((886, 600, 1008, 720), 170, 330, fill=(150, 112, 70))
    person(draw, 480, 950, 420, (196, 198, 204))
    person(draw, 330, 960, 440, (206, 206, 204))
    draw.rectangle((570, 800, 680, 826), fill=(120, 84, 62))
    draw.rectangle((612, 700, 630, 800), fill=(110, 84, 60))
    draw.polygon([(560, 706), (682, 706), (658, 636), (584, 636)], fill=(255, 222, 140))
    return glow(image, (622, 690), 560, (190, 130, 54), 0.9)


def doctor_white(rnd: random.Random) -> Image.Image:
    """
    Тёмный исход «Записок»: белый кабинет без теней, очередь ровная, в зеркале кто-то заперт
    """
    image = gradient((250, 252, 252), (224, 232, 236))
    draw = ImageDraw.Draw(image)
    draw.rectangle((0, 740, 1920, 1080), fill=(214, 224, 230))
    for x in range(0, 1920, 120):
        draw.line([(x, 740), (960 + (x - 960) * 1.8, 1080)], fill=(192, 206, 214), width=6)
    for i in range(9):
        person(draw, 90 + i * 118, 830, 260, (146, 162, 176), (206, 198, 194))
    draw.rectangle((1230, 130, 1640, 720), fill=(176, 190, 200))
    draw.rectangle((1262, 162, 1608, 688), fill=(70, 86, 110))
    person(draw, 1436, 690, 430, (150, 160, 176), (196, 180, 172))
    for x in (1350, 1526):
        draw.ellipse((x - 26, 350, x + 26, 402), fill=(206, 188, 178))
        draw.line([(x, 390), (1436 + (x - 1436) * 0.5, 470)], fill=(150, 160, 176), width=26)
    draw.polygon([(1000, 780), (1240, 780), (1270, 840), (970, 840)], fill=(250, 252, 252))
    draw.polygon([(1040, 760), (1180, 756), (1190, 790), (1040, 794)], fill=(232, 236, 240))
    return glow(image, (900, 200), 800, (40, 44, 46), 0.6)


def turbin_room(draw: ImageDraw.ImageDraw, rnd: random.Random, wall, floor) -> None:
    """
    Дом на спуске: обои, высокие двери, кремовые шторы
    """
    for x in range(20, 1920, 100):
        draw.line([(x, 0), (x, 720)], fill=dim(wall, 0.9), width=26)
    boards(draw, 720, floor)


def empty_house(rnd: random.Random) -> Image.Image:
    """
    Пустой дом Турбиных: снег под окном и холодная печь с остатком надписи
    """
    image = gradient((92, 98, 122), (74, 76, 100))
    draw = ImageDraw.Draw(image)
    turbin_room(draw, rnd, (90, 94, 118), (96, 88, 98))
    window(draw, (180, 120, 520, 560), (150, 166, 200), (110, 106, 122))
    draw.polygon(curve([(100, 860), (220, 780), (420, 770), (600, 830), (640, 880), (80, 890)]), fill=(222, 230, 242))
    tile_stove(draw, 780, 880, 400, 820, (206, 212, 222))
    draw.line([(1010 + k * 14, 566 + (8 if k % 2 else -8)) for k in range(11)], fill=(60, 66, 116), width=9)
    draw.line([(1024 + k * 14, 598 + (7 if k % 2 else -7)) for k in range(8)], fill=(60, 66, 116), width=8)
    draw.rectangle((1420, 170, 1700, 740), fill=(116, 108, 120))
    draw.rectangle((1446, 196, 1674, 440), fill=(98, 92, 106))
    draw.rectangle((1446, 470, 1674, 716), fill=(98, 92, 106))
    draw.polygon([(1340, 960), (1440, 900), (1520, 930), (1430, 990)], fill=(84, 70, 74))
    return glow(image, (350, 330), 520, (50, 58, 80), 0.8)


def lamp_shade(draw: ImageDraw.ImageDraw, x: int, y: int) -> None:
    """
    Висячая лампа под абажуром с бахромой
    """
    draw.line([(x, 0), (x, y)], fill=(90, 66, 54), width=10)
    draw.polygon(curve([(x - 60, y), (x - 170, y + 120), (x + 170, y + 120), (x + 60, y)]), fill=(224, 146, 76))
    for a in range(x - 150, x + 151, 30):
        draw.line([(a, y + 116), (a, y + 148)], fill=(196, 110, 60), width=9)


def turbin_table(rnd: random.Random, is_museum: bool = False) -> Image.Image:
    """
    Стол под лампой: скатерть, синий сервиз, кремовые шторы. В музее тот же стол за шнурком
    """
    image = gradient((150, 112, 92), (116, 82, 74)) if not is_museum else gradient((206, 196, 180), (180, 168, 156))
    draw = ImageDraw.Draw(image)
    turbin_room(draw, rnd, (138, 98, 84) if not is_museum else (196, 184, 168), (122, 82, 62))
    for x in (120, 1380):
        window(draw, (x + 60, 110, x + 360, 560), (36, 42, 78) if not is_museum else (226, 226, 222), (96, 70, 60))
        for a, b in ((x, 1), (x + 420, -1)):
            draw.polygon(curve([(a - 40 * b, 60), (a + 130 * b, 66), (a + 70 * b, 330), (a + 20 * b, 460), (a + 64 * b, 730), (a - 50 * b, 730)]), fill=(240, 224, 190))
    tile_stove(draw, 820, 740, 280, 680, (234, 230, 222), lines=8, fire=not is_museum)
    if is_museum:
        draw.rectangle((806, 76, 1114, 530), outline=(150, 190, 206), width=16)
    lamp_shade(draw, 960, 150)
    draw.polygon([(420, 740), (1500, 740), (1640, 860), (280, 860)], fill=(250, 246, 236))
    draw.rectangle((280, 856, 1640, 960), fill=(226, 218, 204))
    for i in range(8):
        x = 450 + i * 145
        draw.ellipse((x - 50, 776, x + 50, 812), fill=(214, 224, 238))
        draw.rectangle((x - 22, 742, x + 22, 790), fill=(58, 88, 156))
    if is_museum:
        for x in (120, 700, 1220, 1800):
            draw.rectangle((x - 12, 800, x + 12, 1050), fill=GOLD)
            draw.ellipse((x - 24, 776, x + 24, 824), fill=GOLD)
        for x in (120, 700, 1220):
            draw.line(curve([(x, 830), (x + 270, 940), (x + 560, 830)]), fill=(150, 34, 52), width=24)
        for x in (520, 960, 1400):
            draw.rectangle((x - 60, 900, x + 60, 946), fill=(252, 250, 244), outline=(120, 100, 80), width=5)
        return glow(image, (960, 260), 900, (50, 46, 34), 0.7)

    return glow(image, (960, 420), 720, (150, 88, 30), 0.9)


def bedroom_door(rnd: random.Random) -> Image.Image:
    """
    Коридор и белая дверь спальни, под ней полоска света
    """
    image = gradient((72, 60, 76), (50, 42, 58))
    draw = ImageDraw.Draw(image)
    turbin_room(draw, rnd, (66, 54, 72), (74, 56, 58))
    draw.rectangle((700, 90, 1220, 800), fill=(196, 188, 182))
    draw.rectangle((740, 130, 1180, 800), fill=(236, 232, 226))
    for box in ((780, 180, 940, 430), (980, 180, 1140, 430), (780, 480, 940, 750), (980, 480, 1140, 750)):
        draw.rectangle(box, outline=(196, 188, 182), width=14)
    draw.ellipse((1138, 452, 1172, 488), fill=GOLD)
    draw.polygon([(740, 794), (1180, 794), (1300, 880), (620, 880)], fill=(240, 196, 110))
    # Имя на косяке: мелкие зарубки, прочесть нельзя
    for i in range(7):
        draw.line([(712, 560 + i * 17), (732, 554 + i * 17 + rnd.randint(-3, 3))], fill=(96, 70, 62), width=6)
    draw.rectangle((330, 640, 520, 664), fill=(110, 78, 62))
    draw.rectangle((412, 664, 438, 860), fill=(96, 66, 54))
    draw.rectangle((416, 540, 434, 640), fill=(246, 240, 220))
    flame(draw, 425, 540, 46)
    return glow(glow(image, (960, 840), 420, (150, 96, 34), 0.8), (425, 520), 300, (150, 96, 36), 0.8)


def new_house(rnd: random.Random) -> Image.Image:
    """
    Светлый исход «Белой гвардии»: печь вымыта, ребёнок пишет на ней первую строку
    """
    image = gradient((226, 206, 172), (200, 172, 138))
    draw = ImageDraw.Draw(image)
    turbin_room(draw, rnd, (216, 194, 160), (160, 116, 82))
    window(draw, (180, 120, 520, 560), (232, 240, 244), (236, 228, 212))
    tile_stove(draw, 780, 880, 400, 820, (248, 248, 244), fire=True)
    draw.line([(1010 + k * 14, 566 + (8 if k % 2 else -8)) for k in range(11)], fill=(60, 66, 116), width=9)
    draw.line([(800 + k * 16, 640 + (10 if k % 2 else -8)) for k in range(6)], fill=(44, 40, 52), width=12)
    person(draw, 730, 930, 270, (196, 92, 74))
    draw.ellipse((694, 640, 766, 706), fill=(120, 84, 64))
    draw.line([(752, 760), (806, 660)], fill=(196, 92, 74), width=22)
    person(draw, 1330, 940, 430, (116, 96, 120))
    sitting(draw, 1580, 940, 250, (120, 110, 90))
    for x, c in ((1240, (186, 150, 104)), (1410, (146, 120, 140))):
        draw.ellipse((x - 70, 900, x + 70, 1010), fill=c)
        draw.polygon([(x - 26, 912), (x, 868), (x + 26, 912)], fill=dim(c, 0.8))
    draw.ellipse((420, 880, 560, 960), fill=(150, 160, 170))
    return glow(image, (350, 330), 640, (60, 48, 22), 0.8)


def institute_hall(rnd: random.Random, is_dawn: bool = False) -> Image.Image:
    """
    Вестибюль нового института: колонны, натёртый пол и ящик
    """
    image = gradient((186, 204, 196), (156, 176, 170)) if not is_dawn else gradient((248, 214, 176), (222, 190, 164))
    draw = ImageDraw.Draw(image)
    window(draw, (720, 100, 1200, 470), (212, 230, 236) if not is_dawn else (255, 236, 190), (232, 234, 226))
    for x in (120, 420, 1420, 1720):
        draw.rectangle((x, 60, x + 90, 740), fill=(236, 238, 230))
        draw.rectangle((x + 60, 60, x + 90, 740), fill=(206, 212, 204))
        draw.rectangle((x - 20, 40, x + 110, 80), fill=(222, 226, 216))
    draw.rectangle((0, 740, 1920, 1080), fill=(176, 160, 132))
    for i in range(-6, 14):
        for k in range(4):
            if (i + k) % 2:
                a, b = 960 + (i - 4) * (150 + k * 52), 960 + (i - 3) * (150 + k * 52)
                c, d = 960 + (i - 3) * (202 + k * 52), 960 + (i - 4) * (202 + k * 52)
                draw.polygon([(a, 740 + k * 85), (b, 740 + k * 85), (c, 825 + k * 85), (d, 825 + k * 85)], fill=(120, 104, 92))
    if is_dawn:
        draw.polygon([(700, 700), (1240, 700), (1300, 770), (640, 770)], fill=(134, 92, 66))
        draw.rectangle((640, 770, 1300, 800), fill=(108, 72, 54))
        draw.polygon([(860, 712), (1060, 706), (1080, 756), (850, 762)], fill=(252, 250, 240))
        for k in range(2):
            draw.line([(890 + k * 90 + i * 12, 740 + (8 if i % 2 else -6)) for i in range(6)], fill=(50, 54, 110), width=7)
        person(draw, 600, 940, 460, (206, 206, 202))
        person(draw, 1350, 940, 460, (52, 54, 66))
        draw.line(curve([(1500, 1000), (1560, 960), (1620, 1000), (1680, 970), (1720, 940)]), fill=(84, 104, 74), width=20)
        draw.ellipse((1706, 918, 1746, 950), fill=(84, 104, 74))
        draw.ellipse((1712, 936, 1726, 948), fill=(240, 200, 70))
        return glow(image, (960, 280), 720, (80, 54, 20), 0.8)

    draw.polygon([(640, 640), (1180, 640), (1280, 590), (760, 590)], fill=(196, 152, 98))
    draw.rectangle((640, 640, 1180, 960), fill=(178, 132, 82))
    draw.polygon([(1180, 640), (1280, 590), (1280, 890), (1180, 960)], fill=(140, 100, 62))
    for y in (700, 790, 880):
        draw.line([(640, y), (1180, y)], fill=(128, 92, 58), width=9)
    draw.line([(690 + k * 26, 750 + (16 if k % 2 else -14)) for k in range(16)], fill=(250, 250, 244), width=12)
    draw.line([(760 + k * 26, 836 + (14 if k % 2 else -12)) for k in range(10)], fill=(250, 250, 244), width=12)
    return glow(image, (960, 280), 640, (44, 48, 44), 0.7)


def ivanov_study(rnd: random.Random) -> Image.Image:
    """
    Кабинет Иванова: лампа, банка с лягушкой, чёрная камера и окно во двор
    """
    image = gradient((132, 142, 138), (102, 110, 112))
    draw = ImageDraw.Draw(image)
    boards(draw, 720, (118, 92, 74))
    window(draw, (740, 110, 1100, 520), (196, 216, 214), (216, 214, 204))
    for x0 in (80, 1420):
        draw.rectangle((x0, 100, x0 + 420, 720), fill=(82, 62, 54))
        for y in (130, 280, 430, 580):
            draw.rectangle((x0 + 20, y, x0 + 400, y + 120), fill=(54, 48, 52))
            for x in range(x0 + 34, x0 + 380, 58):
                draw.rectangle((x, y + 24, x + 42, y + 116), fill=rnd.choice(((132, 172, 150), (176, 190, 160), (150, 160, 176), (120, 96, 76))))
    draw.polygon([(320, 740), (1600, 740), (1700, 850), (220, 850)], fill=(128, 88, 62))
    draw.rectangle((220, 850, 1700, 1000), fill=(100, 68, 52))
    draw.rectangle((560, 590, 740, 790), fill=(178, 210, 204))
    draw.rectangle((560, 660, 740, 790), fill=(126, 176, 160))
    draw.polygon(curve([(590, 780), (596, 720), (650, 690), (706, 720), (714, 780)]), fill=(86, 148, 72))
    for x in (626, 676):
        draw.ellipse((x - 16, 680, x + 16, 712), fill=(230, 214, 110))
    draw.rectangle((1080, 610, 1300, 790), fill=(38, 36, 44))
    draw.rectangle((1150, 540, 1226, 620), fill=(52, 50, 58))
    draw.ellipse((1146, 656, 1234, 744), fill=GOLD)
    draw.ellipse((1166, 676, 1214, 724), fill=(54, 26, 32))
    draw.rectangle((432, 600, 450, 780), fill=GOLD)
    draw.polygon([(360, 616), (522, 616), (492, 530), (390, 530)], fill=(76, 142, 100))
    draw.polygon([(800, 774), (980, 766), (1000, 820), (796, 828)], fill=(248, 246, 234))
    return glow(image, (440, 680), 460, (130, 110, 44), 0.8)


def ray_cellar(rnd: random.Random) -> Image.Image:
    """
    Подвал института: старые камеры под чехлами, одна светит красным
    """
    image = gradient((44, 34, 46), (32, 24, 34))
    draw = ImageDraw.Draw(image)
    for y in range(0, 700, 74):
        for x in range(-60 + (y // 74 % 2) * 80, 1920, 160):
            draw.rectangle((x, y, x + 150, y + 66), fill=dim((66, 52, 62), rnd.uniform(0.8, 1.15)))
    draw.rectangle((0, 700, 1920, 1080), fill=(48, 38, 46))
    for x in (120, 420, 1360, 1640):
        draw.polygon(curve([(x - 20, 860), (x, 560), (x + 90, 500), (x + 190, 560), (x + 220, 860)]), fill=(120, 112, 118))
        draw.line([(x + 60, 580), (x + 40, 850)], fill=(92, 84, 92), width=12)
    draw.rectangle((820, 380, 1100, 640), fill=(28, 24, 32))
    draw.rectangle((910, 290, 1010, 390), fill=(44, 40, 48))
    draw.ellipse((896, 446, 1024, 574), fill=GOLD)
    draw.ellipse((922, 472, 998, 548), fill=(255, 90, 60))
    draw.polygon([(930, 540), (990, 540), (1330, 1060), (590, 1060)], fill=(196, 44, 40))
    draw.polygon([(946, 540), (974, 540), (1130, 1060), (790, 1060)], fill=(250, 100, 70))
    return glow(image, (960, 700), 560, (190, 40, 26), 1.0)


def hens_yard(rnd: random.Random) -> Image.Image:
    """
    Тёмный исход «Роковых яиц»: ровные насесты, на них лежат, яйца в рост человека
    """
    image = gradient((250, 220, 160), (236, 196, 130))
    draw = ImageDraw.Draw(image)
    draw.rectangle((0, 560, 1920, 1080), fill=(214, 182, 118))
    draw.rectangle((0, 420, 1920, 570), fill=(186, 104, 76))
    draw.polygon([(0, 424), (1920, 424), (1860, 340), (60, 340)], fill=(140, 66, 58))
    for row, y in enumerate((610, 740, 890)):
        k = 0.7 + row * 0.2
        draw.rectangle((0, y, 1920, y + 20), fill=(128, 88, 58))
        for i in range(7):
            x = 110 + i * 290 + row * 40
            body = [(x + a * 24 * k, y - 28 * k + math.sin(a * 0.9) * 20 * k) for a in range(9)]
            draw.line(body, fill=rnd.choice(((104, 122, 78), (124, 134, 84), (94, 108, 82))), width=int(46 * k))
            hx, hy = body[-1]
            draw.ellipse((hx - 32 * k, hy - 60 * k, hx + 38 * k, hy + 4 * k), fill=(112, 130, 82))
            draw.ellipse((hx - 16 * k, hy - 84 * k, hx + 14 * k, hy - 48 * k), fill=(206, 54, 48))
            draw.polygon([(hx + 30 * k, hy - 38 * k), (hx + 64 * k, hy - 26 * k), (hx + 30 * k, hy - 14 * k)], fill=(232, 176, 70))
    for x in (300, 960, 1600):
        draw.ellipse((x - 74, 900, x + 74, 1080), fill=(250, 244, 228))
        draw.ellipse((x - 44, 926, x - 6, 990), fill=(255, 255, 250))
    return glow(image, (960, 300), 900, (50, 34, 6), 0.8)


def flat_wall(draw: ImageDraw.ImageDraw, wall, floor) -> None:
    """
    Квартира, в которую на одну ночь поместился дворец: обои кончаются колонной
    """
    for y in range(40, 700, 110):
        for x in range(40 + (y // 110 % 2) * 70, 1920, 140):
            draw.polygon([(x, y - 26), (x + 20, y), (x, y + 26), (x - 20, y)], fill=dim(wall, 0.84))
    boards(draw, 720, floor)


def ball_flat(rnd: random.Random) -> Image.Image:
    """
    Утро после бала: огарки, колонна торчит из кладовой, спят музыканты
    """
    image = gradient((146, 124, 150), (116, 94, 118))
    draw = ImageDraw.Draw(image)
    flat_wall(draw, (138, 114, 142), (112, 80, 72))
    window(draw, (140, 120, 460, 520), (246, 208, 178), (176, 156, 164))
    for x in (1240, 1420, 1590):
        draw.rectangle((x, 40, x + 84, 740), fill=(232, 224, 214))
        draw.rectangle((x + 56, 40, x + 84, 740), fill=(196, 182, 178))
        draw.rectangle((x - 18, 20, x + 102, 62), fill=GOLD)
    draw.rectangle((1180, 0, 1220, 760), fill=(108, 72, 62))
    draw.rectangle((640, 160, 960, 730), fill=(116, 80, 68))
    draw.rectangle((670, 190, 930, 440), fill=(98, 66, 58))
    draw.ellipse((900, 470, 930, 500), fill=GOLD)
    for i, x in enumerate((1060, 1110, 1160, 520, 570)):
        h = 40 + i * 13 % 50
        draw.rectangle((x - 11, 740 - h, x + 11, 740), fill=(240, 232, 210))
    for x in (420, 760, 1130):
        sitting(draw, x, 960, 210, (52, 46, 60))
    draw.ellipse((880, 830, 1040, 980), fill=(176, 60, 58))
    draw.ellipse((896, 822, 1024, 868), fill=(240, 230, 210))
    for _ in range(30):
        x, y = rnd.randint(60, 1860), rnd.randint(780, 1060)
        draw.polygon([(x, y), (x + 22, y - 8), (x + 26, y + 8)], fill=rnd.choice(((206, 80, 96), (232, 200, 110), (240, 236, 226))))
    return glow(image, (300, 320), 620, (110, 66, 40), 0.8)


def flat_hall(rnd: random.Random) -> Image.Image:
    """
    Передняя: пустая вешалка, один белый плащ с тёмно-красной изнанкой и миска
    """
    image = gradient((104, 88, 104), (78, 62, 78))
    draw = ImageDraw.Draw(image)
    flat_wall(draw, (98, 80, 98), (92, 66, 60))
    draw.rectangle((260, 220, 1400, 262), fill=(110, 74, 58))
    for x in range(330, 1380, 130):
        draw.line([(x, 250), (x, 310), (x + 26, 322)], fill=GOLD, width=13)
    draw.polygon(curve([(860, 300), (760, 420), (700, 760), (690, 900), (960, 930), (1100, 890), (1080, 700), (1000, 420), (930, 300)]), fill=(242, 238, 228))
    draw.polygon(curve([(910, 320), (890, 560), (840, 900), (1000, 926), (1010, 700), (960, 440)]), fill=(132, 26, 38))
    draw.ellipse((520, 910, 700, 990), fill=(150, 92, 62))
    draw.ellipse((540, 906, 680, 954), fill=(196, 146, 108))
    draw.rectangle((1540, 130, 1840, 760), fill=(206, 170, 110))
    draw.rectangle((1540, 130, 1590, 760), fill=(110, 74, 62))
    draw.polygon([(1590, 760), (1840, 760), (1900, 960), (1300, 960)], fill=(210, 172, 112))
    draw.rectangle((170, 760, 220, 940), fill=(70, 74, 96))
    return glow(image, (1690, 460), 560, (170, 120, 50), 0.9)


def palace_balcony(rnd: random.Random) -> Image.Image:
    """
    Балкон дворца в белом полдне: кресло спинкой к нам, собака, лужа, внизу плоский город
    """
    image = gradient((250, 240, 214), (242, 222, 180))
    draw = ImageDraw.Draw(image)
    draw.rectangle((0, 430, 1920, 640), fill=(226, 200, 156))
    for _ in range(54):
        x, y, w = rnd.randint(-20, 1880), rnd.randint(440, 580), rnd.randint(50, 130)
        draw.rectangle((x, y, x + w, y + 60), fill=dim((236, 214, 172), rnd.uniform(0.84, 1.06)))
        draw.rectangle((x + w // 3, y + 22, x + w // 3 + 14, y + 46), fill=(150, 116, 88))
    draw.rectangle((0, 640, 1920, 1080), fill=(224, 206, 178))
    for i in range(-8, 18):
        draw.line([(960 + (i - 5) * 150, 640), (960 + (i - 5) * 380, 1080)], fill=(196, 174, 146), width=8)
    draw.rectangle((0, 600, 1920, 650), fill=(250, 244, 230))
    for x in (40, 500, 1340, 1790):
        draw.rectangle((x, 0, x + 100, 760), fill=(252, 248, 238))
        draw.rectangle((x + 66, 0, x + 100, 760), fill=(214, 200, 180))
        draw.rectangle((x - 24, 740, x + 124, 790), fill=(236, 228, 212))
    draw.polygon(curve([(1000, 960), (980, 900), (1120, 870), (1300, 890), (1340, 950), (1200, 990)]), fill=(110, 30, 42))
    for x, y in ((1120, 890), (1190, 910), (1236, 884)):
        draw.polygon([(x, y), (x + 44, y - 20), (x + 56, y + 16), (x + 16, y + 26)], fill=(176, 112, 74))
    draw.rectangle((760, 560, 1020, 900), fill=(150, 104, 66))
    draw.polygon([(740, 560), (890, 480), (1040, 560)], fill=(170, 122, 78))
    draw.ellipse((836, 430, 944, 550), fill=(156, 148, 140))
    draw.polygon(curve([(520, 960), (540, 880), (640, 860), (730, 890), (750, 960)]), fill=(92, 78, 72))
    draw.ellipse((470, 890, 570, 970), fill=(92, 78, 72))
    for x in (490, 530):
        draw.polygon([(x, 900), (x + 8, 836), (x + 32, 892)], fill=(92, 78, 72))
    draw.rectangle((1130, 700, 1290, 722), fill=(196, 178, 150))
    draw.rectangle((1200, 722, 1222, 860), fill=(176, 158, 132))
    draw.ellipse((1140, 660, 1280, 716), fill=(206, 130, 70))
    draw.ellipse((1154, 664, 1266, 694), fill=(206, 230, 236))
    return glow(image, (960, 200), 800, (30, 28, 18), 0.7)


def judge_hall(rnd: random.Random, is_perfect: bool = False) -> Image.Image:
    """
    Зал суда: кресло на возвышении. В тёмном исходе люстра горит в полную силу и теней нет
    """
    image = gradient((62, 34, 52), (42, 24, 40)) if not is_perfect else gradient((255, 246, 214), (250, 226, 170))
    draw = ImageDraw.Draw(image)
    wall = (74, 40, 60) if not is_perfect else (250, 234, 190)
    for x in range(60, 1920, 220):
        draw.rectangle((x, 60, x + 90, 740), fill=dim(wall, 1.3 if not is_perfect else 0.92))
        draw.rectangle((x - 14, 40, x + 104, 76), fill=GOLD)
    draw.rectangle((0, 740, 1920, 1080), fill=(56, 34, 46) if not is_perfect else (244, 214, 156))
    for k in range(4):
        draw.rectangle((620 - k * 60, 800 + k * 52, 1300 + k * 60, 852 + k * 52), fill=dim((132, 42, 56), 1.15 - k * 0.14))
    draw.polygon([(800, 800), (800, 300), (960, 170), (1120, 300), (1120, 800)], fill=(116, 30, 46))
    draw.polygon([(836, 640), (836, 330), (960, 226), (1084, 330), (1084, 640)], fill=(156, 46, 60))
    draw.rectangle((780, 620, 1140, 690), fill=(170, 54, 66))
    for x in (770, 1112):
        draw.rectangle((x, 540, x + 40, 800), fill=GOLD)
    for i in range(9 if not is_perfect else 15):
        x = (240 + i * 180) if not is_perfect else 540 + i * 60
        y = 700 if not is_perfect else 150 + abs(i - 7) * 4
        draw.rectangle((x - 10, y, x + 10, y + 50), fill=(244, 236, 214))
        flame(draw, x, y, 46)
    if is_perfect:
        draw.line([(960, 0), (960, 190)], fill=GOLD, width=20)
        draw.line([(520, 206), (1400, 206)], fill=GOLD, width=18)
        person(draw, 960, 690, 400, (40, 42, 54))
        for x in range(60, 1920, 128):
            draw.ellipse((x - 44, 960, x + 14, 1070), fill=(236, 206, 180))
            draw.ellipse((x - 6, 954, x + 52, 1064), fill=(244, 218, 196))
        return glow(image, (960, 240), 900, (40, 34, 10), 0.8)

    return glow(image, (960, 520), 700, (150, 66, 34), 0.8)


SAME_PLACE = {
    "garden_gate_night": "garden_gate",
    "malinovka_yard_flowers": "malinovka_yard", "malinovka_yard_bloom": "malinovka_yard",
    "old_house_candle": "old_house",
    "frigate_night_off": "frigate_night", "frigate_dark_off": "frigate_dark",
    "bu_room": "bu_stove", "house_museum": "turbin_table",
}


def scene(name: str) -> Image.Image:
    """
    Собирает фон и превращает его в мозаику
    """
    # Одно место в разном виде рисуется с одним зерном, чтобы менялось только важное
    seed = zlib.crc32(SAME_PLACE.get(name, name).encode())
    painters = {
        "yard": lambda r: yard(r, "start"),
        "yard_lazarus": lambda r: yard(r, "lazarus"),
        "yard_spider": lambda r: yard(r, "spider"),
        "stairs": stairs, "room": room, "square": square, "house": house, "izba": izba,
        "manor": manor, "cell": cell, "dark_room": dark_room, "dacha": dacha,
        "street": street, "barn": barn, "night_sky": night_sky,
        "real_street": real_street, "culture_layer": culture_layer, "yaga_hut": yaga_hut, "church": church, "forge": forge,
        "hut": hut, "parlour": parlour, "inn": inn, "road": road, "avenue": avenue,
        "department": department, "night_square": night_square, "studio": studio,
        "hall": hall, "estate": estate, "meadow": meadow, "station": station, "grave": grave,
        "field": field, "oak_road": oak_road, "sasha_house": sasha_house, "post": post,
        "office": office, "village": village, "salon": salon, "study": study, "sickroom": sickroom,
        "shore": shore, "steppe": steppe, "doss_house": doss_house, "harbour": harbour,
        "ploughland": ploughland, "cliff": cliff, "storm": storm,
        "abyss_study": abyss_study,
        "theatre": theatre,
        "graveside": graveside,
        "dark_house": dark_house,
        "ball": lambda r: ball(r, lit=True),
        "ball_dark": lambda r: ball(r, lit=False),
        "tower": tower,
        "manor_fire": manor_fire,
        "ward": ward,
        "old_cell": lambda r: neat_cell(r, own=False),
        "own_cell": lambda r: neat_cell(r, own=True),
        "blizzard_house": blizzard_house,
        "dead_feast": dead_feast,
        "coffin_church": coffin_church,
        "empty_stage": empty_stage, "backstage": backstage, "lotto_room": lotto_room,
        "old_stage": old_stage, "vanya_office": vanya_office, "forestry": forestry,
        "country_station": country_station, "sisters_parlour": sisters_parlour, "nursery": nursery,
        "fir_avenue": fir_avenue, "dacha_veranda": dacha_veranda, "croquet_lawn": croquet_lawn,
        "white_orchard": white_orchard, "boarded_house": boarded_house,
        "writing_desk": writing_desk,
        "paper_embankment": paper_embankment,
        "baron_vault": baron_vault,
        "mozart_tavern": mozart_tavern,
        "plague_feast": plague_feast,
        "happy_house": happy_house,
        "happy_fortress": happy_fortress,
        "maiden_room": maiden_room,
        "tatyana_room": tatyana_room,
        "dream_hut": dream_hut,
        "mill_field": mill_field,
        "lensky_grave": lensky_grave,
        "happy_end": happy_end,
        "chernomor_garden": chernomor_garden,
        "dadon_capital": dadon_capital,
        "silk_tent": silk_tent,
        "lukomorye": lukomorye,
        "pass_night": pass_night,
        "pass_peaks": pass_peaks,
        "monastery_garden": monastery_garden,
        "storm_slope": storm_slope,
        "two_huts": two_huts,
        "moon_glade": moon_glade,
        "mountain_road": mountain_road,
        "home_village": home_village,
        "fort_room": fort_room,
        "spa_waters": spa_waters,
        "duel_ledge": duel_ledge,
        "inn_gate": inn_gate,
        "castle_ruins": castle_ruins,
        "convent_wall": convent_wall,
        "kazbek_church": kazbek_church,
        "keepers_well": keepers_well,
        "sea_cliff": sea_cliff,
        "sea_cliff_night": sea_cliff_night,
        "cliff_oak": cliff_oak,
        "endless_storm": endless_storm,
        "noon_room": noon_room,
        "garden_gate": garden_gate, "garden_gate_night": lambda r: garden_gate(r, True),
        "agafya_room": agafya_room,
        "agafya_table": agafya_table,
        "golden_noon": golden_noon,
        "agafya_kitchen": agafya_kitchen,
        "uncle_study": uncle_study,
        "aduev_parlour": aduev_parlour,
        "parlour_evening": parlour_evening,
        "wedding_hall": wedding_hall,
        "ravine_bottom": ravine_bottom,
        "flower_slope": flower_slope,
        "frigate_cabin": frigate_cabin,
        "frigate_sunset": frigate_sunset,
        "frigate_dawn": frigate_dawn,
        "cradle_sea": cradle_sea,
        "malinovka_yard": lambda r: malinovka_yard(r, 0),
        "malinovka_yard_flowers": lambda r: malinovka_yard(r, 1),
        "malinovka_yard_bloom": lambda r: malinovka_yard(r, 2),
        "old_house": lambda r: old_hall(r, lit=False),
        "old_house_candle": lambda r: old_hall(r, lit=True),
        "frigate_night": lambda r: frigate_night(r, 0),
        "frigate_night_off": lambda r: frigate_night(r, 46),
        "frigate_dark": lambda r: frigate_dark(r, 0),
        "frigate_dark_off": lambda r: frigate_dark(r, 46),
        "bu_stove": lambda r: writer_room(r, is_night=True),
        "bu_room": lambda r: writer_room(r, is_night=False),
        "poster_square": poster_square, "moon_path": moon_path, "moon_road": moon_road, "blizzard_gate": blizzard_gate, "doctor_hall": doctor_hall,
        "doctor_room": doctor_room, "surgery_room": surgery_room, "doctor_bed": doctor_bed, "doctor_white": doctor_white, "empty_house": empty_house,
        "turbin_table": turbin_table, "bedroom_door": bedroom_door, "new_house": new_house, "institute_hall": institute_hall, "ivanov_study": ivanov_study,
        "ray_cellar": ray_cellar, "hens_yard": hens_yard, "ball_flat": ball_flat, "flat_hall": flat_hall, "palace_balcony": palace_balcony,
        "judge_hall": judge_hall,
        "house_museum": lambda r: turbin_table(r, is_museum=True),
        "institute_dawn": lambda r: institute_hall(r, is_dawn=True),
        "judge_light": lambda r: judge_hall(r, is_perfect=True),
    }
    # Двор во всех вариантах один и тот же, меняются только окна
    layout = random.Random(7 if name.startswith("yard") else seed)
    base = painters[name](layout).filter(ImageFilter.GaussianBlur(3))
    rng = np.random.default_rng(7 if name.startswith("yard") else seed)
    density = 0.16 + edges(base)
    points = scatter(SCENE, density, 7000, rng)
    result = mosaic(base, points, rng).convert("RGB")
    return Image.blend(result, base.convert("RGB"), 0.25)


SCENES = ("real_street", "culture_layer", "yaga_hut", "yard", "yard_lazarus", "yard_spider", "stairs", "room", "square",
          "house", "izba", "manor", "cell", "dark_room", "dacha", "street", "barn", "night_sky",
          "church", "forge", "hut", "parlour", "inn", "road", "avenue", "department",
          "night_square", "studio", "hall", "estate", "meadow", "station", "grave", "field",
          "oak_road", "sasha_house", "post", "office", "village", "salon", "study", "sickroom",
          "shore", "steppe", "doss_house", "harbour", "ploughland", "cliff", "storm",
          "abyss_study", "theatre", "graveside", "dark_house", "ball", "ball_dark", "tower",
          "manor_fire", "ward", "old_cell", "own_cell", "blizzard_house", "dead_feast",
          "coffin_church", "empty_stage", "backstage", "lotto_room", "old_stage", "vanya_office",
          "forestry", "country_station", "sisters_parlour", "nursery", "fir_avenue", "dacha_veranda",
          "croquet_lawn", "white_orchard", "boarded_house",
          "writing_desk", "paper_embankment", "baron_vault", "mozart_tavern", "plague_feast",
          "happy_house", "happy_fortress", "maiden_room", "tatyana_room", "dream_hut",
          "mill_field", "lensky_grave", "happy_end", "chernomor_garden", "dadon_capital",
          "silk_tent", "lukomorye",
          "pass_night", "pass_peaks", "monastery_garden", "storm_slope", "two_huts",
          "moon_glade", "mountain_road", "home_village", "fort_room", "spa_waters",
          "duel_ledge", "inn_gate", "castle_ruins", "convent_wall", "kazbek_church",
          "keepers_well", "sea_cliff", "sea_cliff_night", "cliff_oak", "endless_storm",
          "noon_room", "garden_gate", "garden_gate_night", "agafya_room", "agafya_table", "golden_noon",
          "agafya_kitchen", "uncle_study", "aduev_parlour", "parlour_evening", "wedding_hall",
          "ravine_bottom", "flower_slope", "frigate_cabin", "frigate_sunset", "frigate_dawn",
          "cradle_sea", "malinovka_yard", "malinovka_yard_flowers", "malinovka_yard_bloom",
          "old_house", "old_house_candle", "frigate_night", "frigate_night_off", "frigate_dark",
          "frigate_dark_off",
          "bu_stove", "bu_room", "poster_square", "moon_path", "moon_road", "blizzard_gate",
          "doctor_hall", "doctor_room", "surgery_room", "doctor_bed", "doctor_white", "empty_house",
          "turbin_table", "bedroom_door", "new_house", "institute_hall", "ivanov_study", "ray_cellar",
          "hens_yard", "ball_flat", "flat_hall", "palace_balcony", "judge_hall", "house_museum",
          "institute_dawn", "judge_light")


# Те, кого только вспоминают: портрет в раме и он же под вуалью
RECALLED = ("anna", "anna_veil")


def save(name: str) -> str:
    """
    Рисует одну картинку и кладёт её в игру
    """
    paint = scene if name in SCENES else recalled if name in RECALLED else grown_peak if name in GROWN else portrait
    image = paint(name)
    path = OUT / f"{name}.webp"
    image.save(path, quality=88, method=4)
    return f"{path.name}: {path.stat().st_size // 1024} КБ"


def main() -> None:
    """
    Рисует указанные картинки, а без указаний все
    """
    sys.stdout.reconfigure(encoding="utf-8")
    OUT.mkdir(parents=True, exist_ok=True)
    names = sys.argv[1:] or list(dict.fromkeys([*PEOPLE, *CREATURES, *RECALLED, *GROWN, *SCENES]))
    with ProcessPoolExecutor(max_workers=4) as pool:
        for line in pool.map(save, names):
            print(line)


if __name__ == "__main__":
    main()

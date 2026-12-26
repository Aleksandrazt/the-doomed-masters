"""
Рисует схему писателей docs/relations-map.svg по таблицам из docs/RELATIONS.md
"""

import math
import re
import sys
from html import escape
from pathlib import Path

DOCS = Path(__file__).resolve().parent.parent / "docs"
SOURCE = DOCS / "RELATIONS.md"
TARGET = DOCS / "relations-map.svg"

# Порядок по кругу подобран так, чтобы линии меньше пересекались
ORDER = (
    "Достоевский",
    "Толстой",
    "Чехов",
    "Гончаров",
    "Горький",
    "Платонов",
    "Пушкин",
    "Лермонтов",
    "Андреев",
    "Булгаков",
    "Гоголь",
)
# Имена в таблицах стоят в разных падежах, поэтому ищем по основе
STEMS = {name: name[:5] for name in ORDER} | {"Толстой": "Толст", "Горький": "Горьк"}

WIDTH, HEIGHT = 1400, 1060
CENTER = (WIDTH / 2, 500)
RADIUS = (560, 410)
BOX = (230, 92)
LINE_LENGTH = 30
ALLY, DISPUTE = "#D8B45F", "#E0736B"


def section_rows(text: str, title: str) -> list[list[str]]:
    """
    Возвращает строки таблицы из раздела без заголовка
    """
    body = text.split(f"## {title}\n", 1)[1].split("\n## ", 1)[0]
    rows = [line.strip("|").split("|") for line in body.splitlines() if line.startswith("|")]
    return [[cell.strip() for cell in row] for row in rows[2:]]


def find_authors(cell: str) -> list[str]:
    """
    Находит писателей в ячейке в порядке упоминания
    """
    found = [(cell.find(stem), name) for name, stem in STEMS.items() if stem in cell]
    return [name for _, name in sorted(found)]


def positions() -> dict[str, tuple[float, float]]:
    """
    Расставляет писателей по овалу
    """
    result = {}
    for index, name in enumerate(ORDER):
        angle = -math.pi / 2 + 2 * math.pi * index / len(ORDER)
        result[name] = (
            CENTER[0] + RADIUS[0] * math.cos(angle),
            CENTER[1] + RADIUS[1] * math.sin(angle),
        )
    return result


def box_edge(
    point: tuple[float, float], toward: tuple[float, float], gap: float
) -> tuple[float, float]:
    """
    Находит точку на границе карточки в направлении линии
    """
    dx, dy = toward[0] - point[0], toward[1] - point[1]
    half_w, half_h = BOX[0] / 2 + gap, BOX[1] / 2 + gap
    scale = min(half_w / abs(dx) if dx else math.inf, half_h / abs(dy) if dy else math.inf)
    return point[0] + dx * scale, point[1] + dy * scale


def curve(start: tuple[float, float], end: tuple[float, float], bend: float) -> str:
    """
    Строит изогнутую линию между двумя карточками
    """
    dx, dy = end[0] - start[0], end[1] - start[1]
    length = math.hypot(dx, dy)
    control = (
        (start[0] + end[0]) / 2 - dy / length * bend,
        (start[1] + end[1]) / 2 + dx / length * bend,
    )
    a, b = box_edge(start, control, 2), box_edge(end, control, 7)
    return f"M{a[0]:.0f} {a[1]:.0f}Q{control[0]:.0f} {control[1]:.0f} {b[0]:.0f} {b[1]:.0f}"


def wrap(text: str) -> list[str]:
    """
    Переносит подпись по словам
    """
    lines = [""]
    for word in text.split():
        if len(lines[-1]) + len(word) + 1 > LINE_LENGTH:
            lines.append("")
        lines[-1] = f"{lines[-1]} {word}".strip()
    return lines


def card(center: tuple[float, float], name: str, idea: str, price: str) -> str:
    """
    Рисует карточку писателя
    """
    x, y = center
    top = y - BOX[1] / 2
    parts = [
        f'<rect x="{x - BOX[0] / 2:.0f}" y="{top:.0f}" width="{BOX[0]}" height="{BOX[1]}" '
        'rx="8" fill="#292238" stroke="#777984"/>',
        f'<text x="{x:.0f}" y="{top + 22:.0f}" font-size="15" fill="#D3C3BC">{escape(name)}</text>',
        f'<text x="{x:.0f}" y="{top + 44:.0f}" font-size="17" font-weight="700" '
        f'fill="#FFFFFF">{escape(idea.upper())}</text>',
    ]
    for index, line in enumerate(wrap(price)):
        parts.append(
            f'<text x="{x:.0f}" y="{top + 64 + index * 16:.0f}" font-size="13" '
            f'fill="#C9C6D6">{escape(line)}</text>'
        )
    return "\n".join(parts)


def legend() -> str:
    """
    Рисует подписи к линиям
    """
    y = HEIGHT - 40
    return (
        f'<path d="M330 {y}h60" stroke="{ALLY}" stroke-width="2.5" stroke-dasharray="8 6"/>'
        f'<text x="402" y="{y + 5}" text-anchor="start" font-size="15" fill="#D3C3BC">'
        "могут стать союзниками</text>"
        f'<path d="M700 {y}h60" stroke="{DISPUTE}" stroke-width="2.5" marker-end="url(#arrow)"/>'
        f'<text x="780" y="{y + 5}" text-anchor="start" font-size="15" fill="#D3C3BC">'
        "приём спорит с этим писателем</text>"
    )


def build(text: str) -> str:
    """
    Собирает схему из таблиц документа
    """
    ideas = {
        find_authors(row[0])[0]: (row[1], row[3]) for row in section_rows(text, "Одиннадцать идей")
    }
    allies = [find_authors(row[0]) for row in section_rows(text, "Кто к кому тянется")]
    disputes = [
        [find_authors(row[0])[0], find_authors(row[1])[0]]
        for row in section_rows(text, "Личные споры")
    ]
    place = positions()
    lines = [
        f'<path d="{curve(place[a], place[b], 28)}" stroke="{ALLY}" stroke-dasharray="8 6"/>'
        for a, b in allies
    ] + [
        f'<path d="{curve(place[a], place[b], 28 if [b, a] in allies else -28)}" '
        f'stroke="{DISPUTE}" marker-end="url(#arrow)"/>'
        for a, b in disputes
    ]
    cards = [card(place[name], name, *ideas[name]) for name in ORDER]
    return "\n".join(
        [
            f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {WIDTH} {HEIGHT}" '
            'font-family="Segoe UI, Arial, sans-serif" text-anchor="middle">',
            "<title>Идеи, союзы и споры одиннадцати писателей</title>",
            '<defs><marker id="arrow" viewBox="0 0 10 10" refX="8" refY="5" markerWidth="6" '
            f'markerHeight="6" orient="auto"><path d="M0 0L10 5L0 10z" fill="{DISPUTE}"/>'
            "</marker></defs>",
            f'<rect width="{WIDTH}" height="{HEIGHT}" fill="#161824"/>',
            '<g fill="none" stroke-width="2.5">',
            *lines,
            "</g>",
            *cards,
            legend(),
            "</svg>\n",
        ]
    )


def main() -> int:
    """
    Обновляет схему, если таблицы изменились
    """
    svg = build(re.sub(r"\r\n", "\n", SOURCE.read_text(encoding="utf-8")))
    TARGET.write_text(svg, encoding="utf-8", newline="\n")
    return 0


if __name__ == "__main__":
    sys.exit(main())

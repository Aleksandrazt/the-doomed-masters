"""
Проверяет относительные ссылки в документах и состав карточек писателей
"""

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
AUTHORS = ROOT / "docs" / "authors"
LINK = re.compile(r"\]\(([^)#\s]+)(?:#[^)]*)?\)")
REQUIRED = ("## Идея", "## Герои", "## Голос", "## Бой", "## Мир", "## Финалы", "## Права")
SKIPPED_DIRS = {".git", "addons", "node_modules", ".venv", "build", "dist"}


def documents() -> list[Path]:
    """
    Находит документы проекта без чужих и служебных папок
    """
    return [p for p in ROOT.rglob("*.md") if not SKIPPED_DIRS & set(p.relative_to(ROOT).parts)]


def broken_links(path: Path) -> list[str]:
    """
    Возвращает ошибки для ссылок на несуществующие файлы
    """
    targets = LINK.findall(path.read_text(encoding="utf-8"))
    local = (t for t in targets if not re.match(r"[a-z]+:", t))
    return [
        f"{path.relative_to(ROOT)}: нет файла {t}" for t in local if not (path.parent / t).exists()
    ]


def card_errors(path: Path, contents: str) -> list[str]:
    """
    Проверяет разделы карточки и ссылку на неё в оглавлении
    """
    headings = [line for line in path.read_text(encoding="utf-8").splitlines() if line[:3] == "## "]
    errors = [
        f"{path.relative_to(ROOT)}: нет раздела «{name[3:]}»"
        for name in REQUIRED
        if not any(h.startswith(name) for h in headings)
    ]
    if f"authors/{path.name}" not in contents:
        errors.append(f"docs/README.md: нет ссылки на {path.name}")
    return errors


def main() -> int:
    """
    Печатает найденные ошибки и возвращает код завершения
    """
    sys.stdout.reconfigure(encoding="utf-8")
    contents = (ROOT / "docs" / "README.md").read_text(encoding="utf-8")
    errors = [e for path in documents() for e in broken_links(path)]
    for card in sorted(AUTHORS.glob("[!_]*.md")):
        errors += card_errors(card, contents)
    print("\n".join(errors))
    return 1 if errors else 0


if __name__ == "__main__":
    sys.exit(main())

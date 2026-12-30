# /// script
# requires-python = ">=3.12"
# dependencies = []
# ///
"""
Собирает игру в отдельную программу, архив и папку с установщиком и деинсталлятором

Запуск: uv run scripts/build_game.py [windows|linux]
Пути к программам можно задать переменными GODOT и ISCC. Что поставить заранее: docs/RELEASE.md
"""

import os
import re
import shutil
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
GAME = ROOT / "src" / "Game"
BUILD = ROOT / "build"
DIST = ROOT / "dist"
PROGRAM = "TheDoomedMasters"
GODOT_FOLDER = Path.home() / "Godot" / "Godot_v4.8-stable_mono_win64"
GODOT = GODOT_FOLDER / "Godot_v4.8-stable_mono_win64_console.exe"
ISCC = Path.home() / "AppData" / "Local" / "Programs" / "Inno Setup 7" / "ISCC.exe"

# Имя сборки в export_presets.cfg и расширение программы
TARGETS = {"windows": ("Windows", ".exe"), "linux": ("Linux", ".x86_64")}

# Без сцен игра откроется, но не начнёт ни одной книги, поэтому проверяем их прямо в сборке
REQUIRED = (b"data/story/main.ink", b"data/authors.json", b"data/battle/skills.json")


def run(*command: object) -> None:
    """
    Запускает программу и останавливает сборку, если та не справилась
    """
    # Компилятор C# остаётся в памяти ждать новой работы, а Godot не закрывается, пока он жив
    alone = {"UseSharedCompilation": "false", "MSBUILDDISABLENODEREUSE": "1"}
    subprocess.run([str(part) for part in command], cwd=ROOT, check=True, env=os.environ | alone)


def tool(variable: str, usual: Path) -> Path:
    """
    Находит программу по переменной окружения или в обычной папке
    """
    path = Path(os.environ.get(variable, usual))
    if not path.exists():
        sys.exit(f"Не найдена программа {path}. Поставьте её или задайте переменную {variable}")
    return path


def version() -> str:
    """
    Берёт версию из настроек проекта: больше она нигде не записана
    """
    text = (GAME / "project.godot").read_text(encoding="utf-8")
    return re.search(r'^config/version="(.+)"$', text, re.MULTILINE).group(1)


def check_pictures() -> None:
    """
    Не даёт собрать игру с заглушками Git LFS вместо картинок и звуков
    """
    for path in [*(GAME / "assets").rglob("*.webp"), *(GAME / "assets").rglob("*.wav")]:
        with path.open("rb") as file:
            if file.read(7) == b"version":
                sys.exit(f"{path.name} не скачан из Git LFS. Выполните: git lfs pull")


def add_licenses(folder: Path, godot: Path) -> None:
    """
    Кладёт рядом с игрой лицензии всего, что в неё вошло
    """
    target = folder / "licenses"
    target.mkdir()
    shutil.copy(ROOT / "LICENSE", target / "TheDoomedMasters-code.txt")
    shutil.copy(ROOT / "LICENSE-CONTENT.md", target / "TheDoomedMasters-content.md")
    shutil.copy(GAME / "assets" / "CREDITS.md", target / "CREDITS.md")
    shutil.copy(GAME / "assets" / "fonts" / "OldStandard-OFL.txt", target)
    shutil.copy(ROOT / "lib" / "ink" / "LICENSE.txt", target / "ink.txt")
    dotnet = Path(os.environ.get("DOTNET_ROOT") or Path(shutil.which("dotnet")).resolve().parent)
    shutil.copy(dotnet / "LICENSE.txt", target / "dotnet.txt")
    shutil.copy(dotnet / "ThirdPartyNotices.txt", target / "dotnet-third-party.txt")
    run(godot, "--headless", "--path", GAME, "--script", ROOT / "scripts" / "godot_licenses.gd",
        "--", target / "godot.txt")
    if not (target / "godot.txt").exists():
        sys.exit("Godot не записал свои лицензии")


def export(target: str, godot: Path) -> Path:
    """
    Собирает программу и проверяет, что в неё вошли сцены и данные
    """
    preset, suffix = TARGETS[target]
    folder = BUILD / target
    shutil.rmtree(folder, ignore_errors=True)
    folder.mkdir(parents=True)
    run("dotnet", "build", GAME / "Game.csproj", "-v", "q", "--nologo")
    run(godot, "--headless", "--path", GAME, "--import")
    program = folder / f"{PROGRAM}{suffix}"
    run(godot, "--headless", "--path", GAME, "--export-release", preset, program)
    pack = folder / f"{PROGRAM}.pck"
    if not program.exists() or not pack.exists():
        sys.exit("Godot не создал программу. Проверьте, стоят ли шаблоны экспорта")
    content = pack.read_bytes()
    if lost := [name.decode() for name in REQUIRED if name not in content]:
        sys.exit(f"В сборку не попали файлы: {', '.join(lost)}")
    return folder


def pack_installer(iscc: Path, folder: Path) -> Path:
    """
    Собирает папку для игрока: установщик, деинсталлятор и записку. Рядом кладёт её архив
    """
    name = f"The Doomed Masters {version()}"
    target = DIST / name
    shutil.rmtree(target, ignore_errors=True)
    target.mkdir()
    for script in ("setup", "uninstall"):
        run(iscc, "/Qp", f"/DVersion={version()}", f"/DSource={folder}", f"/DOutput={target}",
            ROOT / "installer" / f"{script}.iss")
    note = (ROOT / "installer" / "readme.txt").read_text(encoding="utf-8")
    # С меткой в начале русский текст открывает и старый Блокнот
    (target / "Прочти меня.txt").write_text(note, encoding="utf-8-sig", newline="\r\n")
    return Path(shutil.make_archive(str(DIST / f"{PROGRAM}-{version()}-setup"), "zip", DIST, name))


def main() -> None:
    """
    Собирает указанную систему, а без указания Windows
    """
    sys.stdout.reconfigure(encoding="utf-8")
    target = sys.argv[1] if len(sys.argv) > 1 else "windows"
    if target not in TARGETS:
        sys.exit(f"Можно собрать: {', '.join(TARGETS)}")
    godot = tool("GODOT", GODOT)
    iscc = tool("ISCC", ISCC) if target == "windows" else None
    check_pictures()
    folder = export(target, godot)
    add_licenses(folder, godot)
    DIST.mkdir(exist_ok=True)
    name = DIST / f"{PROGRAM}-{version()}-{target}"
    # В zip теряется право на запуск, а программе для Linux оно нужно
    print(shutil.make_archive(str(name), "zip" if target == "windows" else "gztar", folder))
    if iscc:
        print(pack_installer(iscc, folder))


if __name__ == "__main__":
    main()

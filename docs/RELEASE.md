# Сборка и выпуск

## Что установить

Кроме [программ для разработки](STACK.md#что-установить):

- **Шаблоны экспорта Godot 4.8 .NET** — заготовки, из которых получается отдельная программа. В редакторе: «Редактор» → «Управление шаблонами экспорта».
- **[Inno Setup](https://jrsoftware.org/isinfo.php)** — делает установщик. Нужен только для Windows.
- **[ffmpeg](https://ffmpeg.org/download.html)** — монтирует трейлер.

Если программа лежит не там, где её ищет скрипт, путь задают переменные `GODOT`, `ISCC` и `FFMPEG`.

## Собрать игру

```powershell
uv run scripts/build_game.py
```

В папке `dist` появятся:

- `The Doomed Masters <версия>` — папка для игрока: `Установить.exe`, `Удалить.exe` и записка;
- `TheDoomedMasters-<версия>-setup.zip` — она же в архиве, для страницы выпуска;
- `TheDoomedMasters-<версия>-windows.zip` — игра без установки.

Рядом с игрой скрипт кладёт лицензии всего, что в неё вошло. Сборка для Linux: `uv run scripts/build_game.py linux`, на самом Linux её ещё не проверяли.

Номер версии записан в одном месте: `config/version` в `src/Game/project.godot`.

## Снять трейлеры

```powershell
uv run scripts/make_trailer.py
```

Роликов два: `trailer` о самой игре и `heroes` о писателях и героях их книг. Чтобы собрать один, добавьте его имя: `uv run scripts/make_trailer.py heroes`. Кадры записывает сама игра, музыку синтезирует скрипт. Чтобы переснять одну сцену, добавьте её имя: `uv run scripts/make_trailer.py viy`. Порядок кадров, слова и накал музыки лежат в начале скрипта, сама музыка в `scripts/trailer_music.py`. Готовые ролики: `dist/trailer.mp4` и `dist/heroes.mp4`, в git они не попадают из-за размера. В репозитории лежат сжатые копии: `docs/trailers/game.mp4` и `docs/trailers/heroes.mp4`, 720p. После пересборки обновите и их:

```powershell
ffmpeg -y -i dist/heroes.mp4 -vf scale=1280:-2 -r 24 -c:v libopenh264 -b:v 500k -c:a aac -b:a 112k -movflags +faststart docs/trailers/heroes.mp4
```

## Выложить выпуск

1. Поднимите номер версии, влейте PR в `main`, обновите локальный `main`.
2. Соберите игру и поставьте её установщиком. Пройдите вступление и один бой, сохранитесь, выйдите и загрузитесь. Потом удалите её через `Удалить.exe`.
3. Создайте черновик выпуска. Номер замените на свой:

   ```powershell
   gh release create v0.1.0 (Get-Item dist/TheDoomedMasters-0.1.0-*).FullName dist/trailer.mp4 dist/heroes.mp4 --target main --draft --generate-notes --title "The Doomed Masters 0.1.0"
   ```

4. Проверьте черновик на GitHub и нажмите «Publish release». Ссылки в README ведут на последний опубликованный выпуск.

Программа не подписана, поэтому Windows предупреждает о неизвестном издателе. Убирает это платный сертификат.

## Открытие репозитория

Порядок важен: защиту веток GitHub даёт бесплатно только открытым репозиториям.

1. Влейте в `main` всё, что готово.
2. Откройте репозиторий: Settings → General → Danger Zone → Change visibility.
3. Сразу включите защиту `main`:

   ```powershell
   gh api repos/Aleksandrazt/the-doomed-masters/rulesets --input .github/rulesets/main.json
   ```

4. Включите удаление влитых веток и закрытый приём сообщений об уязвимостях:

   ```powershell
   gh repo edit --delete-branch-on-merge
   ```

   ```powershell
   gh api -X PUT repos/Aleksandrazt/the-doomed-masters/private-vulnerability-reporting
   ```

5. В Settings → Actions → General выберите ручное одобрение проверок для всех внешних участников. Тогда чужой код не запустится в проверках без вашего согласия.
6. Проверьте защиту: Settings → Rules → Rulesets, правило «main» должно быть Active.
7. Выложите выпуск, иначе ссылка «Играть» никуда не приведёт.

Что даёт защита:

| Правило | Зачем |
|---|---|
| В `main` только через PR | Никто не изменит игру мимо проверки, владелец тоже |
| Обязательны «Repository lint» и «Core tests» | Сломанная сборка не попадёт в `main` |
| Нельзя удалить `main` и переписать историю | Работа не потеряется |

Одобрение PR вторым человеком не требуется: владелец один, а одобрить свой PR GitHub не даёт. Посторонние вливать PR не могут, у них нет прав на запись.

Картинки и звуки лежат в Git LFS, и скачивания считаются в [лимит владельца](https://docs.github.com/en/billing/concepts/product-billing/git-lfs): бесплатно 10 ГБ в месяц. Полная копия весит около 75 МБ, то есть хватит примерно на 130 скачиваний. Файлы выпусков сюда не входят. Если лимит кончится, у новых участников вместо картинок будут заглушки. Расход виден в Settings аккаунта → Billing.

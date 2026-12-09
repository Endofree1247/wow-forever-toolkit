# WoW Forever Toolkit

Единая утилита на Windows (`.NET Framework 4.8`, без зависимостей) для игроков **World of Warcraft Forever**:

1. **Очистка аддонов (`Очистка аддонов`)** — ищет точные дубли, конфликты (слэш-команды, взаимоисключающие аддоны, пересечение Lua-хуков), схожие по функции аддоны, лишние языковые пакеты (`EN` / `ruRU`) и устаревшие заглушки. Безопасно переносит удалённые папки в `_AddOnsBackup_<дата>` с восстановлением в 1 клик.
2. **HD-иконки 256×256 (`HD-иконки`)** — автоматически находит папку `_forever_`, скачивает официальный пак [hastecraft/forever-icons](https://github.com/hastecraft/forever-icons) с прогрессом (чёрная рамка или оригинальная рамка Blizzard), аккуратно распаковывает без затрагивания `Interface\AddOns` и `WTF`, и при желании включает `graphicsTextureResolution = 2` в `Config.wtf`.
3. **Автообновление с GitHub** — кнопка **«Проверить обновления»** в шапке программы проверяет последний релиз этого репозитория и в 1 клик обновляет `WowForeverToolkit.exe`.

## Скачать и запустить
Скачайте `WowForeverToolkit.exe` из [Releases](https://github.com/Endofree1247/wow-forever-toolkit/releases/latest) и запустите.
*(При первом запуске неподписанного `.exe` Windows SmartScreen может показать предупреждение — нажмите «Подробнее» → «Выполнить в любом случае».)*

## Сборка из исходников
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```
Требуется только стандартный `.NET Framework 4.x` (`csc.exe`), встроенный в Windows 10/11.

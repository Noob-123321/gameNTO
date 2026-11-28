# Глубина — исходники игры

Демоверсия для НТО РКИ 2026–2027, II этап, блок «Программирование».

**Движок:** Unity 6000.6.9f1 (URP, 3D), сборка под Windows.

## Запуск

1. Открыть папку проекта в Unity Hub, версия 6000.6.9f1.
2. Открыть сцену `Assets/Scenes/Menu.unity` (в Build Settings она первая, затем `Assets/Scenes/asd.unity`).
3. Play.

Запуск готовой сборки без редактора: меню → игра → финал → перезапуск.

## Структура

```
Assets/src/Game/      центральный игровой цикл
Assets/src/           остальные скрипты (игрок, меню, наведение, свет)
Assets/StreamingAssets/config/   данные игры: game.json, game.extra.json
Assets/Scenes/        Menu.unity, asd.unity
Assets/Editor/        AutoTest.cs — автотест цикла и граничных случаев
Assets/Models/, Assets/obj/      модели и материалы
ProjectSettings/, Packages/      настройки проекта и зависимости
```

## Центральный цикл

`GameSession` (точка входа, `[DefaultExecutionOrder(-40)]`) читает конфиг, создаёт состояние и устройства, принимает клики игрока и держит HUD. `ShipSimulation` — чистая логика без MonoBehaviour: `CreateInitialState()`, `Advance(state, dt, puzzleSolved)`, `TryStartReactor(state)`, `IsValidConfig(cfg, out reason)`. `GameConfig` грузит `game.json`, затем `MergeOptional("game.extra.json")`, затем `Validate()`. `DeviceFactory` собирает устройства из данных через `DeviceVisuals.Build`. Подробности — в `Архитектура.pdf`.

## Данные

`Assets/StreamingAssets/config/game.json` — 7 устройств 7 типов, параметры корабля, документы, код сейфа, финалы.

`game.extra.json` — пример расширения без правки кода: добавляет второе устройство `oxygenCellB` того же типа `supplyCrate`. Файл уже лежит рядом с `game.json`, поэтому баллон появляется в игре при запуске.

Чтобы вернуть исходное поведение — удалить или переименовать `game.extra.json` и перезапустить сцену.

## Автотест

Меню `Tools → Glubina → AutoTest` в редакторе. Проверяет баланс прохождения, граничные данные (давление ниже порога, кислород около нуля, большой `dt`, длинный прогон), расширение через данные и помощник цикла.

## Управление

Только мышь: наведение и левый клик. Клавиатура не требуется.

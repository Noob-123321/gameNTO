# Кислородный баллон — инструкция для расстановки

Модель готова. Ставит Qoder, я в сцену не лезу.

## Файлы

| Что | Путь |
|---|---|
| Префаб (ставить этот) | `Assets/Prefabs/OxygenBottle.prefab` |
| Модель-источник | `Assets/Models/Bottle/OxygenBottle.fbx` |
| Текстура | `Assets/Models/Bottle/Bottle_Steel.png` |
| Материалы | `Assets/Models/Bottle/Mats/Bottle_Steel.mat`, `Bottle_Metal`, `Bottle_Red`, `Bottle_Brass`, `Bottle_Bakelite` |
| Рендеры | `C:/Users/Artem/OpenBot/Agents/agent-69ebe770-da68-4fc5-9002-0eea672af735/balloon/bottle_render.png`, `unity_bottle.png` |

## Габариты

- Высота **1.242 м**, диаметр **0.232 м**.
- Origin объекта — **на полу** (низ баллона = Y 0), поэтому ставить `position.y = 0`.
- Есть `CapsuleCollider` (height 1.242, radius 0.116, center Y 0.621) — не проваливается сквозь пол и не пропускает игрока.

## Как ставить в левый угол

1. Перетащить `Assets/Prefabs/OxygenBottle.prefab` в сцену `asd.unity`.
2. Поставить к стене левого угла, повернуть вентилем к комнате: `rotation.y` подобрать так, чтобы красные полосы были видны от входа.
3. Отступ от стены — **0.15–0.20 м** от центра баллона, чтобы не проваливался в геометрию стены.
4. `position.y = 0` (или чуть выше пола: 0.01).

## Важно

- Объект **не часть** `oxy`/`OxyPanel` — это отдельный предмет. На `OxygenGauge` и `OxygenCells` он не влияет.
- Не переименовывать узлы префаба и не пересобирать материалы: они ссылаются на `Bottle_Steel.png`.
- Если баллон должен пополнять кислород — это геймплей, не 3D: нужен `Device` с `kind: supplyCrate` (в `game.json` уже есть запись `supplyCrate` с `objectName: SupplyCrate`). Если переиспользовать её, назови объект в сцене `SupplyCrate` и вставь префаб внутрь — тогда `DeviceFactory` подхватит его автоматически. Это правка сцены и данных, поэтому делает Qoder.

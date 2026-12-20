# Откуда взяты модели и текстуры

Handoff manifest для [AstraFirstPerson.unity](../../Assets/Scenes/AstraFirstPerson.unity). Пути в столбце «Сборка» ведут к редактируемым префабам в `Assets/Design/Sunroom/Prefabs/`. Цветные PNG импортированы в sRGB, карты нормалей OpenGL и одноканальные маски контакта в линейном пространстве. [Textures.csv](Textures.csv) фиксирует разрешения, тип, число уровней mip и формат текстур новой сцены после импорта под Windows. [Models.csv](Models.csv) содержит габариты в мм и данные каждого нового FBX в Unity. Размеры берутся с исходной модели до расстановки, у анимированных сеток это границы рендера в импортированной позе.

## Asset provenance

Внешние ассеты в таблице распространяются по [лицензии Poly Haven CC0](https://polyhaven.com/license). Остальные модели и изображения созданы для Origami или взяты из самой мастерской. Для исходных файлов проекта действует лицензия проекта. Снимки из задания, видео и сторонние пакеты в сборку не входят.

| Сборка | Источник и разрешение | Что изменено |
|---|---|---|
| [Workbench](../../Assets/Design/Sunroom/Prefabs/Workbench.prefab) | [Coated Pine](https://polyhaven.com/a/coated_pine), готовые карты мастерской `Surface/Oak.png` и `Surface/OakNormal.png` в `Assets/Design/FirstPlayable/Atelier`, 2K | Сохранены раздельные направления волокон исходного стола. Локальный материал столешницы с уменьшенной гладкостью и силой рельефа, исходная карта гладкости в альфа-канале. Масштаб экземпляра 1,16 × 1 × 0,59. Кружка, карандаши, маркер и колпачок, ластик и васи из той же папки. |
| [Window](../../Assets/Design/Sunroom/Prefabs/Window.prefab), [OrigamiShelf](../../Assets/Design/Sunroom/Prefabs/OrigamiShelf.prefab), [Portrait](../../Assets/Design/Sunroom/Prefabs/Portrait.prefab) | [Plywood](https://polyhaven.com/a/plywood), diffuse и normal GL 1024². [White Plaster 02](https://polyhaven.com/a/white_plaster_02), diffuse и normal GL 1024² | Высветленный шпон, торцы 512 × 128 из того же скана. Откосы 512², слабый рельеф. Геометрия проёма, доски, булавок, цепочки, полки и рамки своя. [Все исходники рисунков и координаты атласа](../../ArtSource/Sunroom/Room/README.md), в том числе [записка](../../ArtSource/Sunroom/Room/Note.svg), [портрет](../../ArtSource/Sunroom/Room/August.svg), [раппорт обоев](../../ArtSource/Sunroom/Room/Bells.svg). |
| [Garden](../../Assets/Design/Sunroom/Prefabs/Garden.prefab) | [Forest Slope](https://polyhaven.com/a/forest_slope), HDR 4K. [Tree Small 02](https://polyhaven.com/a/tree_small_02) и [Shrub 04](https://polyhaven.com/a/shrub_04), Blender и карты 1K | [Список карт и прямые ссылки](../../ArtSource/Sunroom/Garden/README.md). Фрагмент дальнего склона с дымкой на дуге, оригинальные стволы и побеги, выборочная геометрия листьев и веток LOD1. Четыре атласа 1024², у листьев отсечение по альфа-каналу. Ветер на двух ближних ветках через компонент проекта `AstraLeafMotion`. |
| [Craft](../../Assets/Design/Sunroom/Prefabs/Craft.prefab) | [Decorative Book Set 01](https://polyhaven.com/a/decorative_book_set_01), геометрия из Blender 1K | Три книги, изменены размеры, изгиб и UV. Обложки, корешки, канцелярия, пластилин, лента, степлер, краска, пуговицы и бумажные остатки созданы для сцены. [Раскладка оригиналов](../../ArtSource/Sunroom/Craft/README.md) в атласе 2048², книжный срез 256². |
| [ChessPawn](../../Assets/Design/Sunroom/Prefabs/ChessPawn.prefab), [Knight](../../Assets/Design/Sunroom/Prefabs/Knight.prefab), [ChessHands](../../Assets/Design/Sunroom/Prefabs/ChessHands.prefab) | [Chess Set](https://polyhaven.com/a/chess_set), Riley Queen, две сетки из glTF 1K | Центр опоры обеих фигур перенесён на основание, поверхность заменена на сатиновый пластик. У пешки объединены совпадающие вершины и применён один уровень Subdivision Surface. Руки, кожа 512², ногти, рукава, риг, анимация и привязки созданы для сцены. [Повторный экспорт и контроль касаний](../../ArtSource/Sunroom/Hands/README.md). |
| [LakeWind](../../Assets/Design/Sunroom/Prefabs/LakeWind.prefab), [Walker](../../Assets/Design/Sunroom/Prefabs/Walker.prefab), [Die](../../Assets/Design/Sunroom/Prefabs/Die.prefab) | [Оригиналы игры](../../ArtSource/Sunroom/Board/README.md), девять слоёв SVG, чистый PNG 4096 × 2560, сукно и шпон по 1024² | Пять самостоятельных FBX. Складное поле, объёмные ориентиры, игровой жетон, лоток и D6. Резервные кости используют ту же сетку. |
| [Workbench](../../Assets/Design/Sunroom/Prefabs/Workbench.prefab) | [Пеперомия и бумага](../../ArtSource/Sunroom/Botany/README.md) | 21 лист, черешки, горшок с росписью и поддоном, земля, 15 цветных листов. Верх и низ листа разделены, карты пластинки и рельефа 1024², грунта и керамики 512². |
| [OrigamiShelf](../../Assets/Design/Sunroom/Prefabs/OrigamiShelf.prefab) | Журавлик `Atelier/Crane.fbx` и форма лягушки по проектной последовательности `FrogSequence` | Конечное состояние сгибов хранится в сетке `Room/FoldedFrog.asset`. Локальные рисунки [Pear, Apricot и Wave](../../ArtSource/Sunroom/Folds/) 1024², 1024² и 512² соответственно. Набор на полке постоянный. Сохранения и избранное игрока не читаются. |
| [Daylight](../../Assets/Design/Sunroom/Prefabs/Daylight.prefab), [DaylightAir](../../Assets/Design/Sunroom/Prefabs/DaylightAir.prefab) | Карта отражений проекта `Atelier/Resources/AtelierRoom.hdr`, куб 128² на сторону. Локальные шейдеры сцены | Статическая проба с проекцией по объёму, одно солнце, холодное заполнение и тёплый отклик дерева. У проёма мягкие слои света и медленные пылинки. Маски контакта получены проекцией геометрии, хранятся отдельно от иллюстраций в `Assets/Design/Sunroom/Contact`. |
| [SeatedView](../../Assets/Design/Sunroom/Prefabs/SeatedView.prefab) | [Код сцены](../../Assets/Code/Runtime/Sunroom/) | Камера, наклон, мышь и выбор через луч. У сцены нет собственного файла привязок ввода или экранного интерфейса. |

### Где что редактировать

Шесть файлов Blender 4.5.4 LTS находятся в [ArtSource/Sunroom](../../ArtSource/Sunroom/) под именами `Board/LakeWind-v03.blend`, `Botany/Botany_v01.blend`, `Craft/SunroomCraft_v01.blend`, `Garden/Canopy-v03.blend`, `Hands/Hands_v02.blend` и `Room/SunroomRoom_v01.blend`. Сохраняйте дерево папок. Часть карт встроена, часть открывается из `Assets/Design/Sunroom/` по относительным путям. Единица сцены равна метру. У Blender ось Z вверх, Y к окну. При экспорте сверяйтесь с README соответствующей группы, особенно с правилами для рига.

Таблицы `Materials.csv` в исходных папках описывают авторские слоты. Игровые значения хранятся в [материалах Unity](../../Assets/Design/Sunroom/Materials/). При изменении формы предмета проверьте его контактную маску, а при изменении раскладки поля перенесите в префаб координаты из [route.csv](../../ArtSource/Sunroom/Board/route.csv). Эти файлы служат для редактирования и тестов. Готовая сцена загружает сериализованные привязки и не читает CSV при игре.

## Как использованы референсы

В исходном DOCX просмотрены 12 встроенных иллюстраций. Снимки 1–4 задали палитру мха, охры и бумаги, масштаб шагов и поднятых деталей. Из пятого взята идея отдельного отсека для костей. Шестой задаёт ритм обоев и силуэт пробковой доски, оставшиеся шесть относятся к бумаге, календарю, записке, отходам, подвеске и принадлежностям. Все рисунки и надписи внутри сцены собственные. Исходный документ с подписями и ссылками сохранён отдельно у владельца без изменений.

Внешнее освещение сверялось по отдельным кадрам [проёма в листве](https://www.pexels.com/ru-ru/video/2455151/), [планов леса](https://www.pexels.com/video/the-rays-of-the-sun-peeking-through-the-tall-trees-of-a-forest-3162713/), [движения ближних листьев](https://www.pexels.com/video/green-leaves-on-trees-during-daytime-854708/) и [контрового света](https://www.pexels.com/video/sunlight-shining-through-tree-branches-10914354/). По [LUMINA](https://www.youtube.com/watch?v=7DnRHh5hSVg) сверялись заполнение, отражения и воздух. Фрагменты видео и кадры из них не включены в проект.

[Painterly Normals](https://assetstore.unity.com/packages/vfx/shaders/painterly-normals-shader-325417), [Directional URP Volumetric Lighting](https://github.com/ValtielChan/VolumetricLighting) и [Unity URP Volumetric Light](https://github.com/CristianQiu/Unity-URP-Volumetric-Light) остались техническими ориентирами. Пакеты и настройки проекта не менялись.

### Отбор из приложения A

В таблице выше указаны восемь использованных источников Poly Haven. Ещё одиннадцать вариантов использованы для сравнения. Эта таблица фиксирует причины выбора, без включения лишних файлов в проект.

| Просмотренный вариант | Решение для сцены |
|---|---|
| [Stationery Supplies](https://polyhaven.com/a/stationery_supplies) | Оставлены кружка, карандаши, маркер и ластик из мастерской. Так сохраняется их узнаваемый силуэт. |
| [Office Notepads](https://polyhaven.com/a/office_notepads) и [Postcard Set 01](https://polyhaven.com/a/postcard_set_01) | Для вырванной кромки, отогнутых углов и надписей подошла собственная геометрия листов. Размеры бумаги согласованы с календарём и булавками. |
| [Standing Picture Frame 02](https://polyhaven.com/a/standing_picture_frame_02) | Под портрет сделана рамка шириной 125 мм с отдельным стеклом и опорой. |
| [Forest Leaves 02](https://polyhaven.com/a/forest_leaves_02) | Земля скрыта подоконником и листвой на проверенных предельных углах. |
| [Misty Pines](https://polyhaven.com/a/misty_pines) и [Green Sanctuary](https://polyhaven.com/a/green_sanctuary) | Для дальней дымки и светлого просвета хватило одного сектора Forest Slope. Цвет внутри комнаты задают собственные источники света. |
| [Cardboard Box 01](https://polyhaven.com/a/cardboard_box_01) | Тонкая оболочка с выдвинутым лотком и восемью брусками сделана в размер упаковки пластилина. |
| [Wooden Display Shelves 01](https://polyhaven.com/a/wooden_display_shelves_01) | Изучены стыки, для двух ярусов высотой 190 мм спроектирована настольная полка. |
| [Cotton Jersey](https://polyhaven.com/a/cotton_jersey) | Рельеф манжеты и полоски на рукаве созданы вместе с ригом и деформируются с ним. |
| [Wood Table](https://polyhaven.com/a/wood_table) | Применены стол мастерской и Coated Pine. Дополнительный стол не понадобился. |

### Методические материалы

В [репозитории материалов](https://github.com/gamedev-skills/awesome-gamedev-agent-skills) рассмотрены разделы [игровых дисциплин](https://github.com/gamedev-skills/awesome-gamedev-agent-skills/blob/main/skills/disciplines) и [Unity](https://github.com/gamedev-skills/awesome-gamedev-agent-skills/blob/main/skills/unity). Ниже приведены ссылки из задания и места, где можно проверить результат.

| Руководства | Применение |
|---|---|
| [game-visuals](https://github.com/gamedev-skills/awesome-gamedev-agent-skills/blob/main/skills/disciplines/game-visuals/SKILL.md) и [shader-programming](https://github.com/gamedev-skills/awesome-gamedev-agent-skills/blob/main/skills/disciplines/shader-programming/SKILL.md) | Парные кадры при одной экспозиции, проверка глубины луча, раздельные настройки дерева, печати и кожи. |
| [game-feel](https://github.com/gamedev-skills/awesome-gamedev-agent-skills/blob/main/skills/disciplines/game-feel/SKILL.md) и [unity-animation](https://github.com/gamedev-skills/awesome-gamedev-agent-skills/blob/main/skills/unity/unity-animation/SKILL.md) | Разница во времени контакта рук, пауза, опора фигур и проверка контакта пальцев в движении. |
| [camera-systems](https://github.com/gamedev-skills/awesome-gamedev-agent-skills/blob/main/skills/disciplines/camera-systems/SKILL.md) и [unity-input-system](https://github.com/gamedev-skills/awesome-gamedev-agent-skills/blob/main/skills/unity/unity-input-system/SKILL.md) | Угловые ограничения и мёртвая зона. Ввод снимается до обновления ориентации камеры. |
| [unity-physics](https://github.com/gamedev-skills/awesome-gamedev-agent-skills/blob/main/skills/unity/unity-physics/SKILL.md) | Точный размер коллайдеров, отбраковка незавершённых бросков, запрет второго хода при повторном нажатии. |
| [unity-scriptableobjects](https://github.com/gamedev-skills/awesome-gamedev-agent-skills/blob/main/skills/unity/unity-scriptableobjects/SKILL.md) | Настройки относятся к одной камере и лежат в префабе. Новых файлов профиля и обращения к сохранениям для этих параметров нет. |

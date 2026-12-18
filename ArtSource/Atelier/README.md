# Реквизит мастерской

Авторские параметрические модели для FrogWorkshop. Исходники работают в Blender 5.3.1 без дополнительных пакетов. Они запускаются вручную из корня проекта и не участвуют в исполнении игры.

## Сборка

Для каждой команды используется фоновый процесс с заводскими настройками. Если Blender не добавлен в PATH, укажите путь к blender.exe.

```powershell
blender -b --factory-startup --python-exit-code 1 --python ArtSource/Atelier/build.py -- --preview desk tools notions
blender -b --factory-startup --python-exit-code 1 --python ArtSource/Atelier/build.py -- --export --only pencil
blender -b --factory-startup --python-exit-code 1 --python ArtSource/Atelier/build.py -- --export
blender -b --factory-startup --python-exit-code 1 --python ArtSource/Atelier/verify.py
```

Первая команда помещает пробные рендеры Cycles в локальную папку tmp. Там применяется палитра предварительного просмотра. Игровые материалы и положение объектов задаются в Unity. Вторая команда заменяет только Pencil.fbx, третья заменяет весь комплект в Assets/Design/FirstPlayable/Atelier. Параметр --only принимает имена функций в нижнем регистре. Последняя команда импортирует каждый FBX с диска и проверяет размерность трансформаций, UV0, порядок слотов, замкнутость сетки и площади треугольников.

## Конструкция

В исходниках размеры заданы в миллиметрах, +Z направлен вверх, +Y вдаль от игрока. При экспорте размеры преобразуются в метры. В Unity используйте масштаб 1 и нулевой исходный поворот. У каждого файла один меш с префиксом SM_. Точка привязки лежит в центре основания. У Desk она совпадает с центром столешницы. У Cup, Plant и Lamp центр определяется опорой, включая случай асимметричной кроны, ручки или шнура.

| Модель | Габарит X × Z × Y, мм | Слоты в порядке экспорта, без MAT_ |
| --- | --- | --- |
| Desk | 1100 × 850 × 28 | Oak, Walnut |
| Mat | 368 × 302 × 4,27 | Linen, Binding, Thread |
| Tray | 92 × 212 × 10,16 | Maple, Felt, Brass |
| Pencil | 9,1 × 175 × 9,14 | Lacquer, Cedar, Graphite, Brass, Rubber |
| Marker | 13 × 122 × 13,05 | Ivory, Ink, Grip, FeltTip |
| Cap | 16 × 34 × 18,4 | Ink, Ivory |
| Eraser | 48 × 21,08 × 11,6 | Rubber, Sleeve, Print |
| Clip | 25,4 × 8 × 1 | Steel |
| Tape | 50,2 × 50,6 × 14,1 | Washi, Core, Print |
| Swatches | 86,7 × 86,7 × 5,64 | Paper, Terracotta, Sage, Ochre, Print |
| Pincushion | 60,6 × 61,3 × 50,9 | Wool, Thread, Maple, Steel, Coral, Jade, Ochre |
| Crane | 75,5 × 69,8 × 58,3 | Paper, Coral |
| Plant | 150 × 133 × 131 | Clay, Glaze, Soil, Leaf, LeafLight, Stem |
| Cup | 91,4 × 67,2 × 158,3 | Ceramic, Glaze, Cedar, Coral, Jade, Ochre, Graphite |
| Lamp | 257,6 × 444,6 × 220,7 со шнуром | Enamel, Brass, Porcelain, Bulb, Cord |

У Mat основная плоскость ровно на 4 мм выше основания. У Tray поверхность фетра на 2,5 мм выше основания. Pencil и Marker лежат остриём к игроку вдоль −Z, Cap расположен отверстием к +Z. Цветовые варианты используют одинаковые сетки и разные материалы. Лампочка находится около (0, 150, −58) мм, опора имеет диаметр 88 мм.

UV0 для плоскостей столешницы, лотка и коврика занимает 0…1 по габаритам в плане. U соответствует X, V соответствует Z. Для ткани и дерева можно повторять узор по UV. На остальных участках сетки используются локальные проекции и развёртки по дуге с базовым периодом 100 мм. Острова могут перекрываться. Если сцене понадобится запечённое освещение, создайте отдельный UV-канал для карты света.

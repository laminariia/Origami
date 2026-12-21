# Лес за окном

В `ArtSource/Sunroom/Garden/Canopy-v03.blend` сохранены отдельные детали стволов и ветвей, четыре встроенных атласа и контрольная камера. В `Assets/Design/Sunroom/Garden` размещены три FBX и четыре sRGB PNG 1024×1024. Все исходные модели и изображения в таблице взяты с Poly Haven под [CC0](https://polyhaven.com/license). Сторонние скрипты отключены при загрузке, видеоматериалов нет.

| Источник | Обработка в Blender |
|---|---|
| [Forest Slope](https://polyhaven.com/a/forest_slope), [4K HDR](https://dl.polyhaven.org/file/ph-assets/HDRIs/hdr/4k/forest_slope_4k.hdr) | Выбран сектор с высокими соснами и светлым проёмом. Подготовлены мягкая атмосферная дымка, тональная кривая, свет от окна и размытие в глубине. GdRidge охватывает проём на сегменте цилиндра радиусом 5,61 м |
| [Tree Small 02](https://polyhaven.com/a/tree_small_02), [Blend 1K](https://dl.polyhaven.org/file/ph-assets/Models/blend/1k/tree_small_02/tree_small_02_1k.blend), [ветка](https://dl.polyhaven.org/file/ph-assets/Models/png/1k/tree_small_02/tree_small_02_branch_diff_1k.png), [лист](https://dl.polyhaven.org/file/ph-assets/Models/png/1k/tree_small_02/tree_small_02_leaves_diff_1k.png), [маска](https://dl.polyhaven.org/file/ph-assets/Models/png/1k/tree_small_02/tree_small_02_leaves_alpha_1k.png) | Выбраны четыре пучка листвы LOD1 и два оттенка. Авторские стволы и боковые побеги, кора с тёплым краевым светом. GdRind и GdCanopy |
| [Shrub 04](https://polyhaven.com/a/shrub_04), [Blend 1K](https://dl.polyhaven.org/file/ph-assets/Models/blend/1k/shrub_04/shrub_04_1k.blend), [цвет](https://dl.polyhaven.org/file/ph-assets/Models/jpg/1k/shrub_04/shrub_04_diff_1k.jpg), [маска](https://dl.polyhaven.org/file/ph-assets/Models/png/1k/shrub_04/shrub_04_alpha_1k.png) | Изолированы варианты c и a LOD1 у краёв проёма. Подготовлены маска в канале A, оттенки тени и просвечивающего листа. GdSprig |

Все материалы `Materials.csv` используют Unlit, без записи в карту теней и приёма теней комнаты. GdRidge сплошной, Clamp. GdRind и GdRindHaze сплошные, Repeat. GdSprig, GdSprigDeep, GdCanopyNew, GdCanopyShade двусторонние, Alpha Clip 0.45, mipmaps с сохранением площади маски, alphaIsTransparency. Глубина пишется, прозрачной сортировки нет.

| Имя | Позиция Unity XYZ, м | Движение |
|---|---|---|
| Garden | (0, 0, 0) | Статично |
| SprigWest | (−.977, .754, .658) | Вокруг местной Z в пределах ±2° у нижней точки побега |
| SprigEast | (−.116, .731, .670) | Вокруг местной Z в пределах ±1.5° с другой фазой |

Поворот в покое нулевой, масштаб всех объектов 1. Дальняя граница камеры 7 м. От основной точки камеры до наиболее удалённой вершины 6.152 м. В Blender 4.5.4 LTS проверены четыре карты после переоткрытия файла, все 81 луч сетки оконного проёма, направление лицевой стороны фона и вылет побегов в пределах ±2.2°. Наименьший Z ветвей 0.593 м при плоскости стены 0.515 м. Ветки не взаимодействуют с физикой игры.

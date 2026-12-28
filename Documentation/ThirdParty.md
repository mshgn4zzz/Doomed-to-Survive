# Состав поставки

В репозиторий входят сцены, игровые модули, тесты, графика и локальные ассеты прототипа «Площадка № 9». Условия сторонних компонентов перечислены отдельно. Для собственной части проекта отдельная открытая лицензия не назначена.

## Код

| Компонент | Как подключён | Условия и исходники |
| --- | --- | --- |
| Unity 6000.7.0f1, Universal RP 17.7, Input System, uGUI, Test Framework и модули движка | Unity Package Manager, [manifest.json](../Packages/manifest.json) | [Unity](https://unity.com/legal). Условия каждого пакета находятся в его LICENSE.md |
| UniTask 2.5.11 | Git UPM | [Cysharp, MIT](https://github.com/Cysharp/UniTask/blob/2.5.11/LICENSE) |
| VContainer 1.19.0 | Git UPM | [hadashiA, MIT](https://github.com/hadashiA/VContainer/blob/1.19.0/LICENSE) |
| DOTween Free 1.3.045 | [DLL, readme и лицензия](../Assets/Plugins/Demigiant/DOTween) и [модуль DOTweenModuleUtils](../Assets/Plugins/Demigiant/DOTween/Modules/DOTweenModuleUtils.cs) | [Daniele Giardini, Demigiant](https://dotween.demigiant.com/license.php), [файл лицензии](../Assets/Plugins/Demigiant/DOTween/License.txt) |

Модуль лежит в исходном виде в папке плагина. Unity подключает его через [DOTween.Modules.asmdef](../Assets/Plugins/Demigiant/DOTween/Modules/DOTween.Modules.asmdef). Дополнительные физические расширения отключены в определении сборки. Компоненты Pro не используются.

## Шрифты

- [Rubik Medium](../Assets/Content/Resources/Print/Rubik-OFL.txt)
- [Russo One Regular](Fonts/russoone-OFL.txt)
- [Oswald SemiBold](Fonts/oswald-OFL.txt)
- [IBM Plex Mono Medium](Fonts/ibmplexmono-OFL.txt)
- [Caveat](https://fonts.google.com/specimen/Caveat) для пометок на карте, [SIL OFL](Fonts/caveat-OFL.txt)

Файлы шрифтов в [Resources/Print](../Assets/Content/Resources/Print) распространяются с приложенными текстами SIL Open Font License.

## Модели и материалы

Объёмные модули [обеих локаций](../ModelSource) собраны в [Sculta 0.5.1](https://github.com/wrong-nebula/sculta/releases/tag/v0.5.1). Для пересборки [конвертеру](../ModelSource/Sculta.py) нужен внешний исполняемый файл Sculta. Для запуска в Unity достаточно готовых ресурсов. Пропорции балкона и способ освещения персонажей унаследованы из исходного проекта.

Для штукатурки, крашеных стен, оснований, металла и кафеля использованы полные наборы карт цвета, нормалей и ARM из [Poly Haven, CC0](https://polyhaven.com/en/license).

| Файлы в [Scenery](../Assets/Scenery) | Источник |
| --- | --- |
| `cracked_concrete_wall_*` | [Cracked Concrete Wall](https://polyhaven.com/a/cracked_concrete_wall) |
| `peeling_painted_wall_*` | [Peeling Painted Wall](https://polyhaven.com/a/peeling_painted_wall) |
| `concrete_floor_damaged_01_*` | [Concrete Floor Damaged 01](https://polyhaven.com/a/concrete_floor_damaged_01) |
| `rusty_metal_04_*` | [Rusty Metal 04](https://polyhaven.com/a/rusty_metal_04) |
| `worn_tile_floor_*` | [Worn Tile Floor](https://polyhaven.com/a/worn_tile_floor) |

### Модель Милы

В проекте сохранены [модель и запечённые с неё спрайты](../Assets/Content/MilaComparison) из раннего эксперимента. Текущая [сцена сравнения](MilaComparison.md) их не использует. Исходная сетка *Pup Street Style* создана в [Meshy](https://www.meshy.ai/) с помощью Meshy 6 Lite. Условия исходной сетки — [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). [Условия бесплатного плана](https://help.meshy.ai/en/articles/15696428-what-is-included-on-the-free-plan) и [разъяснение Meshy](https://help.meshy.ai/en/articles/16102098-can-i-use-meshy-assets-commercially).

> Base mesh “Pup Street Style” by [Meshy](https://www.meshy.ai/), licensed under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Modified for Mila. Changes include sculpting, replacement hands and shoes, face, hair, ears, tail, clothing details, vertex colors, rigging, poses, animation and sprite renders.

Разрешение на коммерческую публикацию исходного дизайна, связанного с Mimi by Typh, в материалах проекта отсутствует. Указание Meshy относится к базовой сетке.

## Иллюстрации и звук

Листы Милы адаптированы по предоставленному автором проекта листу дизайна персонажа. Отдельного разрешения правообладателя исходного дизайна на коммерческую публикацию в материалах проекта нет. Исходные рисунки движений, противники, часть значков и оформление интерфейса подготовлены с помощью ImageGen. Старые листы рук [сохранены отдельно](../ModelSource/FirstPersonArchive). В игре применяются трёхмерные кисти, рукава, предметы и оружие из Blender. Их исходники находятся в [Forge](../Tools/Forge.py), [ProvisionModels](../Tools/ProvisionModels.py), [OpeningModels](../Tools/OpeningModels.py) и [PartnerModels](../Tools/PartnerModels.py). Четыре новых значка мастерской отрисованы в Blender из игровых моделей с помощью [SupplyIcons](../Tools/SupplyIcons.py). [Art.md](Art.md) описывает распределение 3D и 2D в игре. В [Sound.md](Sound.md) перечислены первоисточники записей, музыка и обработка.

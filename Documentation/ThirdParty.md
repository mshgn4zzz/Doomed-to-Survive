# Состав поставки

В репозиторий входят сцены, игровые модули, тесты, графика и локальные ассеты прототипа «Площадка № 9». Условия сторонних компонентов перечислены отдельно. Для собственной части проекта отдельная открытая лицензия не назначена.

## Код

| Компонент | Как подключён | Условия и исходники |
| --- | --- | --- |
| Unity 6000.7.0f1, Universal RP 17.7, Input System, uGUI, Test Framework и модули движка | Unity Package Manager, [manifest.json](../Packages/manifest.json) | [Unity](https://unity.com/legal). Условия каждого пакета находятся в его LICENSE.md |
| UniTask 2.5.11 | Git UPM | [Cysharp, MIT](https://github.com/Cysharp/UniTask/blob/2.5.11/LICENSE) |
| VContainer 1.19.0 | Git UPM | [hadashiA, MIT](https://github.com/hadashiA/VContainer/blob/1.19.0/LICENSE) |
| DOTween Free | [DLL, readme и лицензия](../Assets/Plugins/Demigiant/DOTween) плюс [локальный UPM-архив](../Packages/DOTween.Modules-1.0.2.tgz) | [Daniele Giardini, Demigiant](https://dotween.demigiant.com/license.php), [файл лицензии](../Assets/Plugins/Demigiant/DOTween/License.txt) |

У DOTween в архиве лежат неизменённый модуль DOTweenModuleUtils.cs, readme, лицензия, метаданные, манифест Unity и определение сборки. Версия 1.0.2 относится к локальной упаковке. Дополнительные физические расширения отключены в определении сборки. Компоненты Pro не используются.

## Шрифты

- [Rubik Medium](../Assets/Content/Resources/Print/Rubik-OFL.txt)
- [Russo One Regular](Fonts/russoone-OFL.txt)
- [Oswald SemiBold](Fonts/oswald-OFL.txt)
- [IBM Plex Mono Medium](Fonts/ibmplexmono-OFL.txt)

Файлы шрифтов в [Resources/Print](../Assets/Content/Resources/Print) распространяются с приложенными текстами SIL Open Font License.

## Графика и звук

Геометрия старого балкона, дальняя панорама и шейдер освещения персонажей унаследованы из исходной сцены проекта. Дизайн Милы, листы движений, предметы, противники, интерфейс и панели для испытания изготовлены для этого прототипа. [Art.md](Art.md) описывает метод и содержит запросы к ImageGen. [Sound.md](Sound.md) перечисляет музыку, звукорежиссёрские решения и первоисточники записей.

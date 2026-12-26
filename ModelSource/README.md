# Модели Площадки № 9

Сцены открываются прямо в Unity 6000.7.0f1. Меши уже собраны. Для изменения исходных моделей нужны [Sculta CLI 0.5.1](https://github.com/wrong-nebula/sculta/releases/tag/v0.5.1), Python 3.10+ и NumPy. Проверено с NumPy 2.5.5 под Linux x86-64.

![Свет на общей галерее](../Documentation/Frames/landing.jpg)

## Зачем здесь Sculta

В [Sculta](https://github.com/wrong-nebula/sculta) форму задаёт текстовый файл. В [лестничном марше](Sculta/Flight.sculta) видны высота ступени, глубина проступи и профиль бетона. Размеры меняются в одном месте, а марш повторяется в обоих подъездах. [Дверной проём](Sculta/Party.sculta) вырезан в объёме стены. Сечение трубы или гнутого поручня проходит вдоль ломаной. Расположение объектов, освещение, коллайдеры и маршруты остаются в Unity.

У [Blender](https://www.blender.org/features/modeling/) есть интерактивное редактирование сетки, [скульптинг кистями](https://www.blender.org/features/sculpting/) и [Python API](https://docs.blender.org/manual/en/latest/advanced/scripting/introduction.html). Там удобно вручную править силуэт сложной вещи и её топологию. Для повторяющихся пролётов, лестниц, окон и сантехники в этом проекте полезнее явные размеры в исходнике, повторяемая сборка и сравнение изменений строками в Git. Все модули локаций выполнены в Sculta. Blender для их экспорта не требуется.

## С чего начать

| Где смотреть | Что редактировать |
| --- | --- |
| [Apartment](Sculta/Apartment.sculta) | Комната героя и предметы в прологе |
| [Balcony](Sculta/Balcony.sculta), [Services](Sculta/Services.sculta), [Leaf](Sculta/Leaf.sculta), [Vestibule](Sculta/Vestibule.sculta) | Балкон, проводка, створка и рама. Один и тот же балкон используется в двух сценах |
| [Tenement](Sculta/Tenement.sculta), [Gallery](Sculta/Gallery.sculta), [Industry](Sculta/Industry.sculta) | Панельные дома, балконы соседей и дальние здания |
| [Deck](Sculta/Deck.sculta), [Underpass](Sculta/Underpass.sculta), [Lift](Sculta/Lift.sculta), [Cabinet](Sculta/Cabinet.sculta) | Полигон, крытый переход, лифт и медпункт |
| [StairShell](Sculta/StairShell.sculta), [Flight](Sculta/Flight.sculta), [Party](Sculta/Party.sculta) | Подъезды по обе стороны квартиры |
| [Flat](Sculta/Flat.sculta), [Call](Sculta/Call.sculta), [Bureau](Sculta/Bureau.sculta), [Divan](Sculta/Divan.sculta) | Прихожая, стена между комнатами, телефон, шкаф и кровать |
| [Television](Sculta/Television.sculta), [Phosphor](Sculta/Phosphor.sculta), [Tuning](Sculta/Tuning.sculta) | Корпус, выпуклое стекло с сигналом и ручка выключателя |
| [Runtime](Sculta/Runtime) | Вещи на полках, кнопки вызова, мишени и поднимающиеся стены |

## Сборка

Команды выполняются из папки проекта. Задайте путь к исполняемому файлу через `SCULTA` или `--sculta`. По умолчанию конвертер ищет `Artifacts/Toolchain/sculta` и затем `sculta` в PATH.

```bash
python3 ModelSource/Sculta.py --check
python3 ModelSource/Sculta.py Balcony Flight
python3 ModelSource/Sculta.py --check --glb-dir Artifacts/Models
python3 Tools/CheckProject.py
```

Команда без списка модулей охватывает все исходники. Флаг `--check` сравнивает вновь построенный Mesh с сохранённым побайтно и оставляет Assets без изменений. В `--glb-dir` можно сохранить промежуточные сцены glTF, чтобы увидеть геометрию в любом просмотрщике. Итоговое освещение, фактуры и следы износа видны в Unity.

1. Добавьте файл с уникальным именем в [Sculta](Sculta) или [Sculta/Runtime](Sculta/Runtime). Один модуль даёт один меш. Подвижные детали выносите в отдельные модули. В качестве простого образца подойдёт [рычаг](Sculta/Lever.sculta).
2. Единица длины равна метру. Оси X, Y, Z в файле переходят в X, Z, Y Unity. Положительное вращение вокруг вертикали в Sculta соответствует отрицательному углу Y в Unity. Укажите материал каждой детали через `mat("имя")`.
3. [Конвертер](Sculta.py) запускает [sculta eval --scene --strict](https://github.com/wrong-nebula/sculta/blob/main/docs/reference/cli.md), сворачивает иерархию узлов, переносит позиции и нормали, исправляет порядок обхода треугольников и заполняет [шаблон Unity Mesh](Mesh.template). Индексы выбираются по количеству вершин. Существующие GUID сохраняются.
4. Vertex Color содержит оттенок. В UV0 лежат код поверхности и степень износа из [Surfaces.json](Surfaces.json). [Masonry.shader](../Assets/Shaders/Masonry.shader) вычисляет проекцию для карт по положению и нормали грани. Код 13 используется для обоев, 14 для дерева, 15 для ковра и 16 для помех телевизора.
5. Перетащите готовый Mesh из [Assets/Structures](../Assets/Structures) в MeshFilter, выберите материал по условиям освещения. Модели для появления во время игры лежат в [Resources/Structures](../Assets/Content/Resources/Structures). Сохраните сцену после правок в редакторе.

Изменение меша оставляет расставленные экземпляры на своих местах. Если поменяли размеры комнаты или ширину прохода, подгоните отдельно коллайдеры, свет и точки перемещения. Это особенно важно для [проверок маршрута по двум этажам](../Assets/Game/PlayTests/HouseTests.cs).

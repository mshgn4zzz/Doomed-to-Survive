# Устройство прототипа

Исполняемая единица одна. Границы модулей закреплены восемью сборками `.asmdef`. Четыре из них компилируются с `noEngineReferences` и `overrideReferences`. Граф разрешённых зависимостей проверяет [CheckProject.py](../Tools/CheckProject.py). Все игровые модули расположены в [Assets/Game](../Assets/Game/).

## Слои

| Сборка | Ответственность | Зависимости внутри проекта |
| --- | --- | --- |
| [Survival](../Assets/Game/Survival) | Потребности, травмы, предметы, обмен, рецепты и уход | Нет |
| [Combat](../Assets/Game/Combat) | Оружие, цикл действия, расход сил, патроны, отдача | Survival |
| [Behaviour](../Assets/Game/Behaviour) | Выбор плана Милы, состояния Грузчика и Глотки, прохождение волны | Нет |
| [Application](../Assets/Game/Application) | Сеанс, команды, обмен, применение предметов, разговор, испытание, карта | Три модуля правил |
| [Audio](../Assets/Game/Audio) | Микшер, пул голосов, воспроизведение в точке | Нет |
| [World](../Assets/Game/World) | Мотор и камера, навигация, зрение, стрельба, объекты и анимация | Четыре модуля правил и сеанса, Audio |
| [Presentation](../Assets/Game/Presentation) | Виды и презентеры журнала, карты, пролога и HUD | Правила, сеанс, World и Audio |
| [Entry](../Assets/Game/Entry) | Сборка объектов, начало и завершение сцены, основной цикл | Все семь сборок |

Слои World и Presentation зависят от Unity. Контейнер VContainer есть в Entry. На границах сцены закрывается область видимости, снимаются подписки и освобождаются камеры, навигационная сетка, спрайты, поверхности и экземпляры материалов. Для последующих уровней стоит оставить Expedition в родительской области видимости, а объекты конкретной карты создавать в дочерней.

### Как идёт кадр

1. [RangePresenter](../Assets/Game/Entry/RangePresenter.cs) получает снимок клавиатуры и мыши через [DeviceInput](../Assets/Game/World/DeviceInput.cs). При чтении карты [ChartPresenter](../Assets/Game/Presentation/ChartPresenter.cs) оставляет управление взглядом и медленным шагом. При открытом журнале событие обрабатывает [BookPresenter](../Assets/Game/Presentation/BookPresenter.cs). Нажатие, закрывшее страницу, не превращается в выстрел.
2. [FieldSimulation](../Assets/Game/World/FieldSimulation.cs) обновляет модель, позицию и взгляд. Затем выполняются команды, действия оружия, смена стен, противники, Мила, фокус взаимодействия и вид от первого лица.
3. [Surveyor](../Assets/Game/World/Surveyor.cs) обновляет память игрока о пройденных участках. Правила разведки и отображения описаны [отдельно](Navigation.md). [FieldPresenter](../Assets/Game/Presentation/FieldPresenter.cs) читает состояние и обновляет [FieldView](../Assets/Game/Presentation/FieldView.cs). Модель хранит здоровье, боезапас и остальное состояние. Представление отвечает за текст, рисунок, полосы и указатели. Ввод в журнале поступает через кнопки к его презентеру. Такой же принцип MVP применён во вступлении.
4. [OpeningPresenter](../Assets/Game/Entry/OpeningPresenter.cs) запускается через точку входа VContainer. UniTask отвечает за ожидание реплик, отмену и загрузку Playground. DOTween управляет движением камеры и элементами интерфейса. Амплитуда удара, колебания при шаге и возврат прицела вычисляются в PlayerSight. Кадр и скрипт знакомства линейны, дополнительных зависимостей от R3 и Cinemachine нет.

Отдельная редакторская сборка [FirstRun](../Assets/Game/FirstRun/StartDefaultScene.cs) использует [IProcessSceneWithReport](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Build.IProcessSceneWithReport.OnProcessScene.html), чтобы начать вступление при Play из пустой стартовой сцены. Проверка пропускает сохранённые сцены, многосценный режим и пользовательские объекты. В поставляемую игру этот обработчик не входит.

## Где менять механику

**Движение.** В [PlayerMotor](../Assets/Game/World/PlayerMotor.cs) находятся размеры капсулы, ускорение, уклон, буфер прыжка, проверка над головой и высота шага. При подъёме мотор сглаживает только перепад высоты глаз. Прыжок и столкновения относятся к реальному перемещению капсулы. Бег расходует силы пропорционально пройденному расстоянию. [PlayerSight](../Assets/Game/World/PlayerSight.cs) ограничивает боковой вынос камеры стеной. Направление стрельбы хранится отдельно от визуальной тряски. [FieldOptions](../Assets/Game/World/FieldOptions.cs) задаёт диапазоны пользовательских настроек.

**Оружие.** Характеристики каждого экземпляра и таблица горизонтальных отклонений находятся в [Loadout](../Assets/Game/Combat/Loadout.cs). [WeaponCycle](../Assets/Game/Combat/WeaponCycle.cs) вычисляет фазы и сообщает о контакте, заряжании или падении патронов. [PlayerArms](../Assets/Game/World/PlayerArms.cs) хранит ожидающую команду и передаёт события [стрельбе](../Assets/Game/World/PlayerArms.Ranged.cs) и [ударам](../Assets/Game/World/PlayerArms.Melee.cs). [LootYard](../Assets/Game/World/LootYard.cs) подбирает место падения с учётом препятствий. [LooseMagazine](../Assets/Game/World/LooseMagazine.cs) перемещает модель с коллайдером до касания и отскока. Подбор игроком и Милой идёт через одну операцию `SupplyPoint.TryTake`. Окно арсенала строит рисунок отдачи по тем же данным. Текущий интерфейс, слоты цифр и размещение стоек рассчитаны на шесть стволов и клинков суммарно. При добавлении седьмого нужно расширить раскладку, добавить название, модель, точки хвата и позу.

**Предметы.** [Workshop](../Assets/Game/Survival/Workshop.cs) хранит рецепты. [Recipe](../Assets/Game/Survival/Recipe.cs) проверяет оба расходника до их изъятия. [Survivor](../Assets/Game/Survival/Survivor.cs) отделяет выбор лечения от фактического расходования, чтобы его можно было прервать. [LootYard](../Assets/Game/World/LootYard.cs) задаёт расположение и возобновление запасов. Цвет выделения задаётся в экземпляре RangeScope в сцене Playground, поле **Outline Color**.

**Применение.** В [Expedition.Use](../Assets/Game/Application/Expedition.Use.cs) у героев два независимых экземпляра [ItemUse](../Assets/Game/Application/ItemUse.cs). Они связывают намерение, длительность, фазу контакта, прерывание и единственное списание предмета. События клавиш, нажатия в сумке и планы напарницы попадают в [SupplyActions](../Assets/Game/World/SupplyActions.cs). [HeldSupplies](../Assets/Game/World/HeldSupplies.cs) использует фазу применения для постановки рук, отдельных деталей предмета и точки захвата. [MilaPawn.Use](../Assets/Game/World/MilaPawn.Use.cs) выбирает соответствующий кадр напарницы. [WeaponPanel](../Assets/Game/Presentation/WeaponPanel.cs) выводит общий кадр камеры рук. См. [проверки расходов и прерываний](../Assets/Game/RulesTests/UseRules.cs) и [проверки в сцене](../Assets/Game/PlayTests/UseTests.cs).

**Мила.** [CompanionMind](../Assets/Game/Behaviour/CompanionMind.cs) получает снимок ситуации и выбирает одно действие. Пример приоритета — поднять напарника важнее сбора, а укрытие при обстреле важнее выдачи патронов. [MilaDirector](../Assets/Game/World/MilaDirector.cs) собирает наблюдения и исполняет план. Бой, помощь и сбор разнесены по файлам этого класса. [MilaPawn](../Assets/Game/World/MilaPawn.cs) связывает состояние с направлением и позой. [MilaOrders](../Assets/Game/World/MilaOrders.cs) проверяет доступность указанной точки. У Милы отдельный [набор оружия](../Assets/Game/Combat/CompanionArms.cs), магазины и сумка. Два порога дистанции исключают постоянную смену оружия при маневрировании у границы. Активный ствол, его заряд и число свободных патронов в сумке читаются из одной модели. [Expedition.Supplies](../Assets/Game/Application/Expedition.Supplies.cs) определяет срочность подбора и резерв Милы. Решение проверяется повторно в момент передачи. Путь до предмета и расстояние до противника проверяются в [MilaDirector.Support](../Assets/Game/World/MilaDirector.Support.cs).

**Противники.** [Predator](../Assets/Game/Behaviour/Predator.cs) управляет замахом, атакой, восстановлением и оглушением. [Encounter.Hunt](../Assets/Game/World/Encounter.Hunt.cs) выбирает цель и запускает действие. [RushLane](../Assets/Game/World/RushLane.cs) фиксирует остановку тарана. [Encounter.Impacts](../Assets/Game/World/Encounter.Impacts.cs) отдельно проверяет обе жертвы в дуге удара и на отрезке рывка. [PulseFront](../Assets/Game/Behaviour/PulseFront.cs) учитывает высоту и однократное прохождение фронта. [SoundWave](../Assets/Game/World/SoundWave.cs) обрезает волну на стенах. Фазы уязвимости и попадания по рисунку описаны в [Art.md](Art.md).

**Слух.** [FieldFeedback](../Assets/Game/World/FieldFeedback.cs) хранит короткую историю шума стрельбы, ударов и шагов. [Encounter](../Assets/Game/World/Encounter.Hunt.cs) сравнивает радиус каждого звука с расстоянием до конкретного врага. Вне прямой видимости он идёт к самой громкой в его точке цели. Если в тот же момент кто-то тихо наступил на пол, звук выстрела остаётся слышимым.

**Поручение.** По **G** [MilaOrders](../Assets/Game/World/MilaOrders.Retrieve.cs) выбирает доступное место у предмета и сохраняет ссылку на точку. Основной приказ остаётся в силе. [MilaDirector](../Assets/Game/World/MilaDirector.Retrieve.cs) проверяет доступность вещи перед подбором. Если её уже нет, поручение завершается. Приоритет боя и реанимации определяет CompanionMind.

**Поза Милы.** [MilaPoses](../Assets/Game/World/MilaPoses.cs) выбирает рисунок и состояние персонажа. [MilaLayers](../Assets/Game/World/Comparison/MilaLayers.cs) переключает цельный рисунок и раздельные слои. Во время обмена поверх обоих вариантов работают рисованные руки, которым [InkLimb](../Assets/Game/World/Exchange/InkLimb.cs) задаёт положение локтя, запястья и пальцев. При смене занятия предыдущие предметы скрываются. [MilaStowage](../Assets/Game/World/MilaStowage.cs) показывает запасное оружие, пока активное уже нарисовано в руках. Перчатки и рукава от первого лица принадлежат [PlayerAssist](../Assets/Game/World/PlayerAssist.cs) и прикреплены к камере игрока. При осмотре Милы в отдельной сцене этот объект не создаётся.

**Общий опыт.** [SharedHistory](../Assets/Game/Application/SharedHistory.cs) удерживает воспоминание о спасении, возвращении или выходе из испытания. Рядовые события не вытесняют его 25 секунд. [Conversation](../Assets/Game/Application/Conversation.cs) подбирает ответ по потребностям, общей истории и ближайшей опасности. Завершив взаимопомощь, Мила задерживается рядом. Новый приказ и бой прерывают паузу.

**Сцена.** Модели локаций имеют [исходники Sculta](../ModelSource/README.md). [StructureLibrary](../Assets/Game/World/StructureLibrary.cs) переиспользует готовые меши интерактивных объектов. В [RangeScope](../Assets/Game/Entry/RangeScope.cs) назначены массивы выключателей [StairLight](../Assets/Game/World/StairLight.cs) и областей боя [EncounterArea](../Assets/Game/World/EncounterArea.cs). Переключатели управляют приборами сцены. Освещением анимированных спрайтов занимается [PaperLight](../Assets/Game/World/Lighting/PaperLight.shader).

**Маршруты.** [WalkSurface](../Assets/Game/World/WalkSurface.cs) собирает поверхность по коллайдерам при загрузке. Приказы и выбор добычи проверяют достижимость, поэтому предмет над головой в квартире требует маршрута по лестнице. [Encounter](../Assets/Game/World/Encounter.cs) учитывает локальные точки появления. [RebuildTrial](../Assets/Game/Application/RebuildTrial.cs) задаёт ритм волн. [ShiftingHall](../Assets/Game/World/ShiftingHall.cs) ставит заранее подготовленные секции между раундами и вырезает из навигационной сетки закрытые места. При пересечении с актёром установка пропускается. Для большого дома потребуется загружать навигацию, укрытия, стойки и ориентиры вместе с секциями.

**Звук.** В [Landing.mixer](../Assets/Content/Resources/Landing.mixer) выделены Master, Foley, Guns, Music, Voice и Interface. [Soundstage](../Assets/Game/Audio/Soundstage.cs) ищет группы по именам, держит отдельные источники фортепиано и фона, переиспользует до 30 источников для эффектов. Описание и атрибуция исходных записей — в [Sound.md](Sound.md).

## Действия в паре

**Разговор на полигоне.** [FieldInteraction](../Assets/Game/World/FieldInteraction.cs) определяет цель под прицелом. Клавиша F рядом с Милой запускает [PartnerDialogue](../Assets/Game/World/PartnerDialogue.cs). [Conversation](../Assets/Game/Application/Conversation.Turns.cs) выбирает до трёх ответов из текущей ситуации, а [DialoguePresenter](../Assets/Game/Presentation/DialoguePresenter.cs) принимает выбор и отслеживает выход из разговора. До завершения ответа управляющие клавиши не передаются оружию. Опасность и потеря видимости прерывают разговор. В панели C остаются приказы, сумка и состояние.

**Передача.** [Handover](../Assets/Game/Application/Handover.cs) хранит участников, фазу касания и время реакции. [Expedition.Packing](../Assets/Game/Application/Expedition.Packing.cs) принимает одиночный предмет, стопку или оружие из меню. Вещи меняют владельца одновременно при касании. Прерывание до касания оставляет всё у отправителя, после него вещи остаются у получателя. [Обычная помощь](../Assets/Game/Application/Expedition.Handover.cs) проходит через ту же проверку с коротким движением руки. [Схема анимации и тесты обмена](Handover.md).

**Общий обед.** [SharedRecipe](../Assets/Game/Application/SharedRecipe.cs) запоминает, из какой сумки берётся каждый ингредиент. [Expedition.Kitchen](../Assets/Game/Application/Expedition.Kitchen.cs) проверяет оба вклада до начала приготовления и при разливе. [PairCooking](../Assets/Game/World/PairCooking.cs) управляет руками, наполнением кружек и струёй. При прерывании до разлива запасы остаются на месте. После разлива у каждого своя порция. Сценарии с прерыванием, близкой дистанцией и приседом есть в [SupperTests](../Assets/Game/PlayTests/SupperTests.cs).

**Момент применения.** Кадры подчиняются времени действия. У [WeaponCycle](../Assets/Game/Combat/WeaponCycle.cs) и [CompanionArms](../Assets/Game/Combat/CompanionArms.cs) общие правила подачи патронов через [Weapon](../Assets/Game/Combat/Weapon.cs). При смене непустого магазина заряд меняется при посадке. При стрельбе до пустого магазина нужен ещё и затвор. У помпы момент подачи свой для каждого патрона.

[Поручение](../Assets/Game/World/MilaOrders.Retrieve.cs) выбирает видимый запас в радиусе 14 м и проверяет путь по навигационной сетке. Команда через **G** завершается на подборе. Просьба в [разговоре](../Assets/Game/Application/Conversation.Supplies.cs) добавляет путь обратно к игроку. [MilaDirector](../Assets/Game/World/MilaDirector.Retrieve.cs) дожидается взгляда игрока и запускает тот же обмен с проверкой количества. Вещи, за которыми пришлось вернуться зря, в инвентаре не появляются.

[MilaPickup](../Assets/Game/World/MilaPickup.cs) получает положение, размер и исходный поворот вещи на полке. До захвата видно саму вещь на полке. Только после успешного подбора её сменяет модель в руке того же размера. При взгляде спереди и со спины [ShelfGrip](../Assets/Game/World/Exchange/ShelfGrip.cs) ведёт к цели одну рисованную руку. Мила приподнимает плечо вместе с полосатым рукавом. Вторая рука, пояс и ноги остаются на основном рисунке. Для вида сбоку и подбора с пола есть отдельные рисунки. Высота полки определяет сгиб локтя и наклон корпуса.

[HandProjection](../Assets/Game/World/HandProjection.cs) связывает две камеры. Руки отрисовываются в 16∶9 на полную высоту экрана. Поэтому горизонтальная координата точки контакта пересчитывается относительно центра с учётом пропорций игрового окна, а глубина зависит от обоих углов обзора. Для вспышки и гильз действует обратное преобразование. [PlayerRack](../Assets/Game/World/PlayerRack.cs) проецирует рукоять с камеры мира на камеру рук. [HeldSupplies](../Assets/Game/World/HeldSupplies.Reach.cs) использует центр и габариты исходной модели припаса, для выключателей берёт положение рычажка каждый кадр. Подбор оружия можно прервать до захвата. Запасы с полки зачисляются сразу, как только нажатие **F** обработано.

[FieldCraft](../Assets/Game/Application/FieldCraft.cs) хранит один рецепт Милы. [Expedition](../Assets/Game/Application/Expedition.FieldCraft.cs) сначала проверяет готовые средства в её сумке, затем ищет способ сделать бинт или питьевую воду. Перенос зарезервированных материалов блокируется, изготовление завершается на 74% анимации. [MilaCraft](../Assets/Game/World/MilaCraft.cs) ставит фильтр на бутылку. Мила держит её левой рукой, а правой укладывает ткань, льёт воду и снимает воронку. Если Мила сразу [пьёт](../Assets/Game/World/MilaCraft.Drink.cs), бутылка остаётся в руке до конца действия. Если её ранили до глотка, готовая вода остаётся в сумке. После глотка вторая порция не расходуется. После действия [CompanionMind](../Assets/Game/Behaviour/CompanionMind.cs) снова оценивает обстановку.

## Воспроизведение проверок

В Unity откройте **Window → General → Test Runner**. EditMode охватывает правила без запуска полигона, PlayMode открывает пролог, полигон и сцену сравнения, использует виртуальные устройства Input System и проверяет последствия действий. [InitialPlayTests](../Assets/Game/RulesTests/InitialPlayTests.cs) входит в Play из чистой сцены только в отдельном пакетном редакторе.

Для полного прогона под Linux закройте редактор именно этой копии проекта. Понадобятся установленная и активированная Unity 6000.7.0f1, Git, Vulkan, Cage с Xwayland, Python 3 и FFmpeg. Из корня репозитория запустите

```bash
./Tools/RunTests.sh
```

Переменная `UNITY_EDITOR` задаёт полный путь к Unity, если редактор установлен вне стандартного каталога Hub. Переменная `QA_OUT` меняет каталог результатов. По умолчанию XML, журналы и кадры игры записываются в `Artifacts/Checks`. Виртуальный дисплей запускается для каждого тестового процесса отдельно. Захват выполняется в текстуру камерой игры. Звуковой вывод заглушён. Отдельная проверка FFmpeg читает длительность, максимум и энергию каждой записи. Она не позволяет оценить баланс эффектов на слух.

Проверки структуры и аудиофайлов можно запустить независимо

```bash
python3 Tools/CheckProject.py
python3 Tools/CheckRecordings.py
```

[OpeningTests](../Assets/Game/PlayTests/OpeningTests.cs) проверяет полный ход знакомства на балконе и отдельно путь через **F10**. Во втором случае тест идёт к Миле, открывает диалог, договаривается об общей еде, проверяет обе сумки, листает вкладки, закрывает журнал, стреляет и перезаряжает пистолет. Для этой проверки не требуется переставлять героев, выдавать предметы или вызывать методы диалога напрямую.

[ReachTests](../Assets/Game/PlayTests/ReachTests.cs) проверяет движущуюся кнопку при 4∶3, 21∶9 и 32∶9. [FirstPersonTests](../Assets/Game/PlayTests/FirstPersonTests.cs) сравнивает положение окна выброса и гильзы при углах обзора 50°, 76° и 92°. [MilaStudyTests](../Assets/Game/PlayTests/MilaStudyTests.cs) проверяет стоп-кадр, смену ракурса, свет, положение рук и обе страницы движений. Для дополнительных кадров каждого сектора перед запуском укажите `MILA_CONTACTS=1`. Для подробных серий стрельбы и перезарядки укажите `MOTION_SHEETS=1`.

[EvacuationTests](../Assets/Game/PlayTests/EvacuationTests.cs) проходит три волны и возвращается к лифту. Тест использует состояние мира для выбора цели, управляет через виртуальные устройства Input System и не изменяет позиции, запасы, урон и здоровье участников. В журнале теста выводятся число выстрелов, убитых и время выхода. [PartnerTests](../Assets/Game/PlayTests/PartnerTests.cs) отдельно создаёт нехватку ресурсов, проверяет передачу припасов, прерывание подъёма и невозможность помочь через стену.

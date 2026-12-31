# Запись игровых сцен со звуком

Сценарии запускают реальный пролог и полигон в Unity Play Mode. Ввод идёт через тестовые устройства. Камера и интерфейс записываются вместе, а `AudioRenderer` снимает стереозвук игры. Для обычной игры и прогона тестов эти файлы остаются вне `Assets`.

Для записи нужна отдельная чистая рабочая копия с закрытым редактором. В Linux используются Unity из `ProjectVersion.txt`, Vulkan, cage, Xwayland, Python 3 и `/usr/bin/ffmpeg` с NVENC. Для обработки временных меток нужны компилятор C, pkg-config и заголовки libavformat, libavcodec и libavutil.

Из корня этой копии выполни в Bash

```bash
set -eu
film="$PWD/Artifacts/SessionFilm"
mkdir -p "$film/Kit"
cp Tools/SessionFilm/Kit/{present.c,transcode.c,master.py} "$film/Kit/"
cp -n Tools/SessionFilm/Kit/*.cs Assets/Game/PlayTests/
SOUND=1 QA_OUT="$film/Opening" FILTER=RecordFirstApplicationThroughArrival bash Tools/SessionFilm/Kit/Audio.sh PlayMode
SOUND=1 QA_OUT="$film/Range" FILTER=RecordFirstWalkWithMila bash Tools/SessionFilm/Kit/Audio.sh PlayMode
```

Пролог идёт одним дублем до первых пяти секунд на полигоне. Сценарий `RecordFirstWalkWithMila` проверяет разговор, поручение, обед, передачу вещей, команды и взаимную помощь. Отдельные упражнения `Record…` в остальных файлах `MilaSession.*.cs` задают начальные условия для конкретных проверок.

## Подготовка MP4

В той же оболочке выполни

```bash
cd "$film"
cc -O2 Kit/present.c -o Kit/clockpts $(pkg-config --libs libavformat libavcodec libavutil) -lm
cc -O2 Kit/transcode.c -o Kit/restore $(pkg-config --libs libavformat libavcodec libavutil) -lm
Kit/clockpts Opening/prologue.tsv Opening/prologue.mkv Opening/source.mp4
ffmpeg -n -i Opening/source.mp4 -f f32le -ar 48000 -ac 2 -i Opening/prologue.stereo \
  -map 0:v:0 -map 1:a:0 -vf fps=60 -c:v libx264 -crf 16 -pix_fmt yuv420p \
  -af 'volume=20.8dB,alimiter=limit=0.78:level=0:latency=1' -c:a aac -b:a 256k -movflags +faststart Prologue.mp4
python3 Kit/master.py Mila 'Мила на полигоне' Range:together:16.5
```

Пролог учитывает реальную длительность кадров. Для полигона `master.py` сверяет непрерывность кадров с журналом звука, сохраняет видеопоток и добавляет главы. Формат аргумента — `папка:дубль:усиление_в_дБ`. Для новой записи выбирай новую папку. Медиа и журналы остаются в `Artifacts`.

После записи убери из тестовой копии только добавленные файлы из `Kit` и их сгенерированные `.meta` перед обычным прогоном Play Mode.

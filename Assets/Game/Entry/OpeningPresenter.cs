using System.Threading;
using Cysharp.Threading.Tasks;
using Landing.Audio;
using Landing.Presentation;
using Landing.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using VContainer.Unity;

namespace Landing.Entry
{
    public class OpeningPresenter : IAsyncStartable
    {
        private readonly OpeningView _view;
        private readonly BalconyStage _stage;
        private readonly Soundstage _audio;
        private int _answer;
        private bool _isSkipping;

        public OpeningPresenter(OpeningView view, BalconyStage stage, Soundstage audio)
        {
            _view = view;
            _stage = stage;
            _audio = audio;
        }

        public int Beat { get; private set; }

        public async UniTask StartAsync(CancellationToken cancellation)
        {
            try
            {
                await Play(cancellation);
            }
            catch (System.OperationCanceledException) when (cancellation.IsCancellationRequested)
            {
                return;
            }
        }

        private async UniTask Play(CancellationToken cancellation)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            _audio.StartMusic(.62f);
            _audio.StartAmbience(.19f);
            await RunBeat(0, 4.4f, cancellation);
            _view.Apply();
            _audio.Play("impactMetal_light_001", .21f, 1.25f, Bus.Interface);
            await RunBeat(1, 2.45f, cancellation);
            _view.ShowBalcony();
            _view.HideLine();

            if (_isSkipping == false)
            {
                _audio.SetAmbience(.32f);
            }

            await RunBeat(2, BalconyStage.EnterDuration, cancellation);

            for (int line = 0; line < 6 && _isSkipping == false; line++)
            {
                Say(line);
                float duration = 3.45f;

                if (line == 2)
                {
                    duration = 4.55f;
                }

                if (line == 0 || line == 3)
                {
                    duration = 5.4f;
                }

                await RunBeat(line + 3, duration, cancellation);
            }

            _audio.Speech.Interrupt();
            _view.HideLine();
            await RunBeat(9, 5.34f, cancellation);
            _view.Fade(1);
            cancellation.ThrowIfCancellationRequested();
            await SceneManager.LoadSceneAsync("Playground");
        }

        private async UniTask RunBeat(int index, float duration, CancellationToken token)
        {
            Beat = index;
            float time = 0;
            bool isCuePlayed = false;
            bool isExitSeen = false;
            bool isStruck = false;

            while (time < duration && _isSkipping == false)
            {
                await UniTask.NextFrame(token);
                float delta = Mathf.Min(.09f, Time.unscaledDeltaTime);
                time += delta;
                _stage.AdvanceSpeech(delta);
                Keyboard keys = Keyboard.current;
                Mouse mouse = Mouse.current;

                if (keys != null && keys.f10Key.wasPressedThisFrame)
                {
                    _isSkipping = true;
                    break;
                }

                bool isNext = keys != null && (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame);
                bool isClick = mouse != null && mouse.leftButton.wasPressedThisFrame;

                if (index == 3 || index == 6)
                {
                    if (mouse != null)
                    {
                        int option = _view.Hover(mouse.position.ReadValue());

                        if (isClick && option > 0)
                        {
                            _answer = option - 1;
                            break;
                        }
                    }

                    if (keys != null && (keys.digit1Key.wasPressedThisFrame || keys.digit2Key.wasPressedThisFrame))
                    {
                        _answer = 0;

                        if (keys.digit2Key.wasPressedThisFrame)
                        {
                            _answer = 1;
                        }

                        break;
                    }
                }
                else
                {
                    isNext |= isClick;
                }

                if (index == 0)
                {
                    _stage.WatchScreen(0);
                    _view.Fade(1 - time * 1.85f);

                    if (isNext)
                    {
                        _view.Fade(0);
                        break;
                    }
                }
                else if (index == 1)
                {
                    _stage.WatchScreen(time);

                    if (time > .34f && isCuePlayed == false)
                    {
                        isCuePlayed = true;
                        _audio.Play("Breath", .29f, .9f, Bus.Voice);
                        _view.Say("", "Сотый. Ладно. Пойду проветрюсь.");
                    }

                    if (time > 1.28f && isExitSeen == false)
                    {
                        isExitSeen = true;
                        _audio.Play("bookFlip1", .172f, 1.46f);
                    }

                    _view.Fade((time - 1.83f) / .62f);
                }
                else if (index == 2)
                {
                    _view.Fade(1 - time / .53f);
                    _stage.Enter(time);

                    if (time >= BalconyHands.StrikeTime && isStruck == false)
                    {
                        isStruck = true;
                        _audio.Play("Lighter", .49f, .94f);
                    }

                    if (time > BalconyStage.DoorCue && isCuePlayed == false)
                    {
                        isCuePlayed = true;
                        _audio.Play("Latch", .61f, .95f);
                    }

                    if (time > BalconyStage.ShutCue && isExitSeen == false)
                    {
                        isExitSeen = true;
                        _audio.Play("Shut", .62f, .94f);
                    }
                }
                else if (index == 9)
                {
                    _stage.Leave(time);
                    _audio.SetAmbience(.32f + .38f * Mathf.SmoothStep(0, 1, time * .33f));

                    if (time > 2.2f && isCuePlayed == false)
                    {
                        isCuePlayed = true;
                        _audio.Play("Latch", .68f, .84f);
                        _audio.Play("Rasp", .23f, .74f, Bus.Voice);
                    }

                    if (time >= 3.32f && isExitSeen == false)
                    {
                        isExitSeen = true;
                        _audio.Play("cloth1", .36f, 1.22f);
                        Speak("Здесь же лифт был.", VoiceTone.Quiet);
                    }

                    float fade = Mathf.Clamp01((time - 4.65f) / .66f);
                    _view.Fade(fade);
                    _audio.SetMusicVolume(.62f * (1 - fade));
                }
                else
                {
                    _stage.Converse(index - 3, time, delta);

                    if (index == 5 && time >= BalconyStage.IgnitionTime && isCuePlayed == false)
                    {
                        isCuePlayed = true;
                        _audio.At("Lighter", _stage.FlamePosition, .71f, 1.04f);
                    }

                    if (index == 8 && isCuePlayed == false)
                    {
                        isCuePlayed = true;
                        _audio.Play("impactWood_heavy_002", .32f, .75f);
                        _audio.Play("Roar", .136f, .74f, Bus.Voice);
                    }

                    if (isNext && time > .22f)
                    {
                        break;
                    }
                }
            }
        }

        private void Speak(string line, VoiceTone tone = VoiceTone.Plain)
        {
            _view.Say("МИЛА", line);
            _audio.Speech.Say(line, tone);
        }

        private void Say(int line)
        {
            _audio.Speech.Interrupt();

            switch (line)
            {
                case 0:
                    _answer = 0;
                    const string Greeting = "Привет. Можно с тобой? У нас дома за дым убьют.";
                    _audio.Speech.Say(Greeting, VoiceTone.Plain);
                    _view.Say("НЕЗНАКОМКА", Greeting,
                        "1   Конечно, вставай.", "2   Балкон вроде общий.");
                    break;

                case 1:
                    if (_answer == 0)
                    {
                        _view.Say("ВЫ", "Конечно. Осторожно с перилами, они шатаются.");
                        break;
                    }

                    _view.Say("ВЫ", "Балкон вроде общий. Заходи.");
                    break;

                case 2:
                    Speak("Я Мила, из сорок второй. Ты давно тут живёшь?", VoiceTone.Warm);
                    break;

                case 3:
                    _answer = 0;
                    _view.Say("ВЫ", "Да всю жизнь, считай. Просто я редко выхожу.",
                        "1   С работой глухо.", "2   А ты где пряталась?");
                    break;

                case 4:
                    if (_answer == 0)
                    {
                        Speak("Тоже ищешь? А я уже третий месяц по собеседованиям хожу.");
                        break;
                    }

                    Speak("В сорок второй же. Я неделю назад переехала.", VoiceTone.Warm);
                    break;

                case 5:
                    Speak("Слышишь?.. Это из подъезда. Сходишь со мной?", VoiceTone.Quiet);
                    break;
            }
        }
    }
}

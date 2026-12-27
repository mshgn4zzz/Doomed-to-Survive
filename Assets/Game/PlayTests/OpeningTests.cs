using System.Collections;
using Landing.Entry;
using Landing.Audio;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VContainer;

namespace Landing.PlayTests
{
    public class OpeningTests
    {
        private readonly GameFrame _render = new GameFrame();
        private OpeningPresenter _opening;
        private VirtualInput _devices;
        private float _previousStep;

        [UnitySetUp]
        public IEnumerator EnterBalcony()
        {
            _previousStep = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60;
            yield return SceneManager.LoadSceneAsync("Prologue");
            yield return null;
            yield return null;
            _devices = new VirtualInput();
            var scope = Object.FindAnyObjectByType<PrologueScope>();
            Assert.IsNotNull(scope);
            var artist = scope.Container.Resolve<ArtLibrary>();
            Assert.Greater(artist.FrameCount, 60);
            var sound = scope.Container.Resolve<Soundstage>();
            Assert.GreaterOrEqual(sound.ClipCount, 57);
            _opening = scope.Container.Resolve<OpeningPresenter>();
        }

        [TearDown]
        public void FinishBalcony()
        {
            Time.captureDeltaTime = _previousStep;
            _devices?.Dispose();
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator PlayConversation()
        {
            int last = -1;
            float deadline = Time.realtimeSinceStartup + 80;

            while (IsInPrologue() && Time.realtimeSinceStartup < deadline)
            {
                if (last != _opening.Beat)
                {
                    last = _opening.Beat;
                    yield return new WaitForSecondsRealtime(1.16f);
                    _render.Capture("opening-" + last);

                    if (last == 2)
                    {
                        yield return new WaitForSecondsRealtime(2.17f);
                        _render.Capture("door-light");
                        yield return new WaitForSecondsRealtime(1.37f);
                        _render.Capture("landing");
                        yield return new WaitForSecondsRealtime(.52f);
                        _render.Capture("rail-shadow");
                    }

                    if (last == 3)
                    {
                        var scope = Object.FindAnyObjectByType<PrologueScope>();
                        var stage = scope.Container.Resolve<Soundstage>();
                        Assert.Greater(stage.Speech.Count, 2);
                        Assert.AreEqual("Voice", stage.Vocal.outputAudioMixerGroup.name);
                    }

                    if (last == 6)
                    {
                        yield return new WaitForSecondsRealtime(1.1f);
                        _render.Capture("perch");
                    }

                    if (last == 9)
                    {
                        yield return new WaitForSecondsRealtime(1.95f);
                        _render.Capture("ninth-floor");
                        yield return new WaitForSecondsRealtime(.88f);
                        _render.Capture("lost-lift");
                    }
                }

                yield return null;
            }

            Assert.AreEqual(9, last);
            yield return VerifyTransfer();
            _render.Capture("arrival");
        }

        [UnityTest]
        public IEnumerator SkipOnFirstBeat()
        {
            _devices.Keys(Key.F10);
            yield return null;
            _devices.Keys();
            yield return VerifyTransfer();
            Assert.AreEqual(9, _opening.Beat);
        }

        [UnityTest]
        public IEnumerator ChooseSecondReplyAndSkip()
        {
            _devices.Keys(Key.Space);
            yield return null;
            _devices.Keys();
            float timeout = Time.realtimeSinceStartup + 15;

            while (_opening.Beat < 3 && Time.realtimeSinceStartup < timeout)
            {
                yield return null;
            }

            Assert.AreEqual(3, _opening.Beat);
            _devices.Keys(Key.Digit2);
            yield return null;
            _devices.Keys();
            yield return new WaitForSecondsRealtime(.38f);
            Assert.AreEqual(4, _opening.Beat);
            _render.Capture("reply");
            _devices.Keys(Key.F10);
            yield return null;
            _devices.Keys();
            yield return VerifyTransfer();
        }

        [UnityTest]
        public IEnumerator SelectAnAnswerByClickingOnItsText()
        {
            _devices.Keys(Key.Space);
            yield return null;
            _devices.Keys();
            float limit = Time.realtimeSinceStartup + 15;

            while (_opening.Beat < 3 && Time.realtimeSinceStartup < limit)
            {
                yield return null;
            }

            Assert.AreEqual(3, _opening.Beat);
            yield return new WaitForSecondsRealtime(.45f);
            Text answer = FindCaption("Балкон вроде общий.");
            Assert.IsNotNull(answer);
            Vector2 point = RectTransformUtility.WorldToScreenPoint(null, answer.transform.position);
            _devices.Point(point, false);
            yield return null;
            yield return null;
            _render.Capture("hover");
            Assert.AreEqual(25, answer.fontSize);
            _devices.Point(point, true);
            yield return null;
            _devices.Point(point, false);
            yield return new WaitForSecondsRealtime(.2f);
            Assert.AreEqual(4, _opening.Beat);
            Assert.IsNotNull(FindCaption("Балкон вроде общий. Заходи."));
            _devices.Keys(Key.F10);
            yield return null;
            _devices.Keys();
            yield return VerifyTransfer();
        }

        private Text FindCaption(string part)
        {
            foreach (Text label in Object.FindObjectsByType<Text>())
            {
                if (label.text.Contains(part))
                {
                    return label;
                }
            }

            return null;
        }

        private bool IsInPrologue()
        {
            return SceneManager.GetActiveScene().name == "Prologue";
        }

        private IEnumerator VerifyTransfer()
        {
            float timeout = Time.realtimeSinceStartup + 8;

            while (IsInPrologue() && Time.realtimeSinceStartup < timeout)
            {
                yield return null;
            }

            yield return null;
            yield return null;
            Assert.AreEqual("Playground", SceneManager.GetActiveScene().name);
            Assert.IsNull(Object.FindAnyObjectByType<PrologueScope>());
            var root = Object.FindAnyObjectByType<RangeScope>();
            Assert.IsNotNull(root);
            var camera = root.Container.Resolve<FieldRig>();
            Assert.AreEqual(Camera.main, camera.Camera);
            var partner = root.Container.Resolve<MilaPawn>();
            Assert.Less(Vector3.Distance(camera.PartnerSpawn, partner.Position), .4f);
        }
    }
}

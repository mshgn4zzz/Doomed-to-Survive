using System.Collections;
using Landing.Entry;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public class FirstTake
    {
        private const int Rate = 60;
        private float _original;
        private FilmWriter _movie;
        private VirtualInput _devices;

        [TearDown]
        public void CloseTake()
        {
            Time.captureDeltaTime = _original;
            _devices?.Dispose();
            _movie?.Dispose();
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator RecordFirstApplicationThroughArrival()
        {
            _original = Time.captureDeltaTime;
            Time.captureFramerate = Rate;
            if (System.Environment.GetEnvironmentVariable("SOUND") == "1")
            {
                var configuration = AudioSettings.GetConfiguration();
                configuration.dspBufferSize = 256;
                Assert.IsTrue(AudioSettings.Reset(configuration));
            }

            _devices = new VirtualInput();
            _movie = new FilmWriter("prologue", Rate, 1920, 1080);
            yield return SceneManager.LoadSceneAsync("Prologue");
            PrologueScope scope = Object.FindAnyObjectByType<PrologueScope>();
            var play = scope.Container.Resolve<OpeningPresenter>();
            var stage = scope.Container.Resolve<BalconyStage>();
            var rig = scope.Container.Resolve<BalconyRig>();
            int last = -1;
            float age = 0;
            while (SceneManager.GetActiveScene().name == "Prologue" && _movie.Count < Rate * 180)
            {
                int beat = play.Beat;
                if (beat != last)
                {
                    Assert.AreEqual(last + 1, beat);
                    age = 0;
                    last = beat;
                }

                float next = age + Mathf.Min(.09f, Time.unscaledDeltaTime);
                if (beat == 0 && age < 4.12f && next >= 4.12f)
                {
                    _devices.Keys(Key.Space);
                }
                else if ((beat == 3 || beat == 6) && age < 5.13f && next >= 5.13f)
                {
                    _devices.Keys(Key.Digit1);
                }
                else
                {
                    _devices.Keys();
                }

                age = next;
                Vector3 look = rig.Camera.transform.eulerAngles;
                if (_movie.Count > 0)
                {
                    Time.captureDeltaTime = Mathf.Min(.09f, Time.unscaledDeltaTime);
                }

                _movie.Capture($"Prologue\t{beat}\t{stage.Speaker.Current}\t{look.y:F3}\t{look.x:F3}");
                yield return null;
            }

            Time.captureFramerate = Rate;
            Assert.AreEqual("Playground", SceneManager.GetActiveScene().name);
            Assert.AreEqual(9, last);
            var root = Object.FindAnyObjectByType<RangeScope>();
            var sight = root.Container.Resolve<PlayerSight>();
            var girl = root.Container.Resolve<MilaPawn>();
            var tuning = root.Container.Resolve<FieldOptions>();
            for (int i = 0; i < 5 * Rate; i++)
            {
                float t = i / (float)Rate;
                if (t >= .68f)
                {
                    Vector3 target = girl.GetChest() + .052f * Vector3.up;
                    Vector3 angles = Quaternion.LookRotation(target - sight.Eye.position).eulerAngles;
                    float speed = Mathf.SmoothStep(0, 1, (t - .68f) / .34f);
                    float follow = (1 - Mathf.Exp(-8.1f / Rate)) * speed;
                    float x = Mathf.Clamp(Mathf.DeltaAngle(sight.Yaw, angles.y) * follow, -1, 1);
                    float y = Mathf.DeltaAngle(angles.x, sight.Pitch) * follow;
                    _devices.Aim(false, false, x / tuning.Sensitivity, y / tuning.Sensitivity);
                }

                if (t > 1.53f && t < 2.14f && Vector3.Distance(girl.Position, sight.Eye.position) > 2.86f)
                {
                    _devices.Keys(Key.W);
                }
                else
                {
                    _devices.Keys();
                }

                _movie.Capture("Playground\t10");
                yield return null;
            }

            Assert.IsNotNull(Object.FindAnyObjectByType<RangeScope>());
        }
    }
}

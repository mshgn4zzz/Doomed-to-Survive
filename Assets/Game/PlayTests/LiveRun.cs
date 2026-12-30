using System.Collections;
using Landing.Entry;
using Landing.Application;
using Landing.Behaviour;
using Landing.Presentation;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public abstract class LiveRun
    {
        protected readonly GameFrame Frame = new GameFrame();
        private float _previousStep;

        protected VirtualInput Devices { get; private set; }
        protected IObjectResolver Scope { get; private set; }
        protected Expedition Session { get; private set; }
        protected PlayerMotor Motor { get; private set; }
        protected PlayerSight Sight { get; private set; }
        protected MilaPawn Mila { get; private set; }
        protected MilaInkCheck Drawing { get; private set; }
        protected MilaOrders Orders { get; private set; }
        protected Encounter Enemies { get; private set; }
        protected FieldFeedback Feedback { get; private set; }
        protected BookPresenter Book { get; private set; }

        [UnitySetUp]
        public IEnumerator EnterPlayground()
        {
            Time.timeScale = 1;
            _previousStep = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60;
            yield return SceneManager.LoadSceneAsync("Playground");
            yield return null;
            yield return null;
            var root = Object.FindAnyObjectByType<RangeScope>();
            Scope = root.Container;
            Session = Scope.Resolve<Expedition>();
            Motor = Scope.Resolve<PlayerMotor>();
            Sight = Scope.Resolve<PlayerSight>();
            Mila = Scope.Resolve<MilaPawn>();
            Drawing = new MilaInkCheck(Scope.Resolve<ArtLibrary>(), Mila.Actor.Ink.Surface);
            Drawing.CheckBody();
            Assert.AreSame(Scope.Resolve<PlayerAssist>(), Mila.Assist);
            Orders = Scope.Resolve<MilaOrders>();
            Enemies = Scope.Resolve<Encounter>();
            Feedback = Scope.Resolve<FieldFeedback>();
            Book = Scope.Resolve<BookPresenter>();
            Devices = new VirtualInput();
            yield return null;
        }

        [TearDown]
        public void FinishPlayground()
        {
            Time.timeScale = 1;
            Time.captureDeltaTime = _previousStep;
            Devices?.Dispose();
            LogAssert.NoUnexpectedReceived();
        }

        protected Vector3 GetDisplayedPoint(PaperHands hands, Vector3 position)
        {
            Vector3 view = hands.Camera.WorldToViewportPoint(position);
            var camera = Sight.Eye.GetComponent<Camera>();
            float imageWidth = camera.pixelHeight * hands.Frame.width / (float)hands.Frame.height;
            if (Mathf.Abs(camera.aspect * camera.pixelHeight - camera.pixelWidth) > 1)
            {
                imageWidth = camera.pixelWidth / camera.aspect * hands.Frame.width / hands.Frame.height;
            }

            view.x = .5f + (view.x - .5f) * imageWidth / camera.pixelWidth;
            return view;
        }

        protected void LookAt(Vector3 point)
        {
            var options = Scope.Resolve<FieldOptions>();
            Vector3 direction = point - Sight.Eye.position;
            Vector3 angles = Quaternion.LookRotation(direction).eulerAngles;

            for (int i = 0; i < 4; i++)
            {
                float x = Mathf.DeltaAngle(Sight.Yaw, angles.y);
                float y = Mathf.DeltaAngle(angles.x, Sight.Pitch);
                float scale = options.Sensitivity * (1 - .34f * Sight.Aim);
                Sight.Advance(new FieldInput { Look = new Vector2(x, y) / scale }, 0);
            }

            Physics.SyncTransforms();
        }

        protected void PrepareArena()
        {
            Orders.Direct(Order.Hold);
            Mila.Actor.Warp(new Vector3(8.7f, .05f, -7.3f));
            Orders.Direct(Order.Hold);
            Orders.ToggleFire();
        }

        protected IEnumerator Tap(UnityEngine.InputSystem.Key key)
        {
            Devices.Keys(key);
            yield return null;
            Devices.Keys();
            yield return null;
        }

        protected IEnumerator WaitUntilReady(float timeout = 4)
        {
            float limit = Time.unscaledTime + timeout;

            while (Session.Arms.Action != Landing.Combat.WeaponMotion.Ready && Time.unscaledTime < limit)
            {
                yield return null;
            }

            Assert.AreEqual(Landing.Combat.WeaponMotion.Ready, Session.Arms.Action);
        }

        protected IEnumerator AwaitCondition(System.Func<bool> predicate, float seconds, string message)
        {
            float limit = Time.unscaledTime + seconds;

            while (predicate() == false && Time.unscaledTime < limit)
            {
                yield return null;
            }

            Assert.IsTrue(predicate(), message);
        }
    }
}

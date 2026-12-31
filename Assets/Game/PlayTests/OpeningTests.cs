using System.Collections;
using Landing.Application;
using Landing.Audio;
using Landing.Entry;
using Landing.Presentation;
using Landing.Survival;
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
        public IEnumerator KeepOneDrawingThroughTheBalconyWalkAndConversation()
        {
            var scope = Object.FindAnyObjectByType<PrologueScope>();
            PaperActor mila = scope.Container.Resolve<BalconyStage>().Speaker;
            yield return Tap(Key.Space);
            float deadline = Time.realtimeSinceStartup + 36;
            while (mila.Stride.y <= 0 && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.Greater(mila.Stride.y, 0, $"Opening beat {_opening.Beat}, pose {mila.Current}");
            Sprite first = mila.Surface.sprite;
            int steps = 0;
            while (_opening.Beat < 3 && Time.realtimeSinceStartup < deadline)
            {
                Assert.IsFalse(mila.Surface.forceRenderingOff);
                Assert.IsTrue(mila.Surface.enabled);
                Assert.AreEqual(1, mila.Pivot.GetComponentsInChildren<SpriteRenderer>(true).Length);
                if (mila.Surface.sprite != first && mila.Stride.y > 0)
                {
                    steps++;
                    first = mila.Surface.sprite;
                }

                yield return null;
            }

            Assert.Greater(steps, 3);
            _render.Capture("balcony-conversation");
            Assert.AreEqual(3, _opening.Beat);
            yield return Tap(Key.Digit2);
            yield return new WaitForSecondsRealtime(.18f);
            Assert.AreEqual(4, _opening.Beat);
        }

        [UnityTest]
        public IEnumerator LiftOpenAndLowerThePackBeforeTurningTowardTheLanding()
        {
            var scope = Object.FindAnyObjectByType<PrologueScope>();
            var props = scope.Container.Resolve<BalconyHands>();
            var stage = scope.Container.Resolve<BalconyStage>();
            var rig = scope.Container.Resolve<BalconyRig>();
            Transform eye = rig.Camera.transform;
            Transform lid = props.Pack.Find("HomeLid");
            Transform hand = props.Pack.Find("HomeGrip");
            Transform fingers = eye.Find("SmokeGrip");
            Transform palm = eye.Find("HaltPalm");
            Transform sleeve = eye.Find("HomeSleeve");
            Assert.IsNotNull(lid);
            Assert.IsNotNull(hand);
            Assert.IsNotNull(fingers);
            Assert.IsNotNull(palm);
            Assert.IsNotNull(sleeve);
            Assert.IsNull(eye.Find("TriggerPalm"));
            Assert.IsFalse(props.Pack.gameObject.activeSelf);
            yield return new WaitForSeconds(.7f);
            var image = scope.Container.Resolve<OpeningView>();
            image.Fade(0);
            image.Apply();

            stage.WatchScreen(.76f);
            Vector3 start = props.Pack.localPosition;
            Assert.IsTrue(props.Pack.gameObject.activeSelf);
            Assert.IsTrue(sleeve.gameObject.activeSelf);
            Assert.IsFalse(fingers.gameObject.activeSelf);
            Assert.AreEqual(0, Quaternion.Angle(lid.localRotation, Quaternion.identity));
            _render.Capture("home-reach");
            stage.WatchScreen(1.165f);
            _render.Capture("home-lift");
            stage.WatchScreen(1.326f);
            var grip = new MaterialPropertyBlock();
            hand.GetComponent<MeshRenderer>().GetPropertyBlock(grip);
            Assert.Greater(grip.GetVector("_Gesture").x, .9f);
            _render.Capture("home-flick");
            stage.WatchScreen(1.648f);
            _render.Capture("home-count");
            _render.Capture("home-count-square", 1000, 750);
            Assert.Greater(Quaternion.Angle(lid.localRotation, Quaternion.identity), 88);
            hand.GetComponent<MeshRenderer>().GetPropertyBlock(grip);
            Assert.Less(grip.GetVector("_Gesture").x, .1f);
            Assert.Greater(props.Pack.localPosition.y, start.y + .05f);
            Vector3 pack = rig.Camera.WorldToViewportPoint(props.Pack.position);
            Assert.That(pack.x, Is.InRange(.747f, .88f));
            Assert.That(pack.y, Is.InRange(.21f, .58f));

            stage.Enter(.42f);
            Assert.IsFalse(props.Pack.gameObject.activeSelf);
            Assert.IsFalse(fingers.gameObject.activeSelf);
            Assert.IsFalse(sleeve.gameObject.activeSelf);
            stage.Enter(2.6f);
            _render.Capture("home-draw");
            Assert.IsTrue(fingers.gameObject.activeSelf);
            Assert.IsFalse(props.IsStriking);
            Assert.IsTrue(eye.Find("StrikeGrip").gameObject.activeSelf);
            stage.Enter(3.128f);
            Assert.IsTrue(props.IsStriking);
            _render.Capture("home-ember");
            stage.Enter(3.73f);
            Assert.IsFalse(props.IsStriking);
            _render.Capture("home-drag");
            stage.Enter(4.21f);
            _render.Capture("home-lower");
            Assert.IsFalse(eye.Find("StrikeGrip").gameObject.activeSelf);
            stage.Enter(BalconyStage.DoorCue);
            Assert.IsFalse(sleeve.gameObject.activeSelf);
            Assert.IsFalse(fingers.gameObject.activeSelf);
            Assert.IsFalse(eye.Find("LeftCuff").gameObject.activeSelf);

            stage.Enter(BalconyStage.EnterDuration);
            stage.Converse(1, 0, 0);
            stage.Leave(2.1f);
            Assert.IsFalse(palm.gameObject.activeSelf);
            stage.Leave(3.71f);
            Assert.IsTrue(sleeve.gameObject.activeSelf);
            Assert.IsTrue(palm.gameObject.activeSelf);
            _render.Capture("home-stop");
            stage.Leave(5);
            Assert.IsFalse(sleeve.gameObject.activeSelf);
            Assert.IsFalse(palm.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator FinishSpeakingBeforeLightingAndReactToTheSoundBehindTheDoor()
        {
            var scope = Object.FindAnyObjectByType<PrologueScope>();
            var stage = scope.Container.Resolve<BalconyStage>();
            var sound = scope.Container.Resolve<Soundstage>();
            var image = scope.Container.Resolve<OpeningView>();
            image.Fade(0);
            image.ShowBalcony();
            stage.Enter(BalconyStage.EnterDuration);
            var drawing = new MilaInkCheck(scope.Container.Resolve<ArtLibrary>(), stage.Speaker.Surface);
            stage.Converse(0, .6f, 6);
            drawing.CheckBody();
            sound.Speech.Say("Я Мила, из сорок второй. Ты давно тут живёшь?", VoiceTone.Warm);

            for (int tick = 0; tick < 272; tick++)
            {
                const float Step = 1f / 60;
                float seconds = tick * Step;
                stage.AdvanceSpeech(Step);
                stage.Converse(2, seconds, Step);

                if (sound.Speech.IsSpeaking)
                {
                    Assert.AreEqual("RailChat", stage.Speaker.Current);
                }

                if (tick == 19)
                {
                    drawing.CheckPose("RailChat");
                    _render.Capture("home-introduction");
                }
                else if (tick == 163)
                {
                    Assert.IsTrue(stage.IsLighting);
                    Assert.IsFalse(stage.Speaker.IsSpeaking);
                    Assert.AreEqual("RailLight", stage.Speaker.Current);
                    drawing.CheckBody();
                    _render.Capture("home-lighter");
                }
            }

            Assert.AreEqual("RailDraw", stage.Speaker.Current);
            _render.Capture("home-inhale");
            drawing.CheckBody();
            Assert.IsFalse(stage.IsLighting);

            foreach (float time in new[] { .12f, .84f, 1.85f })
            {
                int line = 5;

                if (time < .3f)
                {
                    line = 4;
                }

                sound.Speech.Interrupt();
                stage.Converse(line, time, .01f);
                string pose = stage.Speaker.Current;
                _render.Capture("home-" + pose + "-rest");
                Assert.IsFalse(stage.Speaker.IsSpeaking);
                sound.Speech.Say("А?", VoiceTone.Plain);
                stage.AdvanceSpeech(.016f);
                stage.Converse(line, time, .016f);
                Assert.AreEqual(pose, stage.Speaker.Current);
                Assert.IsTrue(stage.Speaker.IsSpeaking);
                _render.Capture("home-" + pose + "-voice");
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator StayAtTheRailingFromTheFirstSmokeThroughTheLastReply()
        {
            var scope = Object.FindAnyObjectByType<PrologueScope>();
            var stage = scope.Container.Resolve<BalconyStage>();
            var rig = scope.Container.Resolve<BalconyRig>();
            var hands = scope.Container.Resolve<BalconyHands>();
            var image = scope.Container.Resolve<OpeningView>();
            image.ShowBalcony();
            image.Fade(0);
            Transform eye = rig.Camera.transform;
            PaperActor mila = stage.Speaker;
            stage.Enter(0);
            Vector3 start = eye.position;
            stage.Enter(2.22f);
            Vector3 rail = eye.position;
            Assert.Greater(rail.z - start.z, 3);
            Assert.Greater(eye.forward.z, .95f);
            stage.Enter(3.08f);
            Assert.IsTrue(hands.IsStriking);
            Assert.IsFalse(mila.Pivot.gameObject.activeInHierarchy);
            _render.Capture("first-flame");

            float previousYaw = eye.eulerAngles.y;
            for (int tick = 185; tick <= 665; tick++)
            {
                float time = tick / 60f;
                stage.Enter(time);
                Assert.Less(Vector3.Distance(rail, eye.position), .0001f);
                Assert.Less(Mathf.Abs(Mathf.DeltaAngle(previousYaw, eye.eulerAngles.y)), 2.85f);
                previousYaw = eye.eulerAngles.y;
                if (tick == 391)
                {
                    Assert.Less(eye.forward.z, -.83f);
                    Assert.IsTrue(mila.Pivot.gameObject.activeInHierarchy);
                    Assert.Greater(Quaternion.Angle(Quaternion.identity, rig.Hinge.localRotation), 90);
                    Assert.IsFalse(hands.IsStriking);
                    _render.Capture("opening-entrance");
                }
                else if (tick == 547)
                {
                    Assert.Greater(eye.forward.z, .98f);
                    _render.Capture("opening-sky");
                }
            }

            Assert.Greater(eye.forward.x, .98f);
            Vector3 spot = mila.Pivot.position;
            Assert.Greater(spot.x - rail.x, 1.25f);
            Assert.AreEqual(rail.z, spot.z, .001f);
            Assert.AreEqual(rig.Entrance.position.x, spot.x, .19f);
            Quaternion sight = eye.rotation;
            float view = rig.Camera.fieldOfView;
            for (int line = 0; line < 6; line++)
            {
                for (int tick = 0; tick < 46; tick++)
                {
                    stage.Converse(line, tick * .1f, .1f);
                    Assert.AreEqual(rail, eye.position);
                    Assert.AreEqual(sight, eye.rotation);
                    Assert.AreEqual(view, rig.Camera.fieldOfView);
                    Assert.AreEqual(spot, mila.Pivot.position);
                    Assert.IsFalse(mila.Surface.flipX);
                    StringAssert.StartsWith("Rail", mila.Current);
                    Assert.IsTrue(mila.Surface.enabled);
                }
            }

            stage.Leave(0);
            Assert.AreEqual(rail, eye.position);
            Assert.Less(Quaternion.Angle(sight, eye.rotation), .07f);
            yield return null;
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
                        yield return new WaitForSecondsRealtime(1.95f);
                        _render.Capture("first-smoke");
                        yield return new WaitForSecondsRealtime(3.2f);
                        _render.Capture("door-light");
                        yield return new WaitForSecondsRealtime(.71f);
                        _render.Capture("landing");
                        yield return new WaitForSecondsRealtime(1.97f);
                        _render.Capture("back-to-street");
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
        public IEnumerator ReturnAloneWhenIAmKnockedDownAfterMilaOnTheFirstLanding()
        {
            yield return Tap(Key.F10);
            yield return VerifyTransfer();
            var scope = Object.FindAnyObjectByType<RangeScope>().Container;
            var session = scope.Resolve<Expedition>();
            var rig = scope.Resolve<FieldRig>();
            var motor = scope.Resolve<PlayerMotor>();
            var partner = scope.Resolve<MilaPawn>();
            Assert.IsFalse(session.Player.Body.IsDown);
            yield return Tap(Key.F4);
            Assert.IsTrue(session.Mila.Body.IsDown);
            Vector3 spot = partner.Position;
            _devices.Keys(Key.W);
            yield return new WaitForSeconds(.46f);
            _devices.Keys();
            yield return null;
            Assert.Greater(Vector3.Distance(motor.Position, rig.Spawn), 1);
            float downTime = session.Mila.Body.DownSeconds;
            yield return Tap(Key.F10);
            Assert.IsFalse(session.Player.Body.IsDown);
            Assert.IsTrue(session.Mila.Body.IsDown);
            Assert.Less(Vector3.Distance(motor.Position, rig.Spawn), .21f);
            Assert.Less(Vector3.Distance(spot, partner.Position), .026f);
            Assert.Greater(session.Mila.Body.DownSeconds, downTime);
            Assert.AreEqual(0, session.Rescues);
            Assert.AreEqual(SharedMoment.Return, session.History.Latest);
        }

        [UnityTest]
        public IEnumerator ChooseSecondReplyAndSkip()
        {
            _devices.Keys(Key.Space);
            yield return null;
            _devices.Keys();
            float timeout = Time.realtimeSinceStartup + 31;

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
            float limit = Time.realtimeSinceStartup + 31;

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

        [UnityTest]
        public IEnumerator WalkFromTheBalconyIntoAConversationShareTheFirstMealAndFireAfterClosingTheBag()
        {
            yield return Tap(Key.F10);
            yield return VerifyTransfer();
            var scope = Object.FindAnyObjectByType<RangeScope>().Container;
            var partner = scope.Resolve<MilaPawn>();
            var sight = scope.Resolve<PlayerSight>();
            var field = scope.Resolve<FieldInteraction>();
            var options = scope.Resolve<FieldOptions>();
            var book = scope.Resolve<BookPresenter>();
            var lines = scope.Resolve<Conversation>();
            var session = scope.Resolve<Expedition>();
            var feedback = scope.Resolve<FieldFeedback>();
            var hands = scope.Resolve<PaperHands>();
            float limit = Time.time + 5;
            while (Time.time < limit)
            {
                Vector3 toMila = partner.GetChest() - sight.Eye.position;
                Vector3 angles = Quaternion.LookRotation(toMila).eulerAngles;
                float horizontal = Mathf.DeltaAngle(sight.Yaw, angles.y);
                float vertical = Mathf.DeltaAngle(angles.x, sight.Pitch);
                if (field.IsMila && toMila.magnitude < 2.81f && Mathf.Abs(horizontal) < 3)
                {
                    break;
                }

                _devices.Aim(false, false, horizontal / options.Sensitivity, vertical / options.Sensitivity);
                _devices.Keys(Key.W);
                yield return null;
            }

            _devices.Aim(false, false);
            _devices.Keys();
            yield return null;
            Assert.IsTrue(field.IsMila, $"{partner.Position} from {sight.Eye.position}");
            yield return Tap(Key.F);
            Assert.AreEqual(BookPage.Closed, book.Current);
            Assert.IsTrue(lines.IsActive);
            yield return Tap(Key.Digit1);
            yield return new WaitForSeconds(.97f);
            Assert.AreEqual(Topic.Combine, lines.GetReply(1).Topic);
            yield return Tap(Key.Digit2);
            yield return new WaitForSeconds(1.34f);
            Assert.AreEqual(Topic.Prepare, lines.GetReply(0).Topic);
            yield return Tap(Key.Digit1);
            yield return new WaitForSeconds(2.17f);
            Assert.IsFalse(lines.IsActive);
            Assert.IsTrue(session.Cooking.IsActive);
            Assert.IsTrue(hands.Equipment.IsActive);
            _render.Capture("entry-shared-pot");
            yield return new WaitForSeconds(3.21f);
            Assert.AreEqual(SharedMoment.Supper, session.History.Latest);
            Assert.AreEqual(1, session.Player.Pack.Count(Item.Broth));
            Assert.AreEqual(1, session.Mila.Pack.Count(Item.Broth));
            Assert.IsFalse(hands.Equipment.IsActive);
            Assert.AreEqual(0, feedback.ShotCount);
            yield return Tap(Key.Tab);
            Assert.AreEqual(BookPage.Supplies, book.Current);
            yield return Tap(Key.E);
            Assert.AreEqual(BookPage.Partner, book.Current);
            yield return Tap(Key.Q);
            Assert.AreEqual(BookPage.Supplies, book.Current);
            yield return Tap(Key.Escape);
            Assert.AreEqual(BookPage.Closed, book.Current);
            _devices.Aim(false, false, 84 / options.Sensitivity, 0);
            yield return new WaitForSeconds(.38f);
            int ammo = session.Arms.Current.Loaded;
            _devices.Aim(true, false);
            yield return null;
            _devices.Aim(false, false);
            yield return null;
            Assert.AreEqual(1, feedback.ShotCount);
            Assert.AreEqual(ammo - 1, session.Arms.Current.Loaded);
            yield return Tap(Key.R);
            yield return new WaitForSeconds(1.42f);
            Assert.AreEqual(ammo, session.Arms.Current.Loaded);
            Assert.IsTrue(Time.timeScale > .99f);
        }

        private IEnumerator Tap(Key key)
        {
            _devices.Keys(key);
            yield return null;
            _devices.Keys();
            yield return null;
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

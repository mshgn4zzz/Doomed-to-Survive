using System.Collections;
using System.Collections.Generic;
using Landing.Application;
using Landing.Behaviour;
using Landing.Presentation;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public class LiftTests : LiveRun
    {
        [UnityTest]
        public IEnumerator SeeMilaReachForMyHandCatchTheSleeveAndPullUsUp()
        {
            Orders.Direct(Order.Hold);
            Motor.Warp(Mila.Position + Vector3.back * 1.24f);
            yield return null;
            LookAt(Mila.GetChest());
            var director = Scope.Resolve<MilaDirector>();
            yield return Tap(Key.F10);
            Assert.IsTrue(Session.Player.Body.IsDown);
            yield return AwaitCondition(() => director.ReviveTime > 0, 3, "Mila never reached the player");
            yield return FollowGrip(true);
            Assert.IsFalse(Session.Player.Body.IsDown);
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(0, Sight.Eye.eulerAngles.z)), 10);
            Assert.AreEqual(SharedMoment.SavedPlayer, Session.History.Latest);
            Assert.AreEqual(1, Session.Rescues);
            yield return CheckTheViewOnOurFeet("from-mila");
        }

        private IEnumerator CheckTheViewOnOurFeet(string label)
        {
            var lens = Sight.Eye.GetComponent<Camera>();
            float lowest = 1;
            float highest = 0;
            Vector3 last = Sight.Eye.forward;
            for (int step = 0; step < 34; step++)
            {
                yield return null;
                Vector3 face = Mila.Position + Vector3.up * 1.435f;
                Vector3 screen = lens.WorldToViewportPoint(face);
                lowest = Mathf.Min(lowest, screen.y);
                highest = Mathf.Max(highest, screen.y);
                Assert.Less(Vector3.Angle(last, Sight.Eye.forward), 3.4f, "View snapped during release");
                last = Sight.Eye.forward;
                if (step == 22)
                {
                    Frame.Capture("after-" + label);
                }
            }

            Assert.Greater(lowest, .494f, "Kept looking up after getting to our feet");
            Assert.Less(highest, .832f, "The camera fell behind the rescue");
            Assert.Less(Mathf.Abs(Sight.Pitch), 25);
            Assert.IsFalse(Mila.Assist.Rescue.IsVisible);
            Assert.Greater(Motor.EyeHeight, 1.51f);
        }

        [UnityTest]
        public IEnumerator DropHerHandOnReleaseAndGraspAgainWithoutSpendingTwoRescues()
        {
            var field = Scope.Resolve<FieldInteraction>();
            yield return Tap(Key.F4);
            Motor.Warp(Mila.Position + Vector3.back * 1.37f);
            yield return new WaitForSeconds(.23f);
            LookAt(Mila.GetChest());
            yield return null;
            Assert.IsTrue(field.IsMila);
            Devices.Keys(Key.F);
            yield return new WaitForSeconds(1.46f);
            Assert.IsTrue(field.IsHoldingMila());
            Assert.IsTrue(Mila.Assist.Rescue.IsHolding);
            Frame.Capture("rescue-catch");
            Devices.Keys();
            yield return null;
            yield return null;
            yield return null;
            Assert.IsFalse(field.IsHoldingMila());
            Assert.IsFalse(Mila.Assist.Rescue.IsVisible);
            Assert.AreEqual(0, Session.Rescues);
            yield return AwaitCondition(() => Mila.Actor.Ink.Current == "Down", 1, "Did not let go of our hand");
            Devices.Keys(Key.F);
            yield return AwaitCondition(field.IsHoldingMila, 1, "Could not take her hand again");
            yield return FollowGrip(false);
            Devices.Keys();
            Assert.IsFalse(Session.Mila.Body.IsDown);
            Assert.AreEqual(SharedMoment.SavedMila, Session.History.Latest);
            Assert.AreEqual(1, Session.Rescues);
            yield return CheckTheViewOnOurFeet("to-mila");
        }

        [UnityTest]
        public IEnumerator RefuseOutOfReachRevivalEvenWhenTheRayStillHitsTheCapsule()
        {
            yield return Tap(Key.F4);
            Motor.Warp(Mila.Position + Vector3.back * 2.92f);
            yield return null;
            LookAt(Mila.GetChest());
            Devices.Keys(Key.F);
            yield return new WaitForSeconds(2.64f);
            var field = Scope.Resolve<FieldInteraction>();
            Assert.AreEqual(0, field.Fraction);
            Assert.IsFalse(field.IsMila);
            Assert.IsFalse(Mila.Assist.Rescue.IsVisible);
            Assert.IsTrue(Session.Mila.Body.IsDown);
            Devices.Keys();
        }

        [UnityTest]
        public IEnumerator LetGoAsSoonAsIBackAwayAndDoNotDragHerWithMe()
        {
            yield return Tap(Key.F4);
            Motor.Warp(Mila.Position + Vector3.back * 2.03f);
            Vector3 ground = Mila.Position;
            yield return null;
            LookAt(Mila.GetChest());
            Devices.Keys(Key.F);
            yield return new WaitForSeconds(1.39f);
            Assert.IsTrue(Mila.Assist.Rescue.IsHolding);
            Assert.IsTrue(Orders.IsWithinReach());
            Devices.Keys(Key.F, Key.S);
            yield return new WaitForSeconds(.72f);
            Assert.IsFalse(Orders.IsWithinReach());
            Assert.IsFalse(Mila.Assist.Rescue.IsVisible);
            Assert.IsTrue(Session.Mila.Body.IsDown);
            Assert.Less(Vector3.Distance(ground, Mila.Position), .017f);
            Devices.Keys();
        }

        [UnityTest]
        public IEnumerator FollowHerWhenSheStandsUpAndStillHoldHerHandAtTheNarrowestAngle()
        {
            var options = Scope.Resolve<FieldOptions>();
            float previous = options.Fov;
            var camera = Scope.Resolve<FieldRig>().Camera;
            try
            {
                options.ChangeFov(-40);
                camera.aspect = 4f / 3;
                yield return Tap(Key.F4);
                Motor.Warp(Mila.Position + Vector3.back * 1.103f);
                yield return new WaitForSeconds(.25f);
                LookAt(Mila.GetChest());
                yield return null;
                Devices.Keys(Key.F);
                var field = Scope.Resolve<FieldInteraction>();
                yield return AwaitCondition(field.IsHoldingMila, 1, "Could not reach her hand");
                yield return FollowGrip(false, true);
                Devices.Keys();
                Assert.IsFalse(Session.Mila.Body.IsDown);
                yield return new WaitForSeconds(.785f);
                Assert.IsFalse(Mila.IsCrouching);
                Assert.Greater(Mila.Actor.Ink.PoseScale, .947f);
            }
            finally
            {
                camera.ResetAspect();
                options.ChangeFov((previous - options.Fov) / 3);
            }
        }

        [UnityTest]
        public IEnumerator SeeTheHandBeforeStandingAndGiveTheCameraBackAsSoonAsILookAround()
        {
            var options = Scope.Resolve<FieldOptions>();
            float previous = options.Fov;
            var camera = Scope.Resolve<FieldRig>().Camera;
            try
            {
                options.ChangeFov(-40);
                camera.aspect = 4f / 3;
                Orders.Direct(Order.Hold);
                Motor.Warp(Mila.Position + Vector3.back * 1.214f);
                yield return null;
                LookAt(Mila.GetChest());
                var director = Scope.Resolve<MilaDirector>();
                yield return Tap(Key.F10);
                yield return AwaitCondition(() => director.ReviveTime > 0, 3, "Mila never reached the player");
                yield return FollowGrip(true, true);
                Assert.IsFalse(Session.Player.Body.IsDown);
                Devices.Aim(false, false, 296, 101);
                yield return null;
                Devices.Aim(false, false);
                yield return null;
                float angle = Sight.Pitch;
                yield return new WaitForSeconds(.167f);
                Assert.Less(Mathf.Abs(Mathf.DeltaAngle(Sight.Pitch, angle)), .17f);
            }
            finally
            {
                camera.ResetAspect();
                options.ChangeFov((previous - options.Fov) / 3);
            }
        }

        [UnityTest]
        public IEnumerator LetGoJustBeforeSheFindsHerBalanceAndCatchHerAgainFromTheFloor()
        {
            yield return Tap(Key.F4);
            Motor.Warp(Mila.Position + Vector3.back * 1.195f);
            yield return new WaitForSeconds(.3f);
            LookAt(Mila.GetChest());
            yield return null;
            var field = Scope.Resolve<FieldInteraction>();
            Devices.Keys(Key.F);
            yield return AwaitCondition(() => field.Fraction > .958f, 3, "Did not make it to her feet");
            Assert.IsTrue(Session.Mila.Body.IsDown);
            Assert.IsTrue(Mila.Assist.Rescue.IsVisible);
            Assert.AreEqual("GetBalance", Mila.Actor.Ink.Current);
            Devices.Keys();

            float last = Mila.Actor.Ink.PoseScale;
            float peak = 0;
            var descent = new HashSet<string>();
            for (int step = 0; step < 61; step++)
            {
                yield return null;
                if (step > 1)
                {
                    Assert.IsFalse(field.IsHoldingMila());
                    Assert.IsFalse(Mila.Assist.Rescue.IsVisible);
                }

                PaperActor pose = Mila.Actor.Ink;
                peak = Mathf.Max(peak, last - pose.PoseScale);
                last = pose.PoseScale;
                descent.Add(pose.Current);
                Drawing.CheckPose(pose.Current);
                Assert.IsTrue(Session.Mila.Body.IsDown);
                Assert.AreEqual(0, Session.Rescues);
            }

            Assert.Less(peak, .096f, "She teleported from standing to sitting");
            Assert.GreaterOrEqual(descent.Count, 6);
            Assert.AreEqual("Down", Mila.Actor.Ink.Current);
            Devices.Keys(Key.F);
            yield return AwaitCondition(() => Session.Mila.Body.IsDown == false, 3, "Did not regain her footing");
            Devices.Keys();
            Assert.AreEqual(1, Session.Rescues);
            Assert.IsFalse(Mila.Assist.Rescue.IsVisible);
        }

        private IEnumerator FollowGrip(bool isPlayer, bool isNarrow = false)
        {
            bool isSeries = System.Environment.GetEnvironmentVariable("MILA_CONTACTS") == "1";
            var director = Scope.Resolve<MilaDirector>();
            var field = Scope.Resolve<FieldInteraction>();
            var hands = Mila.Assist.Rescue;
            var seen = new HashSet<string>();
            var props = new MaterialPropertyBlock();
            var strip = Object.FindAnyObjectByType<BearingStrip>();
            Transform log = strip.transform.parent.Find("Log");
            var logBox = log as RectTransform;
            var lens = Sight.Eye.GetComponent<Camera>();
            float smallest = 1;
            float largest = 0;
            float clearance = 1;
            float lastHand = 0;
            float eyeLine = 0;
            float stepUp = 0;
            float lurch = 0;
            Vector3 forward = Sight.Eye.forward;
            int blocked = 0;
            int samples = 0;
            int last = -1;
            float peak = 0;
            int gripped = 0;
            Vector3 first = Vector3.zero;
            Vector3 latest = Vector3.zero;
            string label = "mila";

            if (isPlayer)
            {
                label = "player";
            }

            while (hands.IsVisible == false && samples < 12)
            {
                yield return null;
                Assert.Less(Vector3.Angle(forward, Sight.Eye.forward), 4, "Lost sight before the reach");
                forward = Sight.Eye.forward;
                samples++;
            }

            Assert.IsTrue(hands.IsVisible);
            samples = 0;
            while (hands.IsVisible && samples < 174)
            {
                float phase = Mathf.InverseLerp(.26f, 1, field.Fraction);
                if (isPlayer)
                {
                    phase = director.ReviveTime / 2.5f;
                }

                Assert.IsFalse(Mila.Poses.IsRaised);
                Assert.IsFalse(Mila.Assist.Care.IsVisible);
                Assert.IsFalse(Mila.Poses.Parcel.IsExchanging);
                Assert.AreEqual(MilaMotion.Rescue, Mila.Poses.Motion);
                PaperActor pose = Mila.Actor.Ink;
                Drawing.CheckPose(pose.Current);
                seen.Add(pose.Current);
                Assert.Less(Vector3.Angle(forward, Sight.Eye.forward), 4, "Lost sight of her hand");
                forward = Sight.Eye.forward;
                pose.Surface.GetPropertyBlock(props);
                Vector4 pupils = props.GetVector("_MilaPupils");
                Vector3 right = pose.GetPaintPoint(pupils.x, pupils.y, 0, true);
                Vector3 left = pose.GetPaintPoint(pupils.z, pupils.w, 0, true);
                float span = Vector3.Distance(right, left);
                smallest = Mathf.Min(smallest, span);
                largest = Mathf.Max(largest, span);
                Vector3 screen = lens.WorldToViewportPoint((right + left) * .5f);
                Assert.Greater(screen.y, .24f);
                clearance = Mathf.Min(clearance, 1 - screen.y);
                if (log.gameObject.activeInHierarchy)
                {
                    Vector3 middle = lens.WorldToScreenPoint((right + left) * .5f);
                    if (RectTransformUtility.RectangleContainsScreenPoint(logBox, middle))
                    {
                        blocked++;
                    }
                }

                if (samples > 0 && phase > .21f)
                {
                    stepUp = Mathf.Max(stepUp, Mathf.Abs(screen.y - eyeLine));
                    lurch = Mathf.Max(lurch, Mathf.Abs(hands.Palm.y - lastHand));
                }

                lastHand = hands.Palm.y;
                eyeLine = screen.y;
                int step = Mathf.FloorToInt(phase * 20);
                if (hands.IsHolding)
                {
                    if (gripped == 0)
                    {
                        first = hands.Wrist;
                    }

                    peak = Mathf.Max(peak, Vector3.Distance(hands.Wrist, hands.Palm));
                    Vector3 origin = Sight.Eye.position;
                    Assert.Less(Vector3.Distance(hands.Cuff, origin), .761f);
                    Assert.Less(Vector3.Angle(hands.Cuff - origin, hands.Wrist - origin), .07f);
                    latest = hands.Wrist;
                    gripped++;
                }

                if (step != last && (step == 7 || step == 16 || isSeries && step % 2 == 0))
                {
                    if (isNarrow)
                    {
                        Frame.Capture($"lift-{label}-narrow-{step:D2}", 1200, 900);
                    }
                    else
                    {
                        Frame.Capture($"lift-{label}-{step:D2}");
                    }
                }

                samples++;
                last = step;
                yield return null;
            }

            Assert.Greater(samples, 92);
            Assert.Greater(gripped, 57);
            Assert.Greater(latest.y - first.y, .16f);
            Assert.Less(peak, .141f);
            Assert.IsFalse(hands.IsVisible);
            Assert.AreEqual(0, blocked, "The F prompt is covering her eyes");
            Assert.GreaterOrEqual(seen.Count, 7, "Missing a shift of weight between the knee and the front foot");
            Assert.Less(lurch, .13f, "Her hand jumped past the cuff");
            Assert.Less(stepUp, .139f, "Her face skipped a step during the lift");
            Assert.That(largest, Is.InRange(.079f, .117f));
            Assert.Greater(smallest, largest * .89f);
            Assert.Greater(clearance, .084f, "Her eyes rose above the lens");
        }
    }
}

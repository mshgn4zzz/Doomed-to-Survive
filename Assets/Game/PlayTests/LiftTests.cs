using System.Collections;
using Landing.Application;
using Landing.Behaviour;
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
            Assert.AreEqual("Down", Mila.Actor.Ink.Current);
            Devices.Keys(Key.F);
            yield return AwaitCondition(field.IsHoldingMila, 1, "Could not take her hand again");
            yield return FollowGrip(false);
            Devices.Keys();
            Assert.IsFalse(Session.Mila.Body.IsDown);
            Assert.AreEqual(SharedMoment.SavedMila, Session.History.Latest);
            Assert.AreEqual(1, Session.Rescues);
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

        private IEnumerator FollowGrip(bool isPlayer)
        {
            bool isSeries = System.Environment.GetEnvironmentVariable("MILA_CONTACTS") == "1";
            var director = Scope.Resolve<MilaDirector>();
            var field = Scope.Resolve<FieldInteraction>();
            var hands = Mila.Assist.Rescue;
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

            while (hands.IsVisible && samples < 174)
            {
                float phase = Mathf.InverseLerp(.26f, 1, field.Fraction);
                if (isPlayer)
                {
                    phase = director.ReviveTime / 2.5f;
                }

                Assert.IsFalse(Mila.Poses.IsRaised);
                Assert.IsFalse(Mila.Assist.Care.IsVisible);
                Assert.IsFalse(Mila.Poses.Parcel.IsVisible);
                Assert.AreEqual(MilaMotion.Rescue, Mila.Poses.Motion);
                Drawing.CheckPose("Care");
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
                    Frame.Capture($"lift-{label}-{step:D2}");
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
        }
    }
}

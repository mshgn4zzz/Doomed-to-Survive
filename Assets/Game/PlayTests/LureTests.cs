using System.Collections;
using Landing.Application;
using Landing.Behaviour;
using Landing.Presentation;
using Landing.Survival;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public class LureTests : LiveRun
    {
        [UnityTest]
        public IEnumerator KeepTheCanWhenInterruptedAndFreezeItDuringPause()
        {
            PrepareArena();
            var rack = Scope.Resolve<RattleRack>();
            Assert.AreEqual(TransferResult.Done, Session.Assemble(11, false, false));
            yield return Tap(Key.N);
            yield return new WaitForSeconds(.3f);
            Assert.AreEqual(0, rack.Throws);
            Session.Player.Body.Hurt(1);
            yield return null;
            yield return null;
            Assert.IsFalse(Session.PlayerUse.IsActive);
            Assert.AreEqual(1, Session.Player.Pack.Count(Item.Rattle));
            Assert.AreEqual(0, rack.Throws);
            yield return Tap(Key.N);
            yield return AwaitCondition(() => rack.Throws == 1, 1.4f, "Did not let go of the can");
            Assert.IsFalse(Feedback.TryListen(rack.Latest.Position, out NoiseTrace noise) && noise.IsLure);
            Assert.AreEqual(0, rack.Latest.Contacts);
            Assert.AreEqual(0, Session.Player.Pack.Count(Item.Rattle));
            Book.Open(BookPage.Pause);
            Vector3 position = rack.Latest.Position;
            yield return new WaitForSecondsRealtime(.19f);
            Assert.AreEqual(position, rack.Latest.Position);
            Book.Open(BookPage.Closed);
            yield return AwaitCondition(() => rack.Latest.Contacts > 0, 1.8f, "Missed the entire building");
            Assert.IsTrue(Feedback.TryListen(rack.Latest.Position, out noise));
            Assert.IsTrue(noise.IsLure);
            Assert.Less(Vector3.Distance(noise.Point, rack.Latest.Position), .3f);
            yield return Tap(Key.N);
            Assert.AreEqual(1, rack.Throws);
            yield return AwaitCondition(() => rack.Latest.IsActive == false, 5, "Lure never expired");
            Assert.AreEqual(1, rack.Throws);
        }

        [UnityTest]
        public IEnumerator LeadThePorterAwayFromTwoQuietSurvivors()
        {
            var rack = Scope.Resolve<RattleRack>();
            Orders.Direct(Order.Follow);
            Orders.ToggleFire();
            Devices.Keys(Key.LeftCtrl);
            yield return AwaitCondition(() => Mila.IsCrouching && Orders.IsTogether(), 4, "Not concealed");
            LookAt(Sight.Eye.position + new Vector3(3.2f, .8f, 9));
            Threat porter = Enemies.Spawn(Breed.Porter);
            porter.Actor.Warp(new Vector3(0, .05f, 6.63f));
            Assert.AreEqual(TransferResult.Done, Session.Assemble(11, false, false));
            Devices.Keys(Key.LeftCtrl, Key.N);
            yield return null;
            Devices.Keys(Key.LeftCtrl);
            yield return AwaitCondition(() => rack.Throws == 1, 1.5f, "Throw stalled");
            yield return AwaitCondition(() => rack.Latest.Contacts > 0, 2, "No impact");
            yield return null;
            Vector3 impact = rack.Latest.Position;
            Assert.Greater(Vector3.Distance(impact, Motor.Position), 4.5f);
            Assert.AreEqual(Tactic.CheckNoise, porter.Mind.State);
            Assert.Less(Vector3.Distance(porter.LastSeen, impact), .6f);
            Frame.Capture("lure-impact");
            float before = Vector3.Distance(porter.Position, impact);
            yield return new WaitForSeconds(.69f);
            Assert.Less(Vector3.Distance(porter.Position, impact), before - .4f);
            Assert.Greater(Vector3.Distance(porter.LastSeen, Motor.Position), 4.5f);
            Assert.AreEqual(8, Session.Ammunition);
            Frame.Capture("lure-decoy");
            Devices.Keys();
        }

        [UnityTest]
        public IEnumerator ClearARecentlyLandedCanWhenRestockingTheRange()
        {
            PrepareArena();
            var rack = Scope.Resolve<RattleRack>();
            rack.Toss(Sight.Eye);
            yield return AwaitCondition(() => rack.Latest.Contacts > 0, 1.8f, "No contact");
            RattleFlight can = rack.Latest;
            Assert.IsTrue(can.IsActive);
            yield return Tap(Key.F8);
            Assert.IsFalse(can.IsActive);
            Assert.IsNull(rack.Latest);
            Assert.IsFalse(Feedback.TryListen(can.Position, out NoiseTrace noise) && noise.IsLure);
            Assert.Greater(Session.Player.Pack.Count(Item.Milk), 0);
        }

        [UnityTest]
        public IEnumerator StopAtThinWallsEvenWhenTheArmCouldReachPastTheDoor()
        {
            PrepareArena();
            var rack = Scope.Resolve<RattleRack>();
            Transform eyes = Sight.Eye;
            var wall = new GameObject("Thin door").AddComponent<BoxCollider>();

            try
            {
                wall.transform.SetPositionAndRotation(eyes.position + eyes.forward * .321f, eyes.rotation);
                wall.size = new Vector3(2.4f, 3.9f, .017f);
                Physics.SyncTransforms();
                rack.Toss(eyes);
                rack.Advance(.22f);
                Assert.Greater(rack.Latest.Contacts, 0);
                Assert.Less(Vector3.Dot(rack.Latest.Position - wall.transform.position, eyes.forward), 0);
                Assert.IsTrue(Feedback.TryListen(eyes.position, out NoiseTrace noise));
                Assert.IsTrue(noise.IsLure);
                Assert.Less(Vector3.Dot(noise.Point - wall.transform.position, eyes.forward), 0);
                yield return null;
            }
            finally
            {
                Object.Destroy(wall.gameObject);
            }
        }
    }
}

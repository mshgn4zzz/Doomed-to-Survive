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
    public class PartnerTests : LiveRun
    {
        [UnityTest]
        public IEnumerator FindWaterAndBringItToThirstyPartner()
        {
            Bag bag = Session.Player.Pack;
            bag.TryRemove(Item.Water, bag.Count(Item.Water));
            Session.Player.Body.SpendNeeds(0, 71, 0);
            float thirst = Session.Player.Body.Water;
            yield return AwaitCondition(() => Session.Activity == Plan.ShareProvisions, 22, "No spare flask");
            Assert.AreEqual(0, bag.Count(Item.Water));
            Assert.Greater(Session.Mila.Pack.Count(Item.Water), 1);
            yield return AwaitCondition(() => bag.Count(Item.Water) > 0, 12, "Did not bring the flask");
            Assert.IsTrue(Orders.IsTogether());
            Assert.AreEqual(SharedMoment.OfferedWater, Session.History.Latest);
            Assert.GreaterOrEqual(Session.Mila.Pack.Count(Item.Water), 1);
            Assert.Less(Session.Player.Body.Water, thirst);
            LookAt(Mila.GetChest());
            Frame.Capture("flask");
            yield return new WaitForSeconds(.69f);
            Assert.AreEqual(1, bag.Count(Item.Water));
        }

        [UnityTest]
        public IEnumerator FindBandagesAndDressWoundWhenBothStartedWithNothing()
        {
            Session.Player.Body.Hurt(59);
            foreach (Survivor person in new[] { Session.Player, Session.Mila })
            {
                person.Pack.TryRemove(Item.Bandage, person.Pack.Count(Item.Bandage));
                person.Pack.TryRemove(Item.Medkit, person.Pack.Count(Item.Medkit));
            }

            yield return AwaitCondition(() => Session.Activity == Plan.GiveAid, 18, "No dressing found");
            int supplies = Session.Mila.Pack.Count(Item.Bandage);
            Assert.Greater(supplies, 0);
            yield return AwaitCondition(() => Session.Player.Body.Health >= 65, 12, "No first aid");
            Assert.IsTrue(Orders.IsTogether());
            Assert.AreEqual(supplies - 1, Session.Mila.Pack.Count(Item.Bandage));
            Assert.AreEqual(0, Session.Player.Pack.Count(Item.Bandage));
        }

        [UnityTest]
        public IEnumerator CollectResourcesThenHealAndResupply()
        {
            int initial = Session.Mila.Pack.Revision;
            Assert.AreEqual(Order.Explore, Session.Order);
            yield return AwaitCondition(() => Session.Mila.Pack.Revision > initial, 10, "No autonomous looting");
            Assert.AreEqual(Order.Explore, Session.Order);
            Frame.Capture("scouting");
            yield return Tap(Key.F3);
            Assert.Less(Session.Player.Body.Health, 50);
            yield return AwaitCondition(() => Session.Player.Body.Health > 60, 9, "Companion did not heal");
            Assert.AreEqual(0, Session.Player.Body.Bleeding);
            Assert.IsTrue(Orders.IsTogether());
            Bag owner = Session.Player.Pack;
            Assert.IsTrue(owner.TryRemove(Item.PistolRounds, owner.Count(Item.PistolRounds)));
            yield return AwaitCondition(() => owner.Count(Item.PistolRounds) > 0, 7, "Companion did not resupply");
            Assert.GreaterOrEqual(Session.Mila.Pack.Count(Item.PistolRounds), 8);
            Assert.IsTrue(Orders.IsTogether());
            Frame.Capture("handoff");
        }

        [UnityTest]
        public IEnumerator ObeyCommandsAndOpenDialogueInPerson()
        {
            yield return Tap(Key.X);
            Assert.AreEqual(Order.Follow, Session.Order);
            yield return AwaitCondition(Orders.IsTogether, 7, "Companion did not come");
            yield return new WaitForSeconds(.46f);
            LookAt(Mila.GetChest());
            yield return null;
            yield return null;
            var use = Scope.Resolve<FieldInteraction>();
            Assert.IsTrue(use.IsMila, use.Prompt);
            Frame.Capture("focus");
            yield return Tap(Key.F);
            Assert.AreEqual(BookPage.Closed, Book.Current);
            Assert.IsTrue(Scope.Resolve<Conversation>().IsActive);
            Assert.AreEqual(1, Time.timeScale);
            yield return Tap(Key.Escape);
            yield return new WaitForSeconds(.11f);
            yield return Tap(Key.X);
            Assert.AreEqual(Order.Hold, Session.Order);
            Vector3 halt = Mila.Position;
            Motor.Warp(new Vector3(2.4f, .07f, -2.2f));
            yield return new WaitForSeconds(.6f);
            Assert.Less(Vector3.Distance(Mila.Position, halt), .57f);
            LookAt(new Vector3(-.69f, 0, 6.72f));
            yield return Tap(Key.G);
            Assert.IsTrue(Orders.IsHeading);
            Vector3 target = Orders.Post;
            yield return AwaitCondition(() => Orders.IsHeading == false, 9, "Companion failed to reach mark");
            Assert.Less(Vector3.Distance(Mila.Position, target), 1.05f);
        }

        [UnityTest]
        public IEnumerator KeepTheFallenCompanionInFocusUntilLookingAway()
        {
            var use = Scope.Resolve<FieldInteraction>();
            Orders.Direct(Order.Hold);
            Motor.Warp(Mila.Position + Vector3.back * 1.54f);
            yield return new WaitForSeconds(.16f);
            LookAt(Mila.GetChest());
            yield return Tap(Key.F4);
            Assert.IsTrue(Session.Mila.Body.IsDown);
            Assert.Less(Mila.GetChest().y - Mila.Position.y, .9f);
            Assert.IsTrue(use.IsMila);
            Devices.Keys(Key.F);
            yield return new WaitForSeconds(1);
            Assert.Greater(use.Fraction, .3f);
            LookAt(Sight.Eye.position + Vector3.right);
            yield return null;
            yield return null;
            Assert.IsFalse(use.IsMila);
            Assert.AreEqual(0, use.Fraction);
            Devices.Keys();
        }

        [UnityTest]
        public IEnumerator NeverReviveThroughADividingWall()
        {
            var use = Scope.Resolve<FieldInteraction>();
            Mila.Actor.Warp(new Vector3(6.48f, .05f, .46f));
            Orders.Direct(Order.Hold);
            Motor.Warp(new Vector3(5.25f, .05f, .46f));
            yield return Tap(Key.F4);
            LookAt(Mila.GetChest());
            Assert.Less(Vector3.Distance(Mila.Position, Motor.Position), 2);
            Assert.IsTrue(Physics.Linecast(Sight.Eye.position, Mila.GetChest(), FieldRig.BuildingMask));
            Devices.Keys(Key.F);
            yield return new WaitForSeconds(2.8f);
            Assert.IsFalse(use.IsMila);
            Assert.AreEqual(0, use.Fraction);
            Assert.IsTrue(Session.Mila.Body.IsDown);
            Devices.Keys();
        }

        [UnityTest]
        public IEnumerator BothCanBeRescuedAfterFalling()
        {
            var use = Scope.Resolve<FieldInteraction>();
            yield return Tap(Key.F4);
            Assert.IsTrue(Session.Mila.Body.IsDown);
            Motor.Warp(Mila.Position + Vector3.back * 1.85f);
            yield return new WaitForSeconds(.21f);
            LookAt(Mila.Position + Vector3.up * .64f);
            yield return null;
            Assert.IsTrue(use.IsMila);
            Devices.Keys(Key.F);
            yield return new WaitForSeconds(1.34f);
            Assert.IsTrue(Motor.IsDucked);
            Assert.Greater(use.Fraction, .42f);
            Assert.IsTrue(Orders.IsWithinReach());
            Assert.Greater(Vector3.Distance(Motor.Position, Mila.Position), 1.145f);
            int before = Session.Arms.Current.Loaded;
            Devices.Aim(true, true);
            yield return new WaitForSeconds(.16f);
            Devices.Aim(false, false);
            Assert.AreEqual(before, Session.Arms.Current.Loaded);
            Assert.Less(Sight.Aim, .1f);
            Assert.IsTrue(Session.Mila.Body.IsDown);
            Frame.Capture("fallen");
            Devices.Keys();
            yield return null;
            yield return null;
            Assert.AreEqual(0, use.Fraction);
            Devices.Keys(Key.F);
            yield return new WaitForSeconds(2.7f);
            Devices.Keys();
            Assert.IsFalse(Session.Mila.Body.IsDown);
            Assert.AreEqual(1, Session.Rescues);
            Assert.AreEqual(SharedMoment.SavedMila, Session.History.Latest);
            yield return new WaitForSeconds(1.09f);
            Assert.AreEqual(Plan.Regroup, Session.Activity);
            LookAt(Mila.GetChest());
            Frame.Capture("reunited");

            yield return Tap(Key.F10);
            Assert.IsTrue(Session.Player.Body.IsDown);
            yield return new WaitForSeconds(.84f);
            Frame.Capture("help");
            yield return AwaitCondition(() => Session.Player.Body.IsDown == false, 10, "Player was not revived");
            Assert.AreEqual(2, Session.Rescues);
            Assert.AreEqual(SharedMoment.SavedPlayer, Session.History.Latest);
            Assert.Greater(Session.Player.Body.Health, 20);
        }

        [UnityTest]
        public IEnumerator FollowAtAQuietPaceWithFeetOnTheGroundAndRunWhenCalled()
        {
            Orders.Direct(Order.Hold);
            Orders.ToggleFire();
            Motor.Warp(new Vector3(0, .05f, .4f));
            Mila.Actor.Warp(new Vector3(0, .05f, -7.52f));
            LookAt(Mila.GetChest());
            Devices.Keys(Key.LeftCtrl);
            yield return null;
            Orders.Direct(Order.Follow);
            yield return AwaitCondition(() => Mila.Actor.IsMoving && Mila.IsCrouching, 3, "Did not track crouch");
            yield return new WaitForSeconds(.46f);
            int steps = Mila.Footfalls;
            var props = new MaterialPropertyBlock();
            LookAt(Mila.GetChest());
            Frame.Capture("sneak-toward-me");

            for (int i = 0; i < 36; i++)
            {
                yield return null;
                Mila.Actor.Ink.Surface.GetPropertyBlock(props);
                Assert.IsTrue(Mila.IsCrouching);
                Assert.Less(Mila.Actor.Velocity.magnitude, 2.92f);
                Assert.Less(Mila.Actor.Body.height, 1.31f);
                Assert.AreEqual(0, Mila.Actor.Ink.Pivot.localPosition.y, .001f);
                Assert.AreEqual(3, props.GetVector("_MilaStride").y);
                Assert.AreNotEqual(2, Mila.Actor.Ink.Views.Column);
            }

            Assert.Greater(Mila.Footfalls, steps);
            Devices.Keys();
            yield return AwaitCondition(() => Mila.Actor.Velocity.magnitude > 4.12f, 2, "Did not break into a run");
            yield return null;
            LookAt(Mila.GetChest());
            Frame.Capture("run-toward-me");
            Mila.Actor.Ink.Surface.GetPropertyBlock(props);
            Assert.AreEqual(2, props.GetVector("_MilaStride").y);
            Assert.AreNotEqual(2, Mila.Actor.Ink.Views.Column);
            yield return AwaitCondition(Orders.IsTogether, 5, "Did not catch up");
            yield return new WaitForSeconds(.74f);
            Mila.Actor.Ink.Surface.GetPropertyBlock(props);
            Assert.AreEqual(Vector4.zero, props.GetVector("_MilaStride"));
            int stopped = Mila.Footfalls;
            yield return new WaitForSeconds(.57f);
            Assert.AreEqual(stopped, Mila.Footfalls);
        }

        [UnityTest]
        public IEnumerator FollowRestAndTradeOffNeeds()
        {
            Orders.Direct(Order.Follow);
            yield return AwaitCondition(Orders.IsTogether, 5, "Companion could not reach player");
            Session.Mila.Body.SpendNeeds(39, 38, 57);
            int stock = Session.Mila.Pack.Count(Item.Water);
            yield return AwaitCondition(() => Session.Mila.Body.Water > 36, 7, "Companion did not drink");
            Assert.Less(Session.Mila.Pack.Count(Item.Water), stock);
            yield return AwaitCondition(() => Session.Mila.Body.Food > 36, 7, "Companion did not eat");
            Motor.Warp(new Vector3(2.72f, .05f, -11.94f));
            yield return new WaitForSeconds(1.32f);
            yield return AwaitCondition(Orders.IsTogether, 5, "Companion did not follow to cot");
            LookAt(new Vector3(2.61f, 1.053f, -13.49f));
            yield return null;
            yield return null;
            var use = Scope.Resolve<FieldInteraction>();
            Assert.IsNotNull(use.Focus, use.Prompt);
            Assert.AreEqual(Station.Rest, use.Focus.Station);
            Frame.Capture("cot");
            Devices.Keys(Key.F);
            yield return new WaitForSeconds(1.55f);
            Devices.Keys();
            Assert.Greater(Session.Player.Body.Rest, 98);
            Assert.Greater(Session.Mila.Body.Rest, 98);
        }

        [UnityTest]
        public IEnumerator ReturnToLiftWithoutLosingGear()
        {
            var rig = Scope.Resolve<FieldRig>();
            Session.Player.Pack.Add(Item.Cloth, 12);
            Motor.Warp(new Vector3(-1, .05f, 6));
            yield return Tap(Key.F4);
            Vector3 fallen = Mila.Position;
            yield return Tap(Key.F10);
            yield return new WaitForSeconds(.4f);
            Assert.AreEqual(16, Session.Player.Pack.Count(Item.Cloth));
            Assert.IsFalse(Session.Player.Body.IsDown);
            Assert.IsTrue(Session.Mila.Body.IsDown);
            Assert.AreEqual("Down", Mila.Actor.Ink.Current);
            Assert.Less(Vector3.Distance(fallen, Mila.Position), .017f);
            Assert.Less(Vector3.Distance(rig.Spawn, Motor.Position), .21f);
            Assert.AreEqual(Order.Explore, Session.Order);
        }
    }
}

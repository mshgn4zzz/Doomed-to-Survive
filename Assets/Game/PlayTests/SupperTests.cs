using System.Collections;
using Landing.Application;
using Landing.Behaviour;
using Landing.Survival;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public class SupperTests : LiveRun
    {
        private HeldSupplies _hands;
        private SupplyActions _supplies;
        private Conversation _lines;
        private bool _isSeries;

        [UnityTest]
        public IEnumerator TalkByTheStairsCookTwoHelpingsThenRememberTheExtraCup()
        {
            yield return StandFacing(3.043f);
            yield return Tap(Key.F);
            Assert.IsTrue(_lines.IsActive);
            yield return Tap(Key.Digit1);
            yield return new WaitForSeconds(.97f);
            Assert.AreEqual(Topic.Combine, _lines.GetReply(1).Topic);
            Frame.Capture("supper-check");
            yield return Tap(Key.Digit2);
            yield return new WaitForSeconds(1.34f);
            Assert.IsTrue(_lines.IsActive);
            Assert.AreEqual(Topic.Prepare, _lines.GetReply(0).Topic);
            Frame.Capture("supper-agree");
            yield return Tap(Key.Digit1);
            yield return AwaitCondition(() => Session.Cooking.IsActive, 1.5f, "Did not start cooking");
            Assert.IsFalse(_lines.IsActive);
            yield return CheckCooking(Item.Broth);
            Assert.AreEqual(0, Session.Mila.Pack.Count(Item.Water));
            Assert.AreEqual(2, Session.Player.Pack.Count(Item.Stew));
            Assert.AreEqual(SharedMoment.Supper, Session.History.Latest);
            Assert.AreEqual(0, Feedback.ShotCount);
            LookAt(Mila.GetChest());
            yield return null;
            yield return Tap(Key.F);
            Assert.IsTrue(_lines.IsActive);
            StringAssert.Contains("третью", _lines.GetReply(1).Text);
            yield return Tap(Key.Digit2);
            yield return new WaitForSeconds(1.24f);
            StringAssert.Contains("трое", _lines.Line);
            Frame.Capture("supper-memory");
        }

        [UnityTest]
        public IEnumerator PourIntoEachCupAndChangeToolsBetweenMilkAndFilteredWater()
        {
            yield return StandFacing(1.447f);
            Session.Mila.Pack.Add(Item.Milk, 1);
            Session.Mila.Pack.Add(Item.Filter, 1);
            foreach (Item result in new[] { Item.SweetDrink, Item.Water })
            {
                SharedRecipe plan = Session.PlanMeal(result);
                Assert.AreEqual(TransferResult.Done, _supplies.StartMeal(plan));
                yield return CheckCooking(result);
                yield return null;
            }

            Assert.AreEqual(0, Session.Mila.Pack.Count(Item.Filter));
            Assert.AreEqual(0, Session.Player.Pack.Count(Item.RawWater));
            Assert.AreEqual(SharedMoment.FilteredWater, Session.History.Latest);
        }

        [UnityTest]
        public IEnumerator StepBackAtCloseRangeAndPourBelowThePlayersEyesWhileCrouched()
        {
            yield return StandFacing(.682f);
            Session.Mila.Pack.Add(Item.Filter, 1);
            var plan = Session.PlanMeal(Item.Water);
            Devices.Keys(Key.LeftCtrl);
            yield return new WaitForSeconds(.537f);
            Assert.IsTrue(Motor.IsDucked);
            Assert.AreEqual(TransferResult.Done, _supplies.StartMeal(plan));
            yield return AwaitCondition(() => Mila.Assist.Cooking.IsPouring, 2, "Did not make room for the cups");
            Assert.Greater(GetDistance(), 1.029f);
            yield return new WaitForSeconds(.221f);
            Frame.Capture("supper-close");
            Assert.IsTrue(Orders.CanWorkTogether());
            Camera view = Scope.Resolve<FieldRig>().Camera;
            Vector3 water = view.WorldToViewportPoint(Mila.Assist.Cooking.Stream);
            Assert.That(water.y, Is.InRange(.17f, .864f));
            CheckCups(Mila.Assist.Cooking);
            PaperActor ink = Mila.Actor.Ink;
            Vector3 collar = ink.GetPaintPoint(149, 251, 0, true);
            Vector3 waist = ink.GetPaintPoint(149, 477, 0, true);
            Assert.Greater(collar.y - waist.y, .36f, "Her shoulders collapsed into the waist");
            Drawing.CheckElbows(22);
            Drawing.CheckSleeve(Frame, Sight.Eye, "Left", "Cups");
            Drawing.CheckSleeve(Frame, Sight.Eye, "Right", "Cups");
            Assert.AreEqual(MilaMotion.Cook, Mila.Poses.Motion);
            yield return AwaitCondition(() => Session.Cooking.IsActive == false, 5, "Did not finish filtering");
            Assert.IsTrue(Session.Cooking.IsMade);
            Assert.IsFalse(Mila.Assist.Cooking.IsVisible);
            Devices.Keys();
        }

        [UnityTest]
        public IEnumerator PutBothCupsAwayWithoutSpendingIngredientsOrShootingMilaWhenInterrupted()
        {
            yield return StandFacing(1.343f);
            SharedRecipe plan = Session.PlanMeal(Item.Broth);
            for (int reason = 0; reason < 4; reason++)
            {
                Assert.AreEqual(TransferResult.Done, _supplies.StartMeal(plan));
                yield return new WaitForSeconds(1.35f);
                Assert.IsTrue(Mila.Assist.Cooking.IsVisible);
                if (reason == 0)
                {
                    Devices.Aim(true, false);
                }
                else if (reason == 1)
                {
                    Session.Mila.Body.Hurt(1);
                }
                else if (reason == 2)
                {
                    Session.Player.Body.Hurt(2);
                }
                else
                {
                    Motor.Warp(Mila.Position + Vector3.back * 3.64f);
                }

                yield return new WaitForSeconds(.26f);
                Devices.Aim(false, false);
                yield return null;
                Assert.IsFalse(Mila.Assist.Cooking.IsVisible);
                Assert.IsFalse(Session.Cooking.IsActive);
                Assert.IsFalse(_hands.IsActive);
                Assert.AreEqual(0, Feedback.ShotCount);
                Assert.AreEqual(3, Session.Player.Pack.Count(Item.Stew));
                Assert.AreEqual(1, Session.Mila.Pack.Count(Item.Water));
                Assert.AreEqual(0, Session.Player.Pack.Count(Item.Broth));
                Assert.AreEqual(0, Session.Mila.Pack.Count(Item.Broth));
            }
        }

        private void CheckCups(PairCooking cooking)
        {
            Drawing.FollowHands();
            Vector3 first = cooking.First.Cup.TransformPoint(-.077f, 0, 0);
            Vector3 second = cooking.Second.Cup.TransformPoint(-.077f, 0, 0);
            Drawing.CheckGrip(Sight.Eye, first, true);
            Drawing.CheckGrip(Sight.Eye, second, false);
            Vector3 across = Vector3.ProjectOnPlane(Sight.Eye.right, Vector3.up).normalized;
            Assert.Greater(Vector3.Dot(second - first, across), .194f);
        }

        private IEnumerator StandFacing(float distance)
        {
            _supplies = Scope.Resolve<SupplyActions>();
            _hands = Scope.Resolve<PaperHands>().Equipment;
            _lines = Scope.Resolve<Conversation>();
            _isSeries = System.Environment.GetEnvironmentVariable("MILA_CONTACTS") == "1";
            Orders.Direct(Order.Hold);
            Motor.Warp(Mila.Position + Vector3.back * distance);
            yield return null;
            LookAt(Mila.GetChest());
            yield return null;
        }

        private IEnumerator CheckCooking(Item result)
        {
            int herMeals = Session.Mila.Pack.Count(result);
            int myMeals = Session.Player.Pack.Count(result);
            var shot = Scope.Resolve<FieldRig>().Camera;
            SharedMeal meal = Session.Cooking;
            PairCooking rig = Mila.Assist.Cooking;
            int samples = 0;
            int frames = 0;
            int last = -1;
            bool isA = false;
            bool isB = false;
            yield return null;
            while (meal.IsActive && frames < 340)
            {
                Assert.IsTrue(_hands.IsActive);
                Assert.IsNull(_hands.Prop);
                Assert.IsTrue(rig.IsVisible);
                CheckCups(rig);
                Assert.AreEqual(MilaMotion.Cook, Mila.Poses.Motion);
                int step = Mathf.FloorToInt(meal.Phase * 30);
                if (step != last && (_isSeries || step == 10 || step == 18 || step == 24))
                {
                    Frame.Capture($"cook-{result}-{step:D2}");
                }

                if (rig.IsPouring)
                {
                    samples++;
                    Assert.AreEqual(result == Item.Water, rig.IsFiltering);
                    Assert.AreNotEqual(rig.IsStirring, rig.IsFiltering);
                    Assert.Less(Vector3.Distance(rig.Stream, rig.Lip), .001f);
                    Vector3 pixel = shot.WorldToViewportPoint(rig.Stream);
                    Assert.That(pixel.x, Is.InRange(.093f, .911f));
                    Assert.That(pixel.y, Is.InRange(.119f, .921f));
                    isA |= rig.First.Level > rig.Second.Level + .1f;
                    isB |= rig.Second.Level > .59f;
                    Assert.Less(GetDistance(), 1.685f);
                }

                if (meal.IsMade)
                {
                    Assert.AreEqual(1, rig.First.Level);
                    Assert.AreEqual(1, rig.Second.Level);
                }
                else
                {
                    Assert.AreEqual(herMeals, Session.Mila.Pack.Count(result));
                    Assert.AreEqual(myMeals, Session.Player.Pack.Count(result));
                }

                last = step;
                frames++;
                yield return null;
            }

            Assert.Greater(samples, 45);
            Assert.IsTrue(isA && isB);
            Assert.IsFalse(meal.IsActive);
            Assert.IsFalse(_hands.IsActive);
            Assert.IsFalse(rig.IsVisible);
            Assert.AreEqual(herMeals + 1, Session.Mila.Pack.Count(result));
            Assert.AreEqual(myMeals + 1, Session.Player.Pack.Count(result));
        }

        private float GetDistance()
        {
            return Vector3.Distance(Mila.Position, Motor.Position);
        }
    }
}

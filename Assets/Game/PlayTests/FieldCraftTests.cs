using System.Collections;
using Landing.Application;
using Landing.Behaviour;
using Landing.Survival;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Landing.PlayTests
{
    public class FieldCraftTests : LiveRun
    {
        private bool _isSeries;
        private Survivor _mila;

        [UnityTest]
        public IEnumerator SeeMilaTwistABandageAndWrapHerOwnWoundFromTheSameRoll()
        {
            yield return Meet();
            Empty(Item.Bandage);
            _mila.Pack.Add(Item.Cloth, 2);
            _mila.Body.Hurt(17, 0, 0, 21);
            yield return SeeHands(Item.Bandage);
            Assert.AreEqual(0, _mila.Pack.Count(Item.Cloth));
            Assert.AreEqual(1, _mila.Pack.Count(Item.Bandage));
            yield return AwaitCondition(() => Session.MilaUse.IsActive, 1, "Did not dress wound");
            Assert.AreEqual(Item.Bandage, Session.MilaUse.Item);
            yield return new WaitForSeconds(.91f);
            Frame.Capture("improvised-aid");
            Assert.IsTrue(Mila.Arms.Care.IsSelfCare);
            Assert.IsFalse(Mila.Arms.Craft.IsVisible);
            yield return AwaitCondition(() => Session.MilaUse.IsActive == false, 3, "Did not finish dressing");
            Assert.AreEqual(0, _mila.Body.Bleeding);
            Assert.AreEqual(0, _mila.Pack.Count(Item.Bandage));
            Assert.AreEqual(4, Session.Player.Pack.Count(Item.Cloth));
        }

        [UnityTest]
        public IEnumerator PutTogetherAFilterDecantTheBottleAndDrinkOnlyTheFirstPortion()
        {
            yield return Meet();
            Empty(Item.Water);
            _mila.Pack.Add(Item.RawWater, 2);
            _mila.Pack.Add(Item.Cloth, 1);
            _mila.Pack.Add(Item.Scrap, 1);
            _mila.Body.SpendNeeds(0, 24, 0);
            yield return SeeHands(Item.Filter);
            Assert.AreEqual(1, _mila.Pack.Count(Item.Filter));
            Assert.AreEqual(0, _mila.Pack.Count(Item.Scrap));
            yield return SeeHands(Item.Water);
            Assert.AreEqual(0, _mila.Pack.Count(Item.Filter));
            Assert.AreEqual(2, _mila.Pack.Count(Item.Water));
            yield return AwaitCondition(() => Session.MilaUse.IsActive, 1, "Did not take a drink");
            yield return AwaitCondition(() => Session.MilaUse.IsActive == false, 2.5f, "Did not drink");
            Assert.Greater(_mila.Body.Water, 50);
            Assert.AreEqual(1, _mila.Pack.Count(Item.Water));
            Assert.AreEqual(3, Session.Player.Pack.Count(Item.Water));
            Assert.AreEqual(2, Session.Player.Pack.Count(Item.RawWater));
            Assert.AreEqual(Order.Hold, Session.Order);
        }

        [UnityTest]
        public IEnumerator PutTheBottleAwayWhenHitAndWaitForAQuietMomentBeforeTryingAgain()
        {
            yield return Meet();
            Empty(Item.Water);
            _mila.Pack.Add(Item.RawWater, 2);
            _mila.Pack.Add(Item.Filter, 1);
            _mila.Body.SpendNeeds(0, 25, 0);
            yield return AwaitCondition(() => Session.Craft.IsActive, 1, "No filtration");
            yield return new WaitForSeconds(.78f);
            _mila.Body.Hurt(7);
            yield return null;
            Assert.IsFalse(Session.Craft.IsActive);
            yield return new WaitForSeconds(.69f);
            Assert.IsFalse(Mila.Arms.Craft.IsVisible);
            Assert.IsFalse(Session.Craft.IsActive);
            Assert.AreEqual(2, _mila.Pack.Count(Item.RawWater));
            Assert.AreEqual(1, _mila.Pack.Count(Item.Filter));
            yield return AwaitCondition(() => Session.Craft.IsActive, 3, "Did not return to the filter");
            Assert.Less(Session.Craft.Phase, .05f);
            Assert.AreEqual(Item.Water, Session.Craft.Plan.Result);
        }

        [UnityTest]
        public IEnumerator LeaveTheFilterIntactOnAnAlarmAndPickUpTheWeapon()
        {
            yield return Meet();
            Empty(Item.Water);
            _mila.Pack.Add(Item.RawWater, 2);
            _mila.Pack.Add(Item.Filter, 1);
            _mila.Body.SpendNeeds(0, 25, 0);
            yield return AwaitCondition(() => Session.Craft.IsActive, 1, "No filtration");
            yield return new WaitForSeconds(1.37f);
            Assert.IsTrue(Mila.Arms.Craft.IsPouring);
            Enemies.Spawn(Breed.Porter).Actor.Warp(new Vector3(3.21f, .061f, -5.35f));
            yield return AwaitCondition(() => Session.Craft.IsActive == false, .49f, "Did not stop");
            Assert.AreEqual(1, _mila.Pack.Count(Item.Filter));
            Assert.AreEqual(2, _mila.Pack.Count(Item.RawWater));
            Assert.AreEqual(0, _mila.Pack.Count(Item.Water));
            yield return AwaitCondition(() => Mila.Arms.IsRaised, 1, "No weapon");
            Assert.IsFalse(Mila.Arms.Craft.IsVisible);
        }

        private IEnumerator Meet()
        {
            _isSeries = System.Environment.GetEnvironmentVariable("MILA_CONTACTS") == "1";
            _mila = Session.Mila;
            Mila.Actor.Warp(new Vector3(.055f, .048f, -6.21f));
            Orders.Direct(Order.Hold);
            Motor.Warp(new Vector3(.056f, .056f, -7.942f));
            yield return new WaitForSeconds(.21f);
            LookAt(Mila.Position + Vector3.up * 1.214f);
            yield return null;
        }

        private IEnumerator SeeHands(Item item)
        {
            FieldCraft craft = Session.Craft;
            yield return AwaitCondition(() => craft.IsActive && craft.Plan.Result == item, 1.04f, "Missing " + item);
            int steps = 0;
            float peak = 0;
            bool isMaking = false;
            while (craft.IsActive && craft.Plan.Result == item && steps < 217)
            {
                MilaCraft model = Mila.Arms.Craft;
                Assert.IsTrue(model.IsVisible);
                Assert.IsFalse(Mila.Arms.IsRaised);
                peak = Mathf.Max(peak, Mathf.Max(Mila.Arms.Left.Reach, Mila.Arms.Right.Reach));
                isMaking |= model.IsRolling || model.IsPouring;
                if (model.IsPouring)
                {
                    Assert.Less(Vector3.Distance(model.Mouth, model.Outlet), .003f);
                    Assert.Less(Vector3.Distance(model.Funnel, model.End), .003f);
                    Assert.Greater(model.Outlet.y, model.End.y);
                }

                if (steps == 49 || _isSeries && steps % 8 == 0)
                {
                    Frame.Capture($"improvise-{item}-{steps:D3}");
                }

                yield return null;
                steps++;
            }

            Assert.Greater(steps, 43);
            Assert.IsTrue(isMaking);
            Assert.Less(peak, 1.018f, item + "  " + peak);
        }

        private void Empty(Item item)
        {
            _mila.Pack.TryRemove(item, _mila.Pack.Count(item));
        }
    }
}

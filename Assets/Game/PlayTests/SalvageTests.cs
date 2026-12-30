using System.Collections;
using Landing.Behaviour;
using Landing.Survival;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public class SalvageTests : LiveRun
    {
        private bool _isSeries;
        private float _farthest;
        private float _reach;
        private float _jump;

        [UnityTest]
        public IEnumerator LetMilaReachEveryCacheFromTheFloorAndFromTheTopShelf()
        {
            _isSeries = System.Environment.GetEnvironmentVariable("MILA_CONTACTS") == "1";
            Orders.Direct(Order.Hold);
            var floor = Scope.Resolve<WalkSurface>();
            var stock = Scope.Resolve<LootYard>();
            yield return null;
            int visited = 0;
            Vector3 start = Mila.Position;
            foreach (SupplyPoint cache in stock.Points)
            {
                if (Orders.CanRequest(cache) == false)
                {
                    continue;
                }

                bool found = floor.TryApproach(start, Motor.Position, cache.Position, out Vector3 step);
                Assert.IsTrue(found, cache.Item + " at " + cache.Position);
                Assert.IsNotNull(cache.Visual);
                Mila.Actor.Warp(step);
                Vector3 delta = cache.Position - step;
                Vector3 flat = Vector3.ProjectOnPlane(delta, Vector3.up);
                _farthest = Mathf.Max(_farthest, flat.magnitude);
                Vector3 side = Quaternion.AngleAxis(88, Vector3.up) * flat.normalized;
                float height = Mathf.Clamp(delta.y, .696f, 1.287f);
                Sight.Eye.position = step + side * 1.896f + Vector3.up * (height + .253f) + flat * .174f;
                Sight.Eye.LookAt(step + Vector3.up * height + flat * .326f);
                CheckPickUp(cache, visited);
                visited++;
            }

            Assert.GreaterOrEqual(visited, 32);
            Assert.Less(_farthest, 1.352f);
            Assert.Less(_jump, .122f);
            Assert.Less(_reach, .155f);
        }

        [UnityTest]
        public IEnumerator TakeTheBottleOnlyOnceAndPullItFromTheShelf()
        {
            Orders.Direct(Order.Hold);
            SupplyPoint point = FindWater(false);
            int before = Session.Mila.Pack.Count(Item.Water);
            var grip = Mila.Poses.Pickup;
            Orders.AssignSupply(point);
            yield return AwaitCondition(() => grip.IsVisible && grip.Phase > .275f, 5, "No reach");
            Assert.IsFalse(grip.IsCarrying);
            Assert.IsTrue(point.IsShowing);
            Assert.AreEqual(before, Session.Mila.Pack.Count(Item.Water));
            yield return AwaitCondition(() => grip.IsCarrying, 1, "Did not lift the bottle");
            Assert.IsFalse(point.IsShowing);
            Assert.AreSame(point.Visual.sharedMesh, grip.Model.GetComponent<MeshFilter>().sharedMesh);
            Assert.Less(Vector3.Distance(grip.Contact, grip.Target), .108f, $"{grip.Contact} and {grip.Target}");
            Assert.IsNull(Orders.Request);
            Assert.AreEqual(before + point.Amount, Session.Mila.Pack.Count(Item.Water));
            Drawing.CheckBody();
            Assert.IsFalse(point.TryTake(Session.Player));
            yield return new WaitForSeconds(.321f);
            Assert.IsTrue(grip.IsCarrying);
            Assert.Greater(Vector3.Distance(grip.Target, grip.Centre), .208f);
            yield return new WaitForSeconds(.231f);
            Assert.IsFalse(grip.IsVisible);
            Assert.AreEqual(before + point.Amount, Session.Mila.Pack.Count(Item.Water));
            point.Refill();
            Assert.IsTrue(point.IsShowing);
        }

        [UnityTest]
        public IEnumerator LetThePlayerGrabTheBottleFirstAndCancelBeforeTouch()
        {
            Orders.Direct(Order.Hold);
            SupplyPoint point = FindWater(true);
            var grip = Mila.Poses.Pickup;
            int before = Session.Mila.Pack.Count(Item.Water);
            Orders.AssignSupply(point);
            yield return AwaitCondition(() => grip.IsVisible && grip.Phase > .241f, 6, "No crouched reach");
            Assert.IsTrue(Mila.IsCrouching);
            Assert.IsFalse(grip.IsCarrying);
            Assert.IsTrue(point.TryTake(Session.Player));
            yield return new WaitForSeconds(.646f);
            Assert.IsNull(Orders.Request);
            Assert.IsFalse(grip.IsVisible);
            Assert.AreEqual(before, Session.Mila.Pack.Count(Item.Water));
            point.Refill();
            Orders.AssignSupply(point);
            yield return AwaitCondition(() => grip.IsVisible && grip.Phase > .296f, 3, "Did not reach again");
            Orders.Direct(Order.Follow);
            yield return new WaitForSeconds(.746f);
            Assert.IsFalse(grip.IsVisible);
            Assert.IsTrue(point.IsShowing);
            Assert.AreEqual(before, Session.Mila.Pack.Count(Item.Water));
        }

        private void CheckPickUp(SupplyPoint point, int index)
        {
            var grip = Mila.Poses.Pickup;
            float peak = 0;
            float jump = 0;
            Vector3 current = Vector3.zero;
            for (int step = 0; step <= 40; step++)
            {
                if (step == 21)
                {
                    if (point.Station == Station.Weapon)
                    {
                        point.LiftWeapon();
                    }
                    else
                    {
                        Assert.IsTrue(point.TryTake(Session.Mila));
                    }
                }

                Mila.ReachFor(point, step / 40f);
                Assert.IsTrue(grip.IsVisible);
                Assert.AreEqual(step > 20, grip.IsCarrying);
                Assert.AreEqual(MilaMotion.Collect, Mila.Poses.Motion);
                if (step == 20)
                {
                    string anchor = $"{index} {point.Item}, {grip.Contact} and {grip.Target}, at {Mila.Position}";
                    Assert.Less(Vector3.Distance(grip.Contact, grip.Target), .155f, anchor);
                    Drawing.CheckBody();
                    peak = Vector3.Distance(grip.Contact, grip.Target);
                }

                if (step >= 26)
                {
                    Assert.Less(Vector3.Distance(grip.Centre, grip.Contact), .149f, point.Item.ToString());
                }

                if (step > 0)
                {
                    jump = Mathf.Max(jump, Vector3.Distance(grip.Contact, current));
                }

                current = grip.Contact;
                if (_isSeries && (step == 20 || step == 30 || step % 4 == 0 && (index < 6 || index == 17)) ||
                    step == 22 && (index == 3 || index == 17))
                {
                    Frame.Capture($"stock-{index:D2}-{step:D2}");
                }
            }

            _reach = Mathf.Max(_reach, peak);
            _jump = Mathf.Max(_jump, jump);
        }

        private SupplyPoint FindWater(bool isLow)
        {
            var stock = Scope.Resolve<LootYard>();
            foreach (SupplyPoint cache in stock.Points)
            {
                if (cache.Station != Station.Supplies || cache.Item != Item.Water)
                {
                    continue;
                }

                if (cache.Position.y < 1.54f && isLow == cache.IsShared)
                {
                    return cache;
                }
            }

            throw new System.InvalidOperationException("No water on this floor.");
        }
    }
}

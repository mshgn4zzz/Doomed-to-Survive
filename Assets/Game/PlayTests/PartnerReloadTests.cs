using System.Collections;
using Landing.Behaviour;
using Landing.Combat;
using Landing.Survival;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Landing.PlayTests
{
    public class PartnerReloadTests : LiveRun
    {
        [UnityTest]
        public IEnumerator MoveTheSupportHandToTheRealLatchAndChamberBeforeReturningToFire()
        {
            Orders.Direct(Order.Hold);
            yield return null;
            Motor.Warp(Mila.Position + new Vector3(-1.36f, 0, -.94f));
            yield return null;
            LookAt(Mila.GetChest());
            for (int i = 0; i < 2; i++)
            {
                if (i == 1)
                {
                    Assert.IsTrue(Session.PartnerArms.TryTakeCarbine());
                }

                while (Session.Ammunition > 0)
                {
                    Assert.IsTrue(Session.TryCompanionShot());
                }

                yield return CheckFeed(i, true);
            }
        }

        [UnityTest]
        public IEnumerator TopUpOnGuardWithARoundStillInTheChamber()
        {
            Orders.Direct(Order.Hold);
            while (Session.Ammunition > 2)
            {
                Assert.IsTrue(Session.TryCompanionShot());
            }

            LookAt(Mila.GetChest());
            yield return CheckFeed(0, false);
        }

        [UnityTest]
        public IEnumerator KeepTheReserveWhenInterruptedPriorToSeatingAndKeepTheLoadAfterwards()
        {
            Orders.Direct(Order.Hold);
            yield return null;
            while (Session.Ammunition > 0)
            {
                Assert.IsTrue(Session.TryCompanionShot());
            }

            CompanionArms arms = Session.PartnerArms;
            Bag pack = Session.Mila.Pack;
            int reserve = pack.Count(Item.PistolRounds);
            yield return AwaitCondition(() => arms.ReloadPhase > .721f, 2, "Did not reach the magazine");
            Assert.IsTrue(Mila.TryDamage(1, .283f, 0, 0));
            yield return null;
            Assert.IsFalse(arms.IsReloading);
            Assert.AreEqual(0, arms.Current.Loaded);
            Assert.AreEqual(reserve, pack.Count(Item.PistolRounds));
            yield return AwaitCondition(() => arms.ReloadPhase > .856f, 3.1f, "Did not chamber");
            Assert.IsTrue(Mila.TryDamage(1, .46f, 0, 0));
            yield return null;
            Assert.IsFalse(arms.IsReloading);
            Assert.AreEqual(8, arms.Current.Loaded);
            Assert.AreEqual(reserve - 8, pack.Count(Item.PistolRounds));
            yield return new WaitForSeconds(.65f);
            Assert.AreEqual(Plan.Guard, Session.Activity);
            Assert.AreEqual(reserve - 8, pack.Count(Item.PistolRounds));
        }

        private IEnumerator CheckFeed(int gun, bool isDry)
        {
            CompanionArms arms = Session.PartnerArms;
            Weapon current = arms.Current;
            int initial = current.Loaded;
            int reserve = Session.Mila.Pack.Count(current.Ammo);
            yield return AwaitCondition(() => arms.IsReloading, 2.44f, "No reload");
            float deadline = Time.unscaledTime + 4;
            int last = -1;
            bool isSeries = System.Environment.GetEnvironmentVariable("MILA_CONTACTS") == "1";
            bool isObserved = false;
            bool isSeated = false;
            float peak = 0;
            while (arms.IsReloading && Time.unscaledTime < deadline)
            {
                float phase = arms.ReloadPhase;
                Assert.AreEqual(Plan.Reload, Session.Activity);
                Assert.IsTrue(Mila.Arms.IsRaised);
                Assert.IsFalse(Session.TryCompanionShot());
                Assert.AreEqual(isDry, arms.IsDryReload);
                Assert.AreEqual(initial + reserve, Session.Mila.Pack.Count(current.Ammo) + Session.Ammunition);
                peak = Mathf.Max(peak, Mathf.Max(Mila.Arms.Left.Reach, Mila.Arms.Right.Reach));
                bool isLoaded = phase >= WeaponCycle.InsertPoint;
                if (isDry)
                {
                    isLoaded = phase >= WeaponCycle.ChamberPoint;
                }

                if (isLoaded)
                {
                    isSeated = true;
                    Assert.AreEqual(current.Capacity, Session.Ammunition);
                }
                else
                {
                    Assert.AreEqual(initial, Session.Ammunition);
                }

                if (phase > .77f && phase < .804f)
                {
                    isObserved = true;
                    if (isDry)
                    {
                        Vector3 latch = Mila.Arms.Weapon.GetLatch();
                        Assert.Less(Vector3.Distance(Mila.Arms.LatchGrip.position, latch), .003f);
                        Assert.IsTrue(Mila.Arms.LatchGrip.gameObject.activeInHierarchy);
                        Assert.Greater(Mila.Arms.Weapon.BoltTravel, .024f);
                    }
                    else
                    {
                        Assert.IsFalse(Mila.Arms.LatchGrip.gameObject.activeInHierarchy);
                        Assert.AreEqual(0, Mila.Arms.Weapon.BoltTravel);
                    }
                }

                int index = Mathf.FloorToInt(phase * 32);
                if (index != last && (isSeries || index == 25))
                {
                    Frame.Capture($"feed-{gun}-{initial}-{index:D2}");
                }

                last = index;
                yield return null;
            }

            Assert.IsTrue(isObserved && isSeated);
            Assert.IsFalse(arms.IsReloading);
            Assert.AreEqual(current.Capacity, Session.Ammunition);
            Assert.Less(peak, 1.074f);
            Assert.IsFalse(Mila.Arms.LatchGrip.gameObject.activeInHierarchy);
        }
    }
}

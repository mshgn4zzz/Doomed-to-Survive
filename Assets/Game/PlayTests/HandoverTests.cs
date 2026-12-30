using System.Collections;
using Landing.Application;
using Landing.Behaviour;
using Landing.Combat;
using Landing.Survival;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public class HandoverTests : LiveRun
    {
        private HeldSupplies _hands;
        private SupplyActions _supply;
        private bool _isSeries;

        [UnityTest]
        public IEnumerator SeeTheSameObjectInOnlyOnePairOfHandsAcrossThePass()
        {
            yield return StandFacing(1.69f);
            Item[] provisions = { Item.Water, Item.Broth, Item.Stew, Item.Milk, Item.SweetDrink };

            foreach (Item meal in provisions)
            {
                Session.Player.Pack.Add(meal, 1);
                Assert.AreEqual(TransferResult.Done, _supply.Offer(meal, "Давай."), meal.ToString());
                int stock = Session.Player.Pack.Count(meal);
                yield return WatchHands(meal, false);
                Assert.AreEqual(stock - 1, Session.Player.Pack.Count(meal));
                Assert.IsTrue(Session.MilaUse.IsReceived);
                Session.CancelUses();
                yield return null;
                yield return null;
                Assert.IsFalse(Mila.Poses.Parcel.IsVisible);
            }
        }

        [UnityTest]
        public IEnumerator AcceptPistolRifleAndPumpBoxesAndStillBeAbleToRaiseBothWeapons()
        {
            yield return StandFacing(1.52f);

            foreach (WeaponId gun in new[] { WeaponId.Pistol, WeaponId.Carbine, WeaponId.Pump })
            {
                if (Session.Arms.Current.Id != gun)
                {
                    Assert.IsTrue(Session.Arms.TryEquip(gun));
                    yield return new WaitForSeconds(.46f);
                }

                Item item = Session.Arms.Current.Ammo;
                Bag pack = Session.Player.Pack;
                pack.TryRemove(item, pack.Count(item));
                Assert.AreEqual(TransferResult.Done, _supply.Request(true));
                yield return WatchHands(item, true);
                Assert.AreEqual(Session.Arms.Current.Capacity, pack.Count(item));
                Assert.IsTrue(Session.Arms.TryFire());
                yield return new WaitForSeconds(.86f);
                Assert.AreEqual(WeaponMotion.Ready, Session.Arms.Action);
            }

            Mila.Aim(Motor.Position + Vector3.up, false, 1);
            Assert.IsTrue(Mila.Poses.Weapon.Frame.gameObject.activeInHierarchy);
            Assert.IsFalse(Mila.Poses.Parcel.IsVisible);
        }

        [UnityTest]
        public IEnumerator CancelAnUnfinishedExchangeOnDistanceHitAndHostileArrival()
        {
            yield return StandFacing(1.52f);
            int before = Session.Player.Pack.Count(Item.Water);
            Assert.AreEqual(TransferResult.Done, _supply.Offer(Item.Water, "Пить."));
            yield return new WaitForSeconds(.242f);
            Assert.IsTrue(Mila.Poses.Parcel.IsVisible);
            Motor.Warp(new Vector3(3.21f, 0, -6.73f));
            yield return null;
            yield return null;
            Assert.IsFalse(Session.Gift.IsActive);
            Assert.IsFalse(Mila.Poses.Parcel.IsVisible);
            Assert.AreEqual(before, Session.Player.Pack.Count(Item.Water));
            yield return StandFacing(1.56f);
            Assert.AreEqual(TransferResult.Done, _supply.Offer(Item.Water, "Пить."));
            yield return new WaitForSeconds(.34f);
            Session.Mila.Body.Hurt(8);
            yield return null;
            Assert.IsFalse(Session.Gift.IsActive);
            Assert.AreEqual(before, Session.Player.Pack.Count(Item.Water));
            Assert.AreEqual(TransferResult.Done, _supply.Offer(Item.Water, "Пить."));
            yield return new WaitForSeconds(.25f);
            Enemies.Spawn(Breed.Announcer);
            yield return null;
            yield return null;
            Assert.AreEqual(before, Session.Player.Pack.Count(Item.Water));
            Assert.IsFalse(Session.Gift.IsActive);
            Assert.IsFalse(_hands.IsActive);
            yield return AwaitCondition(() => Session.Ammunition < 8, 6, "Mila failed to recover her weapon");
            Assert.IsNotNull(Mila.Poses.Weapon);
            Assert.IsFalse(Mila.Poses.Parcel.IsVisible);
        }

        private IEnumerator StandFacing(float distance)
        {
            _supply = Scope.Resolve<SupplyActions>();
            _hands = Scope.Resolve<PaperHands>().Equipment;
            _isSeries = System.Environment.GetEnvironmentVariable("MILA_CONTACTS") == "1";
            Orders.Direct(Order.Hold);
            Motor.Warp(Mila.Position + Vector3.back * distance);
            yield return null;
            LookAt(Mila.Position + Vector3.up * 1.24f);
            yield return null;
        }

        private IEnumerator WatchHands(Item item, bool isFromMila)
        {
            Handover gift = Session.Gift;
            Assert.IsTrue(gift.IsActive);
            int last = -1;
            int samples = 0;
            bool isSeenBefore = false;
            bool isSeenAfter = false;
            string name = null;
            Transform received = null;
            yield return null;

            while (gift.IsActive && samples < 95)
            {
                MilaParcel parcel = Mila.Poses.Parcel;
                Assert.IsTrue(parcel.IsVisible, item + " " + gift.Phase);
                Drawing.CheckPose("Idle");
                Assert.IsTrue(parcel.IsExchanging);
                Assert.IsTrue(Mila.Actor.Ink.Surface.forceRenderingOff);
                Assert.AreEqual(MilaMotion.Handover, Mila.Poses.Motion);
                Assert.IsTrue(_hands.IsActive);
                bool isHeld = isFromMila == gift.IsAccepted;
                Assert.AreEqual(isHeld, _hands.Prop != null);
                Assert.AreEqual(isHeld == false, parcel.Prop != null);
                Transform active = parcel.Prop;
                if (isHeld)
                {
                    active = _hands.Prop;
                }

                if (name == null)
                {
                    name = active.name;
                }

                if (isFromMila == false && gift.IsAccepted)
                {
                    received = parcel.Prop;
                }

                Assert.IsTrue(active.gameObject.activeInHierarchy);
                Assert.AreEqual(name, active.name);
                int step = Mathf.FloorToInt(gift.Phase * 20);

                if (step != last && (step == 11 || step == 13 || _isSeries && step % 2 == 0))
                {
                    Frame.Capture($"pass-{item}-{step:D2}");
                }

                isSeenBefore |= gift.IsAccepted == false;
                isSeenAfter |= gift.IsAccepted;
                last = step;
                samples++;
                yield return null;
            }

            Assert.Greater(samples, 31);
            Assert.IsTrue(isSeenBefore);
            Assert.IsTrue(isSeenAfter);
            Assert.IsFalse(gift.IsActive);
            Assert.IsFalse(Mila.Poses.Parcel.IsVisible);
            if (isFromMila == false)
            {
                Assert.AreEqual(MilaMotion.Meal, Mila.Poses.Motion);
                Assert.IsFalse(received.gameObject.activeInHierarchy);
                Assert.IsNull(Mila.Poses.Parcel.Prop);
                Assert.AreEqual(item, Session.MilaUse.Item);
                Drawing.CheckBody();
                Assert.IsFalse(_hands.IsActive);
            }
        }
    }
}

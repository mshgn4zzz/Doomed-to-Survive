using System.Collections;
using Landing.Application;
using Landing.Behaviour;
using Landing.Combat;
using Landing.Survival;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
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
        public IEnumerator FinishTheMealWithTheVesselThatChangedHands()
        {
            yield return StandFacing(1.47f);
            Item[] meals = { Item.Water, Item.Broth, Item.Stew, Item.Milk, Item.SweetDrink };
            foreach (Item meal in meals)
            {
                Session.Mila.Body.SpendNeeds(5, 5, 0);
                Session.Player.Pack.Add(meal, 1);
                int stock = Session.Player.Pack.Count(meal) + Session.Mila.Pack.Count(meal);
                Assert.AreEqual(TransferResult.Done, _supply.Offer(meal, "Держи."), meal.ToString());
                yield return WatchHands(meal, false);
                Transform vessel = Mila.Poses.Parcel.Prop;
                Assert.IsNotNull(vessel);
                Transform stage = vessel.parent;
                var mesh = vessel.GetComponent<MeshFilter>().sharedMesh;
                Assert.Greater(mesh.bounds.size.z, .05f);
                yield return WatchMeal(meal, vessel, mesh);
                Assert.AreEqual(stock - 1, Session.Player.Pack.Count(meal) + Session.Mila.Pack.Count(meal));
                Assert.IsFalse(vessel.gameObject.activeInHierarchy);
                Assert.IsFalse(Mila.Poses.Parcel.IsExchanging);
                Assert.IsFalse(stage.gameObject.activeInHierarchy);
                Assert.IsFalse(_hands.IsActive);
                yield return null;
            }
        }

        private IEnumerator WatchMeal(Item meal, Transform vessel, Mesh mesh)
        {
            bool isLifting = false;
            bool isTasting = false;
            bool isApplied = false;
            int last = -1;
            Transform stage = vessel.parent;
            ItemUse use = Session.MilaUse;
            while (use.IsActive)
            {
                Assert.AreEqual(MilaMotion.Meal, Mila.Poses.Motion);
                Assert.AreEqual(meal, use.Item);
                Assert.IsTrue(use.IsReceived && use.IsHelping == false);
                Assert.IsFalse(_hands.IsActive);
                Drawing.CheckBody();
                Assert.IsEmpty(stage.GetComponentsInChildren<SpriteRenderer>(true));
                if (use.Phase < .89f)
                {
                    Assert.AreSame(vessel, Mila.Poses.Parcel.Prop, $"{meal} at {use.Phase}");
                    Assert.AreSame(mesh, vessel.GetComponent<MeshFilter>().sharedMesh);
                    Assert.IsTrue(vessel.gameObject.activeInHierarchy);
                }

                if (use.Phase >= .46f && use.Phase <= .685f)
                {
                    isLifting |= Vector3.Dot(vessel.up, Vector3.up) < .863f;
                    if (meal == Item.Water)
                    {
                        Assert.IsFalse(vessel.Find("BottleCap").gameObject.activeInHierarchy);
                    }
                    else if (meal == Item.Stew)
                    {
                        Assert.IsFalse(vessel.Find("PullTop").gameObject.activeInHierarchy);
                    }

                    if (use.Phase >= .615f)
                    {
                        Assert.AreEqual("SipSmall", Mila.Actor.Ink.Current);
                        float rim = .052f;
                        if (meal == Item.Water)
                        {
                            rim = .123f;
                        }

                        Assert.Less(Vector3.Distance(Mila.Poses.Parcel.Contact,
                            vessel.TransformPoint(0, rim, 0)), .004f);
                        isTasting = true;
                    }
                }

                isApplied |= use.IsApplied;
                int step = Mathf.FloorToInt(use.Phase * 24);
                if (last != step && (step == 14 || _isSeries))
                {
                    Frame.Capture($"meal-{meal}-{step:D2}");
                    last = step;
                }

                yield return null;
            }

            Assert.IsTrue(isLifting && isTasting && isApplied, meal.ToString());
        }

        [UnityTest]
        public IEnumerator ReleaseTheCupOnDamageBeforeAndAfterDrinking()
        {
            yield return StandFacing(1.63f);
            foreach (bool isEaten in new[] { false, true })
            {
                Item food = Item.Broth;
                Session.Mila.Body.SpendNeeds(5, 5, 0);
                Session.Player.Pack.Add(food, 1);
                int stock = Session.Player.Pack.Count(food);
                int pack = Session.Mila.Pack.Count(food);
                Assert.AreEqual(TransferResult.Done, _supply.Offer(food, "Держи."));
                float moment = .47f;
                if (isEaten)
                {
                    moment = .643f;
                }

                yield return AwaitCondition(() => Session.MilaUse.Phase >= moment, 4, "No drink");
                Transform mug = Mila.Poses.Parcel.Prop;
                Assert.AreEqual(isEaten, Session.MilaUse.IsApplied);
                Assert.IsTrue(Mila.TryDamage(1, .158f, 0, 0));
                yield return null;
                yield return null;

                Assert.IsFalse(Session.MilaUse.IsActive);
                Assert.IsFalse(Mila.Poses.Parcel.IsExchanging);
                Assert.IsFalse(mug.gameObject.activeInHierarchy);
                Assert.AreEqual(stock - 1, Session.Player.Pack.Count(food));
                if (isEaten == false)
                {
                    pack++;
                }

                Assert.AreEqual(pack, Session.Mila.Pack.Count(food));
                yield return new WaitForSeconds(.47f);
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
            Transform first = null;
            yield return null;

            while (gift.IsActive && Mila.Poses.Parcel.IsVisible == false)
            {
                bool isWaiting = Mila.Actor.IsMoveRequested || Mila.Poses.Motion == MilaMotion.Handover;
                Assert.IsTrue(isWaiting, item + " " + gift.Phase);
                Assert.IsFalse(gift.IsAccepted);
                Assert.Less(gift.Phase, .41f);
                Assert.IsTrue(_hands.IsActive);
                Assert.AreEqual(isFromMila == false, _hands.Prop != null);
                if (isFromMila == false)
                {
                    if (first == null)
                    {
                        first = _hands.Prop;
                        name = first.name;
                    }

                    Assert.AreSame(first, _hands.Prop);
                }

                Drawing.CheckBody();
                yield return null;
            }

            while (gift.IsActive && samples < 95)
            {
                MilaParcel parcel = Mila.Poses.Parcel;
                Assert.IsTrue(parcel.IsVisible, item + " " + gift.Phase);
                Drawing.CheckBody();
                Assert.IsTrue(parcel.IsExchanging);
                Assert.IsFalse(Mila.Actor.Ink.Surface.forceRenderingOff);
                Assert.AreEqual(MilaMotion.Handover, Mila.Poses.Motion);
                if (parcel.Prop != null)
                {
                    Assert.IsEmpty(parcel.Prop.parent.GetComponentsInChildren<SpriteRenderer>(true));
                }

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
                    first = active;
                }

                Assert.AreSame(first, active);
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
            Assert.AreEqual(isFromMila == false, Mila.Poses.Parcel.IsVisible);
            if (isFromMila == false)
            {
                Assert.AreEqual(MilaMotion.Meal, Mila.Poses.Motion);
                Assert.IsTrue(first.gameObject.activeInHierarchy);
                Assert.AreSame(first, Mila.Poses.Parcel.Prop);
                Assert.AreEqual(item, Session.MilaUse.Item);
                Drawing.CheckBody();
                Assert.IsFalse(_hands.IsActive);
            }
        }
    }
}

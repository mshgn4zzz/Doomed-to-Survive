using System.Collections;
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
    public class ErrandTests : LiveRun
    {
        [UnityTest]
        public IEnumerator CollectRifleFromTheStandAndFireOneShortBurst()
        {
            Orders.Direct(Order.Hold);
            var use = Scope.Resolve<FieldInteraction>();
            Motor.Warp(new Vector3(-2.01f, .05f, -7.76f));
            yield return null;
            yield return null;
            LookAt(new Vector3(-4.076f, 1.307f, -7.75f));
            yield return null;
            Assert.IsNotNull(use.Focus, use.Prompt);
            Assert.AreEqual(WeaponId.Carbine, use.Focus.Weapon);
            Assert.IsTrue(use.CanRequestSupply());
            Frame.Capture("rifle-order");
            yield return Tap(Key.G);
            Assert.IsNotNull(Orders.Request);
            yield return AwaitCondition(Session.PartnerArms.IsCarbineEquipped, 7, "Carbine still on the rack");
            Assert.IsFalse(use.CanRequestSupply());
            Assert.IsNull(Orders.Request);
            Assert.AreEqual(Order.Hold, Session.Order);
            Assert.AreEqual(30, Session.Ammunition);
            Assert.AreEqual(8, Session.Arms.Current.Loaded);
            Motor.Warp(new Vector3(.69f, .06f, -8.16f));
            yield return new WaitForSeconds(1.47f);
            LookAt(Mila.GetChest());
            yield return Tap(Key.C);
            yield return new WaitForSecondsRealtime(.32f);
            Frame.Capture("rifle-book");
            yield return Tap(Key.C);
            Threat enemy = Enemies.Spawn(Breed.Porter);
            enemy.Actor.Warp(new Vector3(-1.1f, 0, 6.32f));
            yield return AwaitCondition(() => Session.Ammunition < 30, 4, "No opening shot");
            Frame.Capture("rifle-stance");
            yield return new WaitForSeconds(.46f);
            Assert.IsTrue(Session.PartnerArms.IsCarbineEquipped());
            Assert.AreEqual(27, Session.Ammunition);
            Assert.Less(enemy.Mind.Health, enemy.Mind.Maximum);
            enemy.Actor.Warp(Mila.Position + Vector3.forward * 3.61f);
            yield return new WaitForSeconds(.21f);
            Assert.IsFalse(Session.PartnerArms.IsCarbineEquipped());
            Assert.AreEqual(8, Session.Ammunition);
            Assert.AreEqual(WeaponId.Pistol, Session.Arms.Current.Id);
        }

        [UnityTest]
        public IEnumerator FetchWaterFromAcrossTheRoomThenResumeFollowing()
        {
            Orders.Direct(Order.Follow);
            int stock = Session.Mila.Pack.Count(Item.Water);
            int own = Session.Player.Pack.Count(Item.Water);
            LookAt(new Vector3(4.01f, 1.203f, -7.66f));
            yield return Tap(Key.G);
            SupplyPoint request = Orders.Request;
            Assert.IsNotNull(request);
            Assert.AreEqual(Station.Supplies, request.Station);
            Assert.AreEqual(Item.Water, request.Item);
            yield return AwaitCondition(() => request.IsShowing == false, 8, "Supply was not collected");
            Assert.AreEqual(stock + request.Amount, Session.Mila.Pack.Count(Item.Water));
            Assert.AreEqual(own, Session.Player.Pack.Count(Item.Water));
            yield return AwaitCondition(Orders.IsTogether, 7, "Did not return");
            Assert.AreEqual(Plan.Follow, Session.Activity);
            Assert.IsNull(Orders.Request);
        }

        [UnityTest]
        public IEnumerator LetMilaRecoverTheDroppedMagazineOnce()
        {
            Orders.Direct(Order.Hold);
            int stock = Session.Mila.Pack.Count(Item.RifleRounds);
            int reserve = Session.Player.Pack.Count(Item.RifleRounds);
            Session.Player.Body.SpendNeeds(0, 0, 81);
            WeaponCycle arms = Session.Arms;
            Assert.IsTrue(arms.TryEquip(WeaponId.Carbine));
            yield return WaitUntilReady();

            for (int i = 0; i < 6; i++)
            {
                Assert.IsTrue(arms.TryFire());
                yield return WaitUntilReady();
            }

            Assert.IsTrue(arms.TryReload(.12f));
            yield return WaitUntilReady();
            yield return new WaitForSeconds(.74f);
            Assert.AreEqual(reserve - 6, Session.Player.Pack.Count(Item.RifleRounds));
            LookAt(Motor.Position + Vector3.forward * .78f + Vector3.up * .047f);
            yield return Tap(Key.G);
            SupplyPoint request = Orders.Request;
            Assert.IsNotNull(request);
            Assert.IsNotNull(request.Drop);
            Assert.AreEqual(6, request.Amount);
            yield return AwaitCondition(() => request.IsExpired, 6, "Magazine was not collected");
            Assert.AreEqual(stock + 6, Session.Mila.Pack.Count(Item.RifleRounds));
            Assert.AreEqual(reserve - 6, Session.Player.Pack.Count(Item.RifleRounds));
            Assert.IsFalse(request.TryTake(Session.Player));
            Assert.IsNull(Orders.Request);
            Assert.IsTrue(Mila.Poses.Pickup.IsCarrying);
            yield return new WaitForSeconds(.254f);
            Assert.IsTrue(Mila.Poses.Pickup.IsCarrying);
            Assert.AreEqual(stock + 6, Session.Mila.Pack.Count(Item.RifleRounds));
            yield return new WaitForSeconds(.35f);
            Assert.IsFalse(Mila.Poses.Pickup.IsVisible);
        }

        [UnityTest]
        public IEnumerator CancelAnOrderAndNeverDuplicateAClaimedSupply()
        {
            Orders.Direct(Order.Hold);
            int stock = Session.Mila.Pack.Count(Item.Water);
            LookAt(new Vector3(4.01f, 1.203f, -7.66f));
            yield return Tap(Key.G);
            SupplyPoint request = Orders.Request;
            Assert.IsNotNull(request);
            Orders.Direct(Order.Follow);
            Assert.IsNull(Orders.Request);
            yield return new WaitForSeconds(.62f);
            Assert.AreEqual(Plan.Follow, Session.Activity);
            Assert.IsTrue(request.IsShowing);
            Orders.AssignSupply(request);
            yield return new WaitForSeconds(.32f);
            Assert.IsTrue(request.TryTake(Session.Player));
            yield return new WaitForSeconds(.43f);
            Assert.IsNull(Orders.Request);
            Assert.AreEqual(stock, Session.Mila.Pack.Count(Item.Water));
            Assert.IsFalse(request.IsShowing);
        }
    }
}

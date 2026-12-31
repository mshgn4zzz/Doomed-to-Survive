using System.Collections;
using Landing.Application;
using Landing.Combat;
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
    public partial class BookTests
    {
        [UnityTest]
        public IEnumerator MoveIntoReachBeforeOpeningTheHands()
        {
            yield return MeetCompanion();
            Motor.Warp(Mila.Position + Vector3.back * 3.28f);
            yield return null;
            LookAt(Mila.GetChest());
            int steps = Mila.Footfalls;
            yield return OfferFromInventory(Item.Water);
            yield return AwaitTransfer(() => Mila.Actor.IsMoving, 1, "Mila did not approach");
            yield return new WaitForSeconds(.293f);
            Assert.IsFalse(Mila.Poses.Parcel.IsExchanging);
            Assert.Greater(Mila.Actor.Ink.Stride.y, .5f);
            Assert.Greater(Vector3.Dot(Mila.Actor.Ink.Heading, Vector3.back), .93f);
            Frame.Capture("give-walking");
            yield return AwaitTransfer(() => Session.Gift.IsAccepted, 2, "Hands never met");
            Assert.Less(Vector3.Distance(Mila.Position, Motor.Position), 1.418f);
            Assert.Greater(Mila.Footfalls, steps);
            Assert.AreEqual("WaterBottle", Mila.Poses.Parcel.Prop.name);
            yield return WatchStow();
        }

        [UnityTest]
        public IEnumerator RemoveTheOfferedItemIfInterruptedBeforeMilaArrives()
        {
            yield return MeetCompanion();
            Motor.Warp(Mila.Position + Vector3.back * 3.28f);
            yield return null;
            LookAt(Mila.GetChest());
            int stock = Session.Player.Pack.Count(Item.Water);
            yield return OfferFromInventory(Item.Water);
            var pair = Scope.Resolve<PaperHands>().Equipment;
            yield return AwaitTransfer(() => pair.Prop != null && Mila.Actor.IsMoving, 1, "Did not approach");
            Assert.IsFalse(Mila.Poses.Parcel.IsExchanging);
            Transform bottle = pair.Prop;
            Assert.AreEqual("WaterBottle", bottle.name);
            Session.Player.Body.Hurt(3);
            yield return null;
            yield return null;
            Assert.IsFalse(Session.Gift.IsActive);
            Assert.AreEqual(stock + 1, Session.Player.Pack.Count(Item.Water));
            Assert.IsFalse(bottle.gameObject.activeSelf);
            yield return OfferFromInventory(Item.Tape);
            yield return AwaitTransfer(() => Session.Gift.IsAccepted, 3, "Did not take the roll");
            Assert.IsFalse(bottle.gameObject.activeInHierarchy);
            Assert.AreEqual("Tape", Mila.Poses.Parcel.Prop.name);
            yield return WatchStow();
        }

        [UnityTest]
        public IEnumerator FaceThePlayerDuringAShortStepBack()
        {
            yield return MeetCompanion();
            Motor.Warp(Mila.Position + Vector3.back * .715f);
            yield return null;
            yield return OfferFromInventory(Item.Cloth);
            yield return AwaitTransfer(() => Mila.Actor.IsMoving, .471f, "Did not make room");
            yield return AwaitTransfer(() => Mila.Actor.Ink.Stride.y > 0, .173f, "Back step never shown");
            Assert.Greater(Vector3.Dot(Mila.Actor.Ink.Heading, Vector3.back), .93f);
            Assert.IsTrue(Mila.Actor.IsMoveRequested);
            Assert.Less(Mathf.Cos(Mila.Actor.Ink.Stride.w), -.8f);
            Frame.Capture("give-step-back");
            yield return AwaitTransfer(() => Session.Gift.IsAccepted, 2, "Missed close transfer");
            yield return WatchStow();
        }

        [UnityTest]
        public IEnumerator LowerBothPairsOfHandsWhenThePlayerBreaksOffBeforeContact()
        {
            yield return MeetCompanion();
            Bag bag = Session.Player.Pack;
            int stock = bag.Count(Item.Lamp);
            int lamps = Session.Mila.Pack.Count(Item.Lamp);
            yield return OfferFromInventory(Item.Lamp);
            var pair = Scope.Resolve<PaperHands>().Equipment;
            yield return AwaitTransfer(() => Session.Gift.Phase > .419f, 1, "Not offering");
            Assert.IsTrue(Mila.Poses.Parcel.IsExchanging);
            Assert.AreEqual("PocketTorch", pair.Prop.name);
            Transform body = pair.Prop;
            Material surface = body.GetComponentInChildren<MeshRenderer>().sharedMaterial;
            Assert.IsFalse(surface.HasProperty("_MilaPrint"));
            Drawing.CheckBody();
            Devices.Aim(false, true);
            yield return null;
            Devices.Aim(false, false);
            yield return null;
            Assert.IsFalse(Session.Gift.IsAccepted);
            Assert.IsFalse(Session.Gift.IsActive);
            Assert.AreEqual(stock + 1, bag.Count(Item.Lamp));
            Assert.AreEqual(lamps, Session.Mila.Pack.Count(Item.Lamp));
            Assert.IsFalse(body.gameObject.activeInHierarchy);
            Assert.IsFalse(Mila.Poses.Parcel.IsExchanging);
            Assert.IsNull(pair.Prop);
            CheckClear(surface);
            yield return AwaitTransfer(() => Sight.Aim < .05f, 1, "Sight stayed raised");
            yield return OfferFromInventory(Item.Lamp);
            yield return AwaitTransfer(() => Session.Gift.Reaction > .566f, 2, "No inspection on retry");
            Light lamp = Mila.Poses.Parcel.Prop.GetComponentInChildren<Light>();
            Assert.IsTrue(lamp.isActiveAndEnabled);
            Session.Player.Body.Hurt(3);
            yield return null;
            yield return null;
            Assert.IsFalse(lamp.isActiveAndEnabled);
            Assert.IsFalse(Session.Gift.IsActive);
            Assert.IsTrue(Session.Gift.IsAccepted);
            Assert.IsFalse(Mila.Poses.Parcel.IsExchanging);
            Assert.IsNull(pair.Prop);
            Assert.AreEqual(stock + 1, bag.Count(Item.Lamp));
            Assert.AreEqual(lamps + 1, Session.Mila.Pack.Count(Item.Lamp));
            CheckClear(surface);
        }

        private void CheckClear(Material surface)
        {
            Assert.IsNotNull(surface);
            Assert.IsNull(Mila.Poses.Parcel.Prop);
            Assert.IsFalse(Mila.Poses.Parcel.IsExchanging);
        }

        [UnityTest]
        public IEnumerator KeepTheWeaponWithItsOwnerWhenLeavingMidGesture()
        {
            yield return MeetCompanion();
            yield return Tap(Key.K);
            Click(BookAction.Inspect, (int)WeaponId.Carbine);
            Click(BookAction.ShareWeapon);
            yield return AwaitTransfer(() => Session.Gift.Reaction > .4f, 3, "Did not catch the carbine");
            Transform carbine = Mila.Poses.Parcel.Prop;
            Transform bolt = carbine.Find("Carbine.Bolt");
            Assert.Less(bolt.localPosition.z, -.067f);
            Motor.Warp(Mila.Position + Vector3.back * 4.11f);
            yield return null;
            yield return null;
            Assert.IsFalse(Session.Gift.IsActive);
            Assert.IsTrue(Session.Gift.IsAccepted);
            Assert.IsTrue(Session.PartnerArms.IsCarrying(WeaponId.Carbine));
            Assert.IsFalse(Session.Arms.Kit.IsOwned(WeaponId.Carbine));
            Assert.IsFalse(carbine.gameObject.activeInHierarchy);
            Assert.AreEqual(Vector3.zero, bolt.localPosition);
            Assert.IsFalse(Mila.Poses.Parcel.IsExchanging);
            Assert.IsNull(Mila.Poses.Parcel.Prop);
        }

        private IEnumerator OfferFromInventory(Item item)
        {
            Session.Player.Pack.Add(item, 1);
            yield return Tap(Key.Tab);
            Click(BookAction.Select, (int)item);
            Click(BookAction.Trade);
            Assert.IsTrue(Session.Gift.IsActive, item.ToString());
            Assert.AreEqual(item, Session.Gift.Item);
        }
    }
}

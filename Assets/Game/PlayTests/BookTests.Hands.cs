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
        public IEnumerator SeeGauzeAndMedicineBeforeShePutsThemAway()
        {
            yield return MeetCompanion();
            yield return HandOver(Item.Bandage, "BandageRoll");
            yield return HandOver(Item.Dressing, "DressingRoll");
            yield return HandOver(Item.Tablets, "Blister");
            yield return HandOver(Item.Medkit, "MedicineBox");
        }

        [UnityTest]
        public IEnumerator LetTheBottleDisappearBeforeTakingTheNextDrinkFromThePack()
        {
            yield return MeetCompanion();
            Session.Player.Pack.Add(Item.Water, 1);
            int stock = Session.Mila.Pack.Count(Item.Water);
            yield return Tap(Key.Tab);
            Click(BookAction.Select, (int)Item.Water);
            Click(BookAction.Trade);
            Handover gift = Session.Gift;
            yield return AwaitTransfer(() => gift.Reaction >= .335f, 2, "Did not take the bottle");
            Session.Mila.Body.SpendNeeds(0, 57, 0);
            yield return WatchStow();
            Assert.IsFalse(Session.MilaUse.IsActive, "Started drinking before putting the bottle away");
            Assert.AreEqual(stock + 1, Session.Mila.Pack.Count(Item.Water));
            yield return new WaitForSeconds(.19f);
            Assert.IsFalse(Session.MilaUse.IsActive, "Skipped the rest pose between actions");
            yield return AwaitCondition(() => Session.MilaUse.IsActive, 1.26f, "Did not notice the thirst");
            Assert.AreEqual(Item.Water, Session.MilaUse.Item);
            Assert.IsTrue(Session.MilaUse.IsAutomatic);
            yield return AwaitCondition(() => Session.MilaUse.IsActive == false, 3.61f, "Did not finish drinking");
            Assert.IsTrue(Session.MilaUse.IsApplied);
            Assert.AreEqual(stock, Session.Mila.Pack.Count(Item.Water));
        }

        [UnityTest]
        public IEnumerator DistinguishCansWaterAndPreparedMeals()
        {
            yield return MeetCompanion();
            yield return HandOver(Item.Water, "WaterBottle");
            yield return HandOver(Item.RawWater, "RawWater");
            yield return HandOver(Item.Stew, "StewTin");
            yield return HandOver(Item.Milk, "MilkTin");
            yield return HandOver(Item.Broth, "BrothCup");
            yield return HandOver(Item.SweetDrink, "SweetCup");
        }

        [UnityTest]
        public IEnumerator MatchEveryToolToTheDrawingWhileHerRifleIsOnHerBack()
        {
            yield return MeetCompanion();
            Assert.IsTrue(Session.PartnerArms.TryTakeCarbine());
            yield return HandOver(Item.Tape, "Tape");
            yield return HandOver(Item.Scrap, "Scrap");
            yield return HandOver(Item.Cloth, "Cloth");
            yield return HandOver(Item.Bedroll, "SleepingRoll");
            yield return HandOver(Item.Filter, "Filter");
            yield return HandOver(Item.Lamp, "PocketTorch");
            Assert.IsFalse(Session.IsLampOn);
        }

        [UnityTest]
        public IEnumerator KeepTheAmmunitionInItsBoxAndTheRattleInHand()
        {
            yield return MeetCompanion();
            yield return HandOver(Item.PistolRounds, "PistolBox");
            yield return HandOver(Item.RifleRounds, "RifleBox");
            yield return HandOver(Item.Shells, "PumpBox");
            yield return HandOver(Item.Rattle, "Rattle");
            Assert.AreEqual(0, Scope.Resolve<RattleRack>().Throws);
        }

        [UnityTest]
        public IEnumerator WorkTheActionAndReturnTheLongGunsAndTools()
        {
            yield return MeetCompanion();
            yield return Lend(WeaponId.Carbine);
            yield return Lend(WeaponId.Pump);
            yield return Lend(WeaponId.Knife);
            yield return Lend(WeaponId.Hatchet);
            yield return Lend(WeaponId.Pipe);
        }

        private IEnumerator HandOver(Item item, string model)
        {
            Bag sender = Session.Player.Pack;
            Bag receiver = Session.Mila.Pack;
            int amount = Session.Gift.GetBundle(item);
            sender.Add(item, amount);
            int before = sender.Count(item);
            int original = receiver.Count(item);
            yield return Tap(Key.Tab);
            Click(BookAction.Select, (int)item);
            Click(BookAction.Trade);
            Handover gift = Session.Gift;
            Assert.IsTrue(gift.IsActive, model);
            Assert.IsFalse(gift.IsBundle, model);
            Assert.AreEqual(amount, gift.Amount);
            yield return TrackContact(model);
            Assert.AreEqual(before - amount, sender.Count(item));
            Assert.AreEqual(original + amount, receiver.Count(item));
            yield return CheckGesture(item);
            yield return WatchStow();
            Assert.AreEqual(original + amount, receiver.Count(item));
            Assert.AreEqual(before - amount, sender.Count(item));
        }

        private IEnumerator Lend(WeaponId id)
        {
            Weapon weapon = Session.Arms.Kit.Get(id);
            int bullets = weapon.Loaded;
            yield return Tap(Key.K);
            Click(BookAction.Inspect, (int)id);
            Click(BookAction.ShareWeapon);
            Handover gift = Session.Gift;
            Assert.IsTrue(gift.IsWeapon);
            Assert.IsTrue(gift.IsActive);
            yield return TrackContact(id.ToString());
            Assert.IsTrue(Session.PartnerArms.IsCarrying(id));
            Assert.IsFalse(Session.Arms.Kit.IsOwned(id));
            yield return AwaitTransfer(() => gift.Reaction >= .424f, 2, "Did not look at the weapon");
            CheckIllustration("Pass" + id + "3");
            yield return AwaitTransfer(() => gift.Reaction >= .703f, 2, "Did not finish the inspection");
            CheckIllustration("Pass" + id + "4");
            Assert.AreEqual(bullets, weapon.Loaded);

            Frame.Capture("give-" + id);
            yield return WatchStow();
            Assert.AreEqual(bullets, weapon.Loaded, id.ToString());
            yield return Tap(Key.K);
            Click(BookAction.Inspect, (int)id);
            Click(BookAction.ShareWeapon);
            Assert.IsTrue(gift.IsFromMila);
            yield return AwaitTransfer(() => gift.Phase >= .51f, 2, "Weapon stayed on the rack");
            CheckIllustration("Pass" + id + "1");
            Assert.IsFalse(Session.Arms.Kit.IsOwned(id));
            yield return AwaitTransfer(() => gift.IsAccepted, 1, "The grip did not change hands");
            Assert.IsFalse(Mila.Poses.Parcel.IsIllustrated);
            Transform returned = Scope.Resolve<PaperHands>().Equipment.Prop;
            Assert.AreEqual(id.ToString(), returned.name);
            CheckModel(returned, FieldRig.ModelLayer);
            yield return AwaitTransfer(() => gift.IsActive == false, 2, "Did not return weapon");
            Assert.IsFalse(returned.gameObject.activeInHierarchy);
            Assert.IsTrue(Session.Arms.Kit.IsOwned(id));
            Assert.AreSame(weapon, Session.Arms.Kit.Get(id));
            Assert.IsFalse(Session.PartnerArms.IsCarrying(id));
            Assert.AreEqual(bullets, weapon.Loaded);
        }

        private IEnumerator TrackContact(string model, string basket = null)
        {
            var player = Scope.Resolve<PaperHands>();
            Handover gift = Session.Gift;
            MilaParcel scene = Mila.Poses.Parcel;
            yield return AwaitTransfer(() => gift.Phase > .556f, 1.51f, model + " never offered");
            Transform offered = player.Equipment.Prop;
            Assert.IsNotNull(offered, model);
            Assert.AreEqual(model, offered.name);
            CheckModel(offered, FieldRig.ModelLayer);
            Assert.IsFalse(scene.IsIllustrated);
            Assert.IsTrue(scene.IsExchanging);
            Vector3 offer = GetDisplayedPoint(player, offered.position);
            yield return AwaitTransfer(() => gift.IsAccepted, .45f, model + " never received");
            Assert.IsFalse(offered.gameObject.activeInHierarchy, model);
            string key = gift.Item.ToString();
            if (gift.IsWeapon)
            {
                key = gift.Weapon.Id.ToString();
            }

            if (gift.IsBundle)
            {
                key = basket;
            }

            CheckIllustration("Pass" + key + "1");
            var eye = Sight.Eye.GetComponent<Camera>();
            Vector3 received = eye.WorldToViewportPoint(scene.Centre);
            Assert.Less(Vector2.Distance(offer, received), .051f, model + " jumped on contact");
        }

        private IEnumerator WatchStow()
        {
            yield return AwaitTransfer(() => Session.Gift.IsActive == false, 3.04f, "Did not put item away");
            Assert.IsFalse(Mila.Poses.Parcel.IsExchanging);
            Assert.IsFalse(Mila.Poses.Parcel.IsIllustrated);
            Assert.IsFalse(Mila.Poses.Parcel.IsLit);
            Assert.IsNull(Scope.Resolve<PaperHands>().Equipment.Prop);
        }

        private IEnumerator CheckGesture(Item item)
        {
            Handover gift = Session.Gift;
            yield return AwaitTransfer(() => gift.Reaction >= .166f, 1.68f, "Did not inspect " + item);
            CheckIllustration("Pass" + item + "2");
            yield return AwaitTransfer(() => gift.Reaction >= .558f, 1.6f, "No inspection");
            CheckIllustration("Pass" + item + "3");
            Assert.AreEqual(item == Item.Lamp, Mila.Poses.Parcel.IsLit);
            yield return AwaitTransfer(() => gift.Reaction >= .794f, 1.6f, "Missing response");
            string finish = "4";
            if (item == Item.RawWater)
            {
                finish = "2";
            }

            CheckIllustration("Pass" + item + finish);
            Assert.IsFalse(Mila.Poses.Parcel.IsLit);
            Frame.Capture("give-" + item);
        }
    }
}

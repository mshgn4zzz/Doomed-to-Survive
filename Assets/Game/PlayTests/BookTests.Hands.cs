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
        public IEnumerator KeepToolsThreeDimensionalWhileHerRifleIsOnHerBack()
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
            yield return Lend(WeaponId.Carbine, "Carbine.Bolt", .093f);
            yield return Lend(WeaponId.Pump, "Pump.Guard", .133f);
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

        private IEnumerator Lend(WeaponId id, string mechanism = "", float travel = 0)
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
            MilaParcel scene = Mila.Poses.Parcel;
            if (weapon.IsMelee)
            {
                yield return AwaitTransfer(() => gift.Reaction >= .42f, 2, "Did not look at the tool");
                Assert.AreEqual(0, scene.Act.Mechanism);
                Assert.IsTrue(scene.Prop.gameObject.activeInHierarchy);
            }
            else
            {
                yield return AwaitTransfer(() => gift.Reaction >= .414f, 2, "Action never opened");
                Transform part = scene.Prop.Find(mechanism);
                Assert.IsNotNull(part);
                Assert.AreEqual(-travel, part.localPosition.z, .003f);
                yield return AwaitTransfer(() => gift.Reaction >= .675f, 2, "Did not face the player");
                Assert.AreEqual(Vector3.zero, part.localPosition);
            }

            Frame.Capture("give-" + id);
            yield return WatchStow();
            Assert.AreEqual(bullets, weapon.Loaded, id.ToString());
            yield return Tap(Key.K);
            Click(BookAction.Inspect, (int)id);
            Click(BookAction.ShareWeapon);
            Assert.IsTrue(gift.IsFromMila);
            yield return AwaitTransfer(() => gift.Phase >= .51f, 2, "Weapon stayed on the rack");
            Assert.AreEqual(id.ToString(), scene.Prop.name);
            Assert.IsFalse(Session.Arms.Kit.IsOwned(id));
            Transform returned = scene.Prop;
            yield return AwaitTransfer(() => gift.IsAccepted, 1, "The grip did not change hands");
            Assert.AreSame(returned, Scope.Resolve<PaperHands>().Equipment.Prop);
            CheckModel(returned, FieldRig.ModelLayer);
            yield return AwaitTransfer(() => gift.IsActive == false, 2, "Did not return weapon");
            Assert.IsFalse(returned.gameObject.activeInHierarchy);
            Assert.IsTrue(Session.Arms.Kit.IsOwned(id));
            Assert.AreSame(weapon, Session.Arms.Kit.Get(id));
            Assert.IsFalse(Session.PartnerArms.IsCarrying(id));
            Assert.AreEqual(bullets, weapon.Loaded);
        }

        private IEnumerator TrackContact(string model)
        {
            var player = Scope.Resolve<PaperHands>();
            Handover gift = Session.Gift;
            MilaParcel scene = Mila.Poses.Parcel;
            yield return AwaitTransfer(() => gift.Phase > .556f, 1.51f, model + " never offered");
            Transform offered = player.Equipment.Prop;
            Assert.AreEqual(model, offered.name);
            MeshRenderer solid = CheckModel(offered, FieldRig.ModelLayer);
            Material surface = solid.sharedMaterial;
            Assert.IsNull(scene.Prop);
            Assert.IsTrue(scene.IsExchanging);
            Vector3 offer = GetDisplayedPoint(player, offered.position);
            float apparentSize = MeasureSize(player.Camera, offered);
            Quaternion angle = Quaternion.Inverse(player.Camera.transform.rotation) * offered.rotation;
            yield return AwaitTransfer(() => gift.IsAccepted, .45f, model + " never received");
            Assert.AreSame(offered, scene.Prop, model);
            Assert.AreSame(solid, CheckModel(scene.Prop, FieldRig.PartnerLayer));
            Assert.AreSame(surface, solid.sharedMaterial);
            Assert.IsNull(player.Equipment.Prop);
            Assert.IsTrue(scene.Prop.gameObject.activeInHierarchy);
            var eye = Sight.Eye.GetComponent<Camera>();
            Vector3 received = eye.WorldToViewportPoint(scene.Prop.position);
            float ratio = MeasureSize(eye, offered) / apparentSize;
            float turn = Quaternion.Angle(angle, Quaternion.Inverse(eye.transform.rotation) * offered.rotation);
            Assert.That(ratio, Is.InRange(.943f, 1.058f), model + " changed size on contact");
            Assert.Less(turn, 8, model + " flipped on contact");
            Assert.Less(Vector2.Distance(offer, received), .051f, model + " jumped on contact");
            CheckPosture();
        }

        private IEnumerator WatchStow()
        {
            Transform stage = Mila.Poses.Parcel.Prop.parent;
            var surface = Mila.Poses.Parcel.Prop.GetComponentInChildren<MeshRenderer>().sharedMaterial;
            yield return AwaitTransfer(() => Session.Gift.IsActive == false, 3.04f, "Did not put item away");
            Assert.IsFalse(Mila.Poses.Parcel.IsExchanging);
            Assert.IsNull(Mila.Poses.Parcel.Prop);
            Assert.IsFalse(stage.gameObject.activeInHierarchy);
            CheckClear(surface);
        }

        private IEnumerator CheckGesture(Item item)
        {
            Handover gift = Session.Gift;
            Transform model = Mila.Poses.Parcel.Prop;
            string initial = Mila.Actor.Ink.Current;
            yield return AwaitTransfer(() => gift.Reaction >= .407f, 1.68f, "Did not inspect " + item);
            Assert.AreSame(model, Mila.Poses.Parcel.Prop);
            Assert.AreNotEqual(initial, Mila.Actor.Ink.Current, item.ToString());
            CheckPosture();
            Assert.AreEqual(0, model.GetComponentsInChildren<SpriteRenderer>().Length);
            if (item == Item.Lamp || item == Item.Medkit)
            {
                Assert.Greater(Mila.Poses.Parcel.Act.Mechanism, .8f);
            }

            yield return AwaitTransfer(() => gift.Reaction >= .792f, 1.6f, "Missing response");
            Assert.AreSame(model, Mila.Poses.Parcel.Prop);
            Assert.AreEqual(0, Mila.Poses.Parcel.Act.Mechanism);
            Frame.Capture("give-" + item);
        }
    }
}

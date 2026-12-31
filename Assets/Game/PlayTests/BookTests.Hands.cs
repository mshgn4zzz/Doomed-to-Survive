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
        private readonly WristTrack _rightArm = new WristTrack();
        private readonly WristTrack _leftArm = new WristTrack();
        private GesturePage _markings;

        [TearDown]
        public void ReleaseMarkings()
        {
            _markings?.Dispose();
            _markings = null;
        }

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
        public IEnumerator FollowToolsDuringAnExchangeWithTheLayerPreviewOn()
        {
            yield return MeetCompanion();
            Assert.IsTrue(Session.PartnerArms.TryTakeCarbine());
            Mila.ToggleLayers();
            yield return HandOver(Item.Tape, "Tape");
            yield return HandOver(Item.Scrap, "Scrap");
            yield return HandOver(Item.Cloth, "Cloth");
            yield return HandOver(Item.Bedroll, "SleepingRoll");
            yield return HandOver(Item.Filter, "Filter");
            yield return HandOver(Item.Lamp, "PocketTorch");
            Assert.IsTrue(Mila.IsLayered);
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
            if (item == Item.Cloth && Session.PartnerArms.IsCarbineAvailable)
            {
                yield return AwaitTransfer(() => gift.Phase > .071f, .7f, "No handoff");
                Assert.AreEqual(0, Mila.Poses.Parcel.Act.Reach);
                CheckSlingOnCollar();
            }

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
                if (id == WeaponId.Knife)
                {
                    Assert.Less(scene.Act.Left.Contact.y, scene.Act.Right.Contact.y - .128f);
                }

                yield return AwaitTransfer(() => gift.Reaction >= .425f, 2, "No inspection");
                if (id == WeaponId.Knife)
                {
                    Assert.AreEqual(GripDrawing.Trace, scene.Act.Left.Drawing);
                    Vector3 eye = (Sight.Eye.position - scene.Prop.position).normalized;
                    float blade = Mathf.Abs(Vector3.Dot(scene.Prop.right, eye));
                    Assert.Greater(blade, .46f, "Blade was edge-on while tracing the flat of it");
                    Vector3 first = GetLocalGrip(scene.Act);
                    yield return AwaitTransfer(() => gift.Reaction >= .561f, 1, "No movement along blade");
                    Vector3 second = GetLocalGrip(scene.Act);
                    Assert.Greater(second.y - first.y, .095f);
                }
            }
            else
            {
                if (id == WeaponId.Carbine || id == WeaponId.Pump)
                {
                    yield return AwaitTransfer(() => gift.Reaction >= .201f, 2, "Did not lift the stock");
                    Drawing.CheckElbows(14);
                    Drawing.CheckSleeve(Frame, Sight.Eye, "Left", id.ToString());
                    Drawing.CheckSleeve(Frame, Sight.Eye, "Right", id.ToString());
                }

                if (id == WeaponId.Carbine)
                {
                    yield return AwaitTransfer(() => gift.Reaction >= .243f, 2, "No inspection");
                    CheckTriggerFinger(scene.Prop);
                }

                yield return AwaitTransfer(() => gift.Reaction >= .414f, 2, "Action never opened");
                Transform part = scene.Prop.Find(mechanism);
                Assert.IsNotNull(part);
                Assert.AreEqual(-travel, part.localPosition.z, .003f);
                yield return AwaitTransfer(() => gift.Reaction >= .675f, 2, "Did not face the player");
                Assert.AreEqual(Vector3.zero, part.localPosition);
                Assert.Greater(scene.Act.Reaction.y, .88f);
                Assert.AreEqual(4, scene.Act.Reaction.z);
            }

            Frame.Capture("give-" + id);
            if (weapon.IsMelee == false)
            {
                yield return AwaitTransfer(() => gift.Reaction >= .881f, 1, "Did not let the barrel hang");
                Assert.Less(scene.Act.Centre.x, -.287f, "Weapon passed through her chest");
                Assert.Greater(Vector3.Dot(scene.Prop.forward, Vector3.down), .839f);
            }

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

        private void CheckTriggerFinger(Transform gun)
        {
            var eye = Sight.Eye.GetComponent<Camera>();
            Transform fingers = gun.parent.Find("Right • ink/Fingers");
            Vector3 point = fingers.position;
            Vector2 start = MeasureAnglePoint(eye, point);
            Vector2 finger = MeasureAnglePoint(eye, point + fingers.right * .073f) - start;
            Vector2 aim = MeasureAnglePoint(eye, point + gun.forward * .073f) - start;
            Assert.Less(Vector2.Angle(finger, aim), 26, "Index finger turned across the receiver");
        }

        private Vector3 GetLocalGrip(ParcelAct act)
        {
            return Quaternion.Inverse(act.Spin) * (act.Left.Contact - act.Centre);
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
            CheckHand(scene.Prop.parent, "Right • ink");
            CheckHand(scene.Prop.parent, "Left • ink");
            CheckShade(surface, scene.Prop.parent.Find("Right • ink"), "_ShadeRight");
            CheckShade(surface, scene.Prop.parent.Find("Left • ink"), "_ShadeLeft");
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
            MilaParcel scene = Mila.Poses.Parcel;
            if (item == Item.Tape)
            {
                yield return AwaitTransfer(() => gift.Reaction >= .269f, 2, "Did not lower her arm");
                CheckElbowOutline(scene.Prop.parent);
                yield return AwaitTransfer(() => gift.Reaction >= .29f, .3f, "Did not start the toss");
                CheckElbowOutline(scene.Prop.parent);
            }

            yield return AwaitTransfer(() => gift.Reaction >= .462f, 2, "No response");
            Drawing.CheckSleeve(Frame, Sight.Eye, "Left", item.ToString());
            Drawing.CheckSleeve(Frame, Sight.Eye, "Right", item.ToString());
            switch (item)
            {
                case Item.Medkit:
                    Assert.Greater(Quaternion.Angle(Quaternion.identity, scene.Prop.GetChild(0).localRotation), 90);
                    break;

                case Item.Cloth:
                    CheckSlingOnCollar();
                    break;

                case Item.Tape:
                case Item.Scrap:
                    yield return AwaitTransfer(() => gift.Reaction >= .54f, 1, "No catch");
                    Assert.Greater(scene.Act.Centre.y - scene.Act.Left.Contact.y, .11f);
                    Assert.Greater(scene.Act.Centre.y - scene.Act.Right.Contact.y, .11f);
                    break;

                case Item.Water:
                    CheckShadeOnTheBottle(scene.Prop);
                    break;

                case Item.Dressing:
                    Transform strap = scene.Prop.parent.Find("LooseBandage");
                    Transform clip = scene.Prop.parent.Find("DressingClasp");
                    Assert.IsNotNull(clip, "There is nothing to fasten the dressing with");
                    Assert.IsTrue(clip.gameObject.activeInHierarchy);
                    Assert.IsTrue(strap.gameObject.activeInHierarchy);
                    Assert.Greater(strap.localScale.z, .052f);
                    Assert.Greater(Vector3.Dot(clip.up, -clip.parent.forward), .85f);
                    Vector3 pin = clip.TransformPoint(Vector3.forward * .0092f);
                    Assert.Less(Vector3.Distance(strap.TransformPoint(Vector3.forward), pin), .002f);
                    Vector3 grip = clip.parent.InverseTransformPoint(pin);
                    Assert.Less(Vector3.Distance(grip, scene.Act.Left.Contact), .012f);
                    yield return AwaitTransfer(() => gift.Reaction >= .67f, 1, "Did not let go of the buckle");
                    Assert.IsFalse(strap.gameObject.activeSelf);
                    Assert.IsFalse(clip.gameObject.activeSelf);
                    break;

                case Item.Bedroll:
                    Drawing.CheckElbows(16);
                    break;

                case Item.Bandage:
                    Drawing.CheckElbows(16);
                    Transform loose = scene.Prop.parent.Find("LooseBandage");
                    Assert.IsTrue(loose.gameObject.activeInHierarchy);
                    Assert.Greater(loose.localScale.z, .167f);
                    break;

                case Item.Lamp:
                    yield return AwaitTransfer(() => gift.Reaction >= .59f, 1, "No light");
                    var beam = scene.Prop.GetComponentInChildren<Light>();
                    Assert.IsTrue(beam.enabled);
                    Vector3 toward = scene.Prop.parent.TransformPoint(scene.Act.Left.Contact) - beam.transform.position;
                    Assert.Less(Vector3.Angle(beam.transform.forward, toward), 7);
                    yield return AwaitTransfer(() => gift.Reaction >= .765f, 1, "Did not switch off the light");
                    Assert.IsFalse(beam.enabled);
                    break;

                case Item.Broth:
                case Item.SweetDrink:
                    Assert.IsTrue(scene.Act.IsBlinking);
                    Assert.Greater(scene.Act.Centre.y, .18f);
                    break;
            }

            Frame.Capture("give-" + item);
            if (item == Item.Scrap || item == Item.Tape)
            {
                yield return CheckCatch(scene, gift);
            }

            if (item == Item.Medkit)
            {
                yield return AwaitTransfer(() => gift.Reaction >= .538f, 1, "The lid did not lower");
                float opening = Quaternion.Angle(Quaternion.identity, scene.Prop.GetChild(0).localRotation);
                Assert.That(opening, Is.InRange(23f, 83f), "The lid snapped through her hand");
            }
        }

        private IEnumerator CheckCatch(MilaParcel scene, Handover gift)
        {
            yield return AwaitTransfer(() => gift.Reaction >= .633f, 1, "The item never came down");
            Assert.Less(Vector3.Distance(scene.Act.Left.Contact, scene.Act.Centre), .049f);
            Transform palm = scene.Prop.parent.Find("Left • ink/Fingers");
            Quaternion angle = palm.rotation;
            float limit = gift.Reaction + .065f;
            float remaining = .35f;
            while (gift.Reaction < limit && remaining > 0)
            {
                yield return null;
                remaining -= Time.captureDeltaTime;
                CheckPosture();
                Assert.Less(Quaternion.Angle(angle, palm.rotation), 27, "The wrist flipped during the catch");
                angle = palm.rotation;
            }

            Assert.GreaterOrEqual(gift.Reaction, limit);
            Assert.AreEqual(GripDrawing.Pinch, scene.Act.Left.Drawing);
            Assert.Less(Vector3.Distance(scene.Act.Left.Contact, scene.Act.Centre), .047f);
        }
    }
}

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
            yield return AwaitTransfer(() => gift.IsActive == false, 2, "Did not return weapon");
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
            Assert.AreEqual(model, player.Equipment.Prop.name);
            Assert.IsNull(scene.Prop);
            Assert.IsTrue(scene.IsExchanging);
            Vector3 offer = GetDisplayedPoint(player, player.Equipment.Prop.position);
            yield return AwaitTransfer(() => gift.IsAccepted, .45f, model + " never received");
            Assert.AreEqual(model, scene.Prop.name);
            Assert.IsNull(player.Equipment.Prop);
            Assert.IsTrue(scene.Prop.gameObject.activeInHierarchy);
            Vector3 received = Sight.Eye.GetComponent<Camera>().WorldToViewportPoint(scene.Prop.position);
            Assert.Less(Vector2.Distance(offer, received), .051f, model + " jumped on contact");
            CheckHand(scene.Prop.parent, "Right • ink");
            CheckHand(scene.Prop.parent, "Left • ink");
        }

        private void CheckPosture()
        {
            MilaParcel scene = Mila.Poses.Parcel;
            if (scene.IsExchanging == false || scene.Prop == null)
            {
                return;
            }

            if (_markings == null)
            {
                _markings = new GesturePage();
            }

            Transform stage = scene.Prop.parent;
            var eye = Sight.Eye.GetComponent<Camera>();
            CheckWrist(eye, stage.Find("Right • ink"), scene.Act.Right);
            CheckWrist(eye, stage.Find("Left • ink"), scene.Act.Left);
        }

        private void CheckWrist(Camera eye, Transform arm, WristPose pose)
        {
            Transform grip = arm.Find("Fingers");
            Vector2 socket = _markings.GetSocket(pose.Drawing);
            Vector2 elbow = MeasureAnglePoint(eye, arm.Find("Forearm").position);
            Vector2 wrist = MeasureAnglePoint(eye, grip.TransformPoint(socket * .002f));
            Vector2 palm = MeasureAnglePoint(eye, grip.position);
            Vector2 sleeve = MeasureAnglePoint(eye, arm.Find("From cuff").position);
            float upper = Vector2.Distance(sleeve, elbow);
            float lower = Vector2.Distance(wrist, elbow);
            float reach = Vector2.Distance(palm, elbow);
            float length = Vector2.Distance(palm, wrist);
            float bend = Vector2.Angle(wrist - elbow, palm - wrist);
            if (bend > 49 || reach <= length || length <= 0 || upper > length * 3.883f || lower > length * 3.58f)
            {
                Handover gift = Session.Gift;
                Assert.Fail($"{arm.name}, {pose.Drawing} at {gift.Phase:F3} + {gift.Reaction:F3}, " +
                    $"bend {bend:F2}, reach {reach:F1}, upper {upper:F1}, lower {lower:F1}, hand {length:F1}");
            }
        }

        private Vector2 MeasureAnglePoint(Camera eye, Vector3 position)
        {
            Vector3 point = eye.WorldToViewportPoint(position);
            return new Vector2(point.x * eye.aspect, point.y) * eye.pixelHeight;
        }

        private void CheckHand(Transform stage, string label)
        {
            Transform arm = stage.Find(label);
            Assert.IsNotNull(arm);
            Assert.AreEqual(0, arm.GetComponentsInChildren<MeshRenderer>().Length);
            Assert.AreEqual(4, arm.GetComponentsInChildren<SpriteRenderer>(true).Length);
            Assert.IsTrue(arm.Find("Fingers").GetComponent<SpriteRenderer>().enabled);
            Assert.IsTrue(arm.Find("Forearm").GetComponent<SpriteRenderer>().enabled);
        }

        private IEnumerator WatchStow()
        {
            Transform stage = Mila.Poses.Parcel.Prop.parent;
            yield return AwaitTransfer(() => Session.Gift.IsActive == false, 3.04f, "Did not put item away");
            Assert.IsFalse(Mila.Poses.Parcel.IsExchanging);
            Assert.IsNull(Mila.Poses.Parcel.Prop);
            Assert.IsFalse(stage.gameObject.activeInHierarchy);
        }

        private IEnumerator CheckGesture(Item item)
        {
            Handover gift = Session.Gift;
            MilaParcel scene = Mila.Poses.Parcel;
            yield return AwaitTransfer(() => gift.Reaction >= .462f, 2, "No response");
            switch (item)
            {
                case Item.Medkit:
                    Assert.Greater(Quaternion.Angle(Quaternion.identity, scene.Prop.GetChild(0).localRotation), 90);
                    break;

                case Item.Tape:
                case Item.Scrap:
                    yield return AwaitTransfer(() => gift.Reaction >= .54f, 1, "No catch");
                    Assert.Greater(scene.Act.Centre.y - scene.Act.Left.Contact.y, .11f);
                    Assert.Greater(scene.Act.Centre.y - scene.Act.Right.Contact.y, .11f);
                    break;

                case Item.Bandage:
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

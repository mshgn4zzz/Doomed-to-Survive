using System.Collections;
using Landing.Application;
using Landing.Behaviour;
using Landing.Survival;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using VContainer;

namespace Landing.PlayTests
{
    public class TreatmentTests : LiveRun
    {
        private readonly Item[] _items = { Item.Bandage, Item.Dressing, Item.Medkit, Item.Tablets };
        private bool _isSeries;
        private bool _isReel;
        private SupplyActions _supplies;
        private PaperHands _hands;

        [UnityTest]
        public IEnumerator LetMilaWrapMyWristPassTheDoseAndUseTheOrangeKit()
        {
            yield return FacePartner(1.35f);

            foreach (Item item in _items)
            {
                yield return Treat(item, true);
            }
        }

        [UnityTest]
        public IEnumerator SupportHerWristWhileTheBandageTurnsAndTheClipFastens()
        {
            yield return FacePartner(1.31f);

            foreach (Item item in _items)
            {
                yield return Treat(item, false);
            }
        }

        [UnityTest]
        public IEnumerator WithdrawFromMilaBeforeContactAndReturnControlAtOnce()
        {
            yield return FacePartner(1.21f);
            Session.Player.Body.Hurt(20);
            int stock = Session.Mila.Pack.Count(Item.Bandage);
            Assert.AreEqual(TransferResult.Done, _supplies.Start(Item.Bandage, true, UseIntent.Assist));
            yield return new WaitForSeconds(.72f);
            Assert.IsTrue(Mila.Assist.Care.IsVisible);
            Assert.IsTrue(_hands.Equipment.IsActive);
            Assert.Greater(_hands.Equipment.Lowering, .94f);
            Assert.IsFalse(Mila.Poses.IsRaised);
            _supplies.ReadCommands(new FieldInput { IsAiming = true });
            yield return new WaitForSeconds(.163f);
            Assert.IsFalse(Mila.Assist.Care.IsVisible);
            Assert.IsFalse(Session.MilaUse.IsActive);
            Assert.IsFalse(_hands.Equipment.IsActive);
            Assert.AreEqual(0, _hands.Equipment.Lowering);
            Assert.AreEqual(80, Session.Player.Body.Health, .1f);
            Assert.AreEqual(stock, Session.Mila.Pack.Count(Item.Bandage));
        }

        [UnityTest]
        public IEnumerator SeeMilaStepIntoActualReachWhenHelpingFromTheEdgeOfConversationRange()
        {
            yield return FacePartner(3.12f);
            Session.Player.Body.Hurt(20);
            int steps = Mila.Footfalls;
            Assert.AreEqual(TransferResult.Done, _supplies.Start(Item.Bandage, true, UseIntent.Assist));
            yield return new WaitForSeconds(.4f);
            Assert.IsFalse(Session.MilaUse.IsApplied);
            Assert.IsTrue(Mila.Actor.IsMoving);
            Frame.Capture("treat-approach");
            yield return AwaitCondition(() => Session.MilaUse.Phase > .53f, 2.2f, "Did not reach the wrist");
            Assert.Less(Vector3.Distance(Mila.Position, Motor.Position), 1.41f);
            Assert.Greater(Mila.Footfalls, steps);
            Vector3 contact = Camera.main.WorldToViewportPoint(Mila.Assist.Care.Wrist);
            Assert.That(contact.x, Is.InRange(.37f, .63f));
            Assert.That(contact.y, Is.InRange(.242f, .681f));
            Frame.Capture("treat-contact");
            yield return AwaitCondition(() => Session.MilaUse.IsApplied, 1, "Dressing was not applied");
            Assert.AreEqual(100, Session.Player.Body.Health, .1f);
        }

        [UnityTest]
        public IEnumerator LetMeKneelAndKeepBothSetsOfHandsOnTheWoundWhenWeTakeTurnsWithTheRoll()
        {
            yield return FacePartner(.708f);
            Devices.Keys(Key.LeftCtrl);
            yield return new WaitForSeconds(.557f);
            Assert.IsTrue(Motor.IsDucked);
            foreach (bool isHelping in new[] { true, false })
            {
                yield return Treat(Item.Bandage, isHelping);
                Assert.IsTrue(Motor.IsDucked);
            }
        }

        [UnityTest]
        public IEnumerator SeeTheHandAndTheFaceAtBothEndsOfTheFieldOfViewWhileWeHelpEachOther()
        {
            yield return FacePartner(1.34f);
            var camera = Scope.Resolve<FieldRig>().Camera;
            var options = Scope.Resolve<FieldOptions>();
            float previous = options.Fov;
            try
            {
                options.ChangeFov(-40);
                camera.aspect = 4f / 3;
                yield return Treat(Item.Dressing, true);
                yield return Treat(Item.Dressing, false);
                yield return Treat(Item.Tablets, false);
                options.ChangeFov(40);
                camera.aspect = 32f / 9;
                yield return Treat(Item.Tablets, true);
                yield return Treat(Item.Medkit, false);
            }
            finally
            {
                camera.ResetAspect();
                options.ChangeFov((previous - options.Fov) / 3);
            }
        }

        [UnityTest]
        public IEnumerator SeeTheTabletReachHerLipsFromBelowWithoutLiftingMyHandsWithIt()
        {
            yield return FacePartner(1.13f);
            Devices.Keys(Key.LeftCtrl);
            yield return new WaitForSeconds(.557f);
            Assert.IsTrue(Motor.IsDucked);
            yield return Treat(Item.Tablets, false);
            yield return Treat(Item.Tablets, true);
        }

        private void CheckDose(PairTreatment care, int step, bool isFromMila)
        {
            if (isFromMila)
            {
                if (step == 16)
                {
                    Assert.IsTrue(care.IsDispensing);
                    Transform loose = care.Tool.parent.Find("Tablet");
                    Vector3 dose = Sight.Eye.InverseTransformPoint(loose.position);
                    Assert.That(dose.z, Is.InRange(.067f, .226f));
                    Assert.That(dose.y, Is.InRange(-.159f, -.031f));
                    Assert.Less(Mathf.Abs(dose.x), .111f);
                }

                if (step != 12 && step != 14)
                {
                    return;
                }
            }
            else if (step != 10 && step != 12)
            {
                return;
            }

            var camera = Scope.Resolve<FieldRig>().Camera;
            Transform tablet = care.Tool.parent.Find("Tablet");
            Assert.IsTrue(care.IsDispensing);
            float fraction = Frame.MeasureVisibility(camera, tablet, angle: 8);
            Assert.Greater(fraction, .295f, $"Pill in palm at {step} from Mila {isFromMila}");
        }

        private void CheckTablet(PairTreatment care, float phase)
        {
            if (phase > .714f)
            {
                Assert.IsFalse(care.IsDispensing);
            }

            if (phase < .411f || phase >= .644f)
            {
                return;
            }

            Transform pill = care.Tool.parent.Find("Tablet");
            Assert.IsTrue(care.IsDispensing);
            Drawing.CheckGrip(Sight.Eye, pill.position, false);
            if (phase < .604f)
            {
                return;
            }

            Vector3 lips = Mila.Actor.Ink.GetPaintPoint(149.5f, 182.3f, 0, true);
            Vector3 aim = (lips - Sight.Eye.position).normalized;
            Vector3 ray = pill.position - Sight.Eye.position;
            Assert.Less(Vector3.Cross(aim, ray).magnitude, .027f, "Tablet missed her mouth");
            Assert.Less(Vector3.Distance(pill.position, lips), .129f);
            Assert.Greater(lips.y - care.Tool.position.y, .19f, "Blister covering the mouth");
        }

        private void CheckDrawing(PairTreatment care, bool isFromMila, float phase)
        {
            Drawing.CheckPose("Idle");
            Drawing.FollowHands();
            Assert.IsNotNull(Mila.Poses.Gesture);
            PaperActor ink = Mila.Actor.Ink;
            Vector3 collar = ink.GetPaintPoint(149, 251, 0, true);
            Vector3 waist = ink.GetPaintPoint(149, 484, 0, true);
            Assert.That(collar.y - waist.y, Is.InRange(.36f, .51f));
            if (phase < .377f || phase >= .694f)
            {
                return;
            }

            Camera camera = Scope.Resolve<FieldRig>().Camera;
            Vector3 target = camera.WorldToViewportPoint(care.Wrist);
            Vector3 tool = camera.WorldToViewportPoint(care.Tool.position);
            Assert.That(target.x, Is.InRange(.3f, .7f));
            Assert.That(target.y, Is.InRange(.179f, .776f));
            Assert.That(tool.y, Is.InRange(.137f, .821f));
            Vector3 head = camera.WorldToViewportPoint(ink.GetPaintPoint(149, 48, 0, true));
            Assert.That(head.y, Is.InRange(.476f, 1));
            if (isFromMila)
            {
                Drawing.CheckGrip(Sight.Eye, care.Tool.position, true);
            }

            Drawing.CheckElbows(13);
        }

        private IEnumerator FacePartner(float distance)
        {
            _supplies = Scope.Resolve<SupplyActions>();
            _hands = Scope.Resolve<PaperHands>();
            string mode = System.Environment.GetEnvironmentVariable("MILA_CONTACTS");
            _isSeries = mode == "1";
            _isReel = mode == "full";
            Orders.Direct(Order.Hold);
            Motor.Warp(Mila.Position + Vector3.back * distance);
            yield return null;
            LookAt(Mila.Position + Vector3.up * 1.12f);
            yield return null;
        }

        private IEnumerator Treat(Item item, bool isFromMila)
        {
            Survivor medic = Session.Player;
            Survivor patient = Session.Mila;
            ItemUse use = Session.PlayerUse;
            string label = "help";

            if (isFromMila)
            {
                medic = Session.Mila;
                patient = Session.Player;
                use = Session.MilaUse;
                label = "receive";
            }

            if (Motor.IsDucked)
            {
                label += "Low";
            }

            int width = 1600;
            int height = 900;
            var lens = Scope.Resolve<FieldOptions>();
            if (lens.Fov < 57)
            {
                label += "Near";
                width = 1200;
            }
            else if (lens.Fov > 94)
            {
                label += "Wide";
                width = 2560;
                height = 720;
            }

            Vitals body = patient.Body;
            body.Restore();
            body.Hurt(25);

            if (item == Item.Tablets)
            {
                body.Hurt(1, poisonSeconds: 17);
            }

            medic.Pack.Add(item, 1);
            int stock = medic.Pack.Count(item);
            Assert.AreEqual(TransferResult.Done, _supplies.Start(item, isFromMila, UseIntent.Assist));
            yield return null;
            int samples = 0;
            int last = -1;
            float visible = 0;
            float closest = float.MaxValue;
            float travel = 0;
            PairTreatment care = Mila.Assist.Care;
            Assert.IsTrue(care.IsVisible);
            Assert.IsNotNull(care.Tool);
            Vector3 previous = care.Tool.position;

            while (use.IsActive && samples < 179)
            {
                Assert.IsTrue(care.IsVisible);
                if (use.Phase > .11f && use.Phase < .91f)
                {
                    Assert.IsTrue(care.Tool.gameObject.activeInHierarchy);
                }
                Assert.IsFalse(Mila.Poses.Parcel.IsVisible);
                Assert.IsNull(Mila.Poses.Weapon);
                Assert.AreEqual(MilaMotion.Bandage, Mila.Poses.Motion);
                CheckDrawing(care, isFromMila, use.Phase);
                if (item == Item.Tablets && isFromMila == false)
                {
                    CheckTablet(care, use.Phase);
                }

                if (care.IsHelpingHandVisible == false)
                {
                    Assert.IsFalse(care.IsDispensing || care.IsWrapped || care.IsSecured);
                }

                travel += Vector3.Distance(previous, care.Tool.position);
                previous = care.Tool.position;
                closest = Mathf.Min(closest, Vector3.Distance(care.Contact, previous));
                int step = Mathf.FloorToInt(use.Phase * 20);

                if (step != last && item == Item.Tablets)
                {
                    CheckDose(care, step, isFromMila);
                }

                if (step != last && (step == 10 || _isSeries && step % 2 == 0))
                {
                    Drawing.CheckBody();
                    Frame.Capture($"pair-{label}-{item}-{step:D2}", width, height);
                }

                if (step != last && (step == 13 || step == 16 || step == 18) && care.IsWrapped)
                {
                    Transform wrap = care.Tool.parent.Find("Wrap");
                    Transform clip = care.Tool.parent.Find("Fastener");
                    float shown = Frame.MeasureVisibility(Scope.Resolve<FieldRig>().Camera, wrap, clip);
                    Assert.Greater(shown, .32f, $"Cuff over dressing at {label} {item} {step}");
                    if (step == 16)
                    {
                        Assert.Greater(shown, .487f, $"Covered the finished dressing at {label} {item}");
                    }
                }

                if (step != last && (step == 8 || step == 12))
                {
                    var camera = Scope.Resolve<FieldRig>().Camera;
                    visible = Mathf.Max(visible, Frame.MeasureVisibility(camera, care.Tool));
                }

                if (step != last && step == 9)
                {
                    Drawing.CheckSleeve(Frame, Sight.Eye, "Left", label);
                    Drawing.CheckSleeve(Frame, Sight.Eye, "Right", label);
                    Transform fingers = Mila.Actor.Ink.Pivot.parent.Find(
                        "Mila • interaction points/Mila • present/Left • ink/Fingers");
                    float palm = Frame.MeasureVisibility(Scope.Resolve<FieldRig>().Camera, fingers);
                    Assert.Greater(palm, .321f, $"Hidden fingers at {label} {item}");
                }

                if (use.Phase > .67f && use.Phase < .74f)
                {
                    Assert.AreEqual(item == Item.Dressing || item == Item.Bandage, care.IsWrapped);
                    Assert.AreEqual(item == Item.Dressing, care.IsSecured);
                }

                if (_isReel)
                {
                    Frame.Capture($"stitch-{label}-{item}-{samples:D3}", width, height);
                }

                samples++;
                last = step;
                yield return null;
            }

            Assert.Greater(samples, 43);
            Assert.IsFalse(use.IsActive);
            Assert.IsTrue(use.IsApplied);
            Assert.AreEqual(stock - 1, medic.Pack.Count(item));
            Assert.Less(closest, .004f);
            Assert.Greater(travel, .35f);
            Assert.Greater(visible, .312f, $"Lost {item} behind the {label} hand");
            Assert.IsNull(Mila.Poses.Gesture);
            Assert.IsFalse(care.IsVisible);
            Assert.IsFalse(_hands.Equipment.IsActive);
        }
    }
}

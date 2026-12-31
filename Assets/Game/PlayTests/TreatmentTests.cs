using System.Collections;
using Landing.Application;
using Landing.Behaviour;
using Landing.Survival;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public class TreatmentTests : LiveRun
    {
        private readonly Item[] _items = { Item.Bandage, Item.Dressing, Item.Medkit, Item.Tablets };
        private bool _isSeries;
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
            Assert.Greater(Mila.Actor.Ink.Stride.y, 0, Mila.Actor.Ink.Current);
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

        private IEnumerator FacePartner(float distance)
        {
            _supplies = Scope.Resolve<SupplyActions>();
            _hands = Scope.Resolve<PaperHands>();
            _isSeries = System.Environment.GetEnvironmentVariable("MILA_CONTACTS") == "1";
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
            float closest = float.MaxValue;
            float travel = 0;
            PairTreatment care = Mila.Assist.Care;
            while (use.IsActive && care.IsVisible == false)
            {
                Assert.IsTrue(Mila.Actor.IsMoveRequested || Mila.Poses.Motion == MilaMotion.Bandage);
                Assert.IsFalse(use.IsApplied);
                Assert.Less(use.Phase, .34f);
                Drawing.CheckBody();
                yield return null;
            }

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

                Assert.IsFalse(Mila.Poses.Parcel.IsExchanging);
                Assert.IsNull(Mila.Poses.Weapon);
                Assert.AreEqual(MilaMotion.Bandage, Mila.Poses.Motion);
                if (isFromMila == false && use.Phase > .09f)
                {
                    Drawing.CheckPose("Wrap1");
                }

                travel += Vector3.Distance(previous, care.Tool.position);
                previous = care.Tool.position;
                closest = Mathf.Min(closest, Vector3.Distance(care.Contact, previous));
                int step = Mathf.FloorToInt(use.Phase * 20);

                if (step != last && (step == 10 || _isSeries && step % 2 == 0))
                {
                    Drawing.CheckBody();
                    Frame.Capture($"pair-{label}-{item}-{step:D2}");
                }

                if (use.Phase > .67f && use.Phase < .74f)
                {
                    Assert.AreEqual(item == Item.Dressing || item == Item.Bandage, care.IsWrapped);
                    Assert.AreEqual(item == Item.Dressing, care.IsSecured);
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
            Assert.IsFalse(care.IsVisible);
            Assert.IsFalse(_hands.Equipment.IsActive);
        }
    }
}

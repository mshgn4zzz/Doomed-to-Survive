using System.Collections;
using System.Collections.Generic;
using Landing.Application;
using Landing.Behaviour;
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
    public class UseTests : LiveRun
    {
        [UnityTest]
        public IEnumerator PerformEachPlayerActionWithMovingMeshesInTheHandCamera()
        {
            var supplies = Scope.Resolve<SupplyActions>();
            var hands = Scope.Resolve<PaperHands>();
            HeldSupplies held = hands.Equipment;
            PrepareArena();
            var items = new[]
            {
                Item.Stew, Item.Milk, Item.Water, Item.Tablets, Item.Bandage, Item.Medkit, Item.Lamp, Item.Bedroll,
                Item.Broth, Item.SweetDrink, Item.Dressing, Item.Rattle
            };

            foreach (Item item in items)
            {
                Survivor player = Session.Player;
                PrepareItem(player, item);
                int before = player.Pack.Count(item);
                Assert.AreEqual(TransferResult.Done, supplies.Start(item, false));
                var checkpoints = new[] { .229f, .373f, .477f, .601f, .716f, .8f };
                int seen = 0;
                int moving = 0;
                Vector3 previous = Vector3.zero;
                float deadline = Time.unscaledTime + 4;

                while (Session.PlayerUse.IsActive && Time.unscaledTime < deadline)
                {
                    yield return null;
                    float phase = Session.PlayerUse.Phase;

                    if (seen >= checkpoints.Length || phase < checkpoints[seen])
                    {
                        continue;
                    }

                    Assert.IsTrue(held.IsActive);
                    Assert.AreEqual(item, held.Item);
                    Transform prop = held.Prop;
                    Assert.IsNotNull(prop, item.ToString());
                    Assert.IsTrue(prop.IsChildOf(hands.Camera.transform));
                    Assert.IsTrue(prop.gameObject.activeInHierarchy);
                    Assert.IsNotNull(prop.GetComponent<MeshRenderer>());
                    Assert.Greater(prop.GetComponent<MeshFilter>().sharedMesh.vertexCount, 200);
                    Assert.Greater(hands.Camera.transform.InverseTransformPoint(prop.position).z, .06f);

                    if (Vector3.Distance(previous, prop.position) > .003f)
                    {
                        moving++;
                    }

                    previous = prop.position;
                    Vector3 screen = hands.Camera.WorldToViewportPoint(prop.position);
                    Assert.That(screen.x, Is.InRange(.03f, .97f), item.ToString());
                    Assert.That(screen.y, Is.InRange(-.13f, 1.15f), item.ToString());
                    Frame.Capture($"hands-{item}-{seen}");
                    seen++;
                }

                Assert.AreEqual(checkpoints.Length, seen, item.ToString());
                Assert.GreaterOrEqual(moving, 3, item.ToString());
                Assert.IsFalse(held.IsActive);
                Assert.IsFalse(Session.PlayerUse.IsActive);
                Assert.IsTrue(Session.PlayerUse.IsApplied);

                if (item != Item.Lamp && item != Item.Bedroll)
                {
                    before--;
                }

                Assert.AreEqual(before, player.Pack.Count(item));
            }
        }

        [UnityTest]
        public IEnumerator AnimateMilaForEveryUsableSupplyAndKeepFeetStill()
        {
            var supplies = Scope.Resolve<SupplyActions>();
            Orders.Direct(Order.Hold);
            Motor.Warp(Mila.Position + Vector3.back * 2.68f);
            yield return null;
            LookAt(Mila.Position + Vector3.up * .84f + Vector3.right * .36f);
            yield return null;
            Vector3 start = Mila.Position;
            var items = new[]
            {
                Item.Stew, Item.Milk, Item.Water, Item.Tablets, Item.Bandage, Item.Medkit, Item.Broth,
                Item.SweetDrink, Item.Dressing, Item.Bedroll
            };

            foreach (Item item in items)
            {
                PrepareItem(Session.Mila, item);

                if (item == Item.Bedroll)
                {
                    LookAt(Mila.Position + Vector3.right * .39f + Vector3.up * .36f);
                }

                Assert.AreEqual(TransferResult.Done, supplies.Start(item, true));
                if (item == Item.Stew || item == Item.Milk || item == Item.Water || item == Item.Broth ||
                    item == Item.SweetDrink)
                {
                    yield return CheckMeal(item, start);
                    continue;
                }

                if (item != Item.Bedroll)
                {
                    yield return CheckSelfCare(item, start);
                    continue;
                }

                var cells = new HashSet<string>();
                float deadline = Time.unscaledTime + 4;

                while (Session.MilaUse.IsActive && Time.unscaledTime < deadline)
                {
                    yield return null;

                    if (Session.MilaUse.IsActive && cells.Add(Mila.Actor.Ink.Current) && cells.Count == 3)
                    {
                        Frame.Capture("mila-" + item);
                    }
                }

                Assert.AreEqual(3, cells.Count, item.ToString());
                Assert.IsTrue(Session.MilaUse.IsApplied);
                Assert.Less(Vector3.Distance(Mila.Position, start), .17f);
            }
        }

        [UnityTest]
        public IEnumerator InterruptHealingAndResumeAfterPauseWithoutLosingSupplies()
        {
            PrepareArena();
            int loaded = Session.Arms.Current.Loaded;
            int count = Session.Player.Pack.Count(Item.Bandage);
            Session.Player.Body.Hurt(45);
            yield return Tap(Key.H);
            yield return new WaitForSeconds(.46f);
            Assert.IsTrue(Session.PlayerUse.IsActive);
            Devices.Aim(true, false);
            yield return new WaitForSeconds(.35f);
            Devices.Aim(false, false);
            yield return null;
            Assert.IsFalse(Session.PlayerUse.IsActive);
            Assert.AreEqual(loaded, Session.Arms.Current.Loaded);
            Assert.AreEqual(count, Session.Player.Pack.Count(Item.Bandage));
            yield return WaitUntilReady();
            yield return Tap(Key.H);
            yield return new WaitForSeconds(.57f);
            Book.Open(BookPage.Pause);
            float at = Session.PlayerUse.Phase;
            yield return new WaitForSecondsRealtime(.32f);
            Assert.AreEqual(at, Session.PlayerUse.Phase);
            Assert.Greater(at, 0);
            Book.Open(BookPage.Closed);
            yield return AwaitCondition(() => Session.PlayerUse.IsApplied, 3, "Heal stalled");
            Assert.AreEqual(count - 1, Session.Player.Pack.Count(Item.Bandage));
            Assert.AreEqual(87, Session.Player.Body.Health);
            yield return Tap(Key.F8);
            Assert.IsFalse(Session.PlayerUse.IsActive);
            Assert.IsFalse(Session.MilaUse.IsActive);
        }

        [UnityTest]
        public IEnumerator ExchangeFirstAidThenStepOutOfReach()
        {
            var supplies = Scope.Resolve<SupplyActions>();
            Orders.Direct(Order.Hold);
            Motor.Warp(Mila.Position + Vector3.back * 1.86f);
            yield return null;
            LookAt(Mila.GetChest() + Vector3.right * .28f);
            yield return null;
            Session.Mila.Body.Hurt(28);
            int bandages = Session.Player.Pack.Count(Item.Bandage);
            Assert.AreEqual(TransferResult.Done, supplies.Aid(false, true));
            yield return new WaitForSeconds(.8f);
            Frame.Capture("give-aid");
            Motor.Warp(new Vector3(3.1f, 0, -6.73f));
            yield return null;
            yield return null;
            Assert.IsFalse(Session.PlayerUse.IsActive);
            Assert.AreEqual(72, Session.Mila.Body.Health);
            Assert.AreEqual(bandages, Session.Player.Pack.Count(Item.Bandage));
            Motor.Warp(Mila.Position + Vector3.back * 1.85f);
            yield return null;
            LookAt(Mila.GetChest() + Vector3.right * .28f);
            yield return null;
            Session.Player.Body.Hurt(35);
            Assert.AreEqual(TransferResult.Done, supplies.Aid(true, true));
            yield return new WaitForSeconds(.8f);
            Frame.Capture("receive-aid");
            Assert.AreEqual(65, Session.Player.Body.Health);
            yield return AwaitCondition(() => Session.MilaUse.IsApplied, 3, "Mila stalled");
            Assert.AreEqual(97, Session.Player.Body.Health);
            Assert.AreEqual(SharedMoment.TookCare, Session.History.Latest);
        }

        [UnityTest]
        public IEnumerator RecoverBothSurvivorsFromThePoisonDrill()
        {
            Orders.Direct(Order.Hold);
            Motor.Warp(Mila.Position + Vector3.back * 2.3f);
            yield return null;
            LookAt(Mila.GetChest() + Vector3.right * .24f);
            yield return Tap(Key.F12);
            Assert.Greater(Session.Player.Body.Poison, 0);
            Assert.Greater(Session.Mila.Body.Poison, 0);
            int stock = Session.Player.Pack.Count(Item.Tablets);
            int partner = Session.Mila.Pack.Count(Item.Tablets);
            yield return Tap(Key.H);
            Assert.IsTrue(Session.PlayerUse.IsActive);
            Assert.AreEqual(Item.Tablets, Session.PlayerUse.Item);
            yield return AwaitCondition(() => Session.MilaUse.IsActive, 2, "Mila ignored poison");
            Assert.AreEqual(Item.Tablets, Session.MilaUse.Item);
            yield return new WaitForSeconds(.56f);
            Frame.Capture("tablets");
            yield return new WaitForSeconds(1.34f);
            Assert.AreEqual(0, Session.Player.Body.Poison);
            Assert.AreEqual(0, Session.Mila.Body.Poison);
            Assert.AreEqual(stock - 1, Session.Player.Pack.Count(Item.Tablets));
            Assert.AreEqual(partner - 1, Session.Mila.Pack.Count(Item.Tablets));
        }

        [UnityTest]
        public IEnumerator HoldForTreatmentAndCancelByLettingGo()
        {
            var hands = Scope.Resolve<PaperHands>();
            HeldSupplies held = hands.Equipment;
            var target = new Vector3(-2.91f, 1.354f, -13.79f);
            Orders.Direct(Order.Hold);
            Motor.Warp(new Vector3(target.x, 0, target.z + 1.36f));
            yield return null;
            LookAt(target);
            Session.Player.Body.Hurt(25);
            yield return null;
            Devices.Keys(Key.F);
            yield return new WaitForSeconds(.81f);
            Assert.IsTrue(held.IsActive);
            Assert.AreEqual(Item.Medkit, held.Item);
            Assert.AreEqual("MedicineBox", held.Prop.name);
            Assert.IsTrue(held.Prop.parent.Find("MedicineLid").gameObject.activeInHierarchy);
            Assert.AreEqual(75, Session.Player.Body.Health);
            Frame.Capture("clinic");
            Devices.Keys();
            yield return null;
            yield return null;
            Assert.IsFalse(held.IsActive);
            Assert.IsNull(held.Prop);
            Assert.AreEqual(75, Session.Player.Body.Health);
            Devices.Keys(Key.F);
            yield return new WaitForSeconds(1.23f);
            Assert.AreEqual(75, Session.Player.Body.Health);
            yield return new WaitForSeconds(.7f);
            Devices.Keys();
            Assert.AreEqual(100, Session.Player.Body.Health);
        }

        [UnityTest]
        public IEnumerator LetMilaTreatHerselfFromEveryBearingAndPutTheToolsAway()
        {
            Orders.Direct(Order.Hold);
            Mila.Actor.Warp(new Vector3(0, .051f, -5));
            Motor.Warp(new Vector3(2.134f, .051f, -4.216f));
            yield return null;
            bool isSeries = System.Environment.GetEnvironmentVariable("MILA_CONTACTS") == "1";
            var items = new[] { Item.Medkit, Item.Dressing, Item.Tablets };
            var hands = Mila.Arms.Care;
            foreach (Item item in items)
            {
                Vitals body = Session.Mila.Body;
                var use = new ItemUse();
                use.Begin(item, body, body, false, false, false);
                for (int frame = 0; frame < 244 && use.Phase < .632f; frame++)
                {
                    use.Advance(1f / 60, body, body, true, true);
                }

                Vector3 point = Vector3.zero;
                for (int step = 0; step < 12; step++)
                {
                    Vector3 offset = Quaternion.AngleAxis(step * 30, Vector3.up) * Vector3.forward;
                    Sight.Eye.position = Mila.Position + offset * 1.247f + Vector3.up * 1.472f;
                    Sight.Eye.LookAt(Mila.Position + Vector3.up * 1.228f + Vector3.forward * .076f);
                    Mila.ShowUse(use);
                    Assert.IsTrue(hands.IsSelfCare);
                    Assert.IsFalse(hands.IsHelpingHandVisible);
                    Assert.AreEqual(step, Mila.Actor.Ink.Views.Index);
                    Assert.IsTrue(hands.Tool.gameObject.activeInHierarchy);

                    if (step == 0)
                    {
                        point = hands.Tool.position;
                    }

                    Assert.Less(Vector3.Distance(point, hands.Tool.position), .0005f);
                    if (isSeries || step == 1)
                    {
                        Frame.Capture($"care-{item}-{step:D2}");
                    }
                }

                Mila.Show("Idle", Mila.Position + Vector3.forward);
                Assert.IsFalse(hands.IsVisible);
            }
        }

        private IEnumerator CheckSelfCare(Item item, Vector3 start)
        {
            ItemUse use = Session.MilaUse;
            var aid = Mila.Arms.Care;
            bool isSeries = System.Environment.GetEnvironmentVariable("MILA_CONTACTS") == "1";
            float peak = 0;
            float distance = 0;
            bool isBound = false;
            bool isLocked = false;
            bool hasTablet = false;
            Vector3 first = Vector3.zero;
            int samples = 0;
            int previous = -1;
            float deadline = Time.unscaledTime + 4;

            while (use.IsActive && Time.unscaledTime < deadline)
            {
                yield return null;
                if (use.IsActive == false || use.Phase <= 0)
                {
                    continue;
                }

                Assert.IsTrue(aid.IsSelfCare, item.ToString());
                Assert.IsFalse(Mila.Arms.IsRaised);
                Assert.IsFalse(aid.IsHelpingHandVisible);
                Assert.IsTrue(aid.Tool.gameObject.activeInHierarchy);
                if (samples == 0)
                {
                    first = aid.Tool.position;
                }

                int step = Mathf.FloorToInt(use.Phase * 20);
                if (step != previous)
                {
                    if (isSeries)
                    {
                        Frame.Capture($"aid-{item}-{step:D2}");
                    }

                    if (step == 13)
                    {
                        Frame.Capture("mila-" + item);
                    }
                }

                peak = Mathf.Max(peak, Mathf.Max(Mila.Arms.Left.Reach, Mila.Arms.Right.Reach));
                distance = Mathf.Max(distance, Vector3.Distance(first, aid.Tool.position));
                isBound |= aid.IsWrapped;
                isLocked |= aid.IsSecured;
                hasTablet |= aid.IsDispensing;
                previous = step;
                samples++;
            }

            Assert.Greater(samples, 69);
            Assert.Less(peak, 1.041f);
            Assert.Greater(distance, .169f);
            Assert.AreEqual(item == Item.Dressing, isLocked);
            Assert.AreEqual(item == Item.Dressing || item == Item.Bandage, isBound);
            Assert.AreEqual(item == Item.Tablets, hasTablet);
            Assert.IsFalse(aid.IsSelfCare);
            Assert.Less(Vector3.Distance(Mila.Position, start), .17f);
            Assert.IsTrue(use.IsApplied);
        }

        private IEnumerator CheckMeal(Item item, Vector3 start)
        {
            ItemUse use = Session.MilaUse;
            bool isSeries = System.Environment.GetEnvironmentVariable("MILA_CONTACTS") == "1";
            var hands = Mila.Arms.Parcel;
            float deadline = Time.unscaledTime + 4;
            int previous = -1;
            float peak = 0;
            float arc = 0;
            float tip = 1;
            int samples = 0;
            Vector3 initial = Vector3.zero;
            Transform model = null;
            while (use.IsActive && Time.unscaledTime < deadline)
            {
                yield return null;
                if (use.IsActive == false || use.Phase <= 0)
                {
                    continue;
                }

                Assert.IsTrue(hands.IsEating, item.ToString());
                Assert.IsFalse(Mila.Arms.IsRaised);
                Assert.IsNotNull(hands.Prop);
                int step = Mathf.FloorToInt(use.Phase * 20);

                if (samples == 0)
                {
                    initial = hands.Contact;
                    model = hands.Prop;
                }

                Assert.AreSame(model, hands.Prop);
                peak = Mathf.Max(peak, Mathf.Max(Mila.Arms.Right.Reach, Mila.Arms.Left.Reach));
                arc = Mathf.Max(arc, Vector3.Distance(hands.Contact, initial));
                tip = Mathf.Min(tip, Vector3.Distance(hands.Contact, hands.Lips));
                if (step != previous)
                {
                    if (isSeries)
                    {
                        Frame.Capture($"meal-{item}-{step:D2}");
                    }

                    if (step == 12)
                    {
                        Assert.Less(Vector3.Distance(hands.Contact, hands.Lips), .013f);
                        Frame.Capture("mila-" + item);
                    }
                }

                if (use.Phase > .49f && use.Phase < .66f)
                {
                    bool isHot = item == Item.Stew || item == Item.Broth;
                    Assert.AreEqual(isHot, hands.Spoon.gameObject.activeInHierarchy);

                    if (item == Item.Water)
                    {
                        Assert.Greater(Vector3.Distance(hands.Centre, hands.Lid.position), .19f);
                    }
                }

                samples++;
                previous = step;
            }

            Assert.Greater(samples, 69);
            Assert.Greater(arc, .262f);
            Assert.Less(tip, .004f);
            Assert.Less(peak, 1.016f, item.ToString());
            Assert.IsFalse(hands.IsEating);
            Assert.IsTrue(use.IsApplied);
            Assert.Less(Vector3.Distance(Mila.Position, start), .17f);
        }

        private void PrepareItem(Survivor owner, Item item)
        {
            owner.Body.Restore();
            owner.Body.EndProtection();
            owner.Body.SpendNeeds(50, 50, 40);
            owner.Pack.Add(item, 1);

            if (item == Item.Tablets)
            {
                owner.Body.Hurt(1, 0, 15);
            }
            else if (item == Item.Bandage || item == Item.Medkit || item == Item.Dressing)
            {
                owner.Body.Hurt(43, 0, 0, 4);
            }
        }
    }
}

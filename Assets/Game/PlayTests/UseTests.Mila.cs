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
    public partial class UseTests
    {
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

                yield return CheckBedroll(start);
            }
        }

        private IEnumerator CheckBedroll(Vector3 start)
        {
            var bed = Mila.Arms.Bedding;
            float deadline = Time.unscaledTime + 7;
            bool isSeries = System.Environment.GetEnvironmentVariable("MILA_CONTACTS") == "1";
            bool isOpen = false;
            bool isAsleep = false;
            bool isFastened = false;
            bool isPacked = false;
            int last = -1;
            float peak = 0;
            float length = 0;
            while (Session.MilaUse.IsActive && Time.unscaledTime < deadline)
            {
                yield return null;
                if (Session.MilaUse.IsActive == false)
                {
                    break;
                }

                float phase = Session.MilaUse.Phase;
                int index = Mathf.FloorToInt(phase * 32);
                if (last != index && (isSeries || index == 4 || index == 13 || index == 29))
                {
                    Frame.Capture($"bedroll-{index:D2}");
                }

                last = index;
                if (bed.IsVisible)
                {
                    Assert.IsTrue(bed.Roll.gameObject.activeInHierarchy);
                    Assert.IsTrue(Mila.IsCrouching);
                    Assert.IsFalse(Mila.Arms.IsRaised);
                    peak = Mathf.Max(peak, Mathf.Max(Mila.Arms.Right.Reach, Mila.Arms.Left.Reach));
                    isFastened |= bed.IsUnfastened == false;
                    isOpen |= bed.IsUnfastened;
                    if (bed.Sheet.gameObject.activeInHierarchy)
                    {
                        length = Mathf.Max(length, bed.Sheet.localScale.z * .634f);
                        Assert.Less(Mathf.Abs(bed.Sheet.position.y - start.y), .128f);
                    }

                    if (isAsleep)
                    {
                        isPacked |= bed.IsUnfastened == false;
                    }

                    continue;
                }

                Assert.AreEqual("Camp", Mila.Actor.Ink.Current);
                if (isAsleep == false)
                {
                    isAsleep = true;
                    Frame.Capture("mila-Bedroll");
                }
            }

            Assert.IsTrue(isFastened && isOpen && isAsleep && isPacked);
            Assert.Greater(length, 1.045f);
            Assert.Less(peak, 1.046f);
            Assert.IsTrue(Session.MilaUse.IsApplied);
            Assert.Less(Vector3.Distance(Mila.Position, start), .17f);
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
                use.Begin(item, body, body, UseIntent.Self, true);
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
    }
}

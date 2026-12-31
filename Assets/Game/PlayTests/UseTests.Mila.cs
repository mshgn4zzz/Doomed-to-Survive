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
                    yield return CheckSupply(item, start, MilaMotion.Meal);
                    continue;
                }

                if (item != Item.Bedroll)
                {
                    yield return CheckSupply(item, start, MilaMotion.Treat);
                    continue;
                }

                yield return CheckBedroll(start);
            }
        }

        private IEnumerator CheckBedroll(Vector3 start)
        {
            string[] poses = { "KneelRoll", "Unroll", "Camp", "Unroll", "KneelRoll" };
            int pose = -1;
            float deadline = Time.unscaledTime + 7;
            bool isSeries = System.Environment.GetEnvironmentVariable("MILA_CONTACTS") == "1";
            int last = -1;
            while (Session.MilaUse.IsActive && Time.unscaledTime < deadline)
            {
                yield return null;
                if (Session.MilaUse.IsActive == false)
                {
                    break;
                }

                float phase = Session.MilaUse.Phase;
                if (pose < 0 && phase < .061f && Mila.Actor.Ink.Current != poses[0])
                {
                    Assert.Less(Mila.Actor.Ink.Pivot.localPosition.magnitude, .001f);
                    continue;
                }

                int index = Mathf.FloorToInt(phase * 32);
                if (last != index && (isSeries || index == 4 || index == 13 || index == 29))
                {
                    Frame.Capture($"bedroll-{index:D2}");
                }

                last = index;
                Assert.AreEqual(MilaMotion.Rest, Mila.Poses.Motion);
                Assert.IsTrue(Mila.IsCrouching);
                Assert.IsFalse(Mila.Poses.IsRaised);

                if (pose < 0 || Mila.Actor.Ink.Current != poses[pose])
                {
                    pose++;
                    Assert.Less(pose, poses.Length);
                    Drawing.CheckPose(poses[pose]);
                    Drawing.CheckBody();
                    if (pose == 2)
                    {
                        Frame.Capture("mila-Bedroll");
                    }
                }
            }

            Assert.AreEqual(poses.Length - 1, pose);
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
            var hands = Mila.Assist.Care;
            foreach (Item item in items)
            {
                Vitals body = Session.Mila.Body;
                var use = new ItemUse();
                use.Begin(item, body, body, UseIntent.Self, true);
                for (int frame = 0; frame < 244 && use.Phase < .632f; frame++)
                {
                    use.Advance(1f / 60, body, body, true, true);
                }

                Vector3 point = Mila.Actor.Ink.Pivot.position;
                for (int step = 0; step < 12; step++)
                {
                    Vector3 offset = Quaternion.AngleAxis(step * 30, Vector3.up) * Vector3.forward;
                    Sight.Eye.position = Mila.Position + offset * 1.247f + Vector3.up * 1.472f;
                    Sight.Eye.LookAt(Mila.Position + Vector3.up * 1.228f + Vector3.forward * .076f);
                    Mila.ShowUse(use);
                    Assert.AreEqual(MilaMotion.Treat, Mila.Poses.Motion);
                    Assert.IsFalse(hands.IsHelpingHandVisible);
                    Assert.IsFalse(hands.IsVisible);
                    Assert.IsNull(hands.Tool);
                    Drawing.CheckPose(GetSequence(item)[2]);
                    Drawing.CheckBody();
                    Assert.Less(Vector3.Distance(point, Mila.Actor.Ink.Pivot.position), .0005f);
                    if (isSeries || step == 1)
                    {
                        Frame.Capture($"care-{item}-{step:D2}");
                    }
                }

                Mila.Show("Idle", Mila.Position + Vector3.forward);
                Assert.IsFalse(hands.IsVisible);
            }
        }

        private IEnumerator CheckSupply(Item item, Vector3 start, MilaMotion motion)
        {
            ItemUse use = Session.MilaUse;
            bool isSeries = System.Environment.GetEnvironmentVariable("MILA_CONTACTS") == "1";
            string[] poses = GetSequence(item);
            float deadline = Time.unscaledTime + 4;
            int samples = 0;
            int previous = -1;
            int pose = -1;
            string label = "meal";
            int capture = 12;
            if (motion == MilaMotion.Treat)
            {
                label = "aid";
                capture = 13;
            }

            while (use.IsActive && Time.unscaledTime < deadline)
            {
                yield return null;
                if (use.IsActive == false || use.Phase <= 0)
                {
                    continue;
                }

                Assert.AreEqual(motion, Mila.Poses.Motion, item.ToString());
                Assert.IsFalse(Mila.Poses.IsRaised);
                Assert.IsFalse(Mila.Assist.Care.IsVisible);
                Assert.IsFalse(Mila.Assist.Care.IsHelpingHandVisible);
                bool isCup = item == Item.Broth || item == Item.SweetDrink;
                Assert.Less(Vector3.Distance(Mila.Position, start), .17f);
                if (pose < 0 && use.Phase < .117f && Mila.Actor.Ink.Current != poses[0])
                {
                    Assert.IsFalse(Mila.Poses.Parcel.IsVisible);
                    Assert.IsNull(Mila.Poses.Parcel.Prop);
                    continue;
                }

                Assert.AreEqual(isCup, Mila.Poses.Parcel.IsVisible);
                Assert.AreEqual(isCup && use.Phase < .928f, Mila.Poses.Parcel.Prop != null);

                if (pose < 0 || Mila.Actor.Ink.Current != poses[pose])
                {
                    pose++;
                    Assert.Less(pose, poses.Length);
                    Drawing.CheckPose(poses[pose]);
                    Drawing.CheckBody();
                }

                int step = Mathf.FloorToInt(use.Phase * 20);
                if (step != previous)
                {
                    if (isSeries)
                    {
                        Frame.Capture($"{label}-{item}-{step:D2}");
                    }

                    if (step == capture)
                    {
                        int lift = 2;
                        if (item == Item.Broth || item == Item.SweetDrink)
                        {
                            lift = 3;
                        }

                        Drawing.CheckPose(poses[lift]);
                        Frame.Capture("mila-" + item);
                    }
                }

                previous = step;
                samples++;
            }

            Assert.Greater(samples, 69);
            Assert.AreEqual(poses.Length - 1, pose, item.ToString());
            Assert.AreNotEqual(motion, Mila.Poses.Motion);
            Assert.IsTrue(use.IsApplied);
            Assert.Less(Vector3.Distance(Mila.Position, start), .17f);
        }

        private string[] GetSequence(Item item)
        {
            switch (item)
            {
                case Item.Medkit:
                    return new[] { "AidKit1", "AidKit2", "AidKit3", "AidKit2" };

                case Item.Dressing:
                case Item.Bandage:
                    return new[] { "Wrap1", "Wrap2", "Wrap3" };

                case Item.Tablets:
                    return new[] { "CheckPills", "Dispense", "Dose" };

                case Item.Water:
                    return new[] { "Uncap", "Raise", "Swallow", "Raise" };

                case Item.Broth:
                case Item.SweetDrink:
                    return new[]
                    {
                        "WeighSmall", "PourCheck", "TasteSmall", "SipSmall", "PourCheck", "WeighSmall", "BigThanks"
                    };

                case Item.Milk:
                    return new[] { "MilkOpen", "MilkRaise", "MilkTaste", "MilkRaise" };

                default:
                    return new[] { "StewOpen", "StewScoop", "StewEat", "StewScoop" };
            }
        }
    }
}

using System.Collections;
using Landing.Application;
using Landing.Behaviour;
using Landing.Survival;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Landing.PlayTests
{
    public class FieldCraftTests : LiveRun
    {
        private bool _isSeries;
        private Survivor _mila;

        [UnityTest]
        public IEnumerator SeeMilaTwistABandageAndWrapHerOwnWoundFromTheSameRoll()
        {
            yield return Meet();
            Empty(Item.Bandage);
            _mila.Pack.Add(Item.Cloth, 2);
            _mila.Body.Hurt(17, 0, 0, 21);
            yield return SeeHands(Item.Bandage);
            Assert.AreEqual(0, _mila.Pack.Count(Item.Cloth));
            Assert.AreEqual(1, _mila.Pack.Count(Item.Bandage));
            yield return AwaitCondition(() => Session.MilaUse.IsActive, 1, "Did not dress wound");
            Assert.AreEqual(Item.Bandage, Session.MilaUse.Item);
            yield return new WaitForSeconds(.91f);
            Frame.Capture("improvised-aid");
            Assert.AreEqual(MilaMotion.Treat, Mila.Poses.Motion);
            Assert.IsFalse(Mila.Poses.Craft.IsVisible);
            yield return AwaitCondition(() => Session.MilaUse.IsActive == false, 3, "Did not finish dressing");
            Assert.AreEqual(0, _mila.Body.Bleeding);
            Assert.AreEqual(0, _mila.Pack.Count(Item.Bandage));
            Assert.AreEqual(4, Session.Player.Pack.Count(Item.Cloth));
        }

        [UnityTest]
        public IEnumerator PutTogetherAFilterDecantTheBottleAndDrinkOnlyTheFirstPortion()
        {
            yield return Meet();
            Empty(Item.Water);
            _mila.Pack.Add(Item.RawWater, 2);
            _mila.Pack.Add(Item.Cloth, 1);
            _mila.Pack.Add(Item.Scrap, 1);
            _mila.Body.SpendNeeds(0, 24, 0);
            yield return SeeHands(Item.Filter);
            Assert.AreEqual(1, _mila.Pack.Count(Item.Filter));
            Assert.AreEqual(0, _mila.Pack.Count(Item.Scrap));
            yield return SeeHands(Item.Water);
            Assert.AreEqual(0, _mila.Pack.Count(Item.Filter));
            Assert.AreEqual(2, _mila.Pack.Count(Item.Water));
            yield return AwaitCondition(() => Session.MilaUse.IsActive, 1, "Did not take a drink");
            yield return AwaitCondition(() => Session.MilaUse.IsActive == false, 2.5f, "Did not drink");
            Assert.Greater(_mila.Body.Water, 50);
            Assert.AreEqual(1, _mila.Pack.Count(Item.Water));
            Assert.AreEqual(3, Session.Player.Pack.Count(Item.Water));
            Assert.AreEqual(2, Session.Player.Pack.Count(Item.RawWater));
            Assert.AreEqual(Order.Hold, Session.Order);
        }

        [UnityTest]
        public IEnumerator PutTheBottleAwayWhenHitAndWaitForAQuietMomentBeforeTryingAgain()
        {
            yield return Meet();
            Empty(Item.Water);
            _mila.Pack.Add(Item.RawWater, 2);
            _mila.Pack.Add(Item.Filter, 1);
            _mila.Body.SpendNeeds(0, 25, 0);
            yield return AwaitCondition(() => Session.Craft.IsActive, 1, "No filtration");
            yield return new WaitForSeconds(.78f);
            _mila.Body.Hurt(7);
            yield return null;
            Assert.IsFalse(Session.Craft.IsActive);
            yield return new WaitForSeconds(.69f);
            Assert.IsFalse(Mila.Poses.Craft.IsVisible);
            Assert.IsFalse(Session.Craft.IsActive);
            Assert.AreEqual(2, _mila.Pack.Count(Item.RawWater));
            Assert.AreEqual(1, _mila.Pack.Count(Item.Filter));
            yield return AwaitCondition(() => Session.Craft.IsActive, 3, "Did not return to the filter");
            Assert.Less(Session.Craft.Phase, .05f);
            Assert.AreEqual(Item.Water, Session.Craft.Plan.Result);
        }

        [UnityTest]
        public IEnumerator LeaveTheFilterIntactOnAnAlarmAndPickUpTheWeapon()
        {
            yield return Meet();
            Empty(Item.Water);
            _mila.Pack.Add(Item.RawWater, 2);
            _mila.Pack.Add(Item.Filter, 1);
            _mila.Body.SpendNeeds(0, 25, 0);
            yield return AwaitCondition(() => Session.Craft.IsActive, 1, "No filtration");
            yield return new WaitForSeconds(1.37f);
            Assert.IsTrue(Mila.Poses.Craft.IsPouring);
            Enemies.Spawn(Breed.Porter).Actor.Warp(new Vector3(3.21f, .061f, -5.35f));
            yield return AwaitCondition(() => Session.Craft.IsActive == false, .49f, "Did not stop");
            Assert.AreEqual(1, _mila.Pack.Count(Item.Filter));
            Assert.AreEqual(2, _mila.Pack.Count(Item.RawWater));
            Assert.AreEqual(0, _mila.Pack.Count(Item.Water));
            yield return AwaitCondition(() => Mila.Poses.IsRaised, 1, "No weapon");
            Assert.IsFalse(Mila.Poses.Craft.IsVisible);
        }

        [UnityTest]
        public IEnumerator CarryTheSameOpenBottleFromTheFirstFoldToTheLastSwallow()
        {
            yield return Meet();
            Empty(Item.Water);
            _mila.Pack.Add(Item.RawWater, 2);
            _mila.Pack.Add(Item.Cloth, 1);
            _mila.Pack.Add(Item.Scrap, 1);
            _mila.Body.SpendNeeds(0, 24, 0);
            yield return AwaitCondition(() => Session.Craft.IsActive, 1, "No filter");
            Transform bottle = Drawing.GetTool("WaterBottle");
            Transform funnel = Drawing.GetTool("DrinkingFilter");
            Vector3 previous = bottle.position;
            int samples = 0;
            int sips = 0;
            int pours = 0;
            while (Session.Craft.IsActive || Session.MilaUse.IsActive)
            {
                samples++;
                Drawing.FollowHands();
                Assert.Less(samples, 443);
                if (Session.MilaUse.IsActive && Session.MilaUse.Phase > .937f)
                {
                    yield return null;
                    continue;
                }

                Assert.AreSame(bottle, Drawing.GetTool("WaterBottle"));
                Assert.AreSame(Mila.Poses.Craft, Mila.Poses.Gesture);
                Assert.IsFalse(Mila.Poses.Parcel.IsExchanging);
                Drawing.CheckPose("Idle");
                float travel = Vector3.Distance(previous, bottle.position);
                Assert.Less(travel, .11f, $"Sample {samples} of the drink");
                previous = bottle.position;
                if (Session.Craft.IsActive)
                {
                    Assert.AreSame(funnel, Drawing.GetTool("DrinkingFilter"));
                    Assert.Less(Vector3.Distance(bottle.TransformPoint(0, .135f, 0),
                        funnel.TransformPoint(0, -.018f, 0)), .005f);
                    if (Mila.Poses.Craft.IsPouring)
                    {
                        pours++;
                    }
                }
                else if (Session.MilaUse.Phase > .157f && Session.MilaUse.Phase < .357f)
                {
                    Assert.AreSame(funnel, Drawing.GetTool("DrinkingFilter"));
                    Drawing.CheckGrip(Sight.Eye, funnel.TransformPoint(-.111f, .026f, 0), true);
                    if (Session.MilaUse.Phase > .226f)
                    {
                        Vector3 mouth = bottle.TransformPoint(0, .135f, 0);
                        Assert.Greater(Vector3.Distance(mouth, funnel.TransformPoint(0, -.018f, 0)), .062f);
                    }
                }
                else if (Session.MilaUse.Phase > .58f && Session.MilaUse.Phase < .675f)
                {
                    Assert.IsFalse(funnel.gameObject.activeInHierarchy);
                    Assert.AreEqual(MilaMotion.Meal, Mila.Poses.Motion);
                    Assert.AreEqual(Item.Water, Session.MilaUse.Item);
                    Vector3 mouth = Mila.Actor.Ink.GetPaintPoint(149.5f, 182.3f, 0, true);
                    Camera camera = Sight.Eye.GetComponent<Camera>();
                    Drawing.CheckGrip(Sight.Eye, bottle.TransformPoint(.009f, -.029f, -.003f), false);
                    Vector2 lips = camera.WorldToViewportPoint(mouth);
                    Vector2 sip = camera.WorldToViewportPoint(bottle.TransformPoint(0, .136f, 0));
                    Assert.Less(Vector2.Distance(lips, sip), .025f);
                    sips++;
                }

                yield return null;
            }

            Assert.Greater(pours, 44);
            Assert.Greater(sips, 6);
            Assert.AreEqual(1, _mila.Pack.Count(Item.Water));
            Assert.IsFalse(bottle.gameObject.activeInHierarchy);
            Assert.IsFalse(Mila.Poses.IsRaised);
            Assert.IsNull(Mila.Poses.Gesture);
        }

        [UnityTest]
        public IEnumerator LetGoOfTheFreshWaterOnAHitBeforeAndAfterDrinking()
        {
            yield return Meet();
            foreach (float phase in new[] { .267f, .813f })
            {
                Empty(Item.Water);
                Empty(Item.RawWater);
                _mila.Pack.Add(Item.RawWater, 2);
                _mila.Pack.Add(Item.Filter, 1);
                _mila.Body.SpendNeeds(0, 44, 0);
                yield return AwaitCondition(() => Session.Craft.IsActive, 2, "No clean water");
                Transform bottle = Drawing.GetTool("WaterBottle");
                yield return AwaitCondition(() => Session.MilaUse.IsActive && Session.MilaUse.Phase > phase,
                    5, "No drink");
                Assert.AreSame(bottle, Drawing.GetTool("WaterBottle"));
                int count = 2;
                if (phase > .7f)
                {
                    count--;
                }

                Assert.AreEqual(count, _mila.Pack.Count(Item.Water));
                _mila.Body.Hurt(7);
                yield return null;
                yield return null;
                Assert.IsFalse(bottle.gameObject.activeInHierarchy);
                Assert.IsNull(Mila.Poses.Gesture);
                Assert.IsFalse(Session.MilaUse.IsActive);
                Assert.AreEqual(count, _mila.Pack.Count(Item.Water));
            }
        }

        private IEnumerator Meet()
        {
            _isSeries = System.Environment.GetEnvironmentVariable("MILA_CONTACTS") == "1";
            _mila = Session.Mila;
            Mila.Actor.Warp(new Vector3(.055f, .048f, -6.21f));
            Orders.Direct(Order.Hold);
            Motor.Warp(new Vector3(.056f, .056f, -7.942f));
            yield return new WaitForSeconds(.21f);
            LookAt(Mila.Position + Vector3.up * 1.214f);
            yield return null;
        }

        private IEnumerator SeeHands(Item item)
        {
            FieldCraft craft = Session.Craft;
            yield return AwaitCondition(() => craft.IsActive && craft.Plan.Result == item, 1.04f, "Missing " + item);
            int steps = 0;
            bool isBinding = false;
            bool isMaking = false;
            while (craft.IsActive && craft.Plan.Result == item && steps < 217)
            {
                MilaCraft model = Mila.Poses.Craft;
                Assert.IsTrue(model.IsVisible);
                Assert.IsFalse(Mila.Poses.IsRaised);
                Assert.AreEqual(MilaMotion.Craft, Mila.Poses.Motion);
                if (item == Item.Bandage)
                {
                    isMaking |= Mila.Actor.Ink.Current == "OfferAid";
                    isBinding |= Mila.Actor.Ink.Current == "Bind";
                }
                else if (item == Item.Filter)
                {
                    Transform bottle = Drawing.GetTool("WaterBottle");
                    Drawing.CheckGrip(Sight.Eye, bottle.TransformPoint(0, .04f, 0), false);
                    if (craft.Phase < .71f)
                    {
                        Transform gauze = Drawing.GetTool("LooseBandage");
                        Vector3 grip = gauze.TransformPoint(0, 0, .9f);
                        Drawing.CheckGrip(Sight.Eye, grip, true);
                        float gap = Vector3.Distance(grip, model.Funnel);
                        isMaking |= gap > .131f;
                        isBinding |= gap < .041f;
                    }
                }
                else
                {
                    isMaking |= model.IsPouring;
                    if (craft.Phase > .108f && craft.Phase < .164f || craft.Phase > .846f && craft.Phase < .892f)
                    {
                        CheckBottleNeck(Drawing.GetTool("PipeWater"), craft.Phase);
                    }

                    Drawing.CheckPour(Sight.Eye, craft.Phase > .129f && craft.Phase < .879f);
                    Assert.Less(Vector3.Distance(model.Grip, Drawing.GetTool("PipeWater")
                        .TransformPoint(0, -.044f, 0)), .003f);
                }

                if (model.IsPouring)
                {
                    Assert.Less(Vector3.Distance(model.Mouth, model.Outlet), .003f);
                    Assert.Less(Vector3.Distance(model.Funnel, model.End), .003f);
                    Assert.Greater(model.Outlet.y, model.End.y);
                }

                if (steps == 49 || _isSeries && steps % 8 == 0)
                {
                    Drawing.CheckBody();
                    Frame.Capture($"improvise-{item}-{steps:D3}");
                }

                yield return null;
                steps++;
            }

            Assert.Greater(steps, 43);
            Assert.IsTrue(isMaking);
            Assert.AreEqual(item != Item.Water, isBinding);
        }

        private void CheckBottleNeck(Transform raw, float phase)
        {
            const int Size = 56;
            var camera = new GameObject("Mila • bottle neck").AddComponent<Camera>();
            camera.enabled = false;
            camera.nearClipPlane = .05f;
            camera.fieldOfView = 4;
            camera.aspect = 1;
            camera.transform.position = Sight.Eye.position;
            camera.transform.LookAt(raw.TransformPoint(0, .099f, 0));
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.magenta;
            Transform ink = Mila.Actor.Ink.Surface.transform.parent;
            Transform arm = ink.Find("Mila • interaction points/Mila • present/Right • ink/Forearm");
            int layer = arm.gameObject.layer;
            int bottle = raw.gameObject.layer;
            try
            {
                camera.cullingMask = 1 << 30;
                raw.gameObject.layer = 30;
                Color32[] before = Frame.ReadScene(camera, Size);
                arm.gameObject.layer = 30;
                Color32[] after = Frame.ReadScene(camera, Size);
                int covered = 0;
                int visible = 0;
                for (int y = 18; y < 38; y++)
                {
                    for (int x = 25; x < 31; x++)
                    {
                        int index = y * Size + x;
                        Color32 original = before[index];
                        if (original.b >= 177 && original.r >= 177 && original.g < 90)
                        {
                            continue;
                        }

                        visible++;
                        if (Mathf.Abs(after[index].r - original.r) > 16)
                        {
                            covered++;
                        }
                    }
                }

                Assert.Greater(visible, 89);
                Assert.Less(covered, 14, $"Forearm cuts the bottle at {phase:F3}");
            }
            finally
            {
                arm.gameObject.layer = layer;
                raw.gameObject.layer = bottle;
                Object.Destroy(camera.gameObject);
            }
        }

        private void Empty(Item item)
        {
            _mila.Pack.TryRemove(item, _mila.Pack.Count(item));
        }
    }
}

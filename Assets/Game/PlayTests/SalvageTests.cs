using System.Collections;
using System.Collections.Generic;
using Landing.Behaviour;
using Landing.Survival;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public class SalvageTests : LiveRun
    {
        private bool _isSeries;
        private float _farthest;
        private float _reach;
        private float _jump;

        [UnityTest]
        public IEnumerator LetMilaReachEveryCacheFromTheFloorAndFromTheTopShelf()
        {
            _isSeries = System.Environment.GetEnvironmentVariable("MILA_CONTACTS") == "1";
            Orders.Direct(Order.Hold);
            var floor = Scope.Resolve<WalkSurface>();
            var stock = Scope.Resolve<LootYard>();
            yield return null;
            int visited = 0;
            Vector3 start = Mila.Position;
            foreach (SupplyPoint cache in stock.Points)
            {
                if (Orders.CanRequest(cache) == false)
                {
                    continue;
                }

                bool found = floor.TryApproach(start, Motor.Position, cache.Position, out Vector3 step);
                Assert.IsTrue(found, cache.Item + " at " + cache.Position);
                Assert.IsNotNull(cache.Visual);
                Mila.Actor.Warp(step);
                Vector3 delta = cache.Position - step;
                Vector3 flat = Vector3.ProjectOnPlane(delta, Vector3.up);
                _farthest = Mathf.Max(_farthest, flat.magnitude);
                Vector3 side = Quaternion.AngleAxis(88, Vector3.up) * flat.normalized;
                float height = Mathf.Clamp(delta.y, .696f, 1.287f);
                Sight.Eye.position = step + side * 1.896f + Vector3.up * (height + .253f) + flat * .174f;
                Sight.Eye.LookAt(step + Vector3.up * height + flat * .326f);
                CheckPickUp(cache, visited);
                visited++;
            }

            Assert.GreaterOrEqual(visited, 32);
            Assert.Less(_farthest, 1.352f);
            Assert.Less(_jump, .122f);
            Assert.Less(_reach, .155f);
        }

        [UnityTest]
        public IEnumerator SeeTheDrawnFingersReachSuppliesFromEitherSideAndAbove()
        {
            yield return CheckContacts(false);
        }

        [UnityTest]
        public IEnumerator KeepTheHandsEmptyUntilTheRealSupplyReachesThem()
        {
            yield return CheckContacts(true);
        }

        [UnityTest]
        public IEnumerator TakeTheBottleOnlyOnceAndPullItFromTheShelf()
        {
            Orders.Direct(Order.Hold);
            SupplyPoint point = FindWater(false);
            int before = Session.Mila.Pack.Count(Item.Water);
            var grip = Mila.Poses.Pickup;
            Orders.AssignSupply(point);
            yield return AwaitCondition(() => grip.IsVisible && grip.Phase > .275f, 5, "No reach");
            Assert.IsFalse(grip.IsCarrying);
            Assert.IsTrue(point.IsShowing);
            Assert.AreEqual(before, Session.Mila.Pack.Count(Item.Water));
            yield return AwaitCondition(() => grip.IsCarrying, 1, "Did not lift the bottle");
            Assert.IsFalse(point.IsShowing);
            Assert.AreSame(point.Visual.sharedMesh, grip.Model.GetComponent<MeshFilter>().sharedMesh);
            Assert.Less(Vector3.Distance(grip.Contact, grip.Target), .108f, $"{grip.Contact} and {grip.Target}");
            Assert.IsNull(Orders.Request);
            Assert.AreEqual(before + point.Amount, Session.Mila.Pack.Count(Item.Water));
            Drawing.CheckBody();
            Assert.IsFalse(point.TryTake(Session.Player));
            yield return new WaitForSeconds(.321f);
            Assert.IsTrue(grip.IsCarrying);
            Assert.Greater(Vector3.Distance(grip.Target, grip.Centre), .208f);
            yield return new WaitForSeconds(.231f);
            Assert.IsFalse(grip.IsVisible);
            Assert.AreEqual(before + point.Amount, Session.Mila.Pack.Count(Item.Water));
            point.Refill();
            Assert.IsTrue(point.IsShowing);
        }

        [UnityTest]
        public IEnumerator LetThePlayerGrabTheBottleFirstAndCancelBeforeTouch()
        {
            Orders.Direct(Order.Hold);
            SupplyPoint point = FindWater(true);
            var grip = Mila.Poses.Pickup;
            int before = Session.Mila.Pack.Count(Item.Water);
            Orders.AssignSupply(point);
            yield return AwaitCondition(() => grip.IsVisible && grip.Phase > .241f, 6, "No crouched reach");
            Assert.IsTrue(Mila.IsCrouching);
            Assert.IsFalse(grip.IsCarrying);
            Assert.IsTrue(point.TryTake(Session.Player));
            yield return new WaitForSeconds(.646f);
            Assert.IsNull(Orders.Request);
            Assert.IsFalse(grip.IsVisible);
            Assert.AreEqual(before, Session.Mila.Pack.Count(Item.Water));
            point.Refill();
            Orders.AssignSupply(point);
            yield return AwaitCondition(() => grip.IsVisible && grip.Phase > .296f, 3, "Did not reach again");
            Orders.Direct(Order.Follow);
            yield return new WaitForSeconds(.746f);
            Assert.IsFalse(grip.IsVisible);
            Assert.IsTrue(point.IsShowing);
            Assert.AreEqual(before, Session.Mila.Pack.Count(Item.Water));
        }

        [UnityTest]
        public IEnumerator SeeMilaReachTheSamePointFromTwelveDirectionsWithoutStretchingHerBody()
        {
            Orders.Direct(Order.Hold);
            var floor = Scope.Resolve<WalkSurface>();
            var stock = Scope.Resolve<LootYard>();
            yield return null;
            Vector3 start = Mila.Position;
            var views = new HashSet<string>();
            int samples = 0;
            foreach (SupplyPoint cache in stock.Points)
            {
                if (Orders.CanRequest(cache) == false)
                {
                    continue;
                }

                Assert.IsTrue(floor.TryApproach(start, Motor.Position, cache.Position, out Vector3 step));
                if (cache.Position.y - step.y < .9f)
                {
                    continue;
                }

                Mila.Actor.Warp(step);
                Vector3 flat = Vector3.ProjectOnPlane(cache.Position - step, Vector3.up).normalized;
                Vector3 floorPoint = Vector3.zero;
                Vector3 carry = Vector3.zero;
                for (int angle = 0; angle < 360; angle += 30)
                {
                    Vector3 side = Quaternion.AngleAxis(angle, Vector3.up) * flat;
                    Sight.Eye.position = step + side * 2.25f + Vector3.up * 1.49f;
                    Sight.Eye.LookAt(step + Vector3.up * 1.26f);
                    Mila.ReachFor(cache, .5f);
                    Mila.AlignDrawing(0);
                    var ink = Mila.Actor.Ink;
                    var grip = Mila.Poses.Pickup;
                    string detail = cache.Item + " at " + angle + " from " + ink.Current;
                    Assert.IsNotNull(Mila.Poses.Gesture, detail);
                    Assert.Less(Vector3.Distance(grip.Contact, grip.Target), .09f, detail);
                    CheckBackLength(detail);
                    if (angle == 0)
                    {
                        floorPoint = ink.Pivot.position;
                    }

                    Assert.Less(Vector3.Distance(ink.Pivot.position, floorPoint), .005f, detail);
                    views.Add(ink.Current + ink.Surface.flipX);
                    Mila.ReachFor(cache, .812f);
                    if (angle == 0)
                    {
                        carry = grip.Centre;
                    }

                    Assert.Less(Vector3.Distance(grip.Centre, carry), .006f, detail);
                }

                samples++;
                if (samples >= 8)
                {
                    break;
                }
            }

            Assert.AreEqual(8, samples);
            Assert.AreEqual(12, views.Count);
        }

        private IEnumerator CheckContacts(bool isLayered)
        {
            const int InkLayer = 30;
            Orders.Direct(Order.Hold);
            var floor = Scope.Resolve<WalkSurface>();
            var stock = Scope.Resolve<LootYard>();
            yield return null;
            var camera = new GameObject("Mila • pickup check").AddComponent<Camera>();
            camera.enabled = false;
            camera.aspect = 1;
            camera.fieldOfView = 53.13f;
            camera.nearClipPlane = .05f;
            camera.cullingMask = 1 << InkLayer;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.magenta;
            PaperActor ink = Mila.Actor.Ink;
            GameObject drawing = ink.Surface.gameObject;
            int layer = drawing.layer;
            drawing.layer = InkLayer;
            if (isLayered)
            {
                yield return Tap(Key.L);
                Assert.IsTrue(Mila.IsLayered);
            }

            Vector3 start = Mila.Position;
            int checks = 0;
            var bearings = new[] { -159, -120, -90, -60, -43, 0, 43, 60, 90, 120, 159 };

            try
            {
                foreach (SupplyPoint cache in stock.Points)
                {
                    if (Orders.CanRequest(cache) == false)
                    {
                        continue;
                    }

                    Assert.IsTrue(floor.TryApproach(start, Motor.Position, cache.Position, out Vector3 step));
                    Mila.Actor.Warp(step);
                    Vector3 flat = Vector3.ProjectOnPlane(cache.Position - step, Vector3.up);
                    foreach (int angle in bearings)
                    {
                        Vector3 side = Quaternion.AngleAxis(angle, Vector3.up) * flat.normalized;
                        Sight.Eye.position = step + side * 1.964f + Vector3.up * 1.555f;
                        CheckPaintedGrip(camera, cache, angle);
                        checks++;
                    }
                }

                Assert.GreaterOrEqual(checks, 32 * bearings.Length);
                ink.Show("Hi");
                var block = new MaterialPropertyBlock();
                ink.Surface.GetPropertyBlock(block);
                Assert.AreEqual(Vector4.zero, block.GetVector("_MilaReach"));
            }
            finally
            {
                drawing.layer = layer;
                if (isLayered)
                {
                    Mila.ToggleLayers();
                }

                Object.Destroy(camera.gameObject);
            }
        }

        private void CheckPaintedGrip(Camera camera, SupplyPoint cache, int bearing)
        {
            const int Size = 160;
            const int Centre = Size / 2;
            Mila.ReachFor(cache, .5f);
            Mila.AlignDrawing(0);
            if (Mila.IsLayered)
            {
                Assert.IsTrue(Mila.Actor.Ink.Surface.forceRenderingOff);
                string name = Mila.Actor.Ink.Current;
                if (name == "Give" || name == "Scavenge")
                {
                    Transform slot = Mila.Actor.Ink.Pivot.Find("Mila • layers/Item");
                    var item = slot.GetComponent<SpriteRenderer>();
                    Assert.AreSame(Mila.Actor.Ink.Surface.sprite.texture, item.sprite.texture);
                }
            }

            Drawing.CheckBody();
            var grip = Mila.Poses.Pickup;
            camera.transform.position = Sight.Eye.position;
            camera.transform.LookAt(grip.Target);
            Color32[] pixels = Frame.ReadScene(camera, Size);
            float distance = Vector3.Distance(grip.Target, Sight.Eye.position);
            int radius = Mathf.CeilToInt(.046f * Size / distance);
            int coloured = 0;
            for (int y = -radius; y <= radius; y++)
            {
                for (int x = -radius; x <= radius; x++)
                {
                    if (x * x + y * y > radius * radius)
                    {
                        continue;
                    }

                    Color32 paint = pixels[(Centre + y) * Size + Centre + x];
                    if (paint.b < 177 || paint.r < 177 || paint.g > 90)
                    {
                        coloured++;
                    }
                }
            }

            string pose = Mila.Actor.Ink.Current;
            string detail = $"{cache.Item} at {cache.Position} from {bearing}°, pose {pose}";
            CheckCompleteArm(camera, pixels, Size, detail);
            CheckBackLength(detail);
            Assert.Less(Vector3.Distance(grip.Contact, grip.Target), .052f, detail);
            Assert.GreaterOrEqual(coloured, 2, detail);
        }

        private void CheckCompleteArm(Camera camera, Color32[] pixels, int size, string detail)
        {
            PaperActor ink = Mila.Actor.Ink;
            if (Mila.Poses.Gesture == null)
            {
                return;
            }

            string name = "Right • ink";
            if (Mila.Poses.Gesture.Support > 0)
            {
                name = "Left • ink";
            }

            Transform stage = ink.Surface.transform.parent.Find("Mila • interaction points/Mila • present");
            Transform arm = stage.Find(name);
            var upper = arm.Find("From cuff").GetComponent<SpriteRenderer>();
            var lower = arm.Find("Forearm").GetComponent<SpriteRenderer>();
            Assert.IsTrue(upper.enabled && upper.gameObject.activeInHierarchy, detail);
            Assert.IsTrue(lower.enabled && lower.gameObject.activeInHierarchy, detail);
            var block = new MaterialPropertyBlock();
            upper.GetPropertyBlock(block);
            Vector4 curve = block.GetVector("_InkHinge");
            Vector3 elbow = -new Vector3(curve.x, curve.y, 0) / 500;
            Vector3 wrist = new Vector3(curve.z, curve.w, 0) / 500;
            Assert.Less(elbow.magnitude, .121f, detail);
            Assert.Less(wrist.magnitude, .183f, detail);
            if (Mila.Poses.Gesture is ShelfGrip shelf && shelf.IsProfile)
            {
                string joint = "Shoulder";
                if (shelf.IsFar)
                {
                    joint = "Far sleeve";
                }

                Transform sleeve = ink.Pivot.Find("Mila • layers/" + joint);
                var cuff = sleeve.GetComponent<SpriteRenderer>();
                Assert.IsTrue(cuff.enabled && cuff.gameObject.activeInHierarchy, detail);
                cuff.GetPropertyBlock(block);
                Sprite source = ink.Surface.sprite;
                Vector2 sleevePin = block.GetVector("_MilaJoint");
                Vector2 socket = shelf.View.Shoulder / InkScissors.Height;
                socket.x -= source.pivot.x / source.pixelsPerUnit;
                socket.y = 1 - socket.y;
                Assert.Less(Vector2.Distance(sleevePin, socket), .003f, detail);
                float towardCamera = -upper.transform.localPosition.z;
                Assert.AreEqual(shelf.IsFar, towardCamera < 0, detail);
                Assert.Greater(block.GetVector("_MilaPiece").z, towardCamera, detail);
                Assert.Less(Mathf.Abs(shelf.Rotation), 2.686f, detail);
                Assert.Greater(elbow.magnitude, .036f, detail);
                CheckInkLine(camera.WorldToViewportPoint(upper.transform.position), pixels, size, detail, 0);
            }

            for (int step = 1; step <= 14; step++)
            {
                float fraction = step / 14f;
                Vector3 first = upper.transform.TransformPoint(elbow * fraction);
                Vector3 second = lower.transform.TransformPoint(wrist * fraction);
                CheckInkLine(camera.WorldToViewportPoint(first), pixels, size, detail, step);
                CheckInkLine(camera.WorldToViewportPoint(second), pixels, size, detail, step);
            }
        }

        private void CheckInkLine(Vector3 point, Color32[] pixels, int size, string detail, int step)
        {
            int x = Mathf.FloorToInt(point.x * size);
            int y = Mathf.FloorToInt(point.y * size);
            if (x < 0 || y < 0 || x >= size || y >= size)
            {
                return;
            }

            Color32 paint = pixels[y * size + x];
            bool isBlank = paint.r >= 177 && paint.g <= 90 && paint.b >= 177;
            Assert.IsFalse(isBlank, $"{detail} gap at {x},{y} along segment {step}");
        }

        private void CheckBackLength(string detail)
        {
            PaperActor ink = Mila.Actor.Ink;
            if (ink.Current == "Scavenge")
            {
                return;
            }

            Rect size = ink.Surface.sprite.rect;
            float centre = size.width * .5f;
            Vector3 collar = ink.GetPaintPoint(centre, size.height * .25f, 0, true);
            Vector3 belt = ink.GetPaintPoint(centre, size.height * .5f, 0, true);
            float spine = Vector3.Distance(collar, belt);
            Assert.Greater(spine, .323f, detail);
            Assert.Less(spine, .578f, detail);
        }

        private void CheckPickUp(SupplyPoint point, int index)
        {
            var grip = Mila.Poses.Pickup;
            float peak = 0;
            float jump = 0;
            Vector3 current = Vector3.zero;
            for (int step = 0; step <= 40; step++)
            {
                if (step == 21)
                {
                    if (point.Station == Station.Weapon)
                    {
                        point.LiftWeapon();
                    }
                    else
                    {
                        Assert.IsTrue(point.TryTake(Session.Mila));
                    }
                }

                Mila.ReachFor(point, step / 40f);
                Assert.IsTrue(grip.IsVisible);
                Assert.AreEqual(step > 20, grip.IsCarrying);
                Assert.AreEqual(MilaMotion.Collect, Mila.Poses.Motion);
                if (step == 20)
                {
                    string anchor = $"{index} {point.Item}, {grip.Contact} and {grip.Target}, at {Mila.Position}";
                    Assert.Less(Vector3.Distance(grip.Contact, grip.Target), .155f, anchor);
                    Drawing.CheckBody();
                    peak = Vector3.Distance(grip.Contact, grip.Target);
                }

                if (grip.IsCarrying)
                {
                    Vector3 size = point.Visual.transform.lossyScale;
                    Assert.Less(Vector3.Distance(size, grip.Model.lossyScale), .001f, point.Item.ToString());
                }

                if (grip.IsHoldingRifle)
                {
                    float turn = Quaternion.Angle(point.Target.transform.rotation, grip.Model.rotation);
                    Assert.LessOrEqual(turn, 63, "The carbine is flipping in her hand at step " + step);
                }

                if (step >= 26)
                {
                    Assert.Less(Vector3.Distance(grip.Centre, grip.Contact), .149f, point.Item.ToString());
                }

                if (step > 0)
                {
                    float change = Vector3.Distance(grip.Contact, current);
                    jump = Mathf.Max(jump, change);
                }

                current = grip.Contact;
                if (_isSeries && (step == 20 || step == 30 || step % 4 == 0 && (index < 6 || index == 17)) ||
                    step == 22 && (index == 3 || index == 17))
                {
                    Frame.Capture($"stock-{index:D2}-{step:D2}");
                }
            }

            _reach = Mathf.Max(_reach, peak);
            _jump = Mathf.Max(_jump, jump);
        }

        private SupplyPoint FindWater(bool isLow)
        {
            var stock = Scope.Resolve<LootYard>();
            foreach (SupplyPoint cache in stock.Points)
            {
                if (cache.Station != Station.Supplies || cache.Item != Item.Water)
                {
                    continue;
                }

                if (cache.Position.y < 1.54f && isLow == cache.IsShared)
                {
                    return cache;
                }
            }

            throw new System.InvalidOperationException("No water on this floor.");
        }
    }
}

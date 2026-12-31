using System.Collections;
using Landing.Behaviour;
using Landing.Survival;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public partial class SalvageTests : LiveRun
    {
        private bool _isSeries;
        private float _farthest;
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
            Assert.Less(_jump, .001f, "A lifted item moved while the drawing was held");
        }

        [UnityTest]
        public IEnumerator SeeTheDrawnFingersReachSuppliesFromEitherSideAndAbove()
        {
            const int InkLayer = 30;
            Orders.Direct(Order.Hold);
            var floor = Scope.Resolve<WalkSurface>();
            var stock = Scope.Resolve<LootYard>();
            yield return null;
            var camera = new GameObject("Mila • pickup check").AddComponent<Camera>();
            camera.enabled = false;
            camera.aspect = 1;
            camera.fieldOfView = 72;
            camera.nearClipPlane = .05f;
            camera.cullingMask = 1 << InkLayer;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.magenta;
            PaperActor ink = Mila.Actor.Ink;
            GameObject drawing = ink.Surface.gameObject;
            int layer = drawing.layer;
            drawing.layer = InkLayer;
            Vector3 start = Mila.Position;
            int checks = 0;
            var bearings = new[] { -159, -43, 0, 43, 159 };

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
                Object.Destroy(camera.gameObject);
            }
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
            Assert.Less(Vector3.Distance(grip.Centre, grip.Aim), .001f);
            Assert.IsNull(Orders.Request);
            Assert.AreEqual(before + point.Amount, Session.Mila.Pack.Count(Item.Water));
            Drawing.CheckBody();
            Assert.IsFalse(point.TryTake(Session.Player));
            yield return new WaitForSeconds(.321f);
            Assert.IsTrue(grip.IsCarrying);
            Assert.Greater(Vector3.Distance(grip.Aim, grip.Centre), .208f);
            Assert.Less(Vector3.Distance(grip.Contact, grip.Centre), .092f);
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

        private void CheckPaintedGrip(Camera camera, SupplyPoint cache, int bearing)
        {
            const int Size = 240;
            Sight.Eye.LookAt(Mila.Position + Vector3.up * .86f);
            Mila.ReachFor(cache, .5f);
            Drawing.CheckBody();
            var grip = Mila.Poses.Pickup;
            camera.transform.position = Sight.Eye.position;
            camera.transform.rotation = Sight.Eye.rotation;
            Vector3 palm = grip.Contact;
            Vector3 pixel = camera.WorldToViewportPoint(palm) * Size;
            int column = Mathf.FloorToInt(pixel.x);
            int row = Mathf.FloorToInt(pixel.y);
            Color32[] pixels = Frame.ReadScene(camera, Size);
            float distance = Vector3.Distance(palm, Sight.Eye.position);
            int radius = Mathf.CeilToInt(.046f * Size / distance);
            Assert.That(column, Is.InRange(radius, Size - radius - 1));
            Assert.That(row, Is.InRange(radius, Size - radius - 1));
            int coloured = 0;
            for (int y = -radius; y <= radius; y++)
            {
                for (int x = -radius; x <= radius; x++)
                {
                    if (x * x + y * y > radius * radius)
                    {
                        continue;
                    }

                    Color32 paint = pixels[(row + y) * Size + column + x];
                    if (paint.b < 177 || paint.r < 177 || paint.g > 90)
                    {
                        coloured++;
                    }
                }
            }

            string pose = Mila.Actor.Ink.Current;
            string detail = $"{cache.Item} at {cache.Position} from {bearing}°, pose {pose}";
            Assert.Less(Vector3.Distance(grip.Centre, grip.Aim), .001f, detail);
            Assert.GreaterOrEqual(coloured, 2, detail);
        }

        private void CheckPickUp(SupplyPoint point, int index)
        {
            var grip = Mila.Poses.Pickup;
            float jump = 0;
            Vector3 current = Vector3.zero;
            string previous = string.Empty;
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
                    Assert.IsTrue(point.IsShowing);
                    Assert.IsFalse(grip.IsCarrying);
                    Assert.AreEqual(grip.Aim, grip.Centre);
                    Drawing.CheckBody();
                }

                if (step == 21)
                {
                    Assert.Less(Vector3.Distance(grip.Centre, grip.Aim), .001f, "Jump at pickup");
                }

                if (step >= 26)
                {
                    Assert.Less(Vector3.Distance(grip.Centre, grip.Contact), .13f, point.Item.ToString());
                    Assert.AreEqual(0, grip.Model.GetComponentsInChildren<SpriteRenderer>().Length);
                }

                if (previous == Mila.Actor.Ink.Current)
                {
                    jump = Mathf.Max(jump, Vector3.Distance(grip.Contact, current));
                }

                previous = Mila.Actor.Ink.Current;
                current = grip.Contact;
                if (_isSeries && (step == 20 || step == 30 || step % 4 == 0 && (index < 6 || index == 17)) ||
                    step == 22 && (index == 3 || index == 17))
                {
                    Frame.Capture($"stock-{index:D2}-{step:D2}");
                }
            }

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

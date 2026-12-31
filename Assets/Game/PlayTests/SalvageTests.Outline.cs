using System.Collections;
using Landing.Behaviour;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public partial class SalvageTests
    {
        private const int BorderSize = 510;
        private const int BorderLayer = 28;
        private const int BodyLayer = 29;

        [UnityTest]
        public IEnumerator LetTheInteractionColourFollowTheReachingArmWithoutOutliningTheElbowJoint()
        {
            Orders.Direct(Order.Hold);
            var floor = Scope.Resolve<WalkSurface>();
            SupplyPoint bottle = FindWater(true);
            yield return null;
            Assert.IsTrue(floor.TryApproach(Mila.Position, Motor.Position, bottle.Position, out Vector3 step));
            Mila.Actor.Warp(step);
            Vector3 flat = Vector3.ProjectOnPlane(bottle.Position - step, Vector3.up).normalized;
            var camera = new GameObject("Mila • interaction colour").AddComponent<Camera>();
            camera.enabled = false;
            camera.aspect = 1;
            camera.fieldOfView = 33;
            camera.nearClipPlane = .05f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.magenta;
            PaperActor ink = Mila.Actor.Ink;
            try
            {
                ink.Highlight(Color.cyan);
                int[] views = { -76, -63, -47, -38, -28, -18, -5, 16, 27, 38, 50, 72, 81, 103, 117, 129, 153,
                    183, 207, 238, 251, 266 };
                Vector2 count = Vector2.zero;
                foreach (int angle in views)
                {
                    Vector3 side = Quaternion.AngleAxis(angle, Vector3.up) * flat;
                    Sight.Eye.position = step + side * 2.19f + Vector3.up * 1.49f;
                    Sight.Eye.LookAt(step + Vector3.up * .637f);
                    Mila.ReachFor(bottle, .5f);
                    Mila.AlignDrawing(0);
                    camera.transform.SetPositionAndRotation(Sight.Eye.position, Sight.Eye.rotation);
                    count += CheckReachEdge(camera, ink);
                }

                Assert.Greater(count.x, 1200, "Exposed contour over one turn");
                Assert.Greater(count.y, count.x * .751f, "Colour at the edge of the arm");
            }
            finally
            {
                ink.Highlight(Color.clear);
                Object.Destroy(camera.gameObject);
            }
        }

        private Vector2 CheckReachEdge(Camera camera, PaperActor ink)
        {
            SpriteRenderer[] body = ink.Pivot.GetComponentsInChildren<SpriteRenderer>();
            Transform hand = ink.Pivot.parent.Find("Mila • interaction points/Mila • present");
            SpriteRenderer[] arm = hand.GetComponentsInChildren<SpriteRenderer>();
            int[] layers = new int[body.Length + arm.Length];
            Color32[] pixels;
            Color32[] open;
            try
            {
                for (int i = 0; i < body.Length; i++)
                {
                    layers[i] = body[i].gameObject.layer;
                    body[i].gameObject.layer = BodyLayer;
                }

                for (int i = 0; i < arm.Length; i++)
                {
                    layers[i + body.Length] = arm[i].gameObject.layer;
                    arm[i].gameObject.layer = BorderLayer;
                }

                camera.cullingMask = 1 << BodyLayer | 1 << BorderLayer;
                pixels = Frame.ReadScene(camera, BorderSize);
                camera.cullingMask = 1 << BodyLayer;
                open = Frame.ReadScene(camera, BorderSize);
            }
            finally
            {
                for (int i = 0; i < body.Length; i++)
                {
                    body[i].gameObject.layer = layers[i];
                }

                for (int i = 0; i < arm.Length; i++)
                {
                    arm[i].gameObject.layer = layers[i + body.Length];
                }
            }

            int edge = 0;
            int lit = 0;
            int seam = 0;
            for (int i = BorderSize * 6; i < pixels.Length - BorderSize * 6; i++)
            {
                if (IsEmpty(open[i]) == false || IsEmpty(pixels[i]))
                {
                    continue;
                }

                Color32 inkColour = pixels[i];
                bool isLit = inkColour.r < 80 && inkColour.g > 174 && inkColour.b > 174;
                if (IsNextToBackground(pixels, i, 1))
                {
                    edge++;
                    if (isLit)
                    {
                        lit++;
                    }
                }
                else if (isLit && IsNextToBackground(pixels, i, 6) == false)
                {
                    seam++;
                }
            }

            string detail = $"{ink.Current} visible contour {lit}/{edge} isolated highlights {seam}";
            if (edge > 49)
            {
                Assert.Greater(lit, edge * .51f, detail);
            }

            Assert.Less(seam, 3, detail);
            return new Vector2(edge, lit);
        }

        private bool IsNextToBackground(Color32[] pixels, int i, int radius)
        {
            for (int y = -radius; y <= radius; y++)
            {
                for (int x = -radius; x <= radius; x++)
                {
                    if (IsEmpty(pixels[i + y * BorderSize + x]))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private bool IsEmpty(Color32 pixel)
        {
            return pixel.r > 177 && pixel.b > 177 && pixel.g < 90;
        }
    }
}

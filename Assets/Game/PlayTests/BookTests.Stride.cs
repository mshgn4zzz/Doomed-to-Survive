#if UNITY_EDITOR
using System.Collections;
using Landing.Survival;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Landing.PlayTests
{
    public partial class BookTests
    {
        [UnityTest]
        public IEnumerator SeeBothShoesWhenTheLayeredCompanionRunsToCollectAGift()
        {
            yield return MeetCompanion();
            Motor.Warp(Mila.Position + Vector3.back * 3.28f);
            yield return null;
            LookAt(Mila.GetChest());
            yield return Tap(Key.L);
            Assert.IsTrue(Mila.IsLayered);
            yield return OfferFromInventory(Item.Tape);
            yield return AwaitTransfer(() => Mila.Actor.Ink.Stride.y > 0, 1, "No steps during approach");
            for (int i = 0; i < 7; i++)
            {
                yield return new WaitForSeconds(.066f);
                CheckApproach();
            }

            Frame.Capture("give-layered-run");
            yield return AwaitTransfer(() => Session.Gift.IsAccepted, 2, "Did not reach the item");
            yield return WatchStow();
            Assert.IsTrue(Mila.IsLayered);
            yield return WatchReturnToPost();
        }

        private IEnumerator WatchReturnToPost()
        {
            Vector3 home = Orders.Post;
            Vector3 start = Mila.Position;
            Assert.Greater(Vector3.Distance(home, start), 1.16f);
            Vector3 toPlayer = Vector3.ProjectOnPlane(Motor.Position - start, Vector3.up).normalized;
            PaperActor paper = Mila.Actor.Ink;
            Assert.Greater(Vector3.Dot(paper.Heading, toPlayer), .983f);
            bool isSideVisible = false;
            float seconds = 0;
            while (Mila.Actor.IsMoving == false && seconds < .96f)
            {
                Vector3 before = paper.Heading;
                yield return null;
                seconds += Time.captureDeltaTime;
                if (Mathf.Abs(Vector3.Dot(paper.Heading, toPlayer)) < .322f)
                {
                    isSideVisible = true;
                }

                Assert.Less(Vector3.Angle(before, paper.Heading), 16, "Snapped from handover to route");
            }

            Assert.IsTrue(isSideVisible);
            Assert.IsTrue(Mila.Actor.IsMoving);
            yield return AwaitTransfer(() => Vector3.Distance(Mila.Position, home) < .76f, 1, "Lost her post");
        }

        private void CheckApproach()
        {
            const int Ink = 27;
            const int Size = 256;
            PaperActor paper = Mila.Actor.Ink;
            Assert.IsTrue(paper.Surface.forceRenderingOff);
            Assert.Greater(paper.Stride.y, .5f);
            var camera = new GameObject("Mila • layered approach").AddComponent<Camera>();
            camera.enabled = false;
            camera.aspect = 1;
            camera.fieldOfView = 65;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.magenta;
            camera.cullingMask = 1 << Ink;
            camera.transform.position = Sight.Eye.position;
            camera.transform.LookAt(paper.Pivot.position + Vector3.up * .86f);
            SpriteRenderer[] parts = paper.Pivot.GetComponentsInChildren<SpriteRenderer>();
            int[] layers = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                layers[i] = parts[i].gameObject.layer;
                parts[i].gameObject.layer = Ink;
            }

            try
            {
                var block = new MaterialPropertyBlock();
                paper.Surface.GetPropertyBlock(block);
                var region = new FootprintRegion(Size);
                int islands = region.MeasureIslands(Frame.ReadScene(camera, Size));
                Vector3 root = paper.Pivot.position;
                int left = region.CountSole(camera, root, paper.Heading, block.GetVector("_LeftAnkle"));
                int right = region.CountSole(camera, root, paper.Heading, block.GetVector("_RightAnkle"));
                string check = $"{paper.Current} at {paper.Stride.x:F2} with {left}, {right}, {islands}";
                Assert.Greater(Mathf.Min(left, right), 12, check);
                Assert.Less(islands, 36, check);
            }
            finally
            {
                for (int i = 0; i < parts.Length; i++)
                {
                    parts[i].gameObject.layer = layers[i];
                }

                Object.Destroy(camera.gameObject);
            }
        }
    }
}
#endif

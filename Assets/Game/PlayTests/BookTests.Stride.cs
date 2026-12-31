#if UNITY_EDITOR
using System.Collections;
using Landing.Behaviour;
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
        public IEnumerator MatchTheFourWalkingDrawingsWhenFollowingAtPlayerSpeed()
        {
            yield return MeetCompanion();
            Motor.Warp(new Vector3(0, .046f, -5.3f));
            Mila.Actor.Warp(new Vector3(0, .046f, -2.35f));
            Orders.Direct(Order.Follow);
            yield return null;
            LookAt(Mila.Position + Vector3.up * .86f);
            PaperActor paper = Mila.Actor.Ink;
            var steps = new System.Collections.Generic.HashSet<string>();
            int changes = 0;
            string previous = "";
            for (int tick = 0; tick < 105; tick++)
            {
                Devices.Keys(Key.S);
                yield return null;
                if (tick >= 18)
                {
                    Assert.AreEqual(1, paper.Stride.y, paper.Current);
                    Assert.IsFalse(paper.Views.IsLanding);
                    StringAssert.StartsWith("Front", paper.Current);
                    if (previous != paper.Current)
                    {
                        steps.Add(paper.Current);
                        previous = paper.Current;
                        changes++;
                    }

                    Assert.That(paper.PoseScale, Is.InRange(.95f, 1.01f));
                }
            }

            Devices.Keys();
            CollectionAssert.AreEquivalent(new[] { "Front1", "Front2", "Front3", "Front4" }, steps);
            Assert.That(changes, Is.InRange(12, 16));
        }

        [UnityTest]
        public IEnumerator SeeTwoGroundedShoesFromEveryDirectionAtTheEndOfAStep()
        {
            yield return MeetCompanion();
            yield return Tap(Key.L);
            PaperActor paper = Mila.Actor.Ink;
            Vector3 eye = Sight.Eye.position;
            Vector3 front = Vector3.ProjectOnPlane(eye - paper.Pivot.position, Vector3.up).normalized;
            var gait = new MilaGait(paper);
            for (int step = 0; step < 2; step++)
            {
                gait.Reset();
                gait.Advance(0, 16, false, 0);
                float distance = gait.Pace.Length * step * .5f;
                gait.Advance(distance, 16, false, distance / 4);
                for (int degrees = 0; degrees < 360; degrees += 45)
                {
                    Vector3 direction = Quaternion.AngleAxis(degrees, Vector3.up) * front;
                    gait.Show(direction, eye);
                    gait.FinishStep(eye, 0);
                    Mila.AlignDrawing(0);
                    Assert.IsTrue(paper.Views.IsLanding);
                    int leading = step;
                    if (paper.Views.IsMirrored)
                    {
                        leading = 1 - step;
                    }

                    Assert.AreEqual(paper.Views.Landing[leading][paper.Views.Column], paper.Current);
                    Assert.That(paper.PoseScale, Is.InRange(.9f, .94f));
                    CheckApproach();
                }
            }
        }

        [UnityTest]
        public IEnumerator PutBothFeetDownBetweenTheLastRunningStepAndRest()
        {
            yield return MeetCompanion();
            Motor.Warp(new Vector3(0, .046f, -8.13f));
            Mila.Actor.Warp(new Vector3(0, .046f, -2.35f));
            Orders.Direct(Order.Follow);
            yield return null;
            LookAt(Mila.Position + Vector3.up * .86f);
            PaperActor paper = Mila.Actor.Ink;
            bool isRunning = false;
            bool isSettled = false;
            int plants = 0;
            int stops = 0;
            float height = paper.PoseScale;
            for (int tick = 0; tick < 176; tick++)
            {
                if (tick < 76)
                {
                    Devices.Keys(Key.S);
                }
                else
                {
                    Devices.Keys();
                }

                yield return null;
                if (paper.Stride.y == 2)
                {
                    isRunning = true;
                }

                if (isRunning)
                {
                    Assert.Less(Mathf.Abs(height - paper.PoseScale), .124f, paper.Current);
                    if (paper.Views.IsLanding && Mila.Actor.Velocity.sqrMagnitude < 6.25f)
                    {
                        plants++;
                    }

                    if (paper.Stride.y > 0 && Mila.Actor.Velocity.sqrMagnitude < .01f)
                    {
                        stops++;
                        StringAssert.StartsWith("Land", paper.Current, "Stopped with one knee in the air");
                    }

                    if (paper.Stride.y == 0)
                    {
                        isSettled = true;
                        break;
                    }
                }

                height = paper.PoseScale;
            }

            Assert.IsTrue(isRunning);
            Assert.IsTrue(isSettled);
            Assert.That(plants, Is.InRange(4, 17));
            Assert.Greater(stops, 0);
        }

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
                var region = new FootprintRegion(Size);
                int islands = region.MeasureIslands(Frame.ReadScene(camera, Size));
                Vector2Int feet = region.CountShoes(camera, paper.Surface);
                string check = $"{paper.Current} at {paper.Stride.x:F2} with {feet}, {islands}";
                Assert.Greater(Mathf.Min(feet.x, feet.y), 12, check);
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

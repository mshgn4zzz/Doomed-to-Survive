using System.Collections;
using Landing.Application;
using Landing.Behaviour;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public class GestureTests : LiveRun
    {
        [UnityTest]
        public IEnumerator SeeTheDifferenceBetweenAPlanAndAQuietGreetingAndPutHandsDownBeforeShooting()
        {
            var lines = Scope.Resolve<Conversation>();
            var hands = Mila.Arms.Gestures;
            yield return Meet();
            yield return new WaitForSeconds(.76f);
            Assert.AreEqual(Mood.Worried, lines.Expression);
            Assert.IsFalse(lines.IsPlanning);
            Assert.IsTrue(hands.IsVisible);
            Assert.Less(Vector3.Distance(hands.Right, hands.Left), .206f);
            Frame.Capture("hands-worried");
            yield return Tap(Key.Digit3);
            yield return AwaitCondition(() => lines.IsPlanning, 1, "Did not make a plan");
            yield return new WaitForSeconds(.93f);
            Assert.AreEqual(Mood.Listening, lines.Expression);
            Assert.IsTrue(hands.IsVisible);
            Assert.Greater(Vector3.Distance(hands.Right, hands.Left), .568f);
            Frame.Capture("hands-plan");
            yield return Tap(Key.Escape);
            yield return null;
            Assert.IsFalse(hands.IsVisible);
            Assert.IsFalse(lines.IsPlanning);
            Mila.Aim(Motor.Position + Vector3.up, false, 1);
            Assert.IsFalse(hands.IsVisible);
            Assert.IsTrue(Mila.Arms.IsRaised);
        }

        [UnityTest]
        public IEnumerator KeepBothWristsAttachedDuringEveryChangeOfExpression()
        {
            bool isSeries = System.Environment.GetEnvironmentVariable("MILA_CONTACTS") == "1";
            Mood[] moods =
            {
                Mood.Worried, Mood.Amused, Mood.Grateful, Mood.Exhausted, Mood.Offended, Mood.Relieved, Mood.Listening
            };

            yield return Meet();
            yield return new WaitForSeconds(.78f);
            var hands = Mila.Arms.Gestures;
            float time = hands.Elapsed;
            Vector3 right = hands.Right;
            Vector3 left = hands.Left;
            float farthest = 0;

            foreach (Mood mood in moods)
            {
                for (int step = 0; step < 237; step++)
                {
                    float seconds = step / 60f;
                    float opening = 0;
                    if (step < 99)
                    {
                        opening = Mathf.Abs(Mathf.Sin(seconds * 19)) * .96f;
                    }

                    time += 1f / 60;
                    Mila.Converse(mood, time, seconds, opening, step > 171, mood == Mood.Listening);
                    Assert.IsTrue(hands.IsVisible);
                    Assert.IsFalse(Mila.Arms.IsRaised);
                    Assert.IsFalse(Mila.Arms.Care.IsVisible);
                    Assert.IsFalse(Mila.Arms.Rescue.IsVisible);
                    Assert.IsFalse(Mila.Arms.Parcel.IsVisible);
                    Assert.AreEqual("Idle", Mila.Actor.Ink.Current);
                    Assert.Less(hands.RightBend, 39.05f);
                    Assert.Less(hands.LeftBend, 39.05f);
                    Assert.Greater(hands.Right.y - Mila.Position.y, .514f);
                    Assert.Greater(hands.Left.y - Mila.Position.y, .514f);
                    float gap = Vector3.Distance(hands.Right, hands.Left);
                    Assert.Greater(gap, .077f, $"{mood} at {step}");
                    farthest = Mathf.Max(farthest, Mathf.Max(Mila.Arms.Left.Reach, Mila.Arms.Right.Reach));
                    float shift = Vector3.Distance(hands.Right, right);
                    float movement = Mathf.Max(shift, Vector3.Distance(hands.Left, left));
                    Assert.Less(movement, .194f, $"{mood} at {step}");
                    right = hands.Right;
                    left = hands.Left;
                    if (step == 56 || isSeries && step % 12 == 0)
                    {
                        Frame.Capture($"talk-{mood}-{step:D3}");
                    }
                }
            }

            Assert.Less(farthest, 1.014f);
        }

        [UnityTest]
        public IEnumerator LetAnyResponseInterruptAnyOtherWhileBothElbowsRemainInRange()
        {
            yield return Meet();
            var hands = Mila.Arms.Gestures;
            float time = hands.Elapsed;
            float nearest = 1;
            float peak = 0;
            float bend = 0;
            float distance = 0;
            Mood[] moods =
            {
                Mood.Worried, Mood.Amused, Mood.Grateful, Mood.Exhausted, Mood.Offended, Mood.Relieved, Mood.Listening
            };

            foreach (Mood source in moods)
            {
                foreach (Mood next in moods)
                {
                    time += .93f;
                    Mila.Converse(source, time, .93f, 0, true, source == Mood.Listening);
                    Vector3 right = hands.Right;
                    Vector3 left = hands.Left;

                    for (int step = 0; step < 32; step++)
                    {
                        time += 1f / 60;
                        Mila.Converse(next, time, step / 60f, .43f, false, next == Mood.Listening);
                        nearest = Mathf.Min(nearest, Vector3.Distance(hands.Right, hands.Left));
                        peak = Mathf.Max(peak, Mathf.Max(Mila.Arms.Right.Reach, Mila.Arms.Left.Reach));
                        bend = Mathf.Max(bend, Mathf.Max(hands.RightBend, hands.LeftBend));
                        distance = Mathf.Max(distance, Vector3.Distance(right, hands.Right));
                        distance = Mathf.Max(distance, Vector3.Distance(left, hands.Left));
                        right = hands.Right;
                        left = hands.Left;
                    }
                }
            }

            Assert.Greater(nearest, .077f);
            Assert.Less(peak, 1.014f);
            Assert.Less(bend, 39.05f);
            Assert.Less(distance, .193f);
        }

        private IEnumerator Meet()
        {
            Orders.Direct(Order.Hold);
            Motor.Warp(Mila.Position + Vector3.back * 2.069f);
            yield return new WaitForSeconds(.21f);
            LookAt(Mila.GetChest());
            yield return null;
            yield return Tap(Key.F);
            Assert.IsTrue(Scope.Resolve<Conversation>().IsActive);
        }
    }
}

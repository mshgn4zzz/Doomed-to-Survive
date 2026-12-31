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
        private readonly Mood[] _moods =
        {
            Mood.Worried, Mood.Amused, Mood.Grateful, Mood.Exhausted, Mood.Offended, Mood.Relieved, Mood.Listening
        };

        [UnityTest]
        public IEnumerator SeeTheDifferenceBetweenAPlanAndAQuietGreetingAndPutHandsDownBeforeShooting()
        {
            var lines = Scope.Resolve<Conversation>();
            yield return Meet();
            yield return new WaitForSeconds(.76f);
            Assert.AreEqual(Mood.Worried, lines.Expression);
            Assert.IsFalse(lines.IsPlanning);
            Assert.AreEqual(MilaMotion.Listen, Mila.Poses.Motion);
            Drawing.CheckPose("Troubled");
            Drawing.CheckBody();
            Frame.Capture("hands-worried");
            yield return Tap(Key.Digit3);
            yield return AwaitCondition(() => lines.IsPlanning, 1, "Did not make a plan");
            yield return new WaitForSeconds(.93f);
            Assert.AreEqual(Mood.Listening, lines.Expression);
            Drawing.CheckPose("Hi");
            Drawing.CheckBody();
            Frame.Capture("hands-plan");
            yield return Tap(Key.Escape);
            yield return null;
            Assert.AreNotEqual(MilaMotion.Listen, Mila.Poses.Motion);
            Assert.IsFalse(lines.IsPlanning);
            Mila.Aim(Motor.Position + Vector3.up, false, 1);
            Assert.AreEqual(MilaMotion.Aim, Mila.Poses.Motion);
            Assert.IsTrue(Mila.Poses.IsRaised);
            Drawing.CheckBody();
        }

        [UnityTest]
        public IEnumerator KeepTheDrawnGestureThroughEverySyllableAndReturnToListening()
        {
            bool isSeries = System.Environment.GetEnvironmentVariable("MILA_CONTACTS") == "1";
            yield return Meet();
            yield return new WaitForSeconds(.78f);
            float time = .78f;
            foreach (Mood mood in _moods)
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
                    bool isListening = step > 171;
                    Mila.Converse(mood, time, seconds, opening, isListening, mood == Mood.Listening);
                    Assert.AreEqual(MilaMotion.Listen, Mila.Poses.Motion);
                    Assert.IsFalse(Mila.Poses.IsRaised);
                    Assert.IsFalse(Mila.Assist.Care.IsVisible);
                    Assert.IsFalse(Mila.Assist.Rescue.IsVisible);
                    Assert.IsFalse(Mila.Poses.Parcel.IsExchanging);
                    Assert.AreEqual(opening > 0, Mila.Actor.Ink.IsSpeaking);
                    Drawing.CheckPose(GetPose(mood, isListening, seconds));
                    if (step == 56 || isSeries && step % 12 == 0)
                    {
                        Drawing.CheckBody();
                        Frame.Capture($"talk-{mood}-{step:D3}");
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator InterruptAnyResponseWithAnyOtherWithoutReplacingEitherDrawnArm()
        {
            yield return Meet();
            yield return new WaitForSeconds(.241f);
            float time = 0;
            foreach (Mood source in _moods)
            {
                foreach (Mood next in _moods)
                {
                    time += .93f;
                    Mila.Converse(source, time, .93f, 0, false, source == Mood.Listening);
                    Drawing.CheckPose(GetPose(source, false, .93f));
                    for (int step = 0; step < 32; step++)
                    {
                        time += 1f / 60;
                        Mila.Converse(next, time, step / 60f, .43f, false, next == Mood.Listening);
                        Drawing.CheckPose(GetPose(next, false, step / 60f));
                        Assert.IsTrue(Mila.Actor.Ink.IsSpeaking);
                        Assert.IsTrue(Mila.Actor.Ink.IsExpressive);
                    }

                    Drawing.CheckBody();
                }
            }
        }

        private string GetPose(Mood mood, bool isListening, float duration)
        {
            if (isListening)
            {
                return "ListenClose";
            }

            switch (mood)
            {
                case Mood.Listening:
                    return "Hi";

                case Mood.Amused:
                    return "Smile";

                case Mood.Offended:
                    return "CrossArms";

                case Mood.Relieved:
                    if (duration > .904f)
                    {
                        return "Smile";
                    }

                    return "EaseUp";

                case Mood.Grateful:
                    if (duration > .904f)
                    {
                        return "EaseUp";
                    }

                    return "Speak";

                case Mood.Exhausted:
                    return "Blink";

                default:
                    return "Troubled";
            }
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

using System.Collections;
using Landing.Audio;
using Landing.Behaviour;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public class VoicePoseTests : LiveRun
    {
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();

        [UnityTest]
        public IEnumerator LetMilaAnswerAFieldOrderWithoutDroppingTheGunForAPortrait()
        {
            Motor.Warp(Mila.Position + Vector3.back * 1.777f);
            yield return null;
            Mila.Show("Alarm", Motor.Position);
            Orders.Direct(Order.Hold);
            LookAt(Mila.GetChest());
            yield return null;
            var stage = Scope.Resolve<Soundstage>();
            var voice = stage.Speech;
            bool isSeen = false;
            bool isListening = false;
            int open = 0;
            int closed = 0;
            yield return AwaitCondition(() => Mila.Actor.Ink.Current != "Alarm", .216f, "Raise the pistol");
            string initial = Mila.Actor.Ink.Current;
            CollectionAssert.Contains(Mila.Actor.Ink.Views.Pistol, initial);
            Drawing.CheckBody();
            for (int i = 0; i < 204; i++)
            {
                yield return null;
                GetFace();
                Assert.IsTrue(Mila.Poses.IsRaised);
                Assert.AreEqual(initial, Mila.Actor.Ink.Current);
                Drawing.CheckPose(initial);
                Assert.AreEqual(voice.GetOpening() > 0, Mila.Actor.Ink.IsSpeaking);
                bool isMouthOpen = Mila.Actor.Ink.IsSpeaking;
                if (isMouthOpen)
                {
                    open++;
                }
                else
                {
                    closed++;
                }

                if (isSeen == false && isMouthOpen)
                {
                    isSeen = true;
                    Frame.Capture("answer-spoken");
                }

                if (isListening == false && isMouthOpen == false && voice.Count >= 3)
                {
                    isListening = true;
                    Frame.Capture("answer-listening");
                }
            }

            Assert.IsTrue(isSeen && isListening);
            Assert.Greater(open, 11);
            Assert.Greater(closed, 32);
        }

        [UnityTest]
        public IEnumerator FlinchBuckleAndCryForHelpThenClearTheMotionWhenLifted()
        {
            var stage = Scope.Resolve<Soundstage>();
            Motor.Warp(Mila.Position + Vector3.back * 1.72f);
            Orders.Direct(Order.Hold);
            yield return null;
            LookAt(Mila.Position + Vector3.up * .781f);
            Assert.IsTrue(Mila.TryDamage(200, 0, 0, 0));
            float peak = 0;
            bool isHurt = false;
            bool isKneeling = false;
            bool isDown = false;
            bool isCalling = false;
            for (int i = 0; i < 68; i++)
            {
                yield return null;
                GetFace();
                Vector4 pulse = _properties.GetVector("_MilaPulse");
                peak = Mathf.Max(peak, pulse.magnitude);
                string pose = Mila.Actor.Ink.Current;
                if (pose == "Alarm" && isHurt == false)
                {
                    isHurt = true;
                    Assert.AreEqual("MilaPain", stage.Speech.LastCue);
                    Assert.IsTrue(Mila.Actor.Ink.IsSpeaking);
                    Frame.Capture("answer-hurt");
                }

                if (isKneeling == false && pose == "LowFront")
                {
                    isKneeling = true;
                    Frame.Capture("answer-fall");
                }

                if (isDown == false && pose == "Down")
                {
                    isDown = true;
                    Drawing.CheckPose("Down");
                    Frame.Capture("answer-impact");
                }

                if (isCalling == false && stage.Speech.LastCue == "MilaCall")
                {
                    Assert.AreEqual("Down", pose);
                    Assert.IsTrue(Mila.Actor.Ink.IsSpeaking);
                    isCalling = true;
                    Frame.Capture("answer-call");
                }
            }

            Assert.IsTrue(isHurt && isKneeling && isDown && isCalling);
            Assert.AreEqual(0, peak);
            LookAt(Mila.GetChest());
            yield return null;
            Devices.Keys(Key.F);
            yield return AwaitCondition(() => Session.Mila.Body.IsDown == false, 4, "Still down");
            Devices.Keys();
            yield return null;
            yield return null;
            GetFace();
            Assert.AreEqual(Vector4.zero, _properties.GetVector("_MilaPulse"));
        }

        [UnityTest]
        public IEnumerator PreserveTheStepWhileSpeakingAcrossTwelveWalkingDrawings()
        {
            Orders.Direct(Order.Hold);
            yield return null;
            yield return new WaitForSeconds(.23f);
            var actor = Mila.Actor.Ink;
            var response = new MilaResponse(Session, Mila);
            MilaSpeech voice = Scope.Resolve<Soundstage>().Speech;
            voice.Say("Берегись!", VoiceTone.Alarm);
            voice.Advance(.013f, Mila.GetChest(), 2);
            var view = Sight.Eye;
            bool isSeries = System.Environment.GetEnvironmentVariable("MILA_CONTACTS") == "1";

            for (int k = 0; k < 4; k++)
            {
                for (int bearing = 0; bearing < 3; bearing++)
                {
                    Vector3 face = Quaternion.Euler(0, 45 * bearing, 0) * Vector3.back;
                    view.position = Mila.Position + face * 1.172f + Vector3.up * 1.507f;
                    view.LookAt(Mila.Position + Vector3.up * 1.41f);
                    actor.ShowDirection(actor.Views.Walking[k], Vector3.back, view.position);
                    string original = actor.Current;
                    response.Advance(voice, .014f);
                    Assert.AreEqual(original, actor.Current);
                    Assert.IsTrue(actor.IsSpeaking, original);
                    GetFace();
                    Assert.AreEqual(actor.Views.Walking[k][bearing], original);
                    Drawing.CheckPose(original);
                    if (isSeries || k == 1)
                    {
                        Frame.Capture("answer-" + actor.Current);
                    }
                }
            }

            yield return null;
        }

        private void GetFace()
        {
            Mila.Actor.Ink.Surface.GetPropertyBlock(_properties);
            Assert.AreEqual(Vector4.zero, _properties.GetVector("_MilaPulse"));
            Assert.IsFalse(Mila.Actor.Ink.Surface.sharedMaterial.HasProperty("_MilaMood"));
        }
    }
}

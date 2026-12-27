using System.Collections;
using Landing.Audio;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public class MilaSpeechTests : LiveRun
    {
        [UnityTest]
        public IEnumerator CarryFieldLinesOnTheirOwnVoiceBusAndReleaseTheMix()
        {
            var stage = Scope.Resolve<Soundstage>();
            MilaSpeech voice = stage.Speech;
            Feedback.Say("Может, воды? Я ещё бутылку нашла.");
            int start = voice.Count;
            yield return null;
            yield return null;
            Assert.Greater(voice.Count, start);
            Assert.AreEqual("Voice", stage.Vocal.outputAudioMixerGroup.name);
            Assert.Greater(stage.Vocal.spatialBlend, .5f);
            Assert.Less(Vector3.Distance(Mila.GetChest(), stage.Vocal.transform.position), .46f);
            Assert.Greater(voice.Presence, 0);
            yield return new WaitForSeconds(.98f);
            Assert.Greater(voice.Count, start + 2);
            Assert.Less(voice.Count, start + 9);
            yield return new WaitForSeconds(3);
            Assert.Less(voice.Presence, .015f);
        }

        [UnityTest]
        public IEnumerator KeepPainAudibleOverAWarningAndDoNotRepeatOneLineEveryFrame()
        {
            var stage = Scope.Resolve<Soundstage>();
            MilaSpeech track = stage.Speech;
            Feedback.Say("Отойди!", 2, VoiceTone.Alarm);
            yield return null;
            Assert.AreEqual("MilaAlarm", track.LastCue);
            Feedback.Say("Посмотрю, что осталось.");
            Assert.AreEqual("Отойди!", Feedback.Line);
            Mila.TryDamage(6, .2f, 0, 0);
            yield return null;
            Assert.AreEqual("MilaPain", track.LastCue);
            int afterHit = track.Count;
            Feedback.Say("Эй!", 2, VoiceTone.Call);
            yield return new WaitForSeconds(.26f);
            Assert.AreEqual(afterHit, track.Count);
            yield return new WaitForSeconds(.31f);
            Feedback.Say("Эй, ты где?", 2, VoiceTone.Call);
            yield return null;
            Assert.AreEqual("MilaCall", track.LastCue);
            yield return new WaitForSeconds(.25f);
            Assert.AreEqual(afterHit + 1, track.Count);
        }

        [UnityTest]
        public IEnumerator LetTheGaspFinishBeforeCallingForHelp()
        {
            var track = Scope.Resolve<Soundstage>().Speech;
            Assert.IsTrue(Mila.TryDamage(160, 0, 0, 0));
            yield return null;
            Assert.AreEqual("MilaPain", track.LastCue);
            yield return new WaitForSeconds(.71f);
            Assert.AreEqual("MilaCall", track.LastCue);
            Assert.IsTrue(Session.Mila.Body.IsDown);
        }
    }
}

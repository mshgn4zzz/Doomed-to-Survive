using System.Collections;
using Landing.Behaviour;
using Landing.Presentation;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VContainer;

namespace Landing.PlayTests
{
    public class CompassTests : LiveRun
    {
        [UnityTest]
        public IEnumerator TurnTheStripPastNorthAndClampACompanionBehindThePlayer()
        {
            CompassView compass = Scope.Resolve<FieldView>().Compass;
            Orders.Direct(Order.Hold);
            Mila.Actor.Warp(new Vector3(0, .05f, -5.82f));
            Orders.Direct(Order.Hold);
            LookAt(Sight.Eye.position + Quaternion.Euler(0, -6.2f, 0) * Vector3.forward);
            yield return null;
            Assert.That(compass.PartnerOffset, Is.InRange(20, 33));
            Frame.Capture("compass-cross");
            LookAt(Sight.Eye.position + Quaternion.Euler(0, 7.3f, 0) * Vector3.forward);
            yield return null;
            Assert.That(compass.PartnerOffset, Is.InRange(-37, -23));
            LookAt(Sight.Eye.position + Quaternion.Euler(0, -147.1f, 0) * Vector3.forward);
            yield return null;
            Assert.That(compass.PartnerOffset, Is.EqualTo(BearingStrip.Limit * BearingStrip.Unit).Within(.1f));
            Frame.Capture("compass-edge");
        }

        [UnityTest]
        public IEnumerator SeparateAnAllyAndEnemiesOnTheSameBearingAndIndicateAnotherStorey()
        {
            PrepareArena();
            CompassView compass = Scope.Resolve<FieldView>().Compass;
            Motor.Warp(new Vector3(-7.1f, .05f, -17.51f));
            Mila.Actor.Warp(new Vector3(-7.08f, 3.11f, -20.1f));
            Orders.Direct(Order.Hold);
            yield return null;
            LookAt(Motor.Position + Vector3.up * 1.65f + Vector3.back * 3);
            yield return null;
            yield return null;
            Assert.That(compass.PartnerOffset, Is.InRange(-5, 5));
            var strip = Object.FindAnyObjectByType<BearingStrip>();
            Transform marker = strip.transform.Find("Mila");
            Assert.IsNotNull(marker);
            Assert.IsTrue(HasText(marker, "↑"));
            Frame.Capture("compass-up");
            Motor.Warp(new Vector3(-7.08f, 3.11f, -20.1f));
            Mila.Actor.Warp(new Vector3(-7.1f, .05f, -17.51f));
            Orders.Direct(Order.Hold);
            yield return null;
            LookAt(Motor.Position + Vector3.up * 1.65f + Vector3.forward * 3);
            yield return null;
            yield return null;
            Assert.IsTrue(HasText(marker, "↓"));
            Frame.Capture("compass-down");
            Threat porter = Enemies.Spawn(Breed.Porter);
            porter.Actor.Warp(new Vector3(-7.09f, 3.11f, -17.51f));
            yield return null;
            Assert.AreEqual(1, compass.Contacts);
            Assert.That(compass.PartnerOffset, Is.InRange(-6, 6));
            Transform contact = strip.transform.Find("Contact");
            Assert.IsNotNull(contact);
            Assert.Greater(contact.localPosition.y - marker.localPosition.y, 26);
            Frame.Capture("compass-floor");
        }

        [UnityTest]
        public IEnumerator ShowOnlyLiveContactsAndCombineSimilarBearings()
        {
            PrepareArena();
            CompassView compass = Scope.Resolve<FieldView>().Compass;
            Assert.Zero(compass.Contacts);
            Threat porter = Enemies.Spawn(Breed.Porter);
            Threat voice = Enemies.Spawn(Breed.Announcer);
            porter.Actor.Warp(new Vector3(-2.2f, .05f, -4.27f));
            voice.Actor.Warp(new Vector3(1.59f, .05f, -3.49f));
            yield return null;
            Assert.AreEqual(2, compass.Contacts);
            Assert.AreEqual(2, compass.Groups);
            Canvas.ForceUpdateCanvases();
            var ribbon = Object.FindAnyObjectByType<BearingStrip>();
            var mark = Object.FindAnyObjectByType<BearingGem>();
            Assert.Greater(ribbon.canvasRenderer.GetMesh().vertexCount, 200);
            Assert.Greater(mark.canvasRenderer.GetMesh().vertexCount, 8);
            Frame.Capture("compass");
            LookAt(Sight.Eye.position - Vector3.forward + Vector3.right * .809f);
            yield return null;
            Assert.AreEqual(1, compass.Groups);
            Assert.AreEqual(2, compass.Contacts);
            Frame.Capture("compass-stack");
            Enemies.Clear();
            yield return null;
            Assert.Zero(compass.Contacts);
            Assert.Zero(compass.Groups);
        }

        private bool HasText(Transform from, string glyph)
        {
            foreach (Text label in from.GetComponentsInChildren<Text>())
            {
                if (label.text == glyph)
                {
                    return true;
                }
            }

            return false;
        }
    }
}

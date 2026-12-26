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

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator HideDistantThreatsBehindWallsAndChangeTheProximityRangeWhilePlaying()
        {
            PrepareArena();
            CompassView compass = Scope.Resolve<FieldView>().Compass;
            var scope = Object.FindAnyObjectByType<Landing.Entry.RangeScope>();
            using var inspector = new UnityEditor.SerializedObject(scope);
            UnityEditor.SerializedProperty range = inspector.FindProperty("_fieldOptions._obscuredEnemyRange");
            Assert.IsNotNull(range);
            range.floatValue = 8;
            inspector.ApplyModifiedPropertiesWithoutUndo();
            Threat porter = Enemies.Spawn(Breed.Porter);
            porter.Actor.Warp(new Vector3(0, .05f, 4.93f));
            yield return null;
            Assert.IsTrue(porter.IsSeen);
            Assert.AreEqual(1, compass.Contacts);
            porter.Actor.Warp(new Vector3(-6.92f, 3.12f, -17.37f));
            yield return null;
            yield return null;
            Assert.IsFalse(porter.IsSeen);
            Assert.Zero(compass.Contacts);
            Motor.Warp(new Vector3(-5.45f, .05f, -17.54f));
            yield return null;
            yield return null;
            Assert.IsFalse(porter.IsSeen);
            Assert.AreEqual(1, compass.Contacts);
            range.floatValue = 0;
            inspector.ApplyModifiedPropertiesWithoutUndo();
            yield return null;
            Assert.Zero(compass.Contacts);
            range.floatValue = 4;
            inspector.ApplyModifiedPropertiesWithoutUndo();
            yield return null;
            Assert.AreEqual(1, compass.Contacts);
            range.floatValue = 0;
            inspector.ApplyModifiedPropertiesWithoutUndo();
            Motor.Warp(new Vector3(-7.21f, 3.12f, -19.37f));
            yield return null;
            yield return null;
            Assert.IsTrue(porter.IsSeen);
            Assert.AreEqual(1, compass.Contacts);
        }
#endif

        [UnityTest]
        public IEnumerator KeepTheNearestBearingAndAllWarningsWhenThreeDirectionsOverlap()
        {
            yield return null;
            FieldView view = Scope.Resolve<FieldView>();
            CompassView compass = view.Compass;
            var strip = Object.FindAnyObjectByType<BearingStrip>();
            Transform enemy = strip.transform.Find("Contact");
            Transform mila = strip.transform.Find("Mila");
            Transform order = strip.transform.Find("Order");
            var log = strip.transform.parent.Find("Log") as RectTransform;
            Vector3 left = Quaternion.Euler(0, -6.1f, 0) * Vector3.forward * 10;
            Vector3 right = Quaternion.Euler(0, 6.1f, 0) * Vector3.forward * 8;
            Vector3 front = Vector3.forward * 2 + Vector3.up * 3.07f;
            Vector3[] nearby = { left, right, front };

            for (int i = 0; i < nearby.Length; i++)
            {
                compass.Point(0, Vector3.forward, true, Vector3.forward, false, Vector3.zero);

                for (int j = 0; j < nearby.Length; j++)
                {
                    int index = (i + j) % nearby.Length;
                    compass.PlaceThreat(nearby[index], index == 0);
                }

                compass.ShowBearings();
                view.Notify("Мила идёт к отметке", "", "", false);
                Canvas.ForceUpdateCanvases();
                Assert.AreEqual(3, compass.Contacts);
                Assert.AreEqual(1, compass.Groups);
                Assert.That(enemy.localPosition.x, Is.EqualTo(0).Within(.1f));
                Assert.IsTrue(HasText(enemy, "3"));
                Assert.IsTrue(HasText(enemy, "↑"));
                Assert.Greater(enemy.GetComponent<BearingGem>().canvasRenderer.GetMesh().vertexCount, 12);
                Assert.Greater(enemy.localPosition.y - mila.localPosition.y, 26);
                Assert.Greater(mila.localPosition.y - order.localPosition.y, 26);
                Assert.Greater(order.position.y, log.TransformPoint(0, log.rect.yMax + 10, 0).y);
            }

            Frame.Capture("compass-column");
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

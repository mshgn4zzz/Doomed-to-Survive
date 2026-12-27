using System.Collections;
using Landing.Behaviour;
using Landing.Presentation;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public class ChartTests : LiveRun
    {
        [UnityTest]
        public IEnumerator FoldABlankSurveyIntoViewThenResumeWalkingWithoutPausing()
        {
            PrepareArena();
            var chart = Scope.Resolve<ChartPresenter>();
            Assert.IsFalse(chart.IsVisible);
            yield return Tap(Key.M);
            Assert.IsTrue(chart.IsVisible);
            yield return new WaitForSeconds(.223f);
            Frame.Capture("folded-map");
            yield return new WaitForSeconds(.189f);
            Frame.Capture("unfolding-map");
            yield return AwaitCondition(() => chart.Fraction == 1, 1, "The map never opened");
            Assert.IsFalse(Scope.Resolve<FieldPresenter>().IsVisible);
            Assert.AreEqual(BookPage.Closed, Book.Current);
            Assert.AreEqual(1, Time.timeScale);
            Frame.Capture("map-first");
            Frame.Capture("map-tall", 1280, 1024);
            Frame.Capture("map-wide", 1920, 810);
            Vector3 start = Motor.Position;
            Devices.Keys(Key.W);
            yield return new WaitForSeconds(.62f);
            Devices.Keys();
            yield return null;
            Assert.That(Motor.Position.z - start.z, Is.InRange(.4f, 1.4f));
            yield return Tap(Key.Escape);
            yield return AwaitCondition(() => chart.IsVisible == false, 1, "The map never closed");
            Assert.AreEqual(BookPage.Closed, Book.Current);
            yield return null;
            Assert.IsTrue(Scope.Resolve<FieldPresenter>().IsVisible);
        }

        [UnityTest]
        public IEnumerator KeepTheRecentRouteLegibleAfterCrossingAnOlderLoop()
        {
            PrepareArena();
            var chart = Scope.Resolve<ChartPresenter>();
            yield return OpenMap(chart);
            int east = chart.Sheet.East;
            int north = chart.Sheet.North;

            for (int lap = 0; lap < 8; lap++)
            {
                int radius = 13 + lap;
                float angle = 0;

                for (int step = 0; step < 81; step++)
                {
                    float x = radius * Mathf.Cos(angle);
                    float y = radius * Mathf.Sin(angle);
                    chart.Sheet.Arrive(east + Mathf.RoundToInt(x), north + Mathf.RoundToInt(y), step > 0);
                    angle += Mathf.PI / 40;
                }
            }

            chart.Sheet.Arrive(east + 8, north, true);
            chart.Sheet.Arrive(east, north, true);
            yield return new WaitForSeconds(.45f);
            Frame.Capture("map-circles");
            Assert.AreEqual(east, chart.Sheet.East);
            Assert.AreEqual(north, chart.Sheet.North);
        }

        [UnityTest]
        public IEnumerator DragAndZoomEverySheetWithoutFiringOrChangingWeapons()
        {
            PrepareArena();
            var chart = Scope.Resolve<ChartPresenter>();
            yield return MapTheHouse();
            yield return OpenMap(chart);
            Assert.AreEqual(1, chart.Sheet.Level);
            Assert.GreaterOrEqual(chart.Sheet.Notes.Count, 3);
            Frame.Capture("map-visit");
            yield return Tap(Key.Q);
            Assert.AreEqual(0, chart.Sheet.Level);
            Frame.Capture("map-ground");
            yield return Tap(Key.E);
            Assert.AreEqual(1, chart.Sheet.Level);
            float zoom = chart.Scale;
            Vector2 centre = chart.Centre;
            float heading = Sight.Yaw;
            var held = Session.Arms.Current;
            Devices.Scroll(120);
            yield return new WaitForSeconds(.272f);
            Assert.Greater(chart.Scale, zoom + 1);
            Devices.Aim(true, false, 144, -62);
            yield return new WaitForSeconds(.316f);
            Assert.Greater((chart.Centre - centre).magnitude, .63f);
            Assert.AreEqual(heading, Sight.Yaw);
            Assert.AreEqual(0, Feedback.ShotCount);
            Assert.AreSame(held, Session.Arms.Current);
            Frame.Capture("map-close");
            Devices.Aim(false, false);
            yield return Tap(Key.Space);
            yield return new WaitForSeconds(.542f);
            Assert.AreEqual(zoom, chart.Scale, .13f);
            Assert.That((chart.Centre - centre).magnitude, Is.LessThan(.05f));
            yield return Tap(Key.M);
            yield return AwaitCondition(() => chart.IsVisible == false, 1, "Fold did not complete");
        }

        [UnityTest]
        public IEnumerator InterruptReadingOnDamageAndAvoidClicksThroughAnotherMenu()
        {
            PrepareArena();
            var chart = Scope.Resolve<ChartPresenter>();
            yield return OpenMap(chart);
            Session.Player.Body.Hurt(7);
            yield return null;
            Assert.IsFalse(chart.IsVisible);
            yield return OpenMap(chart);
            yield return Tap(Key.Tab);
            Assert.IsFalse(chart.IsVisible);
            Assert.AreEqual(BookPage.Supplies, Book.Current);
            yield return Tap(Key.M);
            Assert.IsFalse(chart.IsVisible);
            Assert.AreEqual(BookPage.Supplies, Book.Current);
            yield return Tap(Key.Escape);
            Assert.AreEqual(BookPage.Closed, Book.Current);
            Assert.AreEqual(0, Feedback.ShotCount);
        }

        [UnityTest]
        public IEnumerator FinishUsingSomethingBeforeOpeningTheMapAndNeverFireOnRelease()
        {
            PrepareArena();
            var chart = Scope.Resolve<ChartPresenter>();
            yield return Tap(Key.T);
            Assert.IsTrue(Session.PlayerUse.IsActive);
            yield return Tap(Key.M);
            Assert.IsFalse(chart.IsVisible);
            Assert.IsTrue(Session.PlayerUse.IsActive);
            yield return AwaitCondition(() => Session.PlayerUse.IsActive == false, 2, "Item did not finish");
            yield return Tap(Key.Digit2);
            yield return WaitUntilReady();
            yield return OpenMap(chart);
            Devices.Aim(true, false, 38, 0);
            yield return Tap(Key.M);
            yield return new WaitForSeconds(.796f);
            Assert.IsFalse(chart.IsVisible);
            Assert.Zero(Feedback.ShotCount);
            Devices.Aim(false, false);
            yield return null;
            Devices.Aim(true, false);
            yield return null;
            Assert.Greater(Feedback.ShotCount, 0);
        }

        [UnityTest]
        public IEnumerator CompareTheDrawnDoorwayToRealityAndCorrectItOnReturn()
        {
            PrepareArena();
            var chart = Scope.Resolve<ChartPresenter>();
            var hall = Scope.Resolve<ShiftingHall>();

            Motor.Warp(new Vector3(-1.85f, .06f, -9.56f));
            yield return new WaitForSeconds(.17f);
            LookAt(new Vector3(-2.64f, 1.213f, -.02f));
            Devices.Keys(Key.W);
            yield return AwaitCondition(() => Motor.Position.z > .7f, 3.9f, "Did not pass through the yard");
            Devices.Keys(Key.S);
            yield return AwaitCondition(() => Motor.Position.z < -9.25f, 4.2f, "Did not return to the lift");
            Devices.Keys();
            yield return new WaitForSeconds(.58f);
            yield return OpenMap(chart);
            int before = chart.Sheet.Revision;
            Frame.Capture("map-before");
            hall.Rearrange(1);
            yield return new WaitForSeconds(2.06f);
            Assert.IsTrue(chart.IsVisible);
            Assert.Greater(hall.Standing, 0);
            Assert.AreEqual(before, chart.Sheet.Revision);
            Frame.Capture("map-stale");
            yield return Tap(Key.M);
            yield return new WaitForSeconds(.49f);
            Devices.Keys(Key.W);
            yield return AwaitCondition(() => Motor.Position.z > -2.6f, 2.8f, "Did not approach the new wall");
            Devices.Keys();
            yield return new WaitForSeconds(.22f);
            Frame.Capture("map-reality");
            yield return OpenMap(chart);
            Assert.Greater(chart.Sheet.Revision, before);
            Frame.Capture("map-amended");
        }

        [UnityTest]
        public IEnumerator MoveThePaperAndBothGlovesTogetherThenReturnTheGunOnDamage()
        {
            PrepareArena();
            var hands = Scope.Resolve<PaperHands>();
            var grip = Scope.Resolve<ChartGrip>();
            var chart = Scope.Resolve<ChartPresenter>();
            Camera camera = hands.Camera;
            Assert.AreEqual(1 << FieldRig.ModelLayer, camera.cullingMask);
            yield return Tap(Key.M);
            yield return new WaitForSeconds(.23f);
            Assert.AreEqual(1 << FieldRig.ChartLayer, camera.cullingMask);
            Transform holder = camera.transform.Find("Carried floor plan");
            Assert.IsTrue(holder.gameObject.activeInHierarchy);
            Transform first = holder.GetChild(0);
            Transform second = holder.GetChild(1);
            Assert.Less(first.localPosition.x, 0);
            Assert.Greater(second.localPosition.x, 0);
            Assert.IsNotNull(first.Find("PaperThumb").GetComponent<MeshFilter>().sharedMesh);
            Assert.IsNotNull(second.Find("PaperThumb").GetComponent<MeshFilter>().sharedMesh);
            float distance = Vector3.Distance(first.position, second.position);
            float width = grip.Surface.bounds.size.x;
            Assert.Greater(width, 0);
            yield return new WaitForSeconds(.215f);
            Frame.Capture("paper-edge-grips");
            yield return AwaitCondition(() => chart.Fraction == 1, 1, "The sheet never unfolded");
            Assert.Greater(grip.Surface.bounds.size.x, width * 1.8f);
            Assert.Greater(Vector3.Distance(first.position, second.position), distance * 1.8f);
            Assert.AreEqual(0, camera.cullingMask & Sight.Eye.GetComponent<Camera>().cullingMask);
            Session.Player.Body.Hurt(8);
            yield return null;
            yield return null;
            Assert.IsFalse(chart.IsVisible);
            Assert.IsFalse(holder.gameObject.activeInHierarchy);
            Assert.AreEqual(1 << FieldRig.ModelLayer, camera.cullingMask);
            Assert.IsTrue(camera.transform.Find("Grip").gameObject.activeInHierarchy);
        }

        private IEnumerator OpenMap(ChartPresenter chart)
        {
            yield return Tap(Key.M);
            yield return AwaitCondition(() => chart.Fraction == 1, 1.28f, "Did not unfold the sheet");
        }

        private IEnumerator MapTheHouse()
        {
            Orders.Direct(Order.Hold);
            Vector3[] places =
            {
                new Vector3(-11.45f, .06f, -14.64f), new Vector3(-10.31f, .06f, -17.5f),
                new Vector3(-10.31f, .88f, -20.71f), new Vector3(-11.4f, 1.57f, -23.31f),
                new Vector3(-12.55f, 2.43f, -20.81f), new Vector3(-12.55f, 3.13f, -17.5f),
                new Vector3(-9.65f, 3.13f, -17.5f), new Vector3(-7.09f, 3.13f, -17.5f),
                new Vector3(-7.01f, 3.13f, -19.41f), new Vector3(-6.88f, 3.13f, -21.32f),
                new Vector3(-6.83f, 3.13f, -22.94f), new Vector3(-3.43f, 3.13f, -22.91f),
                new Vector3(-3.5f, 3.13f, -19.91f), new Vector3(-3.51f, 3.13f, -17.54f),
                new Vector3(.35f, 3.13f, -17.54f)
            };

            foreach (Vector3 spot in places)
            {
                Motor.Warp(spot);
                yield return null;
                yield return null;
            }
        }
    }
}

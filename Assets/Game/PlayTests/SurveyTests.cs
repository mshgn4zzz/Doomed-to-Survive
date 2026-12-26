using System.Collections;
using Landing.Application;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public class SurveyTests : LiveRun
    {
        [UnityTest]
        public IEnumerator LearnOnlyThroughWalkingAndKeepOldPassagesAfterRebuilding()
        {
            PrepareArena();
            var chart = Scope.Resolve<ChartBook>();
            var hall = Scope.Resolve<ShiftingHall>();
            ChartPage page = chart.Current;
            Assert.AreEqual(1, chart.PageCount);
            Assert.AreEqual(SurveyTile.Blank, Read(page, -2.66f, -.18f));
            Motor.Warp(new Vector3(-2.66f, .05f, -.18f));
            yield return null;
            yield return null;
            Assert.AreNotEqual(SurveyTile.Blank, Read(page, -2.66f, -.18f) & SurveyTile.Track);
            Motor.Warp(new Vector3(0, .04f, -9.48f));
            yield return null;
            yield return null;
            int previous = page.Revision;
            hall.Rearrange(1);
            yield return new WaitForSeconds(2.1f);
            Assert.Greater(hall.Standing, 0);
            var point = new Vector3(-2.66f, 1, -.18f);
            Assert.IsTrue(Physics.CheckSphere(point, .061f, FieldRig.BuildingMask));
            Assert.AreEqual(previous, page.Revision);
            Assert.AreNotEqual(SurveyTile.Wall, Read(page, -2.66f, -.18f));
            Motor.Warp(new Vector3(-2.66f, .05f, -2.45f));
            yield return null;
            yield return null;
            Assert.AreEqual(SurveyTile.Wall, Read(page, -2.66f, -.18f));
            hall.Clear();
            yield return null;
            Assert.AreEqual(SurveyTile.Wall, Read(page, -2.66f, -.18f));
            Motor.Warp(new Vector3(-2.66f, .05f, -1.02f));
            yield return null;
            yield return null;
            Assert.AreEqual(SurveyTile.Floor, Read(page, -2.66f, -.18f));
        }

        [UnityTest]
        public IEnumerator RespectOpaqueWallsInTheFlatAndSeparateTheCorridorBelow()
        {
            PrepareArena();
            var chart = Scope.Resolve<ChartBook>();
            Motor.Warp(new Vector3(-7.12f, .05f, -17.51f));
            yield return null;
            yield return null;
            ChartPage lower = chart.Current;
            Assert.AreEqual(SurveyTile.Blank, Read(lower, -7, -21.51f));
            Assert.AreEqual(1, chart.PageCount);
            Motor.Warp(new Vector3(-7.088f, 3.11f, -17.576f));
            yield return null;
            yield return null;
            Assert.AreEqual(2, chart.PageCount);
            Assert.AreEqual(1, chart.Current.Level);
            Assert.AreNotEqual(SurveyTile.Blank, Read(chart.Current, -7.02f, -20.71f));
            Assert.AreEqual(SurveyTile.Blank, Read(chart.Current, -3.64f, -21.36f));
            Assert.AreEqual(SurveyTile.Blank, Read(lower, -7.02f, -20.71f));
            Assert.AreSame(lower, chart.FindNext(chart.Current, -1));
        }

        private SurveyTile Read(ChartPage page, float x, float z)
        {
            int east = Mathf.FloorToInt(x * ChartPage.CellsPerMetre);
            int north = Mathf.FloorToInt(z * ChartPage.CellsPerMetre);
            return page.Read(east, north);
        }
    }
}

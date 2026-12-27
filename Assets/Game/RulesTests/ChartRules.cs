using Landing.Application;
using NUnit.Framework;

namespace Landing.RulesTests
{
    public class ChartRules
    {
        [Test]
        public void KeepIndependentNotesOnDifferentStoreys()
        {
            var book = new ChartBook();
            ChartPage ground = book.Visit(0);
            ground.Observe(7, -44, SurveyTile.Wall);
            ChartPage upper = book.Visit(1);
            Assert.AreEqual(SurveyTile.Blank, upper.Read(7, -44));
            upper.Observe(7, -44, SurveyTile.Floor);
            Assert.AreSame(ground, book.FindNext(upper, -1));
            Assert.AreSame(upper, book.FindNext(ground, 1));
            Assert.AreSame(upper, book.FindNext(upper, 1));
            Assert.AreSame(ground, book.Visit(0));
            Assert.AreEqual(SurveyTile.Wall, ground.Read(7, -44));
            Assert.AreEqual(2, book.PageCount);
        }

        [Test]
        public void RequireAnObservationBeforeLabellingAPoint()
        {
            var page = new ChartPage(0);
            var place = new PaperNote(-3, 5, "Lift");
            page.Describe(place);
            Assert.IsEmpty(page.Notes);
            page.Observe(-3, 5, SurveyTile.Wall);
            page.Describe(place);
            page.Describe(place);
            Assert.AreEqual(1, page.Notes.Count);
        }

        [Test]
        public void KeepTracksUntilAConflictingObservation()
        {
            var page = new ChartPage(0);
            page.Arrive(1, -3, false);
            page.Arrive(8, -3, true);
            page.Observe(4, -3, SurveyTile.Floor);
            Assert.AreEqual(SurveyTile.Floor | SurveyTile.Track, page.Read(4, -3));
            page.Observe(4, -3, SurveyTile.Wall);
            Assert.AreEqual(SurveyTile.Wall, page.Read(4, -3));
            Assert.AreEqual(SurveyTile.Floor | SurveyTile.Track, page.Read(5, -3));
            page.Arrive(123, -3, true);
            Assert.AreEqual(SurveyTile.Blank, page.Read(30, -3));
        }

        [Test]
        public void KeepOnlyTheLinesActuallyWalkedAndDoNotThickenAnOldLoop()
        {
            var page = new ChartPage(0);
            var view = new SurveyTile[64];
            var strokes = new byte[64];
            page.Arrive(-1, -1, false);
            page.Arrive(0, 0, true);
            page.Arrive(0, -1, true);
            page.Arrive(-1, 0, true);
            page.Arrive(-1, -1, true);
            page.CopyWindow(view, 8, -1, -1, strokes);
            Assert.AreEqual(0xee, strokes[0]);
            Assert.AreEqual(0x22, strokes[1]);
            Assert.AreEqual(0, strokes[8]);
            Assert.AreEqual(0, strokes[9]);

            for (int i = 0; i < 114; i++)
            {
                page.Arrive(-1, 0, true);
                page.Arrive(-1, -1, true);
            }

            page.CopyWindow(view, 8, -1, -1, strokes);
            Assert.AreEqual(0x2e, strokes[0]);
            Assert.AreEqual(0x02, strokes[1]);
            page.Observe(0, 0, SurveyTile.Wall);
            page.CopyWindow(view, 8, -1, -1, strokes);
            Assert.AreEqual(0x2a, strokes[0]);
            Assert.AreEqual(0, strokes[1]);
            page.Observe(0, -1, SurveyTile.Obstacle);
            page.CopyWindow(view, 8, -1, -1, strokes);
            Assert.AreEqual(0x22, strokes[0]);
        }

        [Test]
        public void DoNotJoinPenStrokesAcrossLiftsOrEmptySpace()
        {
            var page = new ChartPage(0);
            var view = new SurveyTile[96 * 96];
            var lines = new byte[view.Length];
            page.Arrive(-2, -2, true);
            page.Arrive(3, -2, false);
            page.Arrive(67, 25, true);
            page.CopyWindow(view, 96, -9, -9, lines);
            CollectionAssert.AreEqual(new byte[view.Length], lines);
            page.Arrive(68, 25, true);
            page.CopyWindow(view, 96, -9, -9, lines);
            Assert.AreEqual(0x11, lines[76 + 34 * 96]);
            page.CopyWindow(view, 96, 9313, 73, lines);
            CollectionAssert.AreEqual(new byte[view.Length], lines);
            Assert.Throws<System.ArgumentException>(() => page.CopyWindow(view, 96, 0, 0, new byte[4]));
        }

        [Test]
        public void CopyAPartialWindowAcrossAllQuadrantsWithoutAliasingUnseenTiles()
        {
            var page = new ChartPage(0);
            const int Side = 181;
            var window = new SurveyTile[Side * Side];

            for (int north = -100; north < 100; north += 13)
            {
                for (int east = -110; east < 103; east += 15)
                {
                    page.Observe(east, north, SurveyTile.Stairs);
                }
            }

            page.CopyWindow(window, Side, -84, -92);
            int errors = 0;

            for (int i = 0; i < window.Length; i++)
            {
                SurveyTile source = page.Read(i % Side - 84, i / Side - 92);

                if (source != window[i])
                {
                    errors++;
                }
            }

            Assert.Zero(errors);
            page.CopyWindow(window, Side, 100000, -300000);
            CollectionAssert.AreEqual(new SurveyTile[Side * Side], window);
        }
    }
}

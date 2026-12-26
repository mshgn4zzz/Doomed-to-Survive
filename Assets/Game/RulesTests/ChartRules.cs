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

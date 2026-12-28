using Landing.Application;
using Landing.Behaviour;
using Landing.Combat;
using Landing.Survival;
using NUnit.Framework;

namespace Landing.RulesTests
{
    public class DialogueRules
    {
        private Expedition _pair;
        private Conversation _lines;

        [SetUp]
        public void MeetOnTheLanding()
        {
            _pair = new Expedition(new Workshop(), new Loadout());
            _lines = new Conversation(_pair);
        }

        [Test]
        public void RememberAnInsultUntilThePlayerRepairsIt()
        {
            _lines.Begin();
            Assert.AreEqual(Topic.Memory, _lines.Choose(1));
            _lines.Choose(1);
            Assert.AreEqual(Mood.Offended, _lines.Expression);
            _lines.End();
            _lines.Begin();
            Assert.AreEqual(Mood.Offended, _lines.Expression);
            Assert.AreEqual(Topic.Apologize, _lines.Choose(0));
            Assert.AreEqual(Mood.Relieved, _lines.Expression);
            _lines.End();
            _lines.Begin();
            Assert.AreNotEqual(Mood.Offended, _lines.Expression);
        }

        [Test]
        public void PrioritiseWoundsOverFoodAndNeverOfferAnEmptyBag()
        {
            _pair.Mila.Body.Hurt(47, 0, 0, 2);
            _pair.Player.Body.Hurt(31);
            _lines.Begin();
            _lines.Choose(0);
            Assert.AreEqual(Topic.TendMila, _lines.GetReply(0).Topic);
            Assert.AreEqual(Topic.TendPlayer, _lines.GetReply(1).Topic);
            Assert.AreEqual(Topic.Resume, _lines.GetReply(2).Topic);
            Assert.AreEqual(3, _lines.Count);
            _lines.End();
            _pair.Player.Pack.TryRemove(Item.Bandage, _pair.Player.Pack.Count(Item.Bandage));
            _pair.Player.Pack.TryRemove(Item.Water, _pair.Player.Pack.Count(Item.Water));
            _pair.Player.Pack.TryRemove(Item.Stew, _pair.Player.Pack.Count(Item.Stew));
            _lines.Begin();
            _lines.Choose(0);
            Assert.AreEqual(Topic.TendPlayer, _lines.GetReply(0).Topic);
        }

        [Test]
        public void DiscussAllMemoriesWithoutAnEmptyPageOrMoreThanThreeChoices()
        {
            foreach (SharedMoment moment in System.Enum.GetValues(typeof(SharedMoment)))
            {
                _pair.History.Advance(28);
                _pair.History.Remember(moment);
                _lines.Begin();
                CheckPage();
                _lines.Choose(1);
                CheckPage();
                Assert.AreEqual(_lines.Answer(1, null, true), _lines.Line);
                _lines.Choose(0);
                CheckPage();
                _lines.Choose(1);
                CheckPage();
                _lines.Choose(2);
                CheckPage();
                _lines.End();
                Assert.AreEqual(0, _lines.Count);
            }
        }

        [Test]
        public void SuspendConversationWhileAnyoneNeedsRescue()
        {
            _pair.Mila.Body.Hurt(123);
            _lines.Begin();
            Assert.IsFalse(_lines.IsActive);
            _pair.TryRescue(_pair.Mila);
            _lines.Begin();
            Assert.IsTrue(_lines.IsActive);
            _lines.End();
            _pair.Player.Body.Hurt(123);
            _lines.Begin();
            Assert.IsFalse(_lines.IsActive);
        }

        [Test]
        public void OfferTheOppositeOfTheCurrentOrder()
        {
            _pair.Command(Order.Follow);
            _pair.ChangeFireOrder();
            _lines.Begin();
            _lines.Choose(2);
            Assert.AreEqual(Topic.Stay, _lines.GetReply(0).Topic);
            Assert.AreEqual(Topic.Search, _lines.GetReply(1).Topic);
            StringAssert.Contains("стреляй", _lines.GetReply(2).Text);
            Assert.AreEqual(Topic.Stay, _lines.Choose(0));
            Assert.IsFalse(_lines.IsActive);
        }

        private void CheckPage()
        {
            Assert.IsTrue(_lines.IsActive);
            Assert.That(_lines.Count, Is.InRange(1, 3));
            Assert.IsNotEmpty(_lines.Line);
            Assert.LessOrEqual(_lines.Line.Length, 108);

            for (int i = 0; i < _lines.Count; i++)
            {
                Assert.IsNotEmpty(_lines.GetReply(i).Text);
                Assert.LessOrEqual(_lines.GetReply(i).Text.Length, 59);
            }
        }
    }
}

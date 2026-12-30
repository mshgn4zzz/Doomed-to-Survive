using Landing.Application;
using Landing.Combat;
using Landing.Survival;
using NUnit.Framework;

namespace Landing.RulesTests
{
    public class WatchRules
    {
        private Expedition _pair;

        [SetUp]
        public void Prepare()
        {
            _pair = new Expedition(new Workshop(), new Loadout());
            _pair.Mila.Body.SpendNeeds(0, 0, 54);
        }

        [Test]
        public void OfferAWatchAndGiveTheSleepingBagOnlyAfterCheckingTheLanding()
        {
            _pair.Player.Pack.Add(Item.Bedroll, 1);
            var lines = new Conversation(_pair);
            lines.Begin();
            Assert.AreEqual(Topic.Needs, lines.Choose(0));
            StringAssert.Contains("посторожить", lines.Line);
            StringAssert.Contains("мой спальник", lines.GetReply(0).Text);
            Assert.AreEqual(Topic.Watch, lines.Choose(0));
            Assert.AreEqual(TransferResult.TooFar, _pair.StandWatch(false, true));
            Assert.AreEqual(TransferResult.Unsafe, _pair.StandWatch(true, false));
            Assert.AreEqual(1, _pair.Player.Pack.Count(Item.Bedroll));
            Assert.AreEqual(0, _pair.Mila.Pack.Count(Item.Bedroll));
            Assert.AreEqual(TransferResult.Done, _pair.StandWatch(true, true));
            Assert.IsTrue(_pair.Gift.IsForCamp);
            Assert.AreEqual(UseStep.None, _pair.AdvanceHandover(.41f, true, true));
            Assert.AreEqual(1, _pair.Player.Pack.Count(Item.Bedroll));
            Assert.AreEqual(0, _pair.Mila.Pack.Count(Item.Bedroll));
            Assert.AreEqual(UseStep.Applied, _pair.AdvanceHandover(.37f, true, true));
            Assert.IsFalse(_pair.MilaUse.IsActive);
            Assert.AreEqual(UseStep.None, _pair.AdvanceHandover(2.5f, true, true));
            Assert.IsTrue(_pair.MilaUse.IsActive);
            Assert.AreEqual(0, _pair.Player.Pack.Count(Item.Bedroll));
            Assert.AreEqual(1, _pair.Mila.Pack.Count(Item.Bedroll));
            Assert.AreEqual(TransferResult.Busy, _pair.Exchange(Item.Bedroll, true, true));
            Assert.AreEqual(UseStep.None, _pair.AdvanceUse(true, 3.75f, true, true));
            Assert.AreEqual(UseStep.Interrupted, _pair.AdvanceUse(true, 2, true, false));
            Assert.AreEqual(1, _pair.Mila.Pack.Count(Item.Bedroll));
            Assert.Less(_pair.Mila.Body.Rest, 33);
            Assert.AreEqual(TransferResult.Done, _pair.StandWatch(true, true));
            Assert.AreEqual(UseStep.Applied, _pair.AdvanceUse(true, 6, true, true));
            Assert.AreEqual(SharedMoment.Watch, _pair.History.Latest);
            Assert.AreEqual(100, _pair.Mila.Body.Rest);
            Assert.AreEqual(1, _pair.Mila.Pack.Count(Item.Bedroll));
        }

        [TestCase(.23f, 0)]
        [TestCase(1.34f, 1)]
        public void AbandonTheWatchOnDangerWithoutLosingTheBedroll(float seconds, int delivered)
        {
            _pair.Player.Pack.Add(Item.Bedroll, 1);
            Assert.AreEqual(TransferResult.Done, _pair.StandWatch(true, true));
            _pair.AdvanceHandover(seconds, true, true);
            Assert.AreEqual(UseStep.Interrupted, _pair.AdvanceHandover(.2f, true, false));
            Assert.AreEqual(UseStep.None, _pair.AdvanceHandover(4, true, true));
            Assert.IsFalse(_pair.MilaUse.IsActive);
            Assert.AreEqual(delivered, _pair.Mila.Pack.Count(Item.Bedroll));
            Assert.AreEqual(1 - delivered, _pair.Player.Pack.Count(Item.Bedroll));
            Assert.AreNotEqual(SharedMoment.Watch, _pair.History.Latest);
        }

        [Test]
        public void NeverRememberACompanionWhoWalkedAwayOrSpendTheirSecondBedroll()
        {
            Assert.AreEqual(TransferResult.Missing, _pair.StandWatch(true, true));
            _pair.Mila.Pack.Add(Item.Bedroll, 1);
            _pair.Player.Pack.Add(Item.Bedroll, 1);
            Assert.AreEqual(TransferResult.Done, _pair.StandWatch(true, true));
            Assert.AreEqual(UseStep.Applied, _pair.AdvanceUse(true, 5, false, true));
            Assert.AreEqual(1, _pair.Player.Pack.Count(Item.Bedroll));
            Assert.AreEqual(1, _pair.Mila.Pack.Count(Item.Bedroll));
            Assert.AreNotEqual(SharedMoment.Watch, _pair.History.Latest);
            Assert.AreEqual(UseStep.Interrupted, _pair.AdvanceUse(true, .258f, false, false));
            Assert.IsFalse(_pair.MilaUse.IsActive);
        }
    }
}

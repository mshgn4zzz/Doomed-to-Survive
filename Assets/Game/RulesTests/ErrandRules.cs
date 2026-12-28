using Landing.Application;
using Landing.Combat;
using Landing.Survival;
using NUnit.Framework;

namespace Landing.RulesTests
{
    public class ErrandRules
    {
        private Expedition _pair;
        private Conversation _lines;

        [SetUp]
        public void Prepare()
        {
            _pair = new Expedition(new Workshop(), new Loadout());
            _lines = new Conversation(_pair);
        }

        [TestCase(WeaponId.Pistol, Item.PistolRounds, 8)]
        [TestCase(WeaponId.Carbine, Item.RifleRounds, 30)]
        [TestCase(WeaponId.Pump, Item.Shells, 5)]
        [TestCase(WeaponId.Knife, Item.PistolRounds, 8)]
        public void RememberTheRequestedCalibreEvenWhenThePlayerChangesWeapons(WeaponId slot, Item item, int amount)
        {
            _pair.Arms.TryEquip(slot);
            _pair.Arms.Advance(1);
            AskForSupplies();
            Assert.AreEqual(item, _lines.Rounds);
            Assert.AreEqual(Topic.BringAmmo, _lines.Choose(2));
            Assert.IsFalse(_lines.IsActive);
            _pair.Arms.TryEquip(WeaponId.Pipe);
            _pair.Arms.Advance(1);
            _pair.Mila.Pack.Add(item, 55);
            int before = _pair.Player.Pack.Count(item);
            int carried = _pair.Mila.Pack.Count(item);
            Assert.AreEqual(TransferResult.Done, _pair.Deliver(_lines.Rounds, 55, true, true));
            Assert.AreEqual(amount, _pair.Gift.Amount);
            Assert.IsTrue(_pair.Gift.IsAmmunition);
            Assert.IsTrue(_pair.Gift.IsDelivery);
            Assert.AreEqual(UseStep.None, _pair.AdvanceHandover(.534f, true, true));
            Assert.AreEqual(before, _pair.Player.Pack.Count(item));
            Assert.AreEqual(UseStep.Applied, _pair.AdvanceHandover(.299f, true, true));
            Assert.AreEqual(before + amount, _pair.Player.Pack.Count(item));
            Assert.AreEqual(carried - amount, _pair.Mila.Pack.Count(item));
            Assert.AreEqual(SharedMoment.Errand, _pair.History.Latest);
        }

        [Test]
        public void AskForBandagesOrTabletsDependingOnTheInjury()
        {
            AskForSupplies();
            _lines.Choose(1);
            Assert.AreEqual(3, _lines.Count);
            Assert.AreEqual(Item.Bandage, _lines.Remedy);
            Assert.AreEqual(Topic.BringWater, _lines.GetReply(0).Topic);
            Assert.AreEqual(Topic.BringFood, _lines.GetReply(1).Topic);
            Assert.AreEqual(Topic.BringMedicine, _lines.Choose(2));
            _pair.Player.Body.Hurt(3, 0, 7, 0);
            AskForSupplies();
            _lines.Choose(1);
            Assert.AreEqual(Item.Tablets, _lines.Remedy);
            StringAssert.Contains("таблетки", _lines.GetReply(2).Text);
        }

        [Test]
        public void RespectTheAmountFoundAndNeverDeliverTheSameParcelTwice()
        {
            var item = Item.RifleRounds;
            _pair.Mila.Pack.Add(item, 10);
            int before = _pair.Player.Pack.Count(item);
            Assert.AreEqual(TransferResult.Done, _pair.Deliver(item, 4, true, true));
            Assert.AreEqual(4, _pair.Gift.Amount);
            Assert.AreEqual(TransferResult.Busy, _pair.Deliver(item, 4, true, true));
            Assert.AreEqual(UseStep.Interrupted, _pair.AdvanceHandover(1, false, true));
            Assert.AreEqual(before, _pair.Player.Pack.Count(item));
            Assert.AreEqual(TransferResult.Done, _pair.Deliver(item, 4, true, true));
            Assert.AreEqual(UseStep.Applied, _pair.AdvanceHandover(1, true, true));
            _pair.AdvanceHandover(1, false, true);
            _pair.AdvanceHandover(1, true, true);
            Assert.AreEqual(before + 4, _pair.Player.Pack.Count(item));
        }

        [Test]
        public void LeaveTheSuppliesInTheBagIfThePlayerTurnsAwayOrTheFightingResumes()
        {
            Assert.AreEqual(TransferResult.NotNeeded, _pair.Deliver(Item.Scrap, 3, true, true));
            Assert.AreEqual(TransferResult.Missing, _pair.Deliver(Item.Bandage, 0, true, true));
            Assert.AreEqual(TransferResult.TooFar, _pair.Deliver(Item.Bandage, 1, false, true));
            Assert.AreEqual(TransferResult.Unsafe, _pair.Deliver(Item.Bandage, 1, true, false));
            Assert.AreEqual(TransferResult.Done, _pair.Deliver(Item.Bandage, 1, true, true));
            int before = _pair.Mila.Pack.Count(Item.Bandage);
            Assert.AreEqual(UseStep.Interrupted, _pair.AdvanceHandover(1, true, false));
            Assert.AreEqual(before, _pair.Mila.Pack.Count(Item.Bandage));
            Assert.AreEqual(SharedMoment.Arrival, _pair.History.Latest);
        }

        private void AskForSupplies()
        {
            _lines.Begin();
            Assert.AreEqual(Topic.Plan, _lines.Choose(2));
            Assert.AreEqual(Topic.Search, _lines.Choose(1));
            Assert.IsTrue(_lines.IsActive);
            Assert.AreEqual(3, _lines.Count);
            Assert.AreEqual(Topic.Scout, _lines.GetReply(0).Topic);
        }
    }
}

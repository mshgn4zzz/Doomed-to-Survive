using Landing.Application;
using Landing.Combat;
using Landing.Survival;
using NUnit.Framework;

namespace Landing.RulesTests
{
    public class FieldCraftRules
    {
        private Expedition _pair;
        private Survivor _mila;
        private FieldCraft _craft;

        [SetUp]
        public void Prepare()
        {
            _pair = new Expedition(new Workshop(), new Loadout());
            _mila = _pair.Mila;
            _craft = _pair.Craft;
        }

        [Test]
        public void UseAReadyBandageBeforeTearingClothAndLeaveThePlayersStuffAlone()
        {
            _mila.Pack.Add(Item.Cloth, 2);
            _mila.Body.Hurt(5, 0, 0, 7);
            Assert.IsFalse(_pair.CanImprovise());
            Empty(Item.Bandage);
            Assert.IsFalse(_pair.TryImprovise(false));
            Assert.IsTrue(_pair.TryImprovise(true));
            Assert.AreEqual(Item.Bandage, _craft.Plan.Result);
            Assert.AreEqual(TransferResult.Busy, _pair.Exchange(Item.Cloth, true, true));
            Assert.AreEqual(TransferResult.Busy, _pair.Assemble(0, true, true));
            Assert.AreEqual(2, _craft.Reserved(Item.Cloth));
            Assert.AreEqual(4, _pair.Player.Pack.Count(Item.Cloth));
            Assert.AreEqual(UseStep.None, _craft.Advance(.93f, true));
            Assert.AreEqual(UseStep.Applied, _craft.Advance(.195f, true));
            Assert.AreEqual(0, _craft.Reserved(Item.Cloth));
            Assert.AreEqual(0, _mila.Pack.Count(Item.Cloth));
            Assert.AreEqual(1, _mila.Pack.Count(Item.Bandage));
            Assert.AreEqual(UseStep.Interrupted, _craft.Advance(1, false));
            Assert.AreEqual(1, _mila.Pack.Count(Item.Bandage));
            Assert.IsFalse(_pair.TryImprovise(true));
            Assert.IsTrue(_mila.TryCareForSelf());
            Assert.AreEqual(0, _mila.Body.Bleeding);
        }

        [Test]
        public void PrepareAFilterAndTwoPortionsOfDrinkingWaterOnlyWhenThirsty()
        {
            Stock();
            Assert.IsFalse(_pair.TryImprovise(true));
            _mila.Body.SpendNeeds(0, 61, 0);
            Assert.IsTrue(_pair.TryImprovise(true));
            Assert.AreEqual(Item.Filter, _craft.Plan.Result);
            Assert.AreEqual(UseStep.Applied, _craft.Advance(2, true));
            Assert.IsFalse(_craft.IsActive);
            Assert.AreEqual(1, _mila.Pack.Count(Item.Filter));
            Assert.IsTrue(_pair.TryImprovise(true));
            Assert.AreEqual(Item.Water, _craft.Plan.Result);
            Assert.AreEqual(2, _craft.Reserved(Item.RawWater));
            Assert.AreEqual(TransferResult.Busy, _pair.Exchange(Item.Filter, true, true));
            Assert.AreEqual(TransferResult.Busy, _pair.Assemble(1, true, true));
            Assert.AreEqual(UseStep.Applied, _craft.Advance(4, true));
            Assert.AreEqual(UseStep.None, _craft.Advance(4, true));
            Assert.AreEqual(0, _mila.Pack.Count(Item.Filter));
            Assert.AreEqual(0, _mila.Pack.Count(Item.RawWater));
            Assert.AreEqual(2, _mila.Pack.Count(Item.Water));
            Assert.IsFalse(_pair.TryImprovise(true));
            Assert.IsTrue(_mila.TryCareForSelf());
            Assert.AreEqual(1, _mila.Pack.Count(Item.Water));
            Assert.Greater(_mila.Body.Water, 32);
        }

        [Test]
        public void CancelBeforeTheKnotOnAnAttackOrAnOrderWithoutLosingMaterials()
        {
            Stock();
            _mila.Body.SpendNeeds(0, 56, 0);
            Assert.IsTrue(_pair.TryImprovise(true));
            Assert.AreEqual(UseStep.None, _craft.Advance(.69f, true));
            _mila.Body.Hurt(1);
            Assert.AreEqual(UseStep.Interrupted, _craft.Advance(.8f, true));
            Assert.AreEqual(1, _mila.Pack.Count(Item.Cloth));
            Assert.AreEqual(1, _mila.Pack.Count(Item.Scrap));
            Assert.AreEqual(0, _craft.Reserved(Item.Cloth));
            Assert.IsTrue(_pair.TryImprovise(true));
            _pair.CancelUses();
            Assert.IsFalse(_craft.IsActive);
            Assert.AreEqual(0, _mila.Pack.Count(Item.Filter));
            Assert.AreEqual(1, _mila.Pack.Count(Item.Scrap));
        }

        [Test]
        public void KeepTheSecondBagsSuppliesOffLimitsEvenWhenNearby()
        {
            Empty(Item.Water);
            Empty(Item.Milk);
            _mila.Body.SpendNeeds(0, 56, 0);
            Assert.IsFalse(_pair.TryImprovise(true));
            _mila.Pack.Add(Item.RawWater, 2);
            Assert.IsFalse(_pair.TryImprovise(true));
            _mila.Pack.Add(Item.Filter, 1);
            Assert.IsTrue(_pair.TryImprovise(true));
            Assert.AreEqual(TransferResult.Busy, _pair.OfferMeal(Item.Water, true, true));
            Assert.AreEqual(TransferResult.Busy, _pair.StartUse(Item.Water, true, true, true));
            Assert.AreEqual(TransferResult.Done, _pair.StartUse(Item.Water, false, true, true));
            Assert.AreEqual(UseStep.Interrupted, _craft.Advance(.85f, false));
            Assert.AreEqual(1, _mila.Pack.Count(Item.Filter));
            Assert.IsTrue(_pair.PlayerUse.IsActive);
        }

        private void Stock()
        {
            Empty(Item.Water);
            Empty(Item.Milk);
            _mila.Pack.Add(Item.RawWater, 2);
            _mila.Pack.Add(Item.Cloth, 1);
            _mila.Pack.Add(Item.Scrap, 1);
        }

        private void Empty(Item item)
        {
            _mila.Pack.TryRemove(item, _mila.Pack.Count(item));
        }
    }
}

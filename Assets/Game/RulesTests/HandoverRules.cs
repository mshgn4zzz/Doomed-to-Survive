using Landing.Application;
using Landing.Combat;
using Landing.Survival;
using NUnit.Framework;

namespace Landing.RulesTests
{
    public class HandoverRules
    {
        private Expedition _pair;
        private Survivor _hero;
        private Survivor _mila;

        [SetUp]
        public void Prepare()
        {
            _pair = new Expedition(new Workshop(), new Loadout());
            _hero = _pair.Player;
            _mila = _pair.Mila;
        }

        [Test]
        public void ReserveTheLastFlaskAndChangeOwnerAtTheTouchOnly()
        {
            _hero.Pack.TryRemove(Item.Water, 2);
            int before = _mila.Pack.Count(Item.Water);
            Assert.AreEqual(TransferResult.Done, _pair.OfferMeal(Item.Water, true, true));
            Assert.AreEqual(TransferResult.Busy, _pair.Exchange(Item.Water, false, true));
            Assert.AreEqual(TransferResult.Busy, _pair.CheckRecipe(8, false, true));
            Assert.AreEqual(TransferResult.Busy, _pair.StartUse(Item.Water, false, true, true));
            Assert.AreEqual(UseStep.None, _pair.AdvanceHandover(.49f, true, true));
            Assert.AreEqual(1, _hero.Pack.Count(Item.Water));
            Assert.AreEqual(before, _mila.Pack.Count(Item.Water));
            Assert.AreEqual(UseStep.Applied, _pair.AdvanceHandover(.06f, true, true));
            Assert.AreEqual(before + 1, _mila.Pack.Count(Item.Water));
            Assert.AreEqual(0, _hero.Pack.Count(Item.Water));
            Assert.IsTrue(_pair.MilaUse.IsReceived);
            Assert.IsTrue(_pair.MilaUse.IsActive);
            Assert.AreEqual(UseStep.None, _pair.AdvanceHandover(.7f, true, true));
            Assert.AreEqual(UseStep.Applied, _pair.AdvanceUse(true, 1.74f, true, true));
            Assert.AreEqual(before, _mila.Pack.Count(Item.Water));
            Assert.IsFalse(_pair.Gift.IsActive);
        }

        [Test]
        public void WaitToGiveUntilSafeAndCancelForEitherPersonWhenHurt()
        {
            Assert.AreEqual(TransferResult.Unsafe, _pair.OfferMeal(Item.Water, true, false));
            Assert.AreEqual(TransferResult.TooFar, _pair.OfferMeal(Item.Water, false, true));
            Assert.AreEqual(TransferResult.NotNeeded, _pair.OfferMeal(Item.Tape, true, true));

            foreach (Survivor hurt in new[] { _hero, _mila })
            {
                Assert.AreEqual(TransferResult.Done, _pair.OfferMeal(Item.Water, true, true));
                _pair.AdvanceHandover(.38f, true, true);
                hurt.Body.Hurt(5);
                Assert.AreEqual(UseStep.Interrupted, _pair.AdvanceHandover(.51f, true, true));
                Assert.IsFalse(_pair.Gift.IsActive);
                Assert.IsFalse(_pair.MilaUse.IsActive);
                Assert.AreEqual(3, _hero.Pack.Count(Item.Water));
                Assert.AreEqual(1, _mila.Pack.Count(Item.Water));
            }
        }

        [Test]
        public void KeepAcceptedFoodInTheRightBagEvenIfInterruptedOnWithdrawal()
        {
            Assert.AreEqual(TransferResult.Done, _pair.OfferMeal(Item.Stew, true, true));
            Assert.AreEqual(UseStep.Applied, _pair.AdvanceHandover(.55f, true, true));
            Assert.AreEqual(UseStep.Interrupted, _pair.AdvanceHandover(.14f, false, false));
            _pair.CancelUses();
            Assert.AreEqual(2, _mila.Pack.Count(Item.Stew));
            Assert.AreEqual(2, _hero.Pack.Count(Item.Stew));
            Assert.IsFalse(_pair.Gift.IsActive);
        }

        [Test]
        public void TransferOneMagazineAndKeepHerOwnReserveEvenOnSlowFrames()
        {
            int reserve = _hero.Pack.Count(Item.PistolRounds);
            _hero.Pack.TryRemove(Item.PistolRounds, reserve);
            Assert.AreEqual(TransferResult.Done, _pair.RequestSupplies(true, true, true));
            Assert.AreEqual(8, _pair.Gift.Amount);
            Assert.IsFalse(_pair.TryShareAmmo());
            Assert.AreEqual(TransferResult.Busy, _pair.Exchange(Item.PistolRounds, true, true));
            Assert.AreEqual(UseStep.Applied, _pair.AdvanceHandover(1.7f, true, true));
            Assert.AreEqual(UseStep.None, _pair.AdvanceHandover(.47f, true, true));
            Assert.AreEqual(8, _mila.Pack.Count(Item.PistolRounds));
            Assert.AreEqual(8, _hero.Pack.Count(Item.PistolRounds));
            Assert.AreEqual(SharedMoment.OfferedRounds, _pair.History.Latest);
        }

        [Test]
        public void WaitForBothHandsAndGiveAMealWithoutAutoEatingIt()
        {
            _hero.Pack.TryRemove(Item.Water, 3);
            _hero.Body.SpendNeeds(0, 77, 0);
            _mila.Pack.Add(Item.Water, 1);
            Assert.AreEqual(TransferResult.Done, _pair.RequestSupplies(false, true, true));
            Assert.IsTrue(_pair.Gift.IsFromMila);
            Assert.IsFalse(_pair.Gift.IsAmmunition);
            Assert.AreEqual(UseStep.Interrupted, _pair.AdvanceHandover(.71f, false, true));
            Assert.AreEqual(0, _hero.Pack.Count(Item.Water));
            Assert.AreEqual(TransferResult.Done, _pair.RequestSupplies(false, true, true));
            Assert.AreEqual(UseStep.Applied, _pair.AdvanceHandover(.71f, true, true));
            Assert.IsFalse(_pair.PlayerUse.IsActive);
            Assert.AreEqual(1, _hero.Pack.Count(Item.Water));
            Assert.AreEqual(1, _mila.Pack.Count(Item.Water));
        }
    }
}

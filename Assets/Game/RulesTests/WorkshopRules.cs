using Landing.Application;
using Landing.Combat;
using Landing.Survival;
using NUnit.Framework;

namespace Landing.RulesTests
{
    public class WorkshopRules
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
        public void CookForTwoAndKeepAnHonestReserve()
        {
            _hero.Pack.TryRemove(Item.Stew, 3);
            _hero.Pack.TryRemove(Item.Water, 3);
            _hero.Body.SpendNeeds(72, 67, 0);
            Assert.AreEqual(TransferResult.TooFar, _pair.Assemble(8, true, false));
            Assert.AreEqual(TransferResult.Done, _pair.Assemble(8, true, true));
            Assert.AreEqual(2, _mila.Pack.Count(Item.Broth));
            Assert.IsTrue(_pair.TryShareProvision(out Item food));
            Assert.AreEqual(Item.Broth, food);
            Assert.AreEqual(1, _mila.Pack.Count(Item.Broth));
            Assert.AreEqual(TransferResult.Done, _pair.StartUse(food, false, false, true));
            Assert.AreEqual(UseStep.None, _pair.AdvanceUse(false, .7f, false, true));
            Assert.AreEqual(6, _hero.Body.Food);
            Assert.AreEqual(UseStep.Applied, _pair.AdvanceUse(false, .56f, false, true));
            Assert.AreEqual(34, _hero.Body.Food);
            Assert.AreEqual(24, _hero.Body.Water);
            Assert.AreEqual(0, _hero.Pack.Count(Item.Broth));
            _hero.Body.SpendNeeds(10, 4, 0);
            Assert.IsFalse(_pair.TryShareProvision(out _));
            _mila.Body.SpendNeeds(46, 20, 0);
            Assert.IsTrue(_mila.TryChooseCare(out Item choice));
            Assert.AreEqual(Item.Broth, choice);
            Assert.IsTrue(_mila.TryCareForSelf());
            Assert.AreEqual(0, _mila.Pack.Count(Item.Broth));
        }

        [Test]
        public void ProtectTheLastBottleUntilItIsActuallySwallowed()
        {
            Assert.AreEqual(TransferResult.Done, _pair.StartUse(Item.Water, false, false, true));
            Assert.AreEqual(TransferResult.Done, _pair.Assemble(8, false, false));
            Assert.AreEqual(TransferResult.Done, _pair.Assemble(8, false, false));
            int revision = _hero.Pack.Revision;
            Assert.AreEqual(TransferResult.Busy, _pair.CheckRecipe(8, false, false));
            Assert.AreEqual(TransferResult.Busy, _pair.Assemble(8, false, false));
            Assert.AreEqual(revision, _hero.Pack.Revision);
            _pair.PlayerUse.Cancel();
            Assert.AreEqual(TransferResult.Done, _pair.Assemble(8, false, false));
            Assert.AreEqual(6, _hero.Pack.Count(Item.Broth));
            Assert.AreEqual(TransferResult.Missing, _pair.CheckRecipe(8, false, false));
        }

        [Test]
        public void RecoverBreathWithoutReplacingSleep()
        {
            _hero.Pack.Add(Item.Milk, 1);
            _hero.Body.DrainStamina(100);
            _hero.Body.SpendNeeds(20, 20, 44);
            Assert.AreEqual(TransferResult.Done, _pair.Assemble(9, false, true));
            Assert.IsTrue(_hero.Body.IsExhausted);
            Assert.AreEqual(TransferResult.Done, _pair.StartUse(Item.SweetDrink, false, false, true));
            Assert.AreEqual(UseStep.Applied, _pair.AdvanceUse(false, 1, false, true));
            Assert.IsFalse(_hero.Body.IsExhausted);
            Assert.AreEqual(24, _hero.Body.Stamina);
            Assert.AreEqual(72, _hero.Body.Food);
            Assert.AreEqual(76, _hero.Body.Water);
            Assert.AreEqual(40, _hero.Body.Rest);
            Assert.AreEqual(1, _hero.Pack.Count(Item.SweetDrink));
        }

        [Test]
        public void StopOneFutureBleedButTakeTheBlowAndPoison()
        {
            _hero.Body.Hurt(38, 0, 0, 9);
            Assert.AreEqual(TransferResult.Done, _pair.Assemble(10, false, false));
            Assert.AreEqual(TransferResult.Done, _pair.StartHealing(false, false, false));
            Assert.AreEqual(Item.Dressing, _pair.PlayerUse.Item);
            Assert.AreEqual(UseStep.Applied, _pair.AdvanceUse(false, 2.1f, false, false));
            Assert.AreEqual(80, _hero.Body.Health);
            Assert.AreEqual(0, _hero.Body.Bleeding);
            Assert.AreEqual(75, _hero.Body.GuardSeconds);
            _hero.Body.Hurt(6, .3f);
            Assert.AreEqual(75, _hero.Body.GuardSeconds);
            _hero.Body.Hurt(16, 0, 12, 8);
            Assert.AreEqual(58, _hero.Body.Health);
            Assert.AreEqual(12, _hero.Body.Poison);
            Assert.AreEqual(0, _hero.Body.GuardSeconds);
            Assert.AreEqual(0, _hero.Body.Bleeding);
            _hero.Body.Hurt(4, 0, 0, 5);
            Assert.AreEqual(5, _hero.Body.Bleeding);
        }

        [Test]
        public void LetMilaSaveTheDressingForBleedingAndLoseTheGuardOverTime()
        {
            _mila.Pack.Add(Item.Dressing, 1);
            Assert.IsFalse(_mila.TryChooseCare(out _));
            _mila.Body.Hurt(4, 0, 0, 3);
            Assert.IsTrue(_mila.TryChooseCare(out Item choice));
            Assert.AreEqual(Item.Dressing, choice);
            Assert.IsTrue(_mila.TryCareForSelf());
            _mila.Body.Advance(75.01f);
            _mila.Body.Hurt(4, 0, 0, 5);
            Assert.AreEqual(5, _mila.Body.Bleeding);
            _hero.Pack.Add(Item.Dressing, 1);
            Assert.IsTrue(_hero.Body.TryUse(_hero.Pack, Item.Dressing));
            Assert.IsFalse(_hero.Body.CanUse(Item.Dressing));
            _hero.Body.Restore();
            Assert.AreEqual(0, _hero.Body.GuardSeconds);
        }

        [Test]
        public void CommitOnlyAtReleaseAndNeverRefundAThrownCan()
        {
            Assert.AreEqual(TransferResult.Done, _pair.Assemble(11, false, false));
            Assert.AreEqual(TransferResult.Done, _pair.StartUse(Item.Rattle, false, false, false));
            Assert.AreEqual(UseStep.None, _pair.AdvanceUse(false, .48f, false, false));
            _hero.Body.Hurt(1);
            Assert.AreEqual(UseStep.Interrupted, _pair.AdvanceUse(false, .05f, false, false));
            Assert.AreEqual(1, _hero.Pack.Count(Item.Rattle));
            Assert.AreEqual(TransferResult.Done, _pair.StartUse(Item.Rattle, false, false, false));
            Assert.AreEqual(UseStep.Applied, _pair.AdvanceUse(false, .54f, false, false));
            Assert.AreEqual(UseStep.None, _pair.AdvanceUse(false, 1, false, false));
            _pair.CancelUses();
            Assert.AreEqual(0, _hero.Pack.Count(Item.Rattle));
            Assert.AreEqual(TransferResult.Missing, _pair.StartUse(Item.Rattle, false, false, false));
            _mila.Pack.Add(Item.Rattle, 1);
            Assert.AreEqual(TransferResult.NotNeeded, _pair.StartUse(Item.Rattle, true, true, true));
        }

        [Test]
        public void OfferTheActualMealInConversation()
        {
            Assert.AreEqual(TransferResult.Done, _pair.Assemble(8, false, true));
            _mila.Body.SpendNeeds(16, 25, 0);
            var lines = new Conversation(_pair);
            lines.Begin();
            Assert.AreEqual(Topic.Needs, lines.Choose(0));
            Assert.AreEqual(Topic.OfferMeal, lines.GetReply(0).Topic);
            Assert.AreEqual(Item.Broth, lines.Provision);
            StringAssert.Contains("Похлёбка", lines.GetReply(0).Text);
        }

        [Test]
        public void KeepInputsIfTheDestinationWouldOverflow()
        {
            _hero.Pack.Add(Item.Broth, int.MaxValue);
            _mila.Pack.Add(Item.Broth, 1);
            int revision = _hero.Pack.Revision;
            Assert.AreEqual(TransferResult.Missing, _pair.Assemble(8, false, true));
            Assert.IsFalse(_mila.Pack.TrySend(_hero.Pack, Item.Broth, 1));
            Assert.AreEqual(revision, _hero.Pack.Revision);
            Assert.AreEqual(1, _mila.Pack.Count(Item.Broth));
        }
    }
}

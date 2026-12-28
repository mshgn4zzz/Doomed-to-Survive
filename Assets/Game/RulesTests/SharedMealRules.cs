using Landing.Application;
using Landing.Combat;
using Landing.Survival;
using NUnit.Framework;

namespace Landing.RulesTests
{
    public class SharedMealRules
    {
        private Expedition _pair;
        private Bag _player;
        private Bag _mila;

        [SetUp]
        public void Prepare()
        {
            _pair = new Expedition(new Workshop(), new Loadout());
            _player = _pair.Player.Pack;
            _mila = _pair.Mila.Pack;
        }

        [Test]
        public void CookTwoPortionsWithoutSpendingTheSameIngredientTwice()
        {
            SharedRecipe plan = _pair.PlanMeal(Item.Broth);
            Assert.AreEqual(1, plan.GetCost(Item.Stew, false));
            Assert.AreEqual(1, plan.GetCost(Item.Water, true));
            int cans = _player.Count(Item.Stew);
            int bottles = _mila.Count(Item.Water);
            Assert.AreEqual(TransferResult.Done, _pair.StartMeal(plan, true, true));
            Assert.AreEqual(UseStep.None, _pair.AdvanceMeal(2.4f, true, true));
            Assert.AreEqual(TransferResult.Busy, _pair.Exchange(Item.Stew, false, true));
            Assert.AreEqual(TransferResult.Busy, _pair.Exchange(Item.Water, true, true));
            Assert.AreEqual(TransferResult.Busy, _pair.StartUse(Item.Water, false, true, true));
            Assert.AreEqual(TransferResult.Busy, _pair.OfferMeal(Item.Stew, true, true));
            Assert.AreEqual(TransferResult.Busy, _pair.StartMeal(plan, true, true));
            Assert.AreEqual(UseStep.Applied, _pair.AdvanceMeal(.1f, true, true));
            Assert.IsTrue(_pair.Cooking.IsMade);
            Assert.IsTrue(_pair.Cooking.IsActive);
            Assert.AreEqual(UseStep.None, _pair.AdvanceMeal(1.7f, true, true));
            Assert.IsFalse(_pair.Cooking.IsActive);
            Assert.AreEqual(UseStep.None, _pair.AdvanceMeal(5, true, true));
            CheckPortions(Item.Broth);
            Assert.AreEqual(cans - 1, _player.Count(Item.Stew));
            Assert.AreEqual(bottles - 1, _mila.Count(Item.Water));
            Assert.AreEqual(SharedMoment.Supper, _pair.History.Latest);
        }

        [Test]
        public void FilterTogetherWhenEachHasOnlyOneBottleAndGuardBothInputs()
        {
            _player.TryRemove(Item.RawWater, 1);
            _mila.Add(Item.RawWater, 1);
            _player.Add(Item.Filter, 1);
            SharedRecipe plan = _pair.PlanMeal(Item.Water);
            Assert.IsNotNull(plan);
            Assert.AreEqual(1, plan.GetCost(Item.RawWater, true));
            Assert.AreEqual(1, plan.GetCost(Item.RawWater, false));
            Assert.AreEqual(1, plan.GetCost(Item.Filter, false));
            Assert.AreEqual(TransferResult.Done, _pair.StartMeal(plan, true, true));
            int hers = _mila.Count(Item.Water);
            int mine = _player.Count(Item.Water);
            Assert.AreEqual(UseStep.Applied, _pair.AdvanceMeal(12, true, true));
            Assert.AreEqual(0, _player.Count(Item.RawWater) + _mila.Count(Item.RawWater));
            Assert.AreEqual(0, _player.Count(Item.Filter));
            Assert.AreEqual(hers + 1, _mila.Count(Item.Water));
            Assert.AreEqual(mine + 1, _player.Count(Item.Water));
            Assert.AreEqual(SharedMoment.FilteredWater, _pair.History.Latest);
        }

        [Test]
        public void ProtectBothOfThePlayersBottlesEvenWithAnotherInReserve()
        {
            _player.Add(Item.RawWater, 1);
            _player.Add(Item.Filter, 1);
            _mila.Add(Item.Filter, 1);
            Assert.AreEqual(TransferResult.Done, _pair.StartMeal(_pair.PlanMeal(Item.Water), true, true));
            Assert.AreEqual(TransferResult.Busy, _pair.CheckRecipe(1, false, true));
            _player.Add(Item.RawWater, 1);
            Assert.AreEqual(TransferResult.Done, _pair.Assemble(1, false, true));
            Assert.AreEqual(UseStep.Applied, _pair.AdvanceMeal(4, true, true));
            Assert.AreEqual(0, _player.Count(Item.RawWater));
            Assert.AreEqual(0, _mila.Count(Item.Filter));
        }

        [Test]
        public void KeepTheAgreedSharesInsteadOfTakingSomebodyElsesFood()
        {
            _player.TryRemove(Item.Stew, 3);
            SharedRecipe plan = _pair.PlanMeal(Item.Broth);
            Assert.AreEqual(1, plan.GetCost(Item.Stew, true));
            Assert.AreEqual(1, plan.GetCost(Item.Water, false));
            Assert.AreEqual(TransferResult.Done, _pair.StartMeal(plan, true, true));
            _mila.TryRemove(Item.Stew, 1);
            _player.Add(Item.Stew, 1);
            Assert.AreEqual(UseStep.Interrupted, _pair.AdvanceMeal(5, true, true));
            Assert.AreEqual(1, _player.Count(Item.Stew));
            Assert.AreEqual(1, _mila.Count(Item.Water));
            Assert.AreEqual(3, _player.Count(Item.Water));
            Assert.AreEqual(0, _player.Count(Item.Broth) + _mila.Count(Item.Broth));
            Assert.AreEqual(TransferResult.Missing, _pair.StartMeal(plan, true, true));
        }

        [Test]
        public void BreakOffAtADangerOrInjuryWithoutLosingUnmixedIngredients()
        {
            _mila.Add(Item.Milk, 1);
            SharedRecipe plan = _pair.PlanMeal(Item.SweetDrink);
            Assert.AreEqual(TransferResult.TooFar, _pair.StartMeal(plan, false, true));
            Assert.AreEqual(TransferResult.Unsafe, _pair.StartMeal(plan, true, false));

            for (int reason = 0; reason < 4; reason++)
            {
                Assert.AreEqual(TransferResult.Done, _pair.StartMeal(plan, true, true));
                Assert.AreEqual(UseStep.None, _pair.AdvanceMeal(2, true, true));
                if (reason == 2)
                {
                    _pair.Player.Body.Hurt(1);
                }

                if (reason == 3)
                {
                    _pair.Mila.Body.Hurt(2);
                }

                Assert.AreEqual(UseStep.Interrupted, _pair.AdvanceMeal(2, reason != 0, reason != 1));
                Assert.AreEqual(1, _mila.Count(Item.Milk));
                Assert.AreEqual(3, _player.Count(Item.Water));
            }

            Assert.AreEqual(TransferResult.Done, _pair.StartMeal(plan, true, true));
            Assert.AreEqual(UseStep.Applied, _pair.AdvanceMeal(2.61f, true, true));
            Assert.AreEqual(UseStep.Interrupted, _pair.AdvanceMeal(.1f, false, false));
            CheckPortions(Item.SweetDrink);
        }

        [Test]
        public void ProposeOnlyDishesWeCanMakeTogetherAndNameTheRightPerson()
        {
            var lines = new Conversation(_pair);
            _mila.Add(Item.Milk, 1);
            _mila.Add(Item.Filter, 1);
            lines.Begin();
            Assert.AreEqual(Topic.Needs, lines.Choose(0));
            Assert.AreEqual(Topic.OfferWater, lines.GetReply(0).Topic);
            Assert.AreEqual(Topic.Combine, lines.Choose(1));
            Assert.AreEqual(Item.Broth, lines.Meal.Result);
            StringAssert.Contains("свою тушёнку", lines.Line);
            Assert.AreEqual(Topic.SuggestAnother, lines.Choose(1));
            Assert.AreEqual(Item.SweetDrink, lines.Meal.Result);
            StringAssert.Contains("У меня сгущёнка", lines.Line);
            Assert.AreEqual(Topic.SuggestAnother, lines.Choose(1));
            Assert.AreEqual(Item.Water, lines.Meal.Result);
            StringAssert.Contains("У меня один фильтр", lines.Line);
            Assert.AreEqual(Topic.Prepare, lines.Choose(0));
            Assert.IsFalse(lines.IsActive);
            Assert.AreEqual(TransferResult.Done, _pair.StartMeal(lines.Meal, true, true));

            _pair.CancelUses();
            _mila.TryRemove(Item.Milk, 1);
            _mila.TryRemove(Item.Filter, 1);
            _mila.TryRemove(Item.Stew, 1);
            _mila.TryRemove(Item.Water, 1);
            Assert.IsNull(_pair.PlanMeal(Item.Broth));
            Assert.IsNull(_pair.PlanMeal(Item.Rattle));
            lines.Begin();
            lines.Choose(0);
            Assert.AreEqual(Topic.Combine, lines.Choose(1));
            Assert.IsNull(lines.Meal);
            Assert.AreEqual(Topic.Search, lines.GetReply(0).Topic);
            Assert.AreEqual(Topic.Resume, lines.GetReply(1).Topic);
        }

        private void CheckPortions(Item result)
        {
            Assert.AreEqual(1, _mila.Count(result));
            Assert.AreEqual(1, _player.Count(result));
        }
    }
}

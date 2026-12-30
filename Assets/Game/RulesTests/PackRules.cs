using Landing.Application;
using Landing.Combat;
using Landing.Survival;
using NUnit.Framework;

namespace Landing.RulesTests
{
    public class PackRules
    {
        private Expedition _session;

        [SetUp]
        public void Prepare()
        {
            _session = new Expedition(new Workshop(), new Loadout());
        }

        [Test]
        public void ChooseCareWithoutConsumingUntilTheAnimationFinishes()
        {
            var mila = new Survivor();
            mila.Body.SpendNeeds(68, 61, 0);
            mila.Body.Hurt(6, 0, 8, 7);
            mila.Pack.Add(Item.Bandage, 1);
            mila.Pack.Add(Item.Medkit, 1);
            mila.Pack.Add(Item.Tablets, 1);
            mila.Pack.Add(Item.Water, 1);
            mila.Pack.Add(Item.Milk, 1);
            int revision = mila.Pack.Revision;
            Assert.IsTrue(mila.TryChooseCare(out Item selection));
            Assert.AreEqual(Item.Bandage, selection);
            Assert.AreEqual(revision, mila.Pack.Revision);
            Assert.IsTrue(mila.TryCareForSelf());
            Assert.AreEqual(0, mila.Body.Bleeding);
            Assert.IsTrue(mila.TryCareForSelf());
            Assert.AreEqual(0, mila.Body.Poison);
            Assert.AreEqual(1, mila.Pack.Count(Item.Medkit));
            Assert.IsTrue(mila.TryChooseCare(out selection));
            Assert.AreEqual(Item.Water, selection);
            Assert.IsTrue(mila.TryCareForSelf());
            Assert.IsTrue(mila.TryCareForSelf());
            Assert.AreEqual(0, mila.Pack.Count(Item.Milk));
            Assert.IsFalse(mila.TryChooseCare(out _));
        }

        [Test]
        public void UseMedicalKitForPoisonOnlyWhenTabletsAreMissing()
        {
            var mila = new Survivor();
            mila.Pack.Add(Item.Medkit, 1);
            mila.Body.Hurt(4, 0, 9);
            Assert.IsTrue(mila.TryCareForSelf());
            Assert.AreEqual(0, mila.Body.Poison);
            Assert.AreEqual(0, mila.Pack.Count(Item.Medkit));
            mila.Body.Hurt(300, 0, 10, 4);
            mila.Pack.Add(Item.Bandage, 1);
            Assert.IsFalse(mila.TryCareForSelf());
            Assert.AreEqual(1, mila.Pack.Count(Item.Bandage));
        }

        [Test]
        public void RejectDistantCareCraftAndTransfers()
        {
            Bag bag = _session.Mila.Pack;
            int revision = bag.Revision;
            Assert.AreEqual(TransferResult.TooFar, _session.Exchange(Item.Water, true, false));
            Assert.AreEqual(TransferResult.TooFar, _session.Assemble(0, true, false));
            Assert.AreEqual(TransferResult.TooFar, _session.StartUse(Item.Stew, true, false, true));
            Assert.AreEqual(TransferResult.TooFar, _session.StartHealing(true, true, false));
            Assert.AreEqual(revision, bag.Revision);
        }

        [Test]
        public void PreserveStockWhenMissingAnIngredient()
        {
            var bag = new Bag();
            var recipe = new Recipe(Item.Water, 2, Item.RawWater, 2, Item.Filter, 1);
            bag.Add(Item.RawWater, 4);
            int revision = bag.Revision;
            Assert.IsFalse(recipe.TryMake(bag));
            Assert.AreEqual(revision, bag.Revision);
            bag.Add(Item.Filter, 1);
            Assert.IsTrue(recipe.TryMake(bag));
            Assert.AreEqual(2, bag.Count(Item.Water));
            Assert.AreEqual(2, bag.Count(Item.RawWater));
            Assert.AreEqual(0, bag.Count(Item.Filter));
        }

        [Test]
        public void RequireAndConsumeIngredientsForAllRecipes()
        {
            var workshop = new Workshop();
            Assert.AreEqual(12, workshop.Recipes.Count);

            foreach (Recipe recipe in workshop.Recipes)
            {
                var bag = new Bag();
                Assert.IsFalse(recipe.CanMake(bag));
                bag.Add(recipe.First, recipe.Cost);

                if (recipe.Extra > 0)
                {
                    Assert.IsFalse(recipe.TryMake(bag));
                    bag.Add(recipe.Second, recipe.Extra);
                }

                Assert.IsTrue(recipe.CanMake(bag));
                Assert.IsTrue(recipe.TryMake(bag));
                Assert.AreEqual(recipe.Amount, bag.Count(recipe.Result));
                Assert.AreEqual(0, bag.Count(recipe.First));

                if (recipe.Extra > 0)
                {
                    Assert.AreEqual(0, bag.Count(recipe.Second));
                }

                Assert.IsFalse(recipe.TryMake(bag));
            }
        }

        [Test]
        public void AvoidSleepingDuringEncounters()
        {
            Survivor player = _session.Player;
            player.Pack.Add(Item.Bedroll, 1);
            player.Body.SpendNeeds(0, 0, 72);
            float food = player.Body.Food;
            float thirst = player.Body.Water;
            Assert.AreEqual(TransferResult.Unsafe, _session.StartUse(Item.Bedroll, false, false, false));
            Assert.Less(player.Body.Rest, 20);
            Assert.AreEqual(TransferResult.Done, _session.StartUse(Item.Bedroll, false, false, true));
            Assert.Less(player.Body.Rest, 20);
            Assert.AreEqual(UseStep.Applied, _session.AdvanceUse(false, 3, false, true));
            Assert.AreEqual(100, player.Body.Rest);
            Assert.AreEqual(food - 10, player.Body.Food);
            Assert.AreEqual(thirst - 14, player.Body.Water);
            Assert.AreEqual(1, player.Pack.Count(Item.Bedroll));
        }

        [Test]
        public void ExchangeAmmunitionInBundlesWithoutDuplication()
        {
            Bag partner = _session.Mila.Pack;
            Bag player = _session.Player.Pack;
            int total = partner.Count(Item.PistolRounds) + player.Count(Item.PistolRounds);
            Assert.IsFalse(partner.TrySend(partner, Item.PistolRounds, 4));
            Assert.IsFalse(partner.TrySend(player, Item.PistolRounds, -1));
            Assert.AreEqual(TransferResult.Done, _session.Exchange(Item.PistolRounds, false, true));
            Assert.AreEqual(16, partner.Count(Item.PistolRounds));
            Assert.AreEqual(UseStep.Applied, _session.AdvanceHandover(4, true, true));
            Assert.AreEqual(24, partner.Count(Item.PistolRounds));
            Assert.AreEqual(total, player.Count(Item.PistolRounds) + partner.Count(Item.PistolRounds));
            Assert.AreEqual(TransferResult.Done, _session.Exchange(Item.PistolRounds, true, true));
            Assert.AreEqual(24, partner.Count(Item.PistolRounds));
            Assert.AreEqual(UseStep.Applied, _session.AdvanceHandover(4, true, true));
            Assert.AreEqual(16, partner.Count(Item.PistolRounds));
            Assert.AreEqual(total, player.Count(Item.PistolRounds) + partner.Count(Item.PistolRounds));
        }

        [Test]
        public void KeepOneMagazineWhenOfferingAmmunition()
        {
            const Item rounds = Item.PistolRounds;
            Bag player = _session.Player.Pack;
            Assert.IsFalse(_session.CanShareAmmo());
            Assert.IsTrue(player.TryRemove(rounds, player.Count(rounds)));
            Assert.IsTrue(_session.TryShareAmmo());
            Assert.AreEqual(8, _session.Mila.Pack.Count(rounds));
            Assert.IsTrue(player.TryRemove(rounds, 8));
            Assert.IsFalse(_session.CanShareAmmo());
        }

        [Test]
        public void ShareOnlyExtraProvisionsAndRecheckBeforeHandingThemOver()
        {
            Bag partner = _session.Mila.Pack;
            Bag player = _session.Player.Pack;
            _session.Player.Body.SpendNeeds(90, 90, 0);
            player.TryRemove(Item.Stew, player.Count(Item.Stew));
            player.TryRemove(Item.Water, player.Count(Item.Water));
            Assert.IsFalse(_session.TryShareProvision(out _));
            Assert.Less(_session.GetSupplyWeight(Item.Water), _session.GetSupplyWeight(Item.Scrap));
            partner.Add(Item.Water, 1);
            Assert.IsTrue(_session.TryChooseProvision(out Item found));
            Assert.AreEqual(Item.Water, found);
            player.Add(Item.Water, 1);
            Assert.IsFalse(_session.TryShareProvision(out _));
            Assert.AreEqual(2, partner.Count(Item.Water));
            partner.Add(Item.Milk, 1);
            Assert.IsTrue(_session.TryShareProvision(out Item delivered));
            Assert.AreEqual(Item.Stew, delivered);
            Assert.AreEqual(1, player.Count(Item.Stew));
            Assert.AreEqual(1, partner.Count(Item.Milk));
            Assert.IsFalse(_session.TryShareProvision(out _));
        }

        [Test]
        public void ChooseTabletsForPoisonInsteadOfWastingABandage()
        {
            Bag partner = _session.Mila.Pack;
            int first = partner.Count(Item.Bandage);
            _session.Player.Body.Hurt(1, 0, 13);
            Assert.IsFalse(_session.TryChooseTreatment(out _));
            Assert.Less(_session.GetSupplyWeight(Item.Medkit), _session.GetSupplyWeight(Item.Bandage));
            partner.Add(Item.Tablets, 1);
            Assert.IsTrue(_session.TryChooseTreatment(out Item remedy));
            Assert.AreEqual(Item.Tablets, remedy);
            Assert.AreEqual(TransferResult.Done, _session.StartUse(remedy, true, true, true, UseIntent.Tend));
            Assert.AreEqual(UseStep.Applied, _session.AdvanceUse(true, 2, true, true));
            Assert.AreEqual(0, _session.Player.Body.Poison);
            Assert.AreEqual(0, partner.Count(Item.Tablets));
            Assert.AreEqual(first, partner.Count(Item.Bandage));
        }

        [Test]
        public void TreatBleedingAtCostOfDoctorsBandage()
        {
            Survivor player = _session.Player;
            Survivor mila = _session.Mila;
            int ownerStock = player.Pack.Count(Item.Bandage);
            int aidStock = mila.Pack.Count(Item.Bandage);
            Assert.IsTrue(mila.Body.Hurt(48, 0, 0, 8));
            Assert.AreEqual(TransferResult.Done, _session.StartHealing(false, true, true));
            Assert.AreEqual(52, mila.Body.Health);
            Assert.AreEqual(UseStep.Applied, _session.AdvanceUse(false, 2, true, true));
            Assert.AreEqual(84, mila.Body.Health);
            Assert.AreEqual(0, mila.Body.Bleeding);
            Assert.AreEqual(ownerStock - 1, player.Pack.Count(Item.Bandage));
            Assert.AreEqual(aidStock, mila.Pack.Count(Item.Bandage));
            Assert.AreEqual(TransferResult.NotNeeded, _session.StartHealing(true, true, true));
        }

        [Test]
        public void RequireContinuousInteractionWithSameTarget()
        {
            var hold = new InteractionClock();
            var target = new object();
            var other = new object();
            Assert.IsFalse(hold.TryComplete(target, true, 1, 2));
            Assert.AreEqual(.5f, hold.Fraction);
            Assert.IsFalse(hold.TryComplete(other, true, 1, 2));
            Assert.IsFalse(hold.TryComplete(other, false, .6f, 2));
            Assert.AreEqual(0, hold.Fraction);
            Assert.IsFalse(hold.TryComplete(target, true, 1.8f, 2));
            Assert.IsTrue(hold.TryComplete(target, true, .22f, 2));
            Assert.IsFalse(hold.TryComplete(target, true, 3, 2));
            Assert.AreEqual(0, hold.Fraction);
            Assert.IsFalse(hold.TryComplete(target, false, .1f, 2));
            Assert.IsTrue(hold.TryComplete(target, true, 2, 2));
            Assert.AreEqual(0, hold.Fraction);
        }

        [Test]
        public void SeparateSymptomsAndCures()
        {
            var person = new Survivor();
            Vitals body = person.Body;
            person.Pack.Add(Item.Tablets, 1);
            Assert.IsFalse(body.TryUse(person.Pack, Item.Tablets));
            Assert.IsTrue(body.Hurt(8, 2, 8, 4));
            float movement = body.GetMovementFactor();
            body.Advance(2.5f);
            Assert.AreEqual(0, body.Stun);
            Assert.Greater(body.GetMovementFactor(), movement);
            Assert.AreEqual(83.25f, body.Health, .001f);
            Assert.IsTrue(body.TryUse(person.Pack, Item.Tablets));
            Assert.AreEqual(0, body.Poison);
            Assert.AreEqual(1.5f, body.Bleeding);
            Assert.AreEqual(0, person.Pack.Count(Item.Tablets));
        }

        [Test]
        public void ApplyExhaustionAndRestoreMovementWithRest()
        {
            var body = new Vitals();
            body.SpendNeeds(7, 8, 83);
            Assert.Less(body.GetMovementFactor(), .7f);
            Assert.Greater(body.GetReloadScale(), 1.5f);
            Assert.IsTrue(body.TryExert(93));
            Assert.IsFalse(body.TryExert(15));
            Assert.IsTrue(body.IsExhausted);
            body.Advance(.2f);
            Assert.AreEqual(7, body.Stamina);
            body.Advance(2);
            Assert.IsFalse(body.IsExhausted);
            body.Sleep();
            Assert.AreEqual(1, body.GetMovementFactor());
            Assert.AreEqual(1, body.GetReloadScale());
        }

        [Test]
        public void ApplyHungerToBothSurvivors()
        {
            _session.Advance(5);
            Assert.Less(_session.Mila.Body.Water, 44);
            Assert.Less(_session.Player.Body.Rest, 84);
            Assert.Less(_session.Player.Body.Food, 78);
            _session.Player.Body.SpendNeeds(100, 100, 100);
            _session.Advance(6);
            Assert.Less(_session.Player.Body.Health, 100);
            Assert.AreEqual(100, _session.Mila.Body.Health);
        }

        [Test]
        public void PreventRescueByAnotherDownedSurvivor()
        {
            Assert.IsTrue(_session.Player.Body.Hurt(100));
            Assert.IsTrue(_session.Mila.Body.Hurt(100));
            Assert.IsFalse(_session.TryRescue(_session.Player));
            Assert.IsFalse(_session.TryRescue(_session.Mila));
            Assert.IsFalse(_session.Arms.TryFire());
            _session.Player.Body.Restore();
            Assert.IsTrue(_session.TryRescue(_session.Mila));
            Assert.AreEqual(1, _session.Rescues);
            Assert.IsFalse(_session.Mila.Body.Hurt(100));
            _session.Advance(3.1f);
            Assert.IsTrue(_session.Mila.Body.Hurt(1));
        }
    }
}

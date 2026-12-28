using Landing.Survival;

namespace Landing.Application
{
    public partial class Expedition
    {
        public SharedMeal Cooking { get; } = new SharedMeal();

        public bool IsOccupiedTogether()
        {
            return Cooking.IsActive || Gift.IsActive || IsBeingTreated();
        }

        public SharedRecipe PlanMeal(Item item)
        {
            Recipe recipe = FindServing(item);
            if (recipe == null)
            {
                return null;
            }

            Bag player = Player.Pack;
            Bag mila = Mila.Pack;
            if (player.Count(item) == int.MaxValue || mila.Count(item) == int.MaxValue)
            {
                return null;
            }

            int own = player.Count(recipe.First);
            int hers = mila.Count(recipe.First);
            if (own >= recipe.Cost && mila.Count(recipe.Second) > 0)
            {
                return new SharedRecipe(recipe, recipe.Cost, 0);
            }

            if (hers >= recipe.Cost && player.Count(recipe.Second) > 0)
            {
                return new SharedRecipe(recipe, 0, 1);
            }

            if (recipe.Cost != 2 || own < 1 || hers < 1)
            {
                return null;
            }

            if (player.Count(recipe.Second) > 0)
            {
                return new SharedRecipe(recipe, 1, 1);
            }

            if (mila.Count(recipe.Second) > 0)
            {
                return new SharedRecipe(recipe, 1, 0);
            }

            return null;
        }

        public TransferResult StartMeal(SharedRecipe plan, bool isTogether, bool isSafe)
        {
            TransferResult result = CheckHandover(isTogether, isSafe);
            if (result != TransferResult.Done)
            {
                return result;
            }

            if (plan == null || FindServing(plan.Result) != plan.Recipe ||
                plan.CanMake(Player.Pack, Mila.Pack) == false)
            {
                return TransferResult.Missing;
            }

            Cooking.Begin(plan, Player, Mila);
            return TransferResult.Done;
        }

        public UseStep AdvanceMeal(float dt, bool isTogether, bool isSafe)
        {
            UseStep result = Cooking.Advance(dt, isTogether, isSafe);
            if (result == UseStep.Applied)
            {
                SharedMoment moment = SharedMoment.Supper;
                if (Cooking.Plan.Result == Item.Water)
                {
                    moment = SharedMoment.FilteredWater;
                }

                History.Remember(moment);
            }

            return result;
        }

        private Recipe FindServing(Item result)
        {
            if (result != Item.Broth && result != Item.SweetDrink && result != Item.Water)
            {
                return null;
            }

            for (int i = 0; i < Workshop.Recipes.Count; i++)
            {
                Recipe recipe = Workshop.Recipes[i];
                if (recipe.Result == result)
                {
                    return recipe;
                }
            }

            return null;
        }
    }
}

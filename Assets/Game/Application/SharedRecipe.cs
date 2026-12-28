using System;
using Landing.Survival;

namespace Landing.Application
{
    public class SharedRecipe
    {
        private readonly int _first;
        private readonly int _second;

        public SharedRecipe(Recipe recipe, int firstFromPlayer, int secondFromPlayer)
        {
            if (recipe == null || recipe.Amount != 2 || recipe.Extra != 1 || firstFromPlayer < 0 ||
                firstFromPlayer > recipe.Cost || secondFromPlayer < 0 || secondFromPlayer > recipe.Extra)
            {
                throw new ArgumentException("Expected a recipe for two with a valid share of each ingredient.");
            }

            int contribution = firstFromPlayer + secondFromPlayer;
            if (contribution == 0 || contribution >= recipe.Cost + recipe.Extra)
            {
                throw new ArgumentException("Both survivors must contribute to a shared meal.");
            }

            Recipe = recipe;
            _first = firstFromPlayer;
            _second = secondFromPlayer;
        }

        public Recipe Recipe { get; }
        public Item Result => Recipe.Result;

        public int GetCost(Item item, bool isMila)
        {
            if (item == Recipe.First)
            {
                if (isMila)
                {
                    return Recipe.Cost - _first;
                }

                return _first;
            }

            if (item == Recipe.Second)
            {
                if (isMila)
                {
                    return Recipe.Extra - _second;
                }

                return _second;
            }

            return 0;
        }

        public bool CanMake(Bag player, Bag mila)
        {
            return player != mila && CanPay(player, false) && CanPay(mila, true);
        }

        public bool TryMake(Bag player, Bag mila)
        {
            if (CanMake(player, mila) == false)
            {
                return false;
            }

            PrepareServing(player, false);
            PrepareServing(mila, true);
            return true;
        }

        private bool CanPay(Bag bag, bool isMila)
        {
            return bag.Count(Recipe.Result) < int.MaxValue &&
                bag.Count(Recipe.First) >= GetCost(Recipe.First, isMila) &&
                bag.Count(Recipe.Second) >= GetCost(Recipe.Second, isMila);
        }

        private void PrepareServing(Bag bag, bool isMila)
        {
            int amount = GetCost(Recipe.First, isMila);
            if (amount > 0)
            {
                bag.TryRemove(Recipe.First, amount);
            }

            if (GetCost(Recipe.Second, isMila) > 0)
            {
                bag.TryRemove(Recipe.Second, 1);
            }

            bag.Add(Recipe.Result, 1);
        }
    }
}

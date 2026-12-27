using System;

namespace Landing.Survival
{
    public class Recipe
    {
        public Recipe(Item result, int amount, Item first, int cost, Item second = Item.Cloth, int extra = 0)
        {
            if (amount <= 0 || cost <= 0 || extra < 0 || (extra > 0 && first == second))
            {
                throw new ArgumentException("Invalid recipe ingredients or yield.");
            }

            Result = result;
            Amount = amount;
            First = first;
            Cost = cost;
            Second = second;
            Extra = extra;
        }

        public Item Result { get; }
        public int Amount { get; }
        public Item First { get; }
        public int Cost { get; }
        public Item Second { get; }
        public int Extra { get; }

        public bool CanMake(Bag bag)
        {
            return bag.Count(First) >= Cost && bag.Count(Second) >= Extra &&
                bag.Count(Result) <= int.MaxValue - Amount;
        }

        public bool TryMake(Bag bag)
        {
            if (CanMake(bag) == false)
            {
                return false;
            }

            bag.TryRemove(First, Cost);

            if (Extra > 0)
            {
                bag.TryRemove(Second, Extra);
            }

            bag.Add(Result, Amount);
            return true;
        }
    }
}

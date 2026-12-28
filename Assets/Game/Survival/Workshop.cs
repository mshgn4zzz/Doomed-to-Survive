using System.Collections.Generic;

namespace Landing.Survival
{
    public class Workshop
    {
        public IReadOnlyList<Recipe> Recipes { get; } = new List<Recipe>
        {
            new Recipe(Item.Bandage, 1, Item.Cloth, 2),
            new Recipe(Item.Water, 2, Item.RawWater, 2, Item.Filter, 1),
            new Recipe(Item.Filter, 1, Item.Cloth, 1, Item.Scrap, 1),
            new Recipe(Item.Bedroll, 1, Item.Cloth, 4, Item.Tape, 1),
            new Recipe(Item.Medkit, 1, Item.Bandage, 2, Item.Tablets, 1),
            new Recipe(Item.PistolRounds, 12, Item.Scrap, 2, Item.Tape, 1),
            new Recipe(Item.RifleRounds, 20, Item.Scrap, 3, Item.Tape, 1),
            new Recipe(Item.Shells, 6, Item.Scrap, 2, Item.Tape, 1),
            new Recipe(Item.Broth, 2, Item.Stew, 1, Item.Water, 1),
            new Recipe(Item.SweetDrink, 2, Item.Milk, 1, Item.Water, 1),
            new Recipe(Item.Dressing, 1, Item.Bandage, 1, Item.Tape, 1),
            new Recipe(Item.Rattle, 1, Item.Scrap, 1, Item.Tape, 1)
        }.AsReadOnly();

        public Recipe Find(Item result)
        {
            for (int i = 0; i < Recipes.Count; i++)
            {
                if (Recipes[i].Result == result)
                {
                    return Recipes[i];
                }
            }

            return null;
        }
    }
}

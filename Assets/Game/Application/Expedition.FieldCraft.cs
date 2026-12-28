using Landing.Survival;

namespace Landing.Application
{
    public partial class Expedition
    {
        public FieldCraft Craft { get; } = new FieldCraft();

        public bool CanImprovise()
        {
            return SelectCareRecipe() != null;
        }

        public bool TryImprovise(bool isSafe)
        {
            if (isSafe == false || Player.Body.IsDown || Mila.Body.Stun > 0 || Mila.Body.IsDown ||
                IsOccupiedTogether() || MilaUse.IsActive || Craft.IsActive ||
                PlayerUse.IsActive && PlayerUse.IsHelping)
            {
                return false;
            }

            Recipe plan = SelectCareRecipe();
            if (plan == null)
            {
                return false;
            }

            Craft.Begin(plan, Mila);
            return true;
        }

        private Recipe SelectCareRecipe()
        {
            Vitals body = Mila.Body;
            if (body.IsDown || Mila.TryChooseCare(out _))
            {
                return null;
            }

            if ((body.Health < 50 || body.Bleeding > 0) && TryFindRecipe(Item.Bandage, out Recipe bandage))
            {
                return bandage;
            }

            if (body.Water > 32 || Mila.Pack.Count(Item.RawWater) < 2)
            {
                return null;
            }

            if (TryFindRecipe(Item.Water, out Recipe clean))
            {
                return clean;
            }

            if (Mila.Pack.Count(Item.Filter) == 0 && TryFindRecipe(Item.Filter, out Recipe filter))
            {
                return filter;
            }

            return null;
        }

        private bool TryFindRecipe(Item result, out Recipe recipe)
        {
            recipe = Workshop.Find(result);
            return recipe != null && recipe.CanMake(Mila.Pack);
        }
    }
}

using Landing.Survival;

namespace Landing.Application
{
    public partial class Expedition
    {
        public TransferResult CheckRecipe(int index, bool isMila, bool isTogether)
        {
            if (isMila && isTogether == false)
            {
                return TransferResult.TooFar;
            }

            Survivor owner = GetPerson(isMila);

            if (Player.Body.IsDown || owner.Body.IsDown)
            {
                return TransferResult.Down;
            }

            if (index < 0 || index >= Workshop.Recipes.Count)
            {
                return TransferResult.Missing;
            }

            Recipe recipe = Workshop.Recipes[index];

            if (recipe.CanMake(owner.Pack) == false)
            {
                return TransferResult.Missing;
            }

            if (WillConsumeHeld(owner.Pack, recipe.First, recipe.Cost, isMila) ||
                WillConsumeHeld(owner.Pack, recipe.Second, recipe.Extra, isMila))
            {
                return TransferResult.Busy;
            }

            return TransferResult.Done;
        }

        public TransferResult Assemble(int index, bool isMila, bool isTogether)
        {
            TransferResult result = CheckRecipe(index, isMila, isTogether);

            if (result != TransferResult.Done)
            {
                return result;
            }

            Bag pack = GetPerson(isMila).Pack;

            if (Workshop.Recipes[index].TryMake(pack) == false)
            {
                return TransferResult.Missing;
            }

            return TransferResult.Done;
        }

        private bool WillConsumeHeld(Bag pack, Item item, int cost, bool isMila)
        {
            if (cost <= 0 || IsReservedForUse(item, isMila) == false)
            {
                return false;
            }

            int available = pack.Count(item) - cost;
            if (isMila && available < Craft.Reserved(item))
            {
                return true;
            }

            return available <= 0 || available < Cooking.Reserved(item, isMila);
        }
    }
}

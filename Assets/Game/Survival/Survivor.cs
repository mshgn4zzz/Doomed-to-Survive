namespace Landing.Survival
{
    public class Survivor
    {
        public Bag Pack { get; } = new Bag();
        public Vitals Body { get; } = new Vitals();

        public bool TryHeal(Vitals target)
        {
            if (Body.IsDown || target.IsDown)
            {
                return false;
            }

            return target.TryUse(Pack, Item.Bandage) || target.TryUse(Pack, Item.Medkit);
        }

        public bool TryChooseCare(out Item selection)
        {
            selection = default;

            if (Body.IsDown)
            {
                return false;
            }

            if (Body.Bleeding > 0 || Body.Health < 50)
            {
                if (TryChoose(Item.Bandage, Item.Medkit, out selection))
                {
                    return true;
                }
            }

            if (Body.Poison > 0 && TryChoose(Item.Tablets, Item.Medkit, out selection))
            {
                return true;
            }

            if (Body.Water <= 32 && Pack.Count(Item.Water) > 0)
            {
                selection = Item.Water;
                return true;
            }

            return Body.Food <= 32 && TryChoose(Item.Stew, Item.Milk, out selection);
        }

        public bool TryCareForSelf()
        {
            return TryChooseCare(out Item selection) && Body.TryUse(Pack, selection);
        }

        private bool TryChoose(Item first, Item second, out Item selection)
        {
            if (Pack.Count(first) > 0)
            {
                selection = first;
                return true;
            }

            selection = second;
            return Pack.Count(second) > 0;
        }
    }
}

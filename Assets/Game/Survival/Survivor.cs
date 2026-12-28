namespace Landing.Survival
{
    public class Survivor
    {
        private const float MealThreshold = 32;
        private const float CareThreshold = 50;

        public Bag Pack { get; } = new Bag();
        public Vitals Body { get; } = new Vitals();

        public bool TryChooseCare(out Item selection)
        {
            selection = default;

            if (Body.IsDown)
            {
                return false;
            }

            if (TryChooseRemedy(Body, CareThreshold, out selection))
            {
                return true;
            }

            bool isHungry = Body.Food <= MealThreshold;
            bool isThirsty = Body.Water <= MealThreshold;
            return TryPickRation(Body, isHungry, isThirsty, out selection);
        }

        public bool TryCareForSelf()
        {
            return TryChooseCare(out Item selection) && Body.TryUse(Pack, selection);
        }

        public bool TryChooseRemedy(Vitals patient, float threshold, out Item choice)
        {
            choice = default;

            if (Body.IsDown || patient.IsDown)
            {
                return false;
            }

            bool isBleeding = patient.Bleeding > 0;
            bool isPoisoned = patient.Poison > 0;
            bool isWounded = patient.Health < threshold || isBleeding;

            if (isPoisoned && isBleeding == false && Pack.Count(Item.Tablets) > 0)
            {
                choice = Item.Tablets;
                return true;
            }

            if (isBleeding && Pack.Count(Item.Dressing) > 0)
            {
                choice = Item.Dressing;
                return true;
            }

            if (isWounded && TryChoose(Item.Bandage, Item.Dressing, out choice))
            {
                return true;
            }

            if (isPoisoned && Pack.Count(Item.Tablets) > 0)
            {
                choice = Item.Tablets;
                return true;
            }

            choice = Item.Medkit;
            return (isWounded || isPoisoned) && Pack.Count(choice) > 0;
        }

        public long CountMeals()
        {
            return (long)Pack.Count(Item.Stew) + Pack.Count(Item.Broth) +
                Pack.Count(Item.Milk) + Pack.Count(Item.SweetDrink);
        }

        public long CountDrinks()
        {
            return (long)Pack.Count(Item.Water) + Pack.Count(Item.Broth) + Pack.Count(Item.SweetDrink);
        }

        public bool TryPickRation(Vitals patient, bool isHungry, bool isThirsty, out Item item)
        {
            item = default;

            if (Body.IsDown || patient.IsDown || isHungry == false && isThirsty == false)
            {
                return false;
            }

            if (isHungry && isThirsty && Pack.Count(Item.Broth) > 0)
            {
                item = Item.Broth;
                return true;
            }

            if (isThirsty && (isHungry == false || patient.Water <= patient.Food + 4))
            {
                if (TryChooseDrink(patient, out item))
                {
                    return true;
                }
            }

            if (isHungry)
            {
                if (TryChoose(Item.Stew, Item.Broth, out item) || TryChoose(Item.Milk, Item.SweetDrink, out item))
                {
                    return true;
                }
            }

            return isThirsty && TryChooseDrink(patient, out item);
        }

        private bool TryChooseDrink(Vitals patient, out Item item)
        {
            if (patient.Stamina < 45 && Pack.Count(Item.SweetDrink) > 0)
            {
                item = Item.SweetDrink;
                return true;
            }

            if (TryChoose(Item.Water, Item.SweetDrink, out item))
            {
                return true;
            }

            item = Item.Broth;
            return Pack.Count(item) > 0;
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

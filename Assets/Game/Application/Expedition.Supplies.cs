using System;
using Landing.Combat;
using Landing.Survival;

namespace Landing.Application
{
    public partial class Expedition
    {
        private const int ProvisionThreshold = 29;
        private const float UrgentWeight = .13f;
        private const float UsefulWeight = .34f;

        public bool IsShortOfAmmo()
        {
            Weapon gun = Arms.Current;
            return gun.IsMelee == false && Player.Pack.Count(gun.Ammo) <= gun.Capacity / 2;
        }

        public int GetSpareRounds()
        {
            Weapon gun = Arms.Current;

            if (gun.IsMelee)
            {
                return 0;
            }

            int stock = Mila.Pack.Count(gun.Ammo);

            int magazine = PartnerArms.GetReserveSize(gun.Ammo);
            return Math.Max(0, stock - magazine);
        }

        public bool CanShareAmmo()
        {
            return IsShortOfAmmo() && GetSpareRounds() > 0 && IsPairStanding();
        }

        public bool TryShareAmmo()
        {
            if (CanShareAmmo() == false)
            {
                return false;
            }

            Weapon weapon = Arms.Current;
            int count = Math.Min(weapon.Capacity, GetSpareRounds());
            if (Mila.Pack.TrySend(Player.Pack, weapon.Ammo, count) == false)
            {
                return false;
            }

            History.Remember(SharedMoment.OfferedRounds);
            return true;
        }

        public bool TryChooseProvision(out Item food)
        {
            food = default;

            if (IsPairStanding() == false)
            {
                return false;
            }

            bool isHungry = IsHungryWithoutFood() && Mila.CountMeals() > 1;
            bool isThirsty = IsThirstyWithoutWater() && Mila.CountDrinks() > 1;

            if (Mila.TryPickRation(Player.Body, isHungry, isThirsty, out food) == false)
            {
                return false;
            }

            if (food == Item.Broth || food == Item.SweetDrink)
            {
                if (Mila.CountMeals() < 2 || Mila.CountDrinks() < 2)
                {
                    if (isHungry && Mila.Pack.Count(Item.Stew) > 0)
                    {
                        food = Item.Stew;
                    }
                    else if (isHungry && Mila.Pack.Count(Item.Milk) > 0)
                    {
                        food = Item.Milk;
                    }
                    else if (isThirsty && Mila.Pack.Count(Item.Water) > 0)
                    {
                        food = Item.Water;
                    }
                    else
                    {
                        return false;
                    }
                }
            }

            return IsReservedForUse(food, true) == false;
        }

        public bool TryShareProvision(out Item food)
        {
            if (TryChooseProvision(out food) == false || Mila.Pack.TrySend(Player.Pack, food, 1) == false)
            {
                return false;
            }

            if (food == Item.Water || food == Item.SweetDrink)
            {
                History.Remember(SharedMoment.OfferedWater);
            }
            else
            {
                History.Remember(SharedMoment.OfferedFood);
            }

            return true;
        }

        public bool TryChooseTreatment(out Item remedy)
        {
            remedy = default;

            if (IsPairStanding() == false)
            {
                return false;
            }

            return Mila.TryChooseRemedy(Player.Body, 51, out remedy);
        }

        public float GetSupplyWeight(Item item)
        {
            Vitals player = Player.Body;
            Vitals mila = Mila.Body;

            switch (item)
            {
                case Item.Medkit:
                case Item.Bandage:
                case Item.Dressing:
                case Item.Tablets:
                    if ((NeedsRemedy(mila, item) && Mila.Pack.Count(item) == 0) ||
                        (NeedsRemedy(player, item) && TryChooseTreatment(out _) == false))
                    {
                        return UrgentWeight;
                    }

                    break;

                case Item.Broth:
                case Item.SweetDrink:
                    if (mila.Water <= 32 || mila.Food <= 32 || IsHungryWithoutFood() || IsThirstyWithoutWater())
                    {
                        return UsefulWeight;
                    }

                    break;

                case Item.Water:
                    if (mila.Water <= 32 || IsThirstyWithoutWater())
                    {
                        return UsefulWeight;
                    }

                    break;

                case Item.Milk:
                case Item.Stew:
                    if (mila.Food <= 32 || IsHungryWithoutFood())
                    {
                        return UsefulWeight;
                    }

                    break;

                case Item.PistolRounds:
                case Item.RifleRounds:
                case Item.Shells:
                    if (item == PartnerArms.Current.Ammo && Ammunition == 0 && Mila.Pack.Count(item) == 0)
                    {
                        return UrgentWeight;
                    }

                    if (IsShortOfAmmo() && Arms.Current.Ammo == item && GetSpareRounds() == 0)
                    {
                        return UsefulWeight;
                    }

                    break;
            }

            return 1;
        }

        private bool NeedsRemedy(Vitals body, Item item)
        {
            if (body.Poison > 0 && (item == Item.Tablets || item == Item.Medkit))
            {
                return true;
            }

            return (body.Health < 51 || body.Bleeding > 0) && item != Item.Tablets;
        }

        private bool IsHungryWithoutFood()
        {
            return Player.Body.Food <= ProvisionThreshold && Player.CountMeals() == 0;
        }

        private bool IsThirstyWithoutWater()
        {
            return Player.Body.Water <= ProvisionThreshold && Player.CountDrinks() == 0;
        }

        private bool IsPairStanding()
        {
            return Player.Body.IsDown == false && Mila.Body.IsDown == false;
        }
    }
}

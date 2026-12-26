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

            if (IsThirstyWithoutWater() && Mila.Pack.Count(Item.Water) > 1)
            {
                food = Item.Water;
                return true;
            }

            if (IsHungryWithoutFood() && Mila.Pack.Count(Item.Stew) + Mila.Pack.Count(Item.Milk) > 1)
            {
                food = Item.Stew;

                if (Mila.Pack.Count(food) < 1)
                {
                    food = Item.Milk;
                }

                return true;
            }

            return false;
        }

        public bool TryShareProvision(out Item food)
        {
            if (TryChooseProvision(out food) == false || Mila.Pack.TrySend(Player.Pack, food, 1) == false)
            {
                return false;
            }

            if (food == Item.Water)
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

            Vitals target = Player.Body;
            bool isWounded = target.Health < 51 || target.Bleeding > 0;
            bool isPoisoned = target.Poison > 0;

            if (isWounded && Mila.Pack.Count(Item.Bandage) > 0)
            {
                remedy = Item.Bandage;
                return true;
            }

            if (isPoisoned && Mila.Pack.Count(Item.Tablets) > 0)
            {
                remedy = Item.Tablets;
                return true;
            }

            remedy = Item.Medkit;
            return (isWounded || isPoisoned) && Mila.Pack.Count(remedy) > 0;
        }

        public bool TryTendPartner(out Item remedy)
        {
            if (TryChooseTreatment(out remedy) == false || Player.Body.TryUse(Mila.Pack, remedy) == false)
            {
                return false;
            }

            History.Remember(SharedMoment.TookCare);
            return true;
        }

        public float GetSupplyWeight(Item item)
        {
            Vitals player = Player.Body;
            Vitals mila = Mila.Body;

            switch (item)
            {
                case Item.Medkit:
                case Item.Bandage:
                case Item.Tablets:
                    if ((NeedsRemedy(mila, item) && Mila.Pack.Count(item) == 0) ||
                        (NeedsRemedy(player, item) && TryChooseTreatment(out _) == false))
                    {
                        return UrgentWeight;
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
            if (body.Poison > 0 && item != Item.Bandage)
            {
                return true;
            }

            return (body.Health < 51 || body.Bleeding > 0) && item != Item.Tablets;
        }

        private bool IsHungryWithoutFood()
        {
            return Player.Body.Food <= ProvisionThreshold &&
                Player.Pack.Count(Item.Stew) + Player.Pack.Count(Item.Milk) == 0;
        }

        private bool IsThirstyWithoutWater()
        {
            return Player.Body.Water <= ProvisionThreshold && Player.Pack.Count(Item.Water) == 0;
        }

        private bool IsPairStanding()
        {
            return Player.Body.IsDown == false && Mila.Body.IsDown == false;
        }
    }
}

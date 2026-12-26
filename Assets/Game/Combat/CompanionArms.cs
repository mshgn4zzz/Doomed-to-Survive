using Landing.Survival;

namespace Landing.Combat
{
    public class CompanionArms
    {
        private const float Near = 5.3f;
        private const float Far = 8.6f;
        private readonly Loadout _kit = new Loadout();

        public CompanionArms()
        {
            Current = _kit.Get(WeaponId.Pistol);
        }

        public Weapon Current { get; private set; }
        public bool IsCarbineAvailable { get; private set; }

        public bool IsCarbineEquipped()
        {
            return Current.Id == WeaponId.Carbine;
        }

        public bool TryTakeCarbine()
        {
            if (IsCarbineAvailable)
            {
                return false;
            }

            IsCarbineAvailable = true;
            Current = _kit.Get(WeaponId.Carbine);
            return true;
        }

        public bool TrySwitch(Bag reserve, float range)
        {
            if (IsCarbineAvailable == false)
            {
                return false;
            }

            Weapon pistol = _kit.Get(WeaponId.Pistol);
            Weapon carbine = _kit.Get(WeaponId.Carbine);
            Weapon next = Current;

            if (range > Far)
            {
                next = carbine;
            }
            else if (range < Near)
            {
                next = pistol;
            }

            if (next.Loaded == 0)
            {
                Weapon other = pistol;

                if (next == pistol)
                {
                    other = carbine;
                }

                if (other.Loaded > 0 || reserve.Count(next.Ammo) == 0 && reserve.Count(other.Ammo) > 0)
                {
                    next = other;
                }
            }

            if (Current == next)
            {
                return false;
            }

            Current = next;
            return true;
        }

        public int GetReserveSize(Item ammo)
        {
            if (ammo == Item.PistolRounds)
            {
                return _kit.Get(WeaponId.Pistol).Capacity;
            }

            if (ammo == Item.RifleRounds && IsCarbineAvailable)
            {
                return _kit.Get(WeaponId.Carbine).Capacity;
            }

            return 0;
        }
    }
}

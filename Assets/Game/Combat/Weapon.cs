using System;
using Landing.Survival;

namespace Landing.Combat
{
    public class Weapon
    {
        private readonly float[] _pattern;

        public Weapon(WeaponId id, Item ammo, int capacity, int damage, float interval, float reload,
            float spread, float climb, float[] pattern, int pellets = 1, bool isAutomatic = false)
        {
            if (capacity <= 0 || interval <= 0 || reload <= 0 || pattern == null || pattern.Length == 0)
            {
                throw new ArgumentException("Weapon needs a valid magazine, timing and recoil pattern.");
            }

            Id = id;
            Ammo = ammo;
            Capacity = capacity;
            Loaded = capacity;
            Damage = damage;
            Interval = interval;
            Reload = reload;
            Spread = spread;
            Climb = climb;
            Pellets = pellets;
            IsAutomatic = isAutomatic;
            Reach = 82;
            _pattern = pattern;
        }

        public Weapon(WeaponId id, int damage, float interval, float reach, float cost)
        {
            if (reach <= 0 || cost <= 0 || interval <= 0)
            {
                throw new ArgumentException("Invalid melee profile.");
            }

            Id = id;
            Damage = damage;
            Interval = interval;
            Reach = reach;
            Cost = cost;
            IsMelee = true;
        }

        public WeaponId Id { get; }
        public bool IsAutomatic { get; }
        public bool IsMelee { get; }
        public Item Ammo { get; }
        public int Capacity { get; }
        public int Loaded { get; private set; }
        public int Damage { get; }
        public int Pellets { get; }
        public float Interval { get; }
        public float Reload { get; }
        public float Reach { get; }
        public float Spread { get; }
        public float Climb { get; }
        public float Cost { get; }

        public float GetReloadDuration()
        {
            if (Id == WeaponId.Pump || Loaded == 0)
            {
                return Reload;
            }

            return Reload * .84f;
        }

        public float GetHeavyInterval()
        {
            return Interval * 1.35f + .17f;
        }

        public float GetHeavyReach()
        {
            return Reach + .26f;
        }

        public float GetHeavyDamage()
        {
            return Damage * 2.05f;
        }

        public Kick GetKick(int step)
        {
            if (IsMelee)
            {
                return default;
            }

            return new Kick(_pattern[step % _pattern.Length], Climb * Math.Max(.54f, 1 - step * .055f));
        }

        public bool TryFire()
        {
            if (Loaded <= 0)
            {
                return false;
            }

            Loaded--;
            return true;
        }

        public CycleEvent AdvanceFeed(Bag reserve, float before, float phase, bool isDry)
        {
            CycleEvent signal = CycleEvent.None;
            float feed = WeaponCycle.InsertPoint;

            if (isDry)
            {
                feed = WeaponCycle.ChamberPoint;
            }

            if (before < WeaponCycle.InsertPoint && phase >= WeaponCycle.InsertPoint && GetLoadAmount(reserve) > 0)
            {
                signal = CycleEvent.Insert;
            }

            if (before < feed && phase >= feed && Load(reserve, false) > 0)
            {
                signal |= CycleEvent.Loaded;

                if (isDry)
                {
                    signal |= CycleEvent.Chamber;
                }
            }

            return signal;
        }

        public int GetLoadAmount(Bag bag)
        {
            int wanted = Capacity - Loaded;

            if (Id == WeaponId.Pump)
            {
                wanted = Math.Min(1, wanted);
            }

            return Math.Min(wanted, bag.Count(Ammo));
        }

        public int Load(Bag bag, bool isDropped)
        {
            int amount = GetLoadAmount(bag);

            if (bag.TryRemove(Ammo, amount) == false)
            {
                return 0;
            }

            if (isDropped == false)
            {
                Loaded += amount;
            }

            return amount;
        }
    }
}

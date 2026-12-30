using System.Collections.Generic;

namespace Landing.Combat
{
    public partial class CompanionArms
    {
        private readonly Dictionary<WeaponId, Weapon> _loans = new Dictionary<WeaponId, Weapon>();
        private bool _isOwnCarbineReady;

        public bool IsCarrying(WeaponId id)
        {
            return _loans.ContainsKey(id);
        }

        public bool CanExchange(WeaponCycle player, WeaponId id, bool isReturning)
        {
            if (IsReloading || player.Action != WeaponMotion.Ready || (uint)id >= player.Kit.Size)
            {
                return false;
            }

            Loadout kit = player.Kit;
            if (isReturning)
            {
                return kit.IsOwned(id) == false && _loans.TryGetValue(id, out Weapon current) &&
                    current == kit.Get(id);
            }

            return kit.IsOwned(id) && IsCarrying(id) == false && kit.GetNextOwned(id, 1) != id;
        }

        public bool TryExchange(WeaponCycle player, WeaponId id, bool isReturning)
        {
            if (CanExchange(player, id, isReturning) == false)
            {
                return false;
            }

            Weapon weapon = player.Kit.Get(id);
            if (isReturning)
            {
                _loans.Remove(id);
                IsCarbineAvailable = _isOwnCarbineReady || IsCarrying(WeaponId.Carbine);
                player.Kit.SetOwned(id, true);
                if (weapon == Current)
                {
                    if (id == WeaponId.Carbine && _isOwnCarbineReady)
                    {
                        Current = _kit.Get(id);
                    }
                    else
                    {
                        Current = GetFirearm(WeaponId.Pistol);
                    }
                }

                return true;
            }

            if (player.Current == weapon && player.TryEquip(player.Kit.GetNextOwned(id, 1)) == false)
            {
                return false;
            }

            player.Kit.SetOwned(id, false);
            _loans.Add(id, weapon);
            IsCarbineAvailable = _isOwnCarbineReady || IsCarrying(WeaponId.Carbine);
            if (id == WeaponId.Pistol || id == WeaponId.Carbine)
            {
                Current = weapon;
            }

            return true;
        }

        private Weapon GetFirearm(WeaponId id)
        {
            if (_loans.TryGetValue(id, out Weapon loan))
            {
                return loan;
            }

            return _kit.Get(id);
        }
    }
}

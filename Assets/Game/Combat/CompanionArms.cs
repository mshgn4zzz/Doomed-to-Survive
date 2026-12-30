using System;
using Landing.Survival;

namespace Landing.Combat
{
    public partial class CompanionArms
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
        public bool IsDryReload { get; private set; }
        public float ReloadPhase { get; private set; }
        public bool IsReloading => ReloadPhase > 0 && ReloadPhase < 1;

        public bool IsPistolEmpty()
        {
            return GetFirearm(WeaponId.Pistol).Loaded == 0;
        }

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

            CancelReload();
            _isOwnCarbineReady = true;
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

            Weapon pistol = GetFirearm(WeaponId.Pistol);
            Weapon carbine = GetFirearm(WeaponId.Carbine);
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

            CancelReload();
            Current = next;
            return true;
        }

        public void CancelReload()
        {
            ReloadPhase = 0;
            IsDryReload = false;
        }

        public CycleEvent AdvanceReload(Survivor owner, float seconds)
        {
            bool isBlocked = owner.Body.IsDown || owner.Body.Stun > 0;
            if (isBlocked || IsReloading == false && Current.GetLoadAmount(owner.Pack) == 0)
            {
                CancelReload();
                return CycleEvent.None;
            }

            if (seconds <= 0)
            {
                return CycleEvent.None;
            }

            if (IsReloading == false)
            {
                ReloadPhase = 0;
                IsDryReload = Current.Loaded == 0;
            }

            float duration = 1.62f;
            if (IsCarbineEquipped())
            {
                duration = 2.13f;
            }

            if (IsDryReload == false)
            {
                duration *= .84f;
            }

            float before = ReloadPhase;
            ReloadPhase = Math.Min(1, before + seconds / (duration * owner.Body.GetReloadScale()));
            CycleEvent result = Current.AdvanceFeed(owner.Pack, before, ReloadPhase, IsDryReload);
            if (before < WeaponCycle.WithdrawPoint && ReloadPhase >= WeaponCycle.WithdrawPoint)
            {
                result |= CycleEvent.Withdraw;
            }

            return result;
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

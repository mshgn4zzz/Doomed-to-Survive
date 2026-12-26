using System;
using Landing.Survival;

namespace Landing.Combat
{
    public class WeaponCycle
    {
        public const float HeavyCostScale = 1.72f;
        private const float ResetPatternAfter = .39f;
        private const float ShoveCost = 16;
        private readonly Survivor _owner;
        private float _elapsed;
        private float _length;
        private float _sinceFire;
        private float _carry;
        private bool _isContactPending;
        private bool _isDropPending;
        private int _step;

        public WeaponCycle(Survivor owner, Loadout kit)
        {
            _owner = owner;
            Kit = kit;
            Current = kit.Get(WeaponId.Pistol);
        }

        public Loadout Kit { get; }
        public Weapon Current { get; private set; }
        public WeaponMotion Action { get; private set; }
        public Kick LastKick { get; private set; }
        public int Dropped { get; private set; }
        public int SwingCount { get; private set; }

        public float GetPhase()
        {
            if (_length <= 0)
            {
                return 0;
            }

            return Math.Min(_elapsed / _length, 1);
        }

        public bool TryEquip(WeaponId id)
        {
            if (_owner.Body.IsDown || id == Current.Id || IsAttacking())
            {
                return false;
            }

            _step = 0;
            Current = Kit.Get(id);
            StartMotion(WeaponMotion.Draw, .285f);
            return true;
        }

        public bool TryFire()
        {
            if (Action == WeaponMotion.Reload && Current.Id == WeaponId.Pump && Current.Loaded > 0)
            {
                Cancel();
            }

            if (_owner.Body.IsDown || Action != WeaponMotion.Ready || Current.TryFire() == false)
            {
                return false;
            }

            LastKick = Current.GetKick(_step++);
            _sinceFire = 0;
            float length = Current.Interval;

            if (Current.IsAutomatic)
            {
                length = Math.Max(.01f, length - _carry);
            }

            StartMotion(WeaponMotion.Fire, length);
            return true;
        }

        public bool TryReload(float roll)
        {
            if (_owner.Body.IsDown || Current.IsMelee || Action != WeaponMotion.Ready ||
                Current.GetLoadAmount(_owner.Pack) == 0)
            {
                return false;
            }

            StartMotion(WeaponMotion.Reload, Current.Reload * _owner.Body.GetReloadScale());
            _isDropPending = Current.Id != WeaponId.Pump && _owner.Body.Rest < 18 && roll < .32f;
            return true;
        }

        public bool TryStrike(WeaponMotion move)
        {
            if (move != WeaponMotion.Heavy && move != WeaponMotion.Quick && move != WeaponMotion.Shove)
            {
                return false;
            }

            bool isShove = move == WeaponMotion.Shove;

            if (isShove == false && Current.IsMelee == false)
            {
                return false;
            }

            if (Action != WeaponMotion.Ready && (isShove == false || Action != WeaponMotion.Reload))
            {
                return false;
            }

            float price = Current.Cost;
            float length = Current.Interval;

            if (isShove)
            {
                price = ShoveCost;
                length = .49f;
            }
            else if (move == WeaponMotion.Heavy)
            {
                price *= HeavyCostScale;
                length = Current.GetHeavyInterval();
            }

            if (_owner.Body.TryExert(price) == false)
            {
                return false;
            }

            SwingCount++;
            StartMotion(move, length / _owner.Body.GetEnergyFactor());
            _isContactPending = true;
            return true;
        }

        public CycleEvent Advance(float seconds)
        {
            _sinceFire += seconds;
            _carry = 0;

            if (_sinceFire > ResetPatternAfter)
            {
                _step = 0;
            }

            if (_owner.Body.IsDown)
            {
                Cancel();
                return CycleEvent.None;
            }

            if (Action == WeaponMotion.Ready)
            {
                return CycleEvent.None;
            }

            float before = GetPhase();
            _elapsed += seconds;
            float phase = GetPhase();
            CycleEvent signal = CycleEvent.None;

            if (_isContactPending && phase >= GetContactPoint())
            {
                _isContactPending = false;
                signal |= CycleEvent.Strike;
            }

            if (Action == WeaponMotion.Fire && Current.Id == WeaponId.Pump && before < .42f && phase >= .42f)
            {
                signal |= CycleEvent.Pumped;
            }

            if (Action == WeaponMotion.Reload && before < .58f && phase >= .58f)
            {
                signal |= CycleEvent.Insert;
            }

            if (phase < 1 || signal.HasFlag(CycleEvent.Strike))
            {
                return signal;
            }

            if (Action == WeaponMotion.Reload)
            {
                int amount = Current.Load(_owner.Pack, _isDropPending);

                if (amount > 0)
                {
                    if (_isDropPending)
                    {
                        signal |= CycleEvent.Dropped;
                        Dropped = amount;
                    }
                    else
                    {
                        signal |= CycleEvent.Loaded;
                    }
                }

                if (Current.Id == WeaponId.Pump && Current.GetLoadAmount(_owner.Pack) > 0)
                {
                    _elapsed = 0;
                    return signal;
                }
            }

            if (Action == WeaponMotion.Fire)
            {
                _carry = Math.Clamp(_elapsed - _length, 0, .04f);
            }

            Cancel();
            return signal;
        }

        public void Cancel()
        {
            Action = WeaponMotion.Ready;
            _length = 0;
            _elapsed = 0;
            _isDropPending = false;
            _isContactPending = false;
        }

        public bool IsAttacking()
        {
            return Action == WeaponMotion.Quick || Action == WeaponMotion.Heavy ||
                Action == WeaponMotion.Shove || Action == WeaponMotion.Fire;
        }

        public float GetContactPoint()
        {
            switch (Action)
            {
                case WeaponMotion.Shove:
                    return .32f;

                case WeaponMotion.Heavy:
                    return .63f;

                default:
                    return .43f;
            }
        }

        public float GetStrikeDamage()
        {
            switch (Action)
            {
                case WeaponMotion.Shove:
                    return 12;

                case WeaponMotion.Heavy:
                    return Current.GetHeavyDamage();

                default:
                    return Current.Damage;
            }
        }

        public float GetImpulse()
        {
            if (Action == WeaponMotion.Shove)
            {
                return 9.2f;
            }

            float strength = 1.9f;

            if (Current.Id == WeaponId.Pipe)
            {
                strength = 4.3f;
            }

            if (Action == WeaponMotion.Heavy)
            {
                strength += 3.4f;
            }

            return strength;
        }

        private void StartMotion(WeaponMotion action, float length)
        {
            Cancel();
            Action = action;
            _length = length;
        }
    }
}

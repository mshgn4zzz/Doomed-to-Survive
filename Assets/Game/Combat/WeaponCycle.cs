using System;
using Landing.Survival;

namespace Landing.Combat
{
    public class WeaponCycle
    {
        public const float HeavyCostScale = 1.72f;
        public const float WithdrawPoint = .162f;
        public const float InsertPoint = .68f;
        public const float ChamberPoint = .836f;
        public const float PumpPoint = .46f;
        private const float ResetPatternAfter = .39f;
        private const float ShoveCost = 16;
        private readonly Survivor _owner;
        private float _elapsed;
        private float _length;
        private float _sinceFire;
        private float _carry;
        private float _resistance;
        private bool _isContactPending;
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
        public bool IsDryReload { get; private set; }
        public bool IsDropping { get; private set; }
        public bool IsFirstShell { get; private set; }
        public bool IsLastShell { get; private set; }
        public bool IsRebounding { get; private set; }
        public bool IsSolidHit { get; private set; }
        public float ImpactPhase { get; private set; }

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

            StartMotion(WeaponMotion.Reload, Current.GetReloadDuration() * _owner.Body.GetReloadScale());
            IsDropping = Current.Id != WeaponId.Pump && _owner.Body.Rest < 18 && roll < .32f;
            IsDryReload = Current.Id != WeaponId.Pump && Current.Loaded == 0;
            IsFirstShell = Current.Id == WeaponId.Pump;
            IsLastShell = IsFirstShell && CheckLastShell();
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
                length = .44f;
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

            if (_resistance > 0)
            {
                float held = Math.Min(seconds, _resistance);
                seconds -= held;
                _resistance -= held;
            }

            float before = GetPhase();
            _elapsed += seconds;
            float phase = GetPhase();
            CycleEvent signal = CycleEvent.None;

            if (_isContactPending && before < GetSwingPoint() && phase >= GetSwingPoint())
            {
                signal |= CycleEvent.Swing;
            }

            if (_isContactPending && phase >= GetContactPoint())
            {
                _isContactPending = false;
                signal |= CycleEvent.Strike;
            }

            if (Action == WeaponMotion.Fire && Current.Id == WeaponId.Pump &&
                before < PumpPoint && phase >= PumpPoint)
            {
                signal |= CycleEvent.Pumped;
            }

            if (Action == WeaponMotion.Reload)
            {
                signal |= AdvanceReload(before, phase);
            }

            if (phase < 1 || signal.HasFlag(CycleEvent.Strike))
            {
                return signal;
            }

            if (Action == WeaponMotion.Reload && Current.Id == WeaponId.Pump &&
                Current.GetLoadAmount(_owner.Pack) > 0)
            {
                _elapsed = Math.Clamp(_elapsed - _length, 0, _length * .18f);
                IsFirstShell = false;
                IsLastShell = CheckLastShell();
                return signal;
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
            IsDryReload = false;
            IsDropping = false;
            IsFirstShell = false;
            IsLastShell = false;
            IsRebounding = false;
            IsSolidHit = false;
            ImpactPhase = 0;
            _isContactPending = false;
            _resistance = 0;
        }

        public bool IsAttacking()
        {
            return Action == WeaponMotion.Quick || Action == WeaponMotion.Heavy ||
                Action == WeaponMotion.Shove || Action == WeaponMotion.Fire;
        }

        public float GetSwingPoint()
        {
            float point = GetContactPoint();
            float lead = Math.Min(.138f, _length * .24f);

            if (Action == WeaponMotion.Shove || Current.Id == WeaponId.Knife)
            {
                lead *= .81f;
            }

            return Math.Max(0, point - lead / Math.Max(.001f, _length));
        }

        public float GetContactPoint()
        {
            if (Action == WeaponMotion.Shove)
            {
                return .337f;
            }

            if (Action == WeaponMotion.Heavy)
            {
                switch (Current.Id)
                {
                    case WeaponId.Knife:
                        return .47f;

                    case WeaponId.Pipe:
                        return .528f;

                    default:
                        return .562f;
                }
            }

            if (Current.Id == WeaponId.Knife)
            {
                return .34f;
            }

            return .43f;
        }

        public float GetStrikeThreshold()
        {
            if (Action == WeaponMotion.Shove)
            {
                return .55f;
            }

            if (Action == WeaponMotion.Heavy)
            {
                switch (Current.Id)
                {
                    case WeaponId.Knife:
                        return .86f;

                    case WeaponId.Pipe:
                        return .36f;

                    default:
                        return .54f;
                }
            }

            if (Current.Id == WeaponId.Knife)
            {
                return .73f;
            }

            return .61f;
        }

        public void RegisterImpact(bool isSolid = false)
        {
            if (IsRebounding || _isContactPending || IsAttacking() == false || Action == WeaponMotion.Fire)
            {
                return;
            }

            ImpactPhase = GetPhase();
            IsRebounding = true;
            IsSolidHit = isSolid;

            switch (Action)
            {
                case WeaponMotion.Shove:
                    _resistance = .036f;
                    return;

                case WeaponMotion.Heavy:
                    _resistance = .065f;
                    break;

                case WeaponMotion.Quick:
                    _resistance = .034f;
                    break;
            }

            if (Current.Id == WeaponId.Knife)
            {
                _resistance *= .56f;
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

        private CycleEvent AdvanceReload(float before, float phase)
        {
            CycleEvent signal = CycleEvent.None;

            if (before < WithdrawPoint && phase >= WithdrawPoint && Current.Id != WeaponId.Pump)
            {
                signal = CycleEvent.Withdraw;
            }

            if (IsDropping)
            {
                if (phase >= 1)
                {
                    Dropped = Current.Load(_owner.Pack, true);

                    if (Dropped > 0)
                    {
                        signal |= CycleEvent.Dropped;
                    }
                }

                return signal;
            }

            float feed = InsertPoint;

            if (IsDryReload)
            {
                feed = ChamberPoint;
            }

            if (before < InsertPoint && phase >= InsertPoint && Current.GetLoadAmount(_owner.Pack) > 0)
            {
                signal |= CycleEvent.Insert;
            }

            if (before < feed && phase >= feed && Current.Load(_owner.Pack, false) > 0)
            {
                signal |= CycleEvent.Loaded;

                if (IsDryReload)
                {
                    signal |= CycleEvent.Chamber;
                }
            }

            return signal;
        }

        private bool CheckLastShell()
        {
            return Current.Loaded >= Current.Capacity - 1 || _owner.Pack.Count(Current.Ammo) <= 1;
        }

        private void StartMotion(WeaponMotion action, float length)
        {
            Cancel();
            Action = action;
            _length = length;
        }
    }
}

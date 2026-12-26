using System;

namespace Landing.Behaviour
{
    public class Predator
    {
        public const float RamReach = 9.1f;
        public const float RamSpeed = 12.8f;
        public const float RamRadius = .86f;
        public const float RamPreparation = .88f;
        public const float PulsePreparation = 1.14f;
        public const float EchoPreparation = 1.09f;
        public const float HookPreparation = .56f;
        public const float HookReach = 2.23f;
        public const float HookDamage = 24;
        private const float ArcHeight = 1.07f;
        private const float RushHeight = .49f;
        private const float HookTrigger = 1.65f;
        private const float HookArcCosine = .25f;
        private const float HookCooldown = .92f;
        private const float PulseCooldown = 2.45f;
        private const float RamCooldown = 1.32f;
        private const float CollisionStun = 1.65f;
        private const float KnockbackThreshold = 4;
        private const float CriticalStagger = 28;
        private float _alert;
        private float _recovery;
        private float _stun;
        private float _telegraph;
        private AttackKind _strike;

        public Predator(Breed breed)
        {
            Kind = breed;
            Health = 215;

            if (breed == Breed.Announcer)
            {
                Health = 138;
            }

            Maximum = Health;
        }

        public Breed Kind { get; }
        public Tactic State { get; private set; }
        public float Health { get; private set; }
        public float Maximum { get; }
        public AttackKind Pending => _strike;
        public float TimeToStrike => _telegraph;
        public bool IsDead { get; private set; }

        public bool IsCalling()
        {
            return _strike == AttackKind.Pulse || _strike == AttackKind.Echo;
        }

        public bool CanReachWithHook(float range, float alignment, float elevation = 0)
        {
            return range <= HookReach && alignment >= HookArcCosine && Math.Abs(elevation) < ArcHeight;
        }

        public void Hear(float distance, float loudness)
        {
            if (distance <= loudness && IsDead == false)
            {
                _alert = 5.2f;
            }
        }

        public bool Damage(float amount, bool isWeak, float impulse)
        {
            if (amount <= 0 || IsDead)
            {
                return false;
            }

            _alert = 6;
            bool isInterrupted = isWeak && IsCalling();
            float multiplier = GetMultiplier(isWeak, isInterrupted, impulse);
            Health = Math.Max(0, Health - amount * multiplier);

            if (Health == 0)
            {
                IsDead = true;
                State = Tactic.Dead;
                CancelStrike();
            }
            else if (isInterrupted)
            {
                Stagger(1.37f);
            }
            else if (impulse >= KnockbackThreshold || isWeak && amount >= CriticalStagger)
            {
                Stagger(.38f + .035f * impulse);
            }

            return true;
        }

        public void FinishRush(bool isCollision)
        {
            if (State != Tactic.Rush)
            {
                return;
            }

            if (isCollision)
            {
                Stagger(CollisionStun);
                return;
            }

            _recovery = RamCooldown;
            State = Tactic.Recover;
        }

        public bool CanStartRush(float distance)
        {
            return Kind == Breed.Porter && distance > HookTrigger && distance <= RamReach - 1.2f &&
                _stun <= 0 && _recovery <= 0;
        }

        public AttackKind Advance(float seconds, bool isSeeingTarget, float distance, float elevation = 0,
            bool isClear = true)
        {
            if (IsDead || State == Tactic.Rush)
            {
                return AttackKind.None;
            }

            _alert -= seconds;
            _stun -= seconds;
            _recovery -= seconds;

            if (isSeeingTarget)
            {
                _alert = 4;
            }

            if (_stun > 0)
            {
                State = Tactic.Stagger;
                return AttackKind.None;
            }

            if (_strike != AttackKind.None)
            {
                _telegraph -= seconds;

                if (_telegraph > 0)
                {
                    return AttackKind.None;
                }

                return Release();
            }

            if (_recovery > 0)
            {
                State = Tactic.Recover;
                return AttackKind.None;
            }

            if (isSeeingTarget == false)
            {
                State = Tactic.Roam;

                if (_alert > 0)
                {
                    State = Tactic.CheckNoise;
                }

                return AttackKind.None;
            }

            State = Tactic.Chase;

            float rise = Math.Abs(elevation);

            if (Kind == Breed.Porter && distance <= HookTrigger && rise < ArcHeight)
            {
                Begin(AttackKind.Hook, HookPreparation);
            }
            else if (isClear && CanStartRush(distance) && rise < RushHeight)
            {
                Begin(AttackKind.Ram, RamPreparation);
            }
            else if (Kind == Breed.Announcer && distance <= PulseFront.Reach - 1 && rise < PulseFront.Height)
            {
                Begin(AttackKind.Pulse, PulsePreparation);
            }

            return AttackKind.None;
        }

        private float GetMultiplier(bool isWeak, bool isInterrupted, float impulse)
        {
            if (isInterrupted)
            {
                return 3.35f;
            }

            if (isWeak)
            {
                return 2.25f;
            }

            if (_strike == AttackKind.Ram && impulse < KnockbackThreshold)
            {
                return .29f;
            }

            if (State == Tactic.Stagger && Kind == Breed.Porter)
            {
                return 1.42f;
            }

            return 1;
        }

        private void Stagger(float duration)
        {
            _stun = Math.Max(_stun, duration);
            State = Tactic.Stagger;
            CancelStrike();
        }

        private void Begin(AttackKind attack, float delay)
        {
            _strike = attack;
            _telegraph = delay;
            State = Tactic.Windup;
        }

        private void CancelStrike()
        {
            _strike = AttackKind.None;
            _telegraph = 0;
        }

        private AttackKind Release()
        {
            AttackKind hit = _strike;
            CancelStrike();

            switch (hit)
            {
                case AttackKind.Ram:
                    State = Tactic.Rush;
                    return hit;

                case AttackKind.Hook:
                    State = Tactic.Recover;
                    _recovery = HookCooldown;
                    return hit;

                case AttackKind.Pulse:
                    if (Health <= Maximum * .5f)
                    {
                        Begin(AttackKind.Echo, EchoPreparation);
                        return hit;
                    }

                    break;
            }

            State = Tactic.Recover;
            _recovery = PulseCooldown;
            return hit;
        }
    }
}

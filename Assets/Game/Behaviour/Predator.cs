using System;

namespace Landing.Behaviour
{
    public class Predator
    {
        private int _round;
        private float _alert;
        private float _recovery;
        private float _stun;
        private float _telegraph;
        private AttackKind _strike;

        public Predator(Breed breed)
        {
            Kind = breed;
            Health = 215;

            if (breed == Breed.Weaver)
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
        public bool IsDead { get; private set; }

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
            float multiplier = 1;

            if (isWeak)
            {
                multiplier = 2.25f;

                if (_strike == AttackKind.Web)
                {
                    multiplier = 3.35f;
                }
            }

            Health = Math.Max(0, Health - amount * multiplier);

            if (Health == 0)
            {
                IsDead = true;
                State = Tactic.Dead;
                _strike = AttackKind.None;
            }
            else if (impulse >= 4 || (isWeak && amount >= 28))
            {
                _stun = .38f + .035f * impulse;
                _strike = AttackKind.None;
                State = Tactic.Stagger;
            }

            return true;
        }

        public AttackKind Advance(float seconds, bool isSeeingTarget, float distance)
        {
            if (IsDead)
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

                AttackKind hit = _strike;
                _strike = AttackKind.None;
                State = Tactic.Recover;
                _recovery = .92f;

                if (hit == AttackKind.Cleaver && (distance > 2.24f || isSeeingTarget == false))
                {
                    _recovery = 1.65f;
                }

                return hit;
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

            if (Kind == Breed.Butcher && distance <= 2.05f)
            {
                Begin(AttackKind.Cleaver, .77f);
            }
            else if (Kind == Breed.Weaver && distance <= 17)
            {
                if (_round++ % 3 == 0)
                {
                    Begin(AttackKind.Web, .96f);
                }
                else
                {
                    Begin(AttackKind.Sidearm, .65f);
                }
            }

            return AttackKind.None;
        }

        private void Begin(AttackKind attack, float delay)
        {
            _strike = attack;
            _telegraph = delay;
            State = Tactic.Windup;
        }
    }
}

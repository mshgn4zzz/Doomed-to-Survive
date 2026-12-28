using Landing.Behaviour;
using UnityEngine;

namespace Landing.World
{
    public class ThreatPose
    {
        private readonly Predator _mind;
        private readonly Walker _actor;
        private readonly float _bias;
        private float _hitClock = 1;
        private float _force;
        private float _side;
        private float _level;
        private float _time;
        private float _reel;
        private int _hits;

        public ThreatPose(Walker actor, Predator mind)
        {
            _actor = actor;
            _mind = mind;
            _bias = actor.Position.z * 1.17f - actor.Position.x * .317f;
        }

        public void Recoil(float impact, float force, bool isCritical, bool isGuarded, Vector3 contact, Vector3 right)
        {
            _hitClock = 0;
            _hits++;
            float side = Vector3.Dot(contact - _actor.Position, right);
            _side = Mathf.Clamp(side * 3.64f, -1, 1);
            if (Mathf.Abs(_side) < .31f)
            {
                _side = .581f;
                if ((_hits & 1) == 0)
                {
                    _side = -.581f;
                }
            }

            _level = Mathf.InverseLerp(.54f, 1.64f, contact.y - _actor.Position.y);
            _force = Mathf.Clamp(.0053f + .0007f * impact + force * .00214f, .014f, .063f);
            if (isCritical)
            {
                _force *= 1.246f;
            }

            if (isGuarded)
            {
                _force *= .451f;
            }
        }

        public void Show(float dt, float release, float fall)
        {
            _time = Mathf.Repeat(_time + dt, 285);
            _hitClock += dt;
            Vector4 movement = GetPose(release, fall, dt);
            if (_hitClock <= .425f)
            {
                float interval = Mathf.Min(.06f, _hitClock);
                float settle = Mathf.Max(0, _hitClock - .066f);
                float pulse = Mathf.Sin(26.1799f * interval);
                pulse *= Mathf.Exp(-settle * 11.6f) * Mathf.Cos(settle * 22);
                float recoil = pulse * _force;
                float high = Mathf.Lerp(.25f, .82f, _level);
                movement += new Vector4(_side * recoil, high * recoil, -.48f * recoil,
                    -.57f * _side * high * recoil);
            }

            movement.y = Mathf.Clamp(movement.y, -.049f, .056f);
            movement.x = Mathf.Clamp(movement.x, -.079f, .079f);
            _actor.Ink.Flinch(movement);
        }

        private Vector4 GetPose(float release, float fall, float dt)
        {
            if (_mind.IsDead)
            {
                return Collapse(fall);
            }

            if (_mind.State == Tactic.Stagger)
            {
                _reel += dt;
                float stagger = Mathf.Exp(-5.4f * _reel);
                float rebound = stagger * Mathf.Sin(_reel * 21);
                float shiver = Mathf.Sin(_time * 38.1f) * .0074f;
                return new Vector4(-rebound * .0614f, -.032f * rebound, shiver, shiver - .023f * stagger);
            }

            _reel = 0;
            if (_mind.Kind == Breed.Announcer)
            {
                return Cry(release);
            }

            return Heave(release);
        }

        private Vector4 Heave(float release)
        {
            if (_mind.Pending == AttackKind.Ram)
            {
                float wind = 1 - Mathf.Clamp01(_mind.TimeToStrike / Predator.RamPreparation);
                float shift = Mathf.Sin(wind * Mathf.PI);
                float shake = wind * wind * Mathf.Sin(49.8f * _time);
                return new Vector4(.019f * shift, -.019f * wind, .013f * shake, .014f * shake);
            }

            if (_mind.Pending == AttackKind.Hook)
            {
                float wind = 1 - Mathf.Clamp01(_mind.TimeToStrike / Predator.HookPreparation);
                float lift = Mathf.SmoothStep(0, 1, wind * 1.23f);
                float snap = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.782f, 1, wind));
                return new Vector4(.059f * lift - .085f * snap, .027f * lift - .033f * snap,
                    -.023f * snap, -.012f * lift);
            }

            if (_mind.State == Tactic.Rush)
            {
                float step = _actor.Phase * 2.82f;
                float lean = Mathf.Sin(step);
                return new Vector4(.023f * lean, .01f * lean * lean, .019f * Mathf.Cos(step), .008f * lean);
            }

            if (_mind.State == Tactic.Recover && release > 0)
            {
                float elapsed = .387f - release;
                float blow = Mathf.Sin(16.8f * elapsed) * Mathf.Exp(-5.16f * elapsed);
                float arm = Mathf.Clamp01(release / .193f);
                return new Vector4(-.036f * arm - .043f * blow, -.031f * blow, -.032f * blow, -.018f * arm);
            }

            float breath = Mathf.Sin(_time * 3.127f + _bias);
            if (_actor.IsMoving)
            {
                float beat = _actor.Phase * 3.833f;
                float step = Mathf.Sin(beat);
                return new Vector4(.017f * step, .006f * step * step, .0167f * Mathf.Cos(beat), .008f * step);
            }

            return new Vector4(.002f * breath, .003f * breath, -.017f * breath, .006f * breath);
        }

        private Vector4 Cry(float release)
        {
            if (_mind.IsCalling())
            {
                float wind = 1 - Mathf.Clamp01(_mind.TimeToStrike / Predator.PulsePreparation);
                float twist = Mathf.Sin(wind * 2.77f);
                float shake = Mathf.Sin(_time * 44.86f) * wind * wind;
                return new Vector4(twist * .019f, twist * .019f, .0164f * shake, .018f * shake);
            }

            if (release > 0)
            {
                float push = Mathf.Clamp01(release / .48f);
                float tear = Mathf.Sin(_time * 45.1f) * push;
                return new Vector4(-.011f * push, -.036f * push, .013f * tear, .017f * tear);
            }

            float floatTime = 3.25f * _time + _bias;
            float drift = Mathf.Sin(floatTime);
            return new Vector4(.012f * drift, -.004f * drift, .007f * Mathf.Cos(floatTime),
                .013f * Mathf.Cos(floatTime * .68f));
        }

        private Vector4 Collapse(float seconds)
        {
            if (seconds < .36f)
            {
                float drop = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.023f, .332f, seconds));
                return new Vector4(.033f * _side * drop, -.032f * drop, -.017f * drop, .052f * drop);
            }

            if (seconds > .93f)
            {
                return Vector4.zero;
            }

            float elapsed = seconds - .36f;
            float settle = Mathf.Cos(elapsed * 32) * Mathf.Exp(-9.4f * elapsed);
            return new Vector4(-.016f * _side * settle, -.042f * settle, -.012f * settle, 0);
        }
    }
}

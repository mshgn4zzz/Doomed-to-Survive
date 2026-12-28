using UnityEngine;

namespace Landing.World
{
    public partial class MilaDirector
    {
        private const float GuardDuration = .414f;
        private const float GuardImpact = GuardDuration * .385f;
        private const float GuardReach = 1.79f;
        private Threat _pressing;
        private Vector3 _pushAxis;
        private float _pushTime;

        public bool IsPushing => _pressing != null;
        public float PushPhase => _pushTime / GuardDuration;

        private bool TryStartPush()
        {
            if (_dash > 0 || _enemy == null || _enemy.Mind.IsDead || _mila.IsJumping ||
                _session.Mila.Body.IsDown || _session.Player.Body.IsDown || _session.Mila.Body.Stun > 0)
            {
                return false;
            }

            Vector3 displacement = _enemy.Position - _mila.Position;
            if (displacement.sqrMagnitude > GuardReach * GuardReach || Mathf.Abs(displacement.y) > .71f)
            {
                return false;
            }

            Vector3 chest = _mila.Position + Vector3.up * 1.083f;
            Vector3 target = _enemy.Position + Vector3.up * 1.027f;
            if (_floor.HasView(chest, target) == false || IsLineBlocked(chest, target) ||
                _session.Mila.Body.TryExert(24) == false)
            {
                return false;
            }

            _switchTime = 0;
            _pressing = _enemy;
            _passing = null;
            _pushTime = 0;
            _pushAxis = Vector3.ProjectOnPlane(displacement, Vector3.up).normalized;
            _dash = 3.45f;
            _stepTime = 0;
            _aim = -.46f;
            _burst = 0;
            _nextShot = .667f;
            _action = 0;
            _session.PartnerArms.CancelReload();
            _mila.Actor.Stop();
            _audio.At("Swing", chest, .49f, .89f);
            _mila.Defend(_pushAxis, 0);
            return true;
        }

        private bool AdvancePush(float dt)
        {
            if (_pressing == null)
            {
                return false;
            }

            float before = _pushTime;
            _pushTime += dt;

            if (_session.Mila.Body.IsDown || _session.Mila.Body.Stun > 0 || _session.Player.Body.IsDown ||
                _pushTime >= GuardDuration)
            {
                _pressing = null;
                _pushTime = 0;
                _update = 0;
                return false;
            }

            _mila.Defend(_pushAxis, PushPhase);
            if (before < GuardImpact && _pushTime >= GuardImpact)
            {
                HitAtReach();
            }

            return true;
        }

        private void HitAtReach()
        {
            if (_pressing.Actor.IsRemoved || _pressing.Mind.IsDead)
            {
                return;
            }

            Vector3 point = _pressing.Position + Vector3.up * 1.027f;
            Vector3 chest = _mila.Position + Vector3.up * 1.083f;
            Vector3 strike = point - chest;

            if (strike.sqrMagnitude > GuardReach * GuardReach || Vector3.Dot(strike.normalized, _pushAxis) < .64f ||
                _floor.HasView(chest, point) == false || IsLineBlocked(chest, point))
            {
                return;
            }

            Vector3 contact = point - _pressing.Actor.Body.radius * _pushAxis;
            _enemies.Damage(_pressing, 13, contact, _pushAxis, 7.26f, false);
        }
    }
}

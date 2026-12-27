using Landing.Behaviour;
using UnityEngine;

namespace Landing.World
{
    public partial class MilaDirector
    {
        private Vector3 _safeSide;
        private float _dodge;
        private Threat _passing;
        private Vector3 _exit;

        private bool TryAvoidAttack(float dt)
        {
            bool isBusy = _session.Activity == Plan.Revive && _mila.IsJumping == false;

            if (_session.Mila.Body.IsDown || isBusy)
            {
                _dodge = 0;
                return false;
            }

            if (_mila.IsJumping == false)
            {
                for (int i = 0; i < _enemies.Waves.Count; i++)
                {
                    if (_enemies.Waves[i].IsApproaching(_mila.Position) && _mila.TryJump())
                    {
                        _audio.At("cloth2", _mila.Position, .38f, 1.14f);
                        break;
                    }
                }
            }

            if (_mila.IsJumping)
            {
                _mila.ShowJump();
                return true;
            }

            if (_session.Order == Order.Hold || _session.Mila.Body.Stun > 0)
            {
                return false;
            }

            if (_dodge <= 0 && TryFindEscape() == false)
            {
                if (_passing != null && _passing.Lane != null && _passing.Lane.IsInPath(_exit))
                {
                    _mila.Actor.Stop();
                    _mila.Show("Ready", _passing.Position);
                    return true;
                }

                _passing = null;
                return false;
            }

            _dodge -= dt;
            Travel(_safeSide, 6.46f, .12f);
            return true;
        }

        private bool TryFindEscape()
        {
            for (int i = 0; i < _enemies.Threats.Count; i++)
            {
                Threat threat = _enemies.Threats[i];

                if (threat.Mind.Pending == AttackKind.Hook && TryBackAway(threat))
                {
                    return true;
                }

                RushLane lane = threat.Lane;

                if (lane == null || lane.IsInPath(_mila.Position) == false || threat.Mind.TimeToStrike > .65f)
                {
                    continue;
                }

                if (_dash <= 0 && Vector3.Distance(_mila.Position, threat.Position) < GuardReach &&
                    _session.Mila.Body.Stamina >= 24 && _session.Mila.Body.IsExhausted == false)
                {
                    continue;
                }

                Vector3 side = Vector3.Cross(lane.Direction, Vector3.up);

                if (Vector3.Dot(side, _motor.Position - _mila.Position) > 0)
                {
                    side = -side;
                }

                if (TryStepAside(side, lane) || TryStepAside(-side, lane))
                {
                    _passing = threat;
                    _exit = _mila.Position;
                    return true;
                }
            }

            return false;
        }

        private bool TryBackAway(Threat threat)
        {
            Vector3 from = _mila.Position;
            Vector3 retreat = Vector3.ProjectOnPlane(from - threat.Position, Vector3.up);
            float distance = retreat.magnitude;
            Vector3 axis = retreat.normalized;
            Vector3 to = from + axis * 2.06f;

            float rise = from.y - threat.Position.y;
            float alignment = Vector3.Dot(axis, threat.HookAxis);

            if (threat.Mind.CanReachWithHook(distance, alignment, rise) == false ||
                _floor.TryFind(to, out Vector3 valid, .32f) == false ||
                _mila.Actor.GetClearance(axis, 2.07f) + distance < Predator.HookReach + .16f ||
                _floor.CanReach(from, valid) == false || _session.Mila.Body.TryExert(9) == false)
            {
                return false;
            }

            _passing = null;
            _safeSide = valid;
            _dodge = .48f;
            return true;
        }

        private bool TryStepAside(Vector3 side, RushLane lane)
        {
            Vector3 point = _mila.Position + side * 2.08f;

            if (_floor.TryFind(point, out Vector3 valid, .36f) == false || lane.IsInPath(valid) ||
                _mila.Actor.GetClearance(side, 2.1f) < 1.83f || _floor.CanReach(_mila.Position, valid) == false ||
                _session.Mila.Body.TryExert(9) == false)
            {
                return false;
            }

            _safeSide = valid;
            _dodge = .52f;
            return true;
        }
    }
}

using UnityEngine;

namespace Landing.World
{
    public partial class MilaDirector
    {
        private const float GripMoment = .511f;
        private const float HalfStep = .112f;
        private const float CollectTime = .974f;
        private SupplyPoint _grasp;
        private float _carryTime;
        private bool _isOnFloor;

        private bool TryGrasp(SupplyPoint target, Vector3 approach, float speed)
        {
            if (_grasp != target)
            {
                _grasp = target;
                _isReserved = false;
            }

            if (IsNear(approach, .109f) == false ||
                _floor.HasView(_mila.Position + Vector3.up * 1.38f, target.Position) == false)
            {
                float remaining = Vector3.Distance(_mila.Position, approach);
                float pace = Mathf.Min(speed, 1.38f + remaining * 3);
                Travel(approach, pace, .053f);
                _isReserved = false;
                return false;
            }

            _mila.Actor.Stop();
            if (_isReserved == false)
            {
                _isReserved = true;
                _isOnFloor = target.Position.y - _mila.Position.y < .82f;
                _action = 0;
            }

            float time = _action;
            if (_isOnFloor)
            {
                if (time < HalfStep)
                {
                    _mila.SettleAt(target.Position);
                    return false;
                }

                time -= HalfStep;
            }

            float phase = Mathf.Min(GripMoment, time / CollectTime);
            _mila.ReachFor(target, phase);
            return phase >= GripMoment;
        }

        private void FinishGrasp(SupplyPoint target)
        {
            _grasp = target;
            _carryTime = CollectTime * GripMoment;
            _mila.ReachFor(target, GripMoment);
            _isReserved = false;
            _action = 0;
        }

        private bool TryStow(float dt)
        {
            if (_carryTime <= 0)
            {
                return false;
            }

            _carryTime += dt;
            bool isBusy = _conversation.IsActive || _session.MilaUse.IsActive || _session.IsOccupiedTogether() ||
                _session.PlayerUse.IsHelping && _session.PlayerUse.IsActive;
            bool isHurt = _session.Mila.Body.IsDown || _session.Mila.Body.Stun > 0;
            float finish = CollectTime;
            if (_isOnFloor)
            {
                finish += HalfStep;
            }

            if (isBusy || isHurt || _grasp == null || _grasp.IsShowing || _session.Player.Body.IsDown ||
                _carryTime >= finish || _revision != _orders.Revision)
            {
                ReleaseGrip();
                _update = 0;
                return false;
            }

            _mila.Actor.Stop();
            if (_carryTime >= CollectTime)
            {
                _mila.SettleAt(_mila.Poses.Pickup.Aim);
                return true;
            }

            _mila.ReachFor(_grasp, _carryTime / CollectTime);
            return true;
        }

        private void ReleaseGrip()
        {
            _isReserved = false;
            _carryTime = 0;
            _grasp = null;
        }
    }
}

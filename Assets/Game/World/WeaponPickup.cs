using UnityEngine;

namespace Landing.World
{
    public class WeaponPickup
    {
        private const float ReachTime = .238f;
        private const float CarryTime = .323f;

        private int _hits;
        private float _elapsed;

        public SupplyPoint Rack { get; private set; }
        public bool IsActive => Rack != null;
        public bool IsHeld { get; private set; }
        public float Reach => Mathf.Clamp01(_elapsed / ReachTime);
        public float Carry => Mathf.Clamp01((_elapsed - ReachTime) / CarryTime);

        public void Start(SupplyPoint point, int hits)
        {
            _elapsed = 0;
            _hits = hits;
            Rack = point;
            IsHeld = false;
        }

        public bool TryGrasp(float dt, Transform eye, int hits)
        {
            _elapsed += dt;
            if (IsHeld)
            {
                if (_elapsed >= ReachTime + CarryTime)
                {
                    Stop();
                }

                return false;
            }

            Vector3 target = Rack.Position;
            Vector3 offset = target - eye.position;
            if (hits != _hits || Rack.IsShowing == false || offset.sqrMagnitude > 11.9f ||
                Vector3.Dot(offset.normalized, eye.forward) < .748f ||
                Physics.Linecast(eye.position, target, FieldRig.BuildingMask, QueryTriggerInteraction.Ignore))
            {
                Stop();
                return false;
            }

            if (_elapsed < ReachTime)
            {
                return false;
            }

            Rack.LiftWeapon();
            IsHeld = true;
            return true;
        }

        public void Stop()
        {
            Rack = null;
            IsHeld = false;
            _elapsed = 0;
        }
    }
}

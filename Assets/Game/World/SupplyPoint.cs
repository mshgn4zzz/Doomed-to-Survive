using Landing.Combat;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public class SupplyPoint
    {
        private readonly Transform _prop;
        private readonly Renderer[] _surfaces;
        private readonly Material _normal;
        private readonly Material _focus;
        private readonly Vector3 _base;
        private readonly float _delay;
        private float _refill;
        private bool _isShowing;
        private bool _isHighlighted;
        private bool _isExpired;

        public SupplyPoint(Transform prop, Collider target, Material plain, Material bright, float time)
        {
            _prop = prop;
            _surfaces = prop.GetComponentsInChildren<Renderer>(true);
            _normal = plain;
            _focus = bright;
            _base = prop.localPosition;
            _delay = time;
            _isShowing = true;
            Target = target;
        }

        public Collider Target { get; }
        public Vector3 Position => Target.transform.position;
        public Station Station { get; set; }
        public Item Item { get; set; }
        public WeaponId Weapon { get; set; }
        public bool IsShared { get; set; }
        public LooseMagazine Drop { get; set; }
        public bool IsShowing => _isShowing;
        public bool IsExpired => _isExpired;
        public int Amount { get; set; }
        public float Cooldown => _refill;

        public void Advance(float dt, float time, Vector3 eye)
        {
            if (_isShowing == false)
            {
                _refill -= dt;

                if (_refill <= 0 && _isExpired == false)
                {
                    Refill();
                }

                return;
            }

            if (Drop != null)
            {
                Drop.Advance(dt);
                return;
            }

            float sway = .02f * Mathf.Sin(time * 2.7f + Position.x * 2 + Position.z);
            _prop.localPosition = _base + Vector3.up * sway;

            if (Station == Station.Weapon)
            {
                float yaw = 10 * Mathf.Sin(time * 1.18f + Position.z);
                _prop.localRotation = Quaternion.Euler(6, yaw, -3);
                return;
            }

            Vector3 direction = eye - Position;
            direction.y = 0;

            if (direction.sqrMagnitude > .0001f)
            {
                _prop.rotation = Quaternion.LookRotation(-direction);
            }
        }

        public void Highlight(bool isSelected)
        {
            if (_isHighlighted == isSelected)
            {
                return;
            }

            _isHighlighted = isSelected;
            Material paint = _normal;

            if (isSelected)
            {
                paint = _focus;
            }

            foreach (Renderer renderer in _surfaces)
            {
                renderer.sharedMaterial = paint;
            }
        }

        public bool TryTake(Survivor owner)
        {
            if (IsShowing == false || Station != Station.Supplies || owner.Body.IsDown)
            {
                return false;
            }

            owner.Pack.Add(Item, Amount);
            _refill = _delay;
            _isExpired = _delay <= 0;
            _isShowing = false;
            Target.enabled = false;
            Highlight(false);
            _prop.gameObject.SetActive(false);
            return true;
        }

        public void Refill()
        {
            if (_isExpired)
            {
                return;
            }

            _refill = 0;
            _isShowing = true;
            _prop.gameObject.SetActive(true);
            Target.enabled = true;
        }
    }
}

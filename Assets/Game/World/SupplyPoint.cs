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
        private readonly float _delay;
        private float _refill;
        private bool _isShowing;
        private bool _isHighlighted;
        private bool _isExpired;

        public SupplyPoint(Transform prop, Collider target, Material plain, Material bright, float time)
        {
            _prop = prop;
            Visual = prop.GetComponentInChildren<MeshFilter>(true);
            _surfaces = prop.GetComponentsInChildren<Renderer>(true);
            _normal = plain;
            _focus = bright;
            _delay = time;
            _isShowing = true;
            Target = target;
        }

        public Transform Mount => _prop;
        public Collider Target { get; }
        public MeshFilter Visual { get; }
        public Material Surface => _normal;
        public Vector3 Position => Target.transform.position;
        public Station Station { get; set; }
        public StairLight Breaker { get; set; }
        public Item Item { get; set; }
        public WeaponId Weapon { get; set; }
        public bool IsShared { get; set; }
        public LooseMagazine Drop { get; set; }
        public bool IsShowing => _isShowing;
        public bool IsExpired => _isExpired;
        public int Amount { get; set; }
        public float Cooldown => _refill;

        public void Advance(float dt)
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

            Drop?.Advance(dt);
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
            RemoveStock(_delay);
            return true;
        }

        public void LiftWeapon()
        {
            if (IsShowing && Station == Station.Weapon)
            {
                RemoveStock(2.389f);
            }
        }

        public void Refill()
        {
            if (Breaker != null)
            {
                Breaker.Restore();
                return;
            }

            if (_isExpired)
            {
                return;
            }

            _refill = 0;
            _isShowing = true;
            _prop.gameObject.SetActive(true);
            Target.enabled = true;
        }

        private void RemoveStock(float delay)
        {
            _refill = delay;
            _isExpired = delay <= 0;
            _isShowing = false;
            Target.enabled = false;
            Highlight(false);
            _prop.gameObject.SetActive(false);
        }
    }
}

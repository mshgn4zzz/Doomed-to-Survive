using Landing.Combat;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public class MilaPickup : IHandAction
    {
        private readonly Transform _frame;
        private readonly Transform _carbine;
        private readonly MeshFilter _cargo;
        private readonly MeshRenderer _skin;
        private SupplyPoint _point;
        private Transform _model;
        private Vector3 _hold;
        private Vector3 _offset;
        private Vector3 _extent;
        private Vector3 _size;
        private Quaternion _rotation;
        private bool _isRifle;

        public MilaPickup(PropLibrary props, Transform rig)
        {
            _frame = new GameObject("Mila • salvage").transform;
            _frame.SetParent(rig, false);
            _carbine = props.Build(WeaponId.Carbine, _frame, FieldRig.PartnerLayer, false);
            _carbine.gameObject.SetActive(false);
            _cargo = props.Add("PistolBox", _frame, FieldRig.PartnerLayer).GetComponent<MeshFilter>();
            _cargo.gameObject.SetActive(false);
            _skin = _cargo.GetComponent<MeshRenderer>();
            Hide();
        }

        public SupplyPoint Source => _point;
        public bool IsVisible => _frame.gameObject.activeInHierarchy;
        public bool IsCarrying => IsVisible && _model != null && _model.gameObject.activeInHierarchy;
        public Transform Model => _model;
        public bool IsHoldingRifle => IsCarrying && _model == _carbine;
        public Vector3 Centre { get; private set; }
        public Vector3 Target { get; private set; }
        public Vector3 Aim { get; private set; }
        public Vector3 Contact { get; private set; }
        public float Phase { get; private set; }

        public void Hide()
        {
            _frame.gameObject.SetActive(false);
            _point = null;
        }

        public void Prepare(SupplyPoint point, bool isLow, Vector3 feet)
        {
            if (_point == point && point.IsShowing == false)
            {
                return;
            }

            if (_point != point)
            {
                _carbine.gameObject.SetActive(false);
                _cargo.gameObject.SetActive(false);
                _point = point;
                _isRifle = point.Station == Station.Weapon;
                _model = _carbine;
                if (_isRifle == false)
                {
                    _model = _cargo.transform;
                    _cargo.sharedMesh = point.Visual.sharedMesh;
                    _skin.sharedMaterial = point.Surface;
                }
            }

            if (_isRifle)
            {
                _size = Vector3.one;
                _rotation = point.Target.transform.rotation;
                _extent = new Vector3(.057f, .059f, .234f);
                _offset = Vector3.zero;
                _hold = Vector3.zero;
                Aim = point.Position;
                Target = Aim;
                return;
            }

            Transform original = point.Visual.transform;
            Mesh mesh = point.Visual.sharedMesh;
            _size = original.lossyScale;
            _rotation = original.rotation;
            _extent = Vector3.Scale(mesh.bounds.extents, _size);
            _offset = Vector3.Scale(mesh.bounds.center, _size);
            Aim = original.TransformPoint(mesh.bounds.center);
            _hold = Vector3.zero;
            if (isLow)
            {
                _hold = FindTopGrip(feet, point.Item);
            }

            Target = Aim + _rotation * _hold;
        }

        public float GetRadius(Vector3 direction, float phase)
        {
            if (_isRifle)
            {
                return .128f;
            }

            float lift = RampAt(phase, .527f, .847f);
            float stash = RampAt(phase, .811f, .997f);
            Quaternion spin = GetOrientation(lift, stash);
            Vector3 axis = Quaternion.Inverse(spin) * direction;
            float radius = Mathf.Abs(axis.x) * _extent.x + Mathf.Abs(axis.y) * _extent.y +
                Mathf.Abs(axis.z) * _extent.z;
            return Mathf.Clamp(radius, .023f, .26f);
        }

        public void PickUp(Vector3 palm, float phase)
        {
            _frame.gameObject.SetActive(true);
            Phase = phase;
            float rise = Ramp(.527f, .847f);
            float stash = Ramp(.811f, .997f);
            _model.gameObject.SetActive(_point.IsShowing == false);
            Quaternion spin = GetOrientation(rise, stash);
            Contact = palm;
            Centre = Vector3.Lerp(Target, palm, Ramp(.507f, .621f)) - spin * _hold;
            Centre += Vector3.up * (.013f * Mathf.Sin(rise * Mathf.PI));
            _model.SetPositionAndRotation(Centre - spin * _offset, spin);
            _model.localScale = _size;
        }

        private Vector3 FindTopGrip(Vector3 feet, Item item)
        {
            float height = Mathf.Min(.096f, Mathf.Max(0, _extent.y - .017f));
            var hold = Vector3.up * height;
            if (item == Item.Water || item == Item.Bandage)
            {
                return hold;
            }

            Vector3 line = Vector3.ProjectOnPlane(Aim - feet, Vector3.up).normalized;
            Vector3 inside = Vector3.Cross(line, Vector3.up);
            Vector3 direction = Quaternion.Inverse(_rotation) * (inside * .8f - line * .6f);
            if (item == Item.Stew || item == Item.Tape)
            {
                float distance = .795f;
                if (item == Item.Tape)
                {
                    distance = .556f;
                }

                return hold + direction * (distance * Mathf.Min(_extent.x, _extent.z));
            }

            if (_extent.z < _extent.x)
            {
                hold.z = Mathf.Sign(direction.z) * (.832f * _extent.z);
            }
            else
            {
                hold.x = Mathf.Sign(direction.x) * (.832f * _extent.x);
            }

            return hold;
        }

        private Quaternion GetOrientation(float rise, float stash)
        {
            float side = Mathf.Sign(Vector3.Dot(_frame.forward, _rotation * Vector3.right));
            Quaternion twist = _rotation * Quaternion.Euler(-9, (31 - 17 * stash) * side, 6 + stash * 28);
            if (_isRifle)
            {
                twist = _rotation * Quaternion.Euler(14 + stash * 19, -side * 27, 11 - 7 * stash);
            }

            return Quaternion.Slerp(_rotation, twist, rise);
        }

        private float Ramp(float from, float to)
        {
            return RampAt(Phase, from, to);
        }

        private float RampAt(float phase, float from, float to)
        {
            return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, phase));
        }
    }
}

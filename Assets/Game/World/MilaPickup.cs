using Landing.Combat;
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
        public Vector3 Contact { get; private set; }
        public float Phase { get; private set; }

        public void Hide()
        {
            _frame.gameObject.SetActive(false);
            _point = null;
        }

        public void Prepare(SupplyPoint point)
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
                Target = point.Position;
                return;
            }

            Transform original = point.Visual.transform;
            Mesh mesh = point.Visual.sharedMesh;
            _size = original.lossyScale;
            _rotation = original.rotation;
            _extent = Vector3.Scale(mesh.bounds.extents, _size);
            _offset = Vector3.Scale(mesh.bounds.center, _size);
            Target = original.TransformPoint(mesh.bounds.center);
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

        public void PickUp(Vector3 palm, float phase, bool isLow)
        {
            _frame.gameObject.SetActive(true);
            Phase = phase;
            float rise = Ramp(.527f, .847f);
            float stash = Ramp(.811f, .997f);
            _model.gameObject.SetActive(_point.IsShowing == false);
            Vector3 at = palm;
            if (isLow)
            {
                at.y += Mathf.Max(0, _extent.y - .062f);
            }

            Contact = palm;
            Centre = Vector3.Lerp(Target, at, Ramp(.507f, .621f));
            Centre += Vector3.up * (.013f * Mathf.Sin(rise * Mathf.PI));
            Quaternion spin = GetOrientation(rise, stash);
            _model.SetPositionAndRotation(Centre - spin * _offset, spin);
            _model.localScale = _size;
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

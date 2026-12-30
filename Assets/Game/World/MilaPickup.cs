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

        public void PickUp(Vector3 palm, float phase, bool isLow)
        {
            _frame.gameObject.SetActive(true);
            Phase = phase;
            float rise = Ramp(.527f, .847f);
            float stash = Ramp(.811f, .997f);
            _model.gameObject.SetActive(_point.IsShowing == false);
            float ratio = Mathf.Min(1, .143f / Mathf.Max(.017f, _extent.y));
            Quaternion twist = _frame.rotation * Quaternion.Euler(0, 157 - 12 * stash, 6 + stash * 31);
            if (_isRifle)
            {
                twist = _frame.rotation * Quaternion.Euler(-22, -66 - 11 * stash, -12);
                ratio = .863f;
            }

            Vector3 at = palm;
            if (isLow)
            {
                at.y += Mathf.Max(0, _extent.y - .062f);
            }

            Contact = palm;
            Vector3 waypoint = Vector3.Lerp(at, _frame.TransformPoint(.161f, .839f, .182f), stash);
            Centre = Vector3.Lerp(Target, waypoint, rise);
            Centre += Vector3.up * (.058f * Mathf.Sin(rise * Mathf.PI));
            Quaternion spin = Quaternion.Slerp(_rotation, twist, rise);
            float size = Mathf.Lerp(1, ratio, rise);
            _model.SetPositionAndRotation(Centre - spin * _offset * size, spin);
            _model.localScale = _size * size;
        }

        private float Ramp(float from, float to)
        {
            return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, Phase));
        }
    }
}

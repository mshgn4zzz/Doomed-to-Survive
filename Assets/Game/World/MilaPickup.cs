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
        public Vector3 Aim { get; private set; }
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
                Aim = point.Position;
                return;
            }

            Transform original = point.Visual.transform;
            Mesh mesh = point.Visual.sharedMesh;
            _size = original.lossyScale;
            _rotation = original.rotation;
            _extent = Vector3.Scale(mesh.bounds.extents, _size);
            _offset = Vector3.Scale(mesh.bounds.center, _size);
            Aim = original.TransformPoint(mesh.bounds.center);
        }

        public void PickUp(Vector3 palm, float phase, bool isRaised, Vector3 observer)
        {
            _frame.gameObject.SetActive(true);
            Phase = phase;
            _model.gameObject.SetActive(_point.IsShowing == false);
            Quaternion spin = _rotation;
            Contact = palm;
            float scale = 1;
            Centre = Aim;
            if (_point.IsShowing == false && isRaised)
            {
                spin = GetOrientation(observer);
                Centre = palm;
                if (_isRifle)
                {
                    Centre -= spin * new Vector3(0, .058f, .104f);
                }
                else
                {
                    scale = Mathf.Min(1, .086f / Mathf.Max(.001f, _extent.y));
                    Centre += Vector3.up * (_extent.y * scale - .012f);
                }
            }

            _model.SetPositionAndRotation(Centre - spin * (_offset * scale), spin);
            _model.localScale = _size * scale;
        }

        private Quaternion GetOrientation(Vector3 observer)
        {
            if (_isRifle)
            {
                Vector3 heading = Vector3.ProjectOnPlane(_frame.position - observer, Vector3.up);
                if (heading.sqrMagnitude > .001f)
                {
                    return Quaternion.LookRotation(heading) * Quaternion.Euler(0, 77, -57);
                }

                return _rotation;
            }

            return Quaternion.Euler(0, _rotation.eulerAngles.y, -3);
        }
    }
}

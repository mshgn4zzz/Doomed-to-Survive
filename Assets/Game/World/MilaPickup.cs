using Landing.Combat;
using UnityEngine;

namespace Landing.World
{
    public class MilaPickup : IHandAction
    {
        private readonly Transform _frame;
        private readonly Transform _clasp;
        private readonly Transform _palm;
        private readonly Transform _carbine;
        private readonly Transform _trigger;
        private readonly Transform _brace;
        private readonly MeshFilter _cargo;
        private readonly MeshRenderer _skin;
        private readonly MilaArm _right;
        private readonly MilaArm _left;
        private SupplyPoint _point;
        private Transform _model;
        private Vector3 _offset;
        private Vector3 _extent;
        private Vector3 _size;
        private Quaternion _rotation;
        private bool _isRifle;
        private float _hold;

        public MilaPickup(PropLibrary props, Transform rig, MilaArm right, MilaArm left)
        {
            _frame = new GameObject("Mila • salvage").transform;
            _frame.SetParent(rig, false);
            _right = right;
            _left = left;
            _clasp = props.Add("MilaClasp", _frame, FieldRig.PartnerLayer);
            _palm = props.Add("MilaOpen", _frame, FieldRig.PartnerLayer);
            _palm.localScale = new Vector3(-1, 1, 1);
            _trigger = props.Add("MilaTrigger", _frame, FieldRig.PartnerLayer);
            _brace = props.Add("MilaSupport", _frame, FieldRig.PartnerLayer);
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
                _clasp.gameObject.SetActive(_isRifle == false);
                _palm.gameObject.SetActive(_isRifle == false);
                _trigger.gameObject.SetActive(_isRifle);
                _brace.gameObject.SetActive(_isRifle);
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

        public void PickUp(Vector3 chest, float phase, bool isLow)
        {
            _frame.gameObject.SetActive(true);
            Phase = phase;
            _hold = Ramp(.006f, .501f);
            float rise = Ramp(.527f, .847f);
            float stash = Ramp(.773f, 1);
            bool isTaken = _point.IsShowing == false;
            _model.gameObject.SetActive(isTaken);
            var held = new Vector3(-.052f + stash * .201f, -.084f - stash * .258f, .298f - stash * .126f);
            float ratio = Mathf.Min(1, .143f / Mathf.Max(.017f, _extent.y));
            Quaternion twist = _frame.rotation * Quaternion.Euler(0, 157 - 12 * stash, 6 + stash * 31);
            if (_isRifle)
            {
                held = new Vector3(.113f, -.184f, .277f);
                twist = _frame.rotation * Quaternion.Euler(-22, -66 - 11 * stash, -12);
                ratio = .863f;
            }

            Vector3 local = _frame.InverseTransformPoint(Target);
            Vector3 at = Vector3.Lerp(local, chest + held, rise);
            float bubble = Mathf.Sin(rise * Mathf.PI);
            at.y += .079f * bubble;
            if (local.y > 1.504f)
            {
                float lift = Ramp(.522f, .644f) * (1 - Ramp(.677f, .779f));
                at.y = Mathf.Lerp(local.y, chest.y + held.y, Ramp(.638f, .846f)) + lift * .036f;
                at.z -= .083f * bubble;
            }

            if (isLow == false)
            {
                at.z -= .073f * bubble;
            }

            Centre = _frame.TransformPoint(at);
            Quaternion spin = Quaternion.Slerp(_rotation, twist, rise);
            float size = Mathf.Lerp(1, ratio, rise);
            _model.SetPositionAndRotation(Centre - spin * _offset * size, spin);
            _model.localScale = _size * size;
            if (_isRifle)
            {
                HoldCarbine(chest, size);
                return;
            }

            Grasp(chest, at, isLow, rise, stash);
        }

        private void HoldCarbine(Vector3 chest, float size)
        {
            _trigger.localScale = Vector3.one * size;
            _brace.localScale = Vector3.one * size;
            Vector3 first = _frame.TransformPoint(chest + new Vector3(.173f, -.287f, .196f));
            Vector3 rest = _frame.TransformPoint(chest + new Vector3(-.129f, -.276f, .241f));
            Vector3 barrel = _carbine.TransformPoint(0, .069f, .244f);
            Quaternion spin = Quaternion.Slerp(_frame.rotation, _carbine.rotation, _hold);
            Contact = Vector3.Lerp(first, Centre, _hold);
            _trigger.SetPositionAndRotation(Contact, spin);
            float supporting = Ramp(.463f, .777f);
            var wait = chest + new Vector3(-.111f, -.212f, .352f);
            Vector3 left = Vector3.Lerp(rest, _frame.TransformPoint(wait), _hold);
            Quaternion angle = Quaternion.Slerp(_frame.rotation, spin, supporting);
            _brace.SetPositionAndRotation(Vector3.Lerp(left, barrel, supporting), angle);
            Vector3 grip = _trigger.TransformPoint(.037f, -.031f, -.099f);
            Vector3 front = _brace.TransformPoint(-.032f, -.059f, -.092f);
            _right.ReachFor(chest + Vector3.right * .127f, grip, .018f);
            _left.ReachFor(chest - Vector3.right * .127f, front, -.18f);
        }

        private void Grasp(Vector3 chest, Vector3 at, bool isLow, float rise, float stash)
        {
            float depth = Mathf.Min(.111f, Mathf.Min(_extent.x, _extent.z) * .724f);
            float height = Mathf.Min(.08f, _extent.y * .45f);
            var touch = new Vector3(.034f, -.013f, -depth);
            var below = new Vector3(-.125f, -height - .039f, -.107f);
            if (isLow)
            {
                touch.y = Mathf.Max(.058f, height * .71f);
            }

            Vector3 hand = at + touch;
            var rest = new Vector3(.174f, -.361f, .167f);
            Vector3 place = Vector3.Lerp(chest + rest, hand, _hold);
            float liftElbow = 0;
            if (Target.y - _frame.position.y > 1.493f)
            {
                float stretch = Mathf.Sin(_hold * Mathf.PI);
                place.y += .18f * stretch;
                place.z -= .083f * stretch;
                liftElbow = Ramp(.066f, .384f) * (1 - Ramp(.673f, .863f));
            }

            float pitch;
            if (isLow)
            {
                pitch = 51 - 43 * rise;
            }
            else
            {
                pitch = Mathf.Clamp((chest.y - place.y) * 79, -37, 37);
            }

            Quaternion rotation = Quaternion.Euler(pitch, -9 - 18 * rise, 3 - 13 * rise);
            _clasp.SetLocalPositionAndRotation(place, rotation);
            Contact = _clasp.position;
            Vector3 wrist = _clasp.TransformPoint(.055f, -.024f, -.067f);
            _right.ReachFor(chest + Vector3.right * .127f, wrist, -.158f, liftElbow);
            float cup = _hold * (1 - stash * .684f);
            Vector3 left = chest + new Vector3(-.174f, -.386f, .134f);
            Vector3 support = at + below;

            if (isLow)
            {
                support = Vector3.Lerp(chest + new Vector3(-.194f, -.233f, .238f), support, rise);
            }
            else if (Target.y - _frame.position.y > 1.493f)
            {
                var brace = new Vector3(-.193f, -.306f, .124f);
                support = Vector3.Lerp(chest + brace, support, Ramp(.562f, .836f));
            }

            Quaternion lift = Quaternion.Euler(-6 + 31 * (1 - cup), 24, 21);
            _palm.SetLocalPositionAndRotation(Vector3.Lerp(left, support, cup), lift);
            _left.ReachFor(chest - Vector3.right * .127f, _palm.position, -.207f);
        }

        private float Ramp(float from, float to)
        {
            return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, Phase));
        }
    }
}

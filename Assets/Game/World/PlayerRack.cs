using Landing.Combat;
using UnityEngine;

namespace Landing.World
{
    public class PlayerRack
    {
        private readonly Camera _scene;
        private readonly Camera _lens;
        private readonly Transform _hand;
        private readonly Transform _arm;
        private Vector3 _grip;
        private Quaternion _turn;
        private float _size;

        public PlayerRack(PropLibrary props, Camera scene, Camera lens)
        {
            _scene = scene;
            _lens = lens;
            _hand = props.Add("OpenPalm", lens.transform, FieldRig.ModelLayer, true);
            _arm = props.Add("Sleeve", lens.transform, FieldRig.ModelLayer, true);
            _hand.gameObject.SetActive(false);
            _arm.gameObject.SetActive(false);
        }

        public float Scale { get; private set; } = 1;
        public bool IsReaching => _hand.gameObject.activeSelf;

        public HandPose Place(WeaponPickup exchange, WeaponCycle cycle, HandPose pose)
        {
            Scale = 1;
            if (exchange == null || exchange.IsActive == false)
            {
                ShowHand(false);
                return pose;
            }

            if (exchange.IsHeld == false || IsReaching)
            {
                Project(exchange.Rack);
            }

            if (exchange.IsHeld == false)
            {
                float reach = exchange.Reach;
                float lower = Ease(0, .54f, reach);
                pose.Position += lower * new Vector3(.123f, -.487f, -.087f);
                pose.Euler += lower * new Vector3(34, 24, 11);
                Extend(reach);
                return pose;
            }

            ShowHand(false);
            float carry = exchange.Carry;
            float close = Ease(0, .85f, carry);
            float lift = Ease(0, .62f, carry);
            float align = Ease(.085f, .989f, carry);
            float arc = Mathf.Sin(align * Mathf.PI);
            float dip = Mathf.Sin(lift * Mathf.PI);
            Scale = Mathf.Lerp(_size, 1, close);
            Quaternion spin = Quaternion.Slerp(_turn, Quaternion.Euler(pose.Euler), align);
            float cant = -23;
            float rise = .078f;
            if (cycle.Current.IsMelee)
            {
                cant = 18;
                rise = .021f;
            }

            if (cycle.Current.Id == WeaponId.Pistol)
            {
                cant = -18;
                rise = .064f;
            }

            pose.Position = Vector3.Lerp(_grip, pose.Position, close);
            pose.Position += new Vector3(.061f * dip, arc * rise - dip * .083f, -.054f * dip);
            pose.Euler = (spin * Quaternion.Euler(-14 * dip + 6 * arc, .53f * cant * dip, cant * arc)).eulerAngles;
            if (pose.Left != GripShape.Free)
            {
                float place = Ease(.203f, .636f, carry);
                pose.Support += (1 - place) * new Vector3(-.257f, -.376f, -.052f);
                pose.SupportSpin *= Quaternion.Euler(0, (1 - place) * -19, (1 - place) * 29);
                if (carry < .173f)
                {
                    pose.Left = GripShape.Free;
                }
            }

            return pose;
        }

        private void Project(SupplyPoint spot)
        {
            Transform source = spot.Mount;
            Vector3 view = _scene.WorldToViewportPoint(source.position);
            float distance = .681f;
            float ratio = Mathf.Tan(Mathf.Deg2Rad * _lens.fieldOfView * .5f) /
                Mathf.Tan(Mathf.Deg2Rad * _scene.fieldOfView * .5f);
            _size = Mathf.Clamp(source.lossyScale.x * distance / Mathf.Max(.21f, view.z) * ratio, .31f, .94f);
            view.z = distance;
            Transform camera = _lens.transform;
            _grip = camera.InverseTransformPoint(_lens.ViewportToWorldPoint(view));
            _turn = Quaternion.Inverse(camera.rotation) * source.rotation;
        }

        private void Extend(float phase)
        {
            float reach = Ease(.308f, .99f, phase);
            ShowHand(phase >= .308f);
            var grip = new Vector3(.147f, -.345f, .321f);
            var hook = new Vector3(.056f, -.046f, -.127f);
            var wrist = Vector3.Lerp(grip, _grip + hook, reach);
            wrist.x += .048f * Mathf.Sin(reach * Mathf.PI);
            float size = Mathf.Lerp(.938f, Mathf.Lerp(.698f, .843f, _size), reach);
            _hand.localScale = new Vector3(-1, 1, 1) * size;
            _hand.localPosition = wrist;
            _hand.localRotation = Quaternion.Euler(-34 + 21 * reach, -37 + 17 * reach, -24 - 31 * reach);
            Vector3 elbow = new Vector3(.322f, -.47f, -.166f);
            Vector3 axis = wrist - elbow;
            _arm.localPosition = elbow + axis * .939f;
            _arm.localRotation = Quaternion.LookRotation(axis);
            _arm.localScale = new Vector3(.826f, .826f, axis.magnitude * .939f / .48f);
        }

        private void ShowHand(bool isVisible)
        {
            if (_hand.gameObject.activeSelf != isVisible)
            {
                _hand.gameObject.SetActive(isVisible);
                _arm.gameObject.SetActive(isVisible);
            }
        }

        private float Ease(float from, float to, float t)
        {
            return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, t));
        }
    }
}

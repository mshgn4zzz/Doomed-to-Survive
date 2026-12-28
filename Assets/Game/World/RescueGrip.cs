using UnityEngine;

namespace Landing.World
{
    public class RescueGrip : IHandAction
    {
        private readonly Transform _frame;
        private readonly Transform _eye;
        private readonly MilaArm _right;
        private readonly MilaArm _left;
        private readonly Transform _glove;
        private readonly Transform _sleeve;
        private readonly Transform _palm;
        private readonly Transform _fingers;
        private readonly Transform _hold;

        public RescueGrip(PropLibrary props, Transform rig, Transform eye, MilaArm right, MilaArm left)
        {
            _frame = new GameObject("Mila • steadying a fall").transform;
            _frame.SetParent(rig, false);
            _right = right;
            _left = left;
            _eye = eye;
            _glove = props.Add("OpenPalm", _frame, FieldRig.PartnerLayer);
            _glove.localScale = Vector3.one * .922f;
            _sleeve = props.Add("Sleeve", _frame, FieldRig.PartnerLayer);
            _palm = props.Add("MilaOpen", _frame, FieldRig.PartnerLayer);
            _palm.localScale = new Vector3(-1, 1, 1);
            _fingers = props.Add("MilaOpen", _frame, FieldRig.PartnerLayer);
            _hold = props.Add("MilaClasp", _frame, FieldRig.PartnerLayer);
            Hide();
        }

        public bool IsVisible => _frame.gameObject.activeInHierarchy;
        public bool IsHolding => _hold.gameObject.activeInHierarchy;
        public Vector3 Wrist => _glove.position;

        public void Hide()
        {
            if (_frame.gameObject.activeSelf)
            {
                _frame.gameObject.SetActive(false);
            }
        }

        public void Show(bool isLiftingPlayer, Vector3 chest, float phase, float reach, float pull, float release)
        {
            _frame.gameObject.SetActive(true);
            float high = -.136f;
            float low = -.228f;
            if (isLiftingPlayer == false)
            {
                high = .083f;
                low = -.168f;
            }

            float tension = reach * (1 - release);
            float tremble = Mathf.Sin(phase * 52) * tension;
            float height = Mathf.Lerp(low, high, pull) + tremble * .005f;
            var near = new Vector3(.039f, height, .426f + .041f * reach - .09f * pull);
            Vector3 flat = Vector3.ProjectOnPlane(_eye.position - _frame.position, Vector3.up);
            near.z -= Mathf.Max(0, 1.071f - flat.magnitude) * .735f;
            var center = chest + near;
            var shot = _frame.InverseTransformPoint(_eye.position);
            Vector3 forearm = shot + new Vector3(.225f, -.294f, .061f);
            var grip = Quaternion.Euler(12 - pull * 23, -9 - 5 * pull, -46 + pull * 17);
            Vector3 wait = Vector3.Lerp(shot, center, .393f) + new Vector3(.103f, -.296f, 0);
            Vector3 wrist = Vector3.Lerp(wait, center, tension);
            Vector3 hand = wrist + grip * Vector3.forward * .038f;
            Quaternion angle = Quaternion.Euler(-2 - 12 * pull, 171, -74 - pull * 24);
            _glove.SetLocalPositionAndRotation(hand, angle);
            Vector3 length = hand - forearm;
            _sleeve.SetLocalPositionAndRotation(hand, Quaternion.LookRotation(length));
            _sleeve.localScale = new Vector3(.863f, .863f, length.magnitude / .48f);
            bool isClosed = tension > .935f;
            _hold.gameObject.SetActive(isClosed);
            _fingers.gameObject.SetActive(isClosed == false);
            Vector3 socket = chest + Vector3.right * .114f;
            Vector3 origin = chest + new Vector3(.183f, -.284f, .227f);
            Vector3 fingers = new Vector3(.064f, -.029f, -.061f);

            if (isClosed)
            {
                _hold.SetLocalPositionAndRotation(wrist, grip);
                _right.ReachFor(socket, _hold.TransformPoint(fingers), -.176f);
            }
            else
            {
                Vector3 contact = Vector3.Lerp(origin, center + grip * fingers, tension);
                Quaternion open = Quaternion.Euler(-7 + 34 * tension, -31 - 12 * tension, 41 - 29 * tension);
                _fingers.SetLocalPositionAndRotation(contact, open);
                _right.ReachFor(socket, _fingers.position, -.149f);
            }

            float second = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.525f, 1, tension));
            var rest = new Vector3(-.211f, -.269f, .226f);
            var support = new Vector3(-.091f, -.065f, -.039f);
            Vector3 palm = Vector3.Lerp(chest + rest, center + support, second);
            Quaternion spin = Quaternion.Euler(-18 + second * 7, 17 + 27 * second, -61 + second * 43);
            _palm.SetLocalPositionAndRotation(palm, spin);
            _left.ReachFor(chest - Vector3.right * .114f, _palm.position, -.206f);
        }
    }
}

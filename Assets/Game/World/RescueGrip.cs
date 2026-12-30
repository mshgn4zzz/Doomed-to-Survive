using UnityEngine;

namespace Landing.World
{
    public class RescueGrip : IHandAction
    {
        private readonly Transform _frame;
        private readonly Transform _eye;
        private readonly Transform _glove;
        private readonly Transform _sleeve;

        public RescueGrip(PropLibrary props, Transform rig, Transform eye)
        {
            _frame = new GameObject("Player • steadying a fall").transform;
            _frame.SetParent(rig, false);
            _eye = eye;
            _glove = props.Add("OpenPalm", _frame, FieldRig.PartnerLayer);
            _glove.localScale = Vector3.one * .922f;
            _sleeve = props.Add("Sleeve", _frame, FieldRig.PartnerLayer);
            Hide();
        }

        public bool IsVisible => _frame.gameObject.activeInHierarchy;
        public bool IsHolding { get; private set; }
        public Vector3 Wrist => _glove.position;
        public Vector3 Palm { get; private set; }

        public void Hide()
        {
            _frame.gameObject.SetActive(false);
            IsHolding = false;
        }

        public void Show(Vector3 palm, float reach, float pull, float release)
        {
            _frame.gameObject.SetActive(true);
            float tension = reach * (1 - release);
            IsHolding = tension > .935f;
            Palm = palm;
            Vector3 target = _frame.InverseTransformPoint(palm);
            Vector3 eye = _frame.InverseTransformPoint(_eye.position);
            Vector3 forearm = eye + new Vector3(.225f, -.294f, .061f);
            Vector3 wait = Vector3.Lerp(eye, target, .393f) + new Vector3(.103f, -.296f, 0);
            Quaternion angle = Quaternion.Euler(-2 - 12 * pull, 171, -74 - pull * 24);
            Vector3 grip = target + new Vector3(.039f, -.052f, .038f);
            Vector3 hand = Vector3.Lerp(wait, grip, tension);
            _glove.SetLocalPositionAndRotation(hand, angle);
            Vector3 length = hand - forearm;
            _sleeve.SetLocalPositionAndRotation(hand, Quaternion.LookRotation(length));
            _sleeve.localScale = new Vector3(.863f, .863f, length.magnitude / .48f);
        }
    }
}

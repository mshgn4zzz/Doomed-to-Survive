using UnityEngine;

namespace Landing.World
{
    public class TalkingHands
    {
        private readonly Transform _wrist;
        private readonly MilaArm _arm;
        private readonly float _side;
        private readonly Transform[] _shapes = new Transform[4];
        private Transform _visible;

        public TalkingHands(PropLibrary props, MilaArm arm, Transform root, float side)
        {
            _arm = arm;
            _side = side;
            _wrist = new GameObject("Mila • wrist").transform;
            _wrist.SetParent(root, false);
            _wrist.localScale = new Vector3(side, 1, 1);
            Attach(props, FingerPose.Relaxed, "MilaSoft");
            Attach(props, FingerPose.Fist, "MilaTense");
            Attach(props, FingerPose.Pointing, "MilaPoint");
            Attach(props, FingerPose.Spread, "MilaOpen");
        }

        public Vector3 Position => _wrist.position;
        public float Bend { get; private set; }

        public void Place(Vector3 shoulder, HandGesture gesture)
        {
            Transform shape = _shapes[(int)gesture.Shape];
            if (_visible != shape)
            {
                if (_visible != null)
                {
                    _visible.gameObject.SetActive(false);
                }

                shape.gameObject.SetActive(true);
                _visible = shape;
            }

            _wrist.localPosition = shoulder + gesture.Wrist;
            _arm.ReachFor(shoulder + Vector3.right * (.128f * _side), _wrist.position, gesture.Elbow);

            Vector3 forearm = _wrist.position - _arm.Elbow;
            Vector3 direction = _wrist.parent.InverseTransformDirection(forearm.normalized);
            Vector3 target = gesture.Rotation * Vector3.forward;
            Vector3 legal = Vector3.RotateTowards(direction, target, 39 * Mathf.Deg2Rad, 0);
            _wrist.localRotation = Quaternion.FromToRotation(target, legal) * gesture.Rotation;
            Bend = Vector3.Angle(forearm, _wrist.forward);
        }

        private void Attach(PropLibrary props, FingerPose kind, string mesh)
        {
            Transform hand = props.Add(mesh, _wrist, FieldRig.PartnerLayer);
            hand.gameObject.SetActive(false);
            _shapes[(int)kind] = hand;
        }
    }
}

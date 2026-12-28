using UnityEngine;

namespace Landing.World
{
    public class MilaArm
    {
        private const float UpperLength = .304f;
        private const float ForearmLength = .266f;
        private readonly Transform _upper;
        private readonly Transform _forearm;
        private readonly Transform _frame;
        private readonly float _side;

        public MilaArm(PropLibrary props, Transform frame, float side)
        {
            _frame = frame;
            _side = side;
            _upper = props.Add("MilaUpper", frame, FieldRig.PartnerLayer);
            _forearm = props.Add("MilaForearm", frame, FieldRig.PartnerLayer);
        }

        public Vector3 Elbow => _forearm.position;
        public float Reach { get; private set; }

        public void ReachFor(Vector3 socket, Vector3 hand, float spread, float raise = 0)
        {
            Vector3 shoulder = _frame.TransformPoint(socket);
            Vector3 offset = hand - shoulder;
            float distance = Mathf.Max(.001f, offset.magnitude);
            Vector3 direction = offset / distance;
            var hint = new Vector3(_side * (.5f + spread + .61f * raise), -1 + 1.86f * raise, -.356f);
            Vector3 away = Vector3.ProjectOnPlane(_frame.TransformDirection(hint), direction);

            if (away.sqrMagnitude < .0001f)
            {
                away = Vector3.ProjectOnPlane(_frame.right * _side, direction);
            }

            Reach = distance / (UpperLength + ForearmLength);
            float scale = Mathf.Max(1, Reach * 1.012f);
            float upper = UpperLength * scale;
            float lower = ForearmLength * scale;
            float along = (distance * distance + upper * upper - lower * lower) / (2 * distance);
            float outward = Mathf.Sqrt(Mathf.Max(0, upper * upper - along * along));
            Vector3 elbow = shoulder + direction * along + away.normalized * outward;
            Bind(_upper, shoulder, elbow, UpperLength);
            Bind(_forearm, elbow, hand, ForearmLength);
        }

        private void Bind(Transform segment, Vector3 start, Vector3 end, float size)
        {
            Vector3 axis = end - start;
            Vector3 right = _frame.right;
            Vector3 up = Vector3.Cross(axis.normalized, right);

            if (up.sqrMagnitude < .001f)
            {
                up = _frame.forward;
            }

            segment.SetPositionAndRotation(start, Quaternion.LookRotation(axis, up));
            segment.localScale = new Vector3(1, 1, axis.magnitude / size);
        }
    }
}

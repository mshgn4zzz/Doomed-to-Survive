using UnityEngine;

namespace Landing.World
{
    public class PlayerSleeve
    {
        private const float ClothLength = .48f;
        private const float UpperLength = .329f;
        private const float ForearmLength = .291f;
        private const float ReachLimit = UpperLength + ForearmLength - .073f;
        private readonly Transform _eye;
        private readonly Transform _forearm;
        private readonly Transform _upper;
        private readonly float _side;

        public PlayerSleeve(PropLibrary props, Transform root, bool isLeft)
            : this(props, root, root, isLeft, FieldRig.ModelLayer)
        {
        }

        public PlayerSleeve(PropLibrary props, Transform root, Transform eye, bool isLeft,
            int layer = FieldRig.PartnerLayer)
        {
            _eye = eye;
            _side = 1;
            if (isLeft)
            {
                _side = -1;
            }

            _forearm = props.Add("Sleeve", root, layer, layer == FieldRig.ModelLayer);
            _upper = props.Add("Sleeve", root, layer, layer == FieldRig.ModelLayer);
        }

        public Vector3 Elbow { get; private set; }

        public void Show(bool isVisible)
        {
            _forearm.gameObject.SetActive(isVisible);
            _upper.gameObject.SetActive(isVisible);
        }

        public void Reach(Transform glove, Vector3 socket, float size)
        {
            Vector3 shoulder = _eye.TransformPoint(_side * .167f, -.253f, -.008f);
            glove.localScale = Vector3.one * size;
            Vector3 offset = glove.TransformVector(socket);
            Vector3 reach = glove.position + offset - shoulder;
            float fit = Mathf.Lerp(.88f, .696f, Mathf.InverseLerp(.541f, 1.115f, reach.magnitude));
            glove.localScale = Vector3.one * (size * fit);
            glove.position = Project(glove.position, shoulder - offset * fit);
            Bend(shoulder, glove.TransformPoint(socket), .859f * fit, Vector3.zero);
        }

        public void OfferWrist(Transform hand)
        {
            Vector3 shoulder = _eye.TransformPoint(_side * .186f, -.243f, .157f);
            Vector3 turn = _eye.TransformDirection(_side * .84f, -.773f, -.17f);
            hand.localScale = Vector3.one * .71f;
            hand.position = Project(hand.position, shoulder);
            Bend(shoulder, hand.position, .614f, turn);
        }

        public void Hold(Vector3 position, float width, Vector3 guide = default)
        {
            Vector3 shoulder = _eye.TransformPoint(_side * .178f, -.234f, -.044f);
            Vector3 cuff = Project(position, shoulder);
            float scale = (cuff - _eye.position).magnitude / Mathf.Max(.001f, (position - _eye.position).magnitude);
            Bend(shoulder, cuff, width * Mathf.Clamp(scale, .6f, 1), guide);
        }

        private Vector3 Project(Vector3 point, Vector3 centre)
        {
            if ((point - centre).sqrMagnitude <= ReachLimit * ReachLimit)
            {
                return point;
            }

            Vector3 ray = (point - _eye.position).normalized;
            Vector3 pivot = centre - _eye.position;
            float along = Vector3.Dot(ray, pivot);
            float across = pivot.sqrMagnitude - along * along;
            float span = Mathf.Sqrt(Mathf.Max(0, ReachLimit * ReachLimit - across));
            return _eye.position + ray * (along + span);
        }

        private void Bend(Vector3 shoulder, Vector3 wrist, float width, Vector3 guide)
        {
            Vector3 reach = wrist - shoulder;
            Vector3 axis = reach.normalized;
            if (axis == Vector3.zero)
            {
                axis = _eye.forward;
            }

            float length = Mathf.Max(UpperLength - ForearmLength + .001f, reach.magnitude);
            float along = (UpperLength * UpperLength + length * length - ForearmLength * ForearmLength) / (2 * length);
            float height = Mathf.Sqrt(Mathf.Max(0, UpperLength * UpperLength - along * along));
            if (guide == Vector3.zero)
            {
                guide = _eye.TransformDirection(.365f * _side, -1, -.14f);
            }

            Vector3 bend = Vector3.ProjectOnPlane(guide, axis);
            if (bend.sqrMagnitude < .00001f)
            {
                bend = Vector3.ProjectOnPlane(_eye.right * _side, axis);
                if (bend.sqrMagnitude < .00001f)
                {
                    bend = Vector3.ProjectOnPlane(-_eye.up, axis);
                }
            }

            Elbow = shoulder + axis * along + bend.normalized * height;
            Vector3 lower = wrist - Elbow;
            Vector3 upper = shoulder - Elbow;
            _forearm.SetPositionAndRotation(wrist, Quaternion.LookRotation(lower));
            _forearm.localScale = new Vector3(width, width, (lower.magnitude + .026f) / ClothLength);
            _upper.SetPositionAndRotation(shoulder + upper.normalized * .066f, Quaternion.LookRotation(upper));
            _upper.localScale = new Vector3(width, width, (upper.magnitude + .091f) / ClothLength);
        }
    }
}

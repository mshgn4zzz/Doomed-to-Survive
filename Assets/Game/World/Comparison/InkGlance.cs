using UnityEngine;

namespace Landing.World
{
    public class InkGlance
    {
        private readonly InkMount _head;
        private float _relativeSize;
        private readonly DirectionalFrames _views = new DirectionalFrames();

        public InkGlance(ArtLibrary art, InkPatterns patterns)
        {
            _head = new InkMount(art, patterns, "Head");
        }

        public void Reset()
        {
            _views.Reset();
        }

        public void Select(InkFrame frame, PaperActor ink, Vector3 observer)
        {
            _relativeSize = 1;
            if (frame.IsMoving && frame.IsArmed == false)
            {
                _relativeSize = 1 / ink.PoseScale;
            }

            Vector3 direction = ink.Heading;
            Vector3 eye = Vector3.ProjectOnPlane(observer - ink.Pivot.position, Vector3.up);
            if (frame.IsWatching)
            {
                float bearing = Vector3.SignedAngle(direction, eye, Vector3.up);
                float forward = Mathf.InverseLerp(180, 151, Mathf.Abs(bearing));
                float turn = Mathf.Clamp(bearing, -47, 47) * Mathf.SmoothStep(0, 1, forward);
                direction = Quaternion.AngleAxis(turn, Vector3.up) * direction;
            }

            _views.Select(_views.Standing, direction, eye);
        }

        public Sprite Attach(MaterialPropertyBlock properties, bool isFlipped, bool isRelief, InkPiece head)
        {
            string portrait = _views.Standing[_views.Column];
            float scale = Mathf.Clamp((1 - head.Offset.y) / .237f, .971f * _relativeSize, 1.028f * _relativeSize);
            return _head.Attach(properties, portrait, isFlipped != _views.IsMirrored, isRelief,
                size: Vector2.one * scale);
        }
    }
}

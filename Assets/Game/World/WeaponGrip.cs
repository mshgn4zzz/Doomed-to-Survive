using UnityEngine;

namespace Landing.World
{
    public class WeaponGrip
    {
        private readonly Transform _camera;
        private readonly PlayerSleeve _leftArm;
        private readonly PlayerSleeve _rightArm;
        private readonly Transform _trigger;
        private readonly Transform _fist;
        private readonly Transform[] _shapes;
        private Transform _current;

        public WeaponGrip(PropLibrary props, Transform camera, Transform grip)
        {
            _camera = camera;
            _leftArm = new PlayerSleeve(props, camera, true);
            _rightArm = new PlayerSleeve(props, camera, false);
            _trigger = props.Add("TriggerPalm", grip, FieldRig.ModelLayer, true);
            _fist = props.Add("Fist", grip, FieldRig.ModelLayer, true);
            _shapes = new Transform[(int)GripShape.Brace + 1];
            Add(props, grip, GripShape.Support, "Support");
            Add(props, grip, GripShape.Magazine, "MagazineGrip");
            Add(props, grip, GripShape.Feed, "FeedShell");
            Add(props, grip, GripShape.Rack, "Pinch");
            Add(props, grip, GripShape.Brace, "Fist");
            _shapes[(int)GripShape.Brace].name = "Brace";
        }

        public void Place(HandPose pose, bool isMelee, bool isVisible)
        {
            _trigger.gameObject.SetActive(isMelee == false);
            _fist.gameObject.SetActive(isMelee);
            _rightArm.Show(isVisible);
            _leftArm.Show(pose.Left != GripShape.Free && isVisible);

            if (isVisible == false)
            {
                return;
            }

            var elbow = new Vector3(.35f, -.49f, -.182f);

            if (isMelee)
            {
                PlaceSleeve(_rightArm, _fist, new Vector3(.047f, -.027f, -.058f), elbow);
            }
            else
            {
                PlaceSleeve(_rightArm, _trigger, new Vector3(.045f, -.029f, -.078f), elbow);
            }

            Transform shown = _shapes[(int)pose.Left];

            if (_current != shown)
            {
                if (_current != null)
                {
                    _current.gameObject.SetActive(false);
                }

                _current = shown;

                if (_current != null)
                {
                    _current.gameObject.SetActive(true);
                }
            }

            if (_current == null)
            {
                return;
            }

            _current.localPosition = pose.Support;
            _current.localRotation = pose.SupportSpin;
            _current.localScale = Vector3.one * pose.SupportScale;
            Vector3 socket = new Vector3(-.052f, -.059f, -.054f);

            switch (pose.Left)
            {
                case GripShape.Magazine:
                    socket = new Vector3(-.077f, -.044f, -.048f);
                    break;

                case GripShape.Feed:
                    socket = new Vector3(.058f, -.061f, -.079f);
                    break;

                case GripShape.Rack:
                    _current.localScale = new Vector3(-1, 1, 1) * pose.SupportScale;
                    socket = new Vector3(.119f, -.046f, -.067f);
                    break;

                case GripShape.Brace:
                    _current.localScale = new Vector3(-1, 1, 1) * pose.SupportScale;
                    socket = new Vector3(.047f, -.028f, -.062f);
                    break;
            }

            PlaceSleeve(_leftArm, _current, socket, new Vector3(-.314f, -.53f, -.16f));
        }

        private void Add(PropLibrary props, Transform grip, GripShape shape, string model)
        {
            Transform hand = props.Add(model, grip, FieldRig.ModelLayer, true);
            hand.gameObject.SetActive(false);
            _shapes[(int)shape] = hand;
        }

        private void PlaceSleeve(PlayerSleeve arm, Transform hand, Vector3 socket, Vector3 elbow)
        {
            Vector3 grip = hand.TransformPoint(socket);
            Vector3 point = Vector3.Lerp(_camera.TransformPoint(elbow), grip, .965f);
            float width = .851f * Mathf.Lerp(.541f, 1, Mathf.InverseLerp(.235f, 1, hand.parent.localScale.x));
            arm.Hold(point, width);
        }
    }
}

using System;
using UnityEngine;

namespace Landing.World
{
    public class StudyFloor
    {
        public const float ViewDistance = 2.58f;
        private const float StartOffset = 1.12f;
        private const float FocusHeight = .94f;
        private const float HalfSpacing = .58f;
        private const float FloorClearance = .003f;
        private readonly MilaIllustration _illustration;
        private readonly MilaSculpture _model;
        private readonly Vector3 _left;
        private readonly Vector3 _right;
        private StudyLayout _layout;
        private float _yaw = -1;

        public StudyFloor(FieldRig field, MilaIllustration illustration, MilaSculpture model)
        {
            _illustration = illustration;
            _model = model;
            Physics.SyncTransforms();
            ViewingPoint = field.Spawn + Vector3.back * StartOffset;
            Centre = FindFloor(ViewingPoint + Vector3.forward * ViewDistance);
            FocusPoint = Centre + Vector3.up * FocusHeight;
            _left = FindFloor(Centre - Vector3.right * HalfSpacing);
            _right = FindFloor(Centre + Vector3.right * HalfSpacing);
            AddBody(Illustration);
            AddBody(Model);
        }

        public Vector3 Centre { get; }
        public Vector3 ViewingPoint { get; }
        public Vector3 FocusPoint { get; }
        public Transform Illustration => _illustration.Transform;
        public Transform Model => _model.Transform;

        public void Show(StudyPlayback playback, Vector3 observer)
        {
            if (_layout != playback.Layout || _yaw != playback.Yaw)
            {
                _layout = playback.Layout;
                _yaw = playback.Yaw;
                PlacePair();
            }

            _illustration.Show(playback, observer);
            _model.Show(playback);
        }

        public void Reset()
        {
            _illustration.Reset();
        }

        private void PlacePair()
        {
            Vector3 flat = Centre;
            Vector3 solid = Centre;

            if (_layout == StudyLayout.Pair)
            {
                flat = _left;
                solid = _right;
            }

            Quaternion pose = Quaternion.Euler(0, 180f + _yaw, 0);
            Illustration.SetPositionAndRotation(flat, pose);
            Model.SetPositionAndRotation(solid, pose);
        }

        private void AddBody(Transform target)
        {
            target.gameObject.layer = FieldRig.PartnerLayer;
            var body = target.gameObject.AddComponent<CapsuleCollider>();
            body.height = 1.65f;
            body.radius = .21f;
            body.center = Vector3.up * (body.height * .5f);
        }

        private Vector3 FindFloor(Vector3 location)
        {
            if (Physics.Raycast(location + Vector3.up, Vector3.down, out RaycastHit hit, 2f, FieldRig.BuildingMask,
                QueryTriggerInteraction.Ignore) == false)
            {
                throw new InvalidOperationException("The comparison position must be on the playground floor.");
            }

            return hit.point + Vector3.up * FloorClearance;
        }
    }
}

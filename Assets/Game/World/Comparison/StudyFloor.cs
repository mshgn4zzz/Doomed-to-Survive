using System;
using UnityEngine;

namespace Landing.World
{
    public class StudyFloor
    {
        public const float ViewDistance = 2.58f;
        private const float StartOffset = 1.12f;
        private readonly MilaIllustration _illustration;
        private readonly CapsuleCollider _body;

        public StudyFloor(FieldRig field, MilaIllustration illustration)
        {
            _illustration = illustration;
            Physics.SyncTransforms();
            ViewingPoint = field.Spawn + Vector3.back * StartOffset;
            Vector3 point = ViewingPoint + Vector3.forward * ViewDistance;
            if (Physics.Raycast(point + Vector3.up, Vector3.down, out RaycastHit hit, 2f, FieldRig.BuildingMask,
                QueryTriggerInteraction.Ignore) == false)
            {
                throw new InvalidOperationException("The comparison position must be on the playground floor.");
            }

            Centre = hit.point + Vector3.up * .003f;
            Illustration.position = Centre;
            Illustration.gameObject.layer = FieldRig.PartnerLayer;
            _body = Illustration.gameObject.AddComponent<CapsuleCollider>();
            _body.radius = .21f;
        }

        public Vector3 Centre { get; }
        public Vector3 ViewingPoint { get; }
        public Vector3 FocusPoint => Centre + Vector3.up * .94f;
        public Transform Illustration => _illustration.Transform;

        public void Show(StudyPlayback playback, Vector3 observer)
        {
            Illustration.rotation = Quaternion.Euler(0, 180f + playback.Yaw, 0);
            float height = 1.7f;

            if (playback.Motion == StudyMotion.Crouch)
            {
                height = 1.12f;
            }
            else if (playback.Motion == StudyMotion.Sneak)
            {
                height = 1.28f;
            }

            if (_body.height != height)
            {
                _body.height = height;
                _body.center = Vector3.up * (height * .5f);
            }

            _illustration.Show(playback, observer);
        }

        public void Reset()
        {
            _illustration.Reset();
        }
    }
}

using System;
using UnityEngine;

namespace Landing.World
{
    public sealed class MilaIllustration : IDisposable
    {
        private readonly PaperActor _ink;

        public MilaIllustration(ArtLibrary art)
        {
            Transform = new GameObject("Mila • ink").transform;
            _ink = new PaperActor(art, Transform, 1.77f, "Idle", true);
        }

        public Transform Transform { get; }
        public int ViewIndex => _ink.Views.Index;
        public SpriteRenderer Surface => _ink.Surface;

        public void Reset()
        {
            _ink.Views.Reset();
        }

        public void Show(StudyPlayback playback, Vector3 observer)
        {
            string[] row = DirectionalFrames.Standing;
            float height = 1;
            string expression = null;
            Vector3 forward = Transform.forward;
            switch (playback.Motion)
            {
                case StudyMotion.Walk:
                    row = DirectionalFrames.Walking[playback.Sample];
                    height = .982f;
                    break;
                case StudyMotion.Listen:
                    forward = Quaternion.AngleAxis(playback.ListenYaw, Vector3.up) * forward;
                    expression = playback.Expression;
                    break;
                case StudyMotion.Crouch:
                    row = DirectionalFrames.Crouch;
                    height = .646f;
                    break;
            }

            _ink.ShowDirection(row, forward, observer, height, expression, playback.Relief);
        }

        public void Dispose()
        {
            if (Transform != null)
            {
                UnityEngine.Object.Destroy(Transform.gameObject);
            }
        }
    }
}

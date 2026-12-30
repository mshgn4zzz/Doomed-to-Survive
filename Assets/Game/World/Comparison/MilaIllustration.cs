using System;
using UnityEngine;

namespace Landing.World
{
    public class MilaIllustration : IDisposable
    {
        private readonly MilaLayers _layers;
        private readonly PaperActor _ink;
        private readonly MilaGait _gait;
        private readonly StudyRoutines _routines;
        private StudyMotion _previous;

        public MilaIllustration(ArtLibrary art, PropLibrary props, FieldRig rig)
        {
            Transform = new GameObject("Mila • ink").transform;
            _ink = new PaperActor(art, Transform, 1.77f, "Idle", true);
            _gait = new MilaGait(_ink);
            _layers = new MilaLayers(_ink, art);
            Poses = new MilaPoses(props, _ink, rig.Camera.transform);
            _routines = new StudyRoutines(Poses);
            _ink.ObserveFrom(rig.Camera.transform);
        }

        public Transform Transform { get; }
        public MilaPoses Poses { get; }
        public int ViewIndex => _ink.Views.Index;
        public SpriteRenderer Surface => _ink.Surface;

        public void Reset()
        {
            _layers.SetEnabled(false);
            Poses.Reset();
            _ink.Views.Reset();
            _routines.Reset();
        }

        public void Show(StudyPlayback playback, Vector3 observer)
        {
            DrawPose(playback, observer);
            _layers.SetEnabled(playback.IsLayered);
            var frame = new InkFrame(_ink, Poses, playback.Seconds, playback.Relief, playback.IsSeparated,
                playback.IsWatching);
            _layers.Draw(frame, observer);
        }

        public void Dispose()
        {
            _layers.Dispose();
            if (Transform != null)
            {
                UnityEngine.Object.Destroy(Transform.gameObject);
            }
        }

        private void DrawPose(StudyPlayback playback, Vector3 observer)
        {
            if (_previous != playback.Motion)
            {
                _previous = playback.Motion;
                Poses.Reset();
                _routines.Reset();
            }

            if (playback.IsFieldPage)
            {
                _routines.Play(playback, Transform.position, Transform.forward);
                return;
            }

            string[] row = _ink.Views.Standing;
            float height = 1;
            string expression = null;
            Vector3 forward = Transform.forward;
            switch (playback.Motion)
            {
                case StudyMotion.Walk:
                case StudyMotion.Run:
                case StudyMotion.Sneak:
                    _gait.Draw(forward, observer, playback.Phase, playback.Motion == StudyMotion.Run,
                        playback.Motion == StudyMotion.Sneak, playback.Relief, isLayered: playback.IsLayered);
                    return;

                case StudyMotion.Listen:
                    forward = Quaternion.AngleAxis(playback.ListenYaw, Vector3.up) * forward;
                    expression = playback.Expression;
                    break;

                case StudyMotion.Pistol:
                case StudyMotion.Carbine:
                case StudyMotion.Escort:
                case StudyMotion.Switch:
                    Poses.Preview(playback, Transform.position + forward * 12 + Vector3.up * 1.33f);
                    return;

                case StudyMotion.Crouch:
                    row = _ink.Views.Crouch;
                    height = .646f;
                    break;
            }

            _ink.ShowDirection(row, forward, observer, height, expression, playback.Relief);
        }
    }
}

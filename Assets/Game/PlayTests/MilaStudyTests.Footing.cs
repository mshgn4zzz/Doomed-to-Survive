#if UNITY_EDITOR
using System.Collections;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Landing.PlayTests
{
    public partial class MilaStudyTests
    {
        private const int BootSize = 256;

        [UnityTest]
        public IEnumerator KeepBothBootsOverTheSameGroundAsTheObserverCircles()
        {
            yield return OpenMap();
            const int InkLayer = 30;
            Transform ink = _sprite.Surface.transform;
            int layer = ink.gameObject.layer;
            var camera = new GameObject("Mila • planted feet").AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.aspect = 1;
            camera.orthographicSize = .56f;
            camera.cullingMask = 1 << InkLayer;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.magenta;
            ink.gameObject.layer = InkLayer;
            try
            {
                CheckFooting(camera, StudyMotion.Pose, false);
                CheckFooting(camera, StudyMotion.Crouch, false);
                CheckFooting(camera, StudyMotion.Pistol, false);
                CheckFooting(camera, StudyMotion.Carbine, false);
                CheckFooting(camera, StudyMotion.Pistol, true);
                CheckFooting(camera, StudyMotion.Carbine, true);
            }
            finally
            {
                ink.gameObject.layer = layer;
                Object.Destroy(camera.gameObject);
            }
        }

        private void CheckFooting(Camera camera, StudyMotion motion, bool isAiming)
        {
            Transform model = _floor.Illustration;
            var playback = new StudyPlayback();
            playback.Advance(new FieldInput { Selected = (int)motion + 1 }, 0);
            _sprite.Reset();
            float halfWidth = .191f;
            if (motion == StudyMotion.Pose || motion == StudyMotion.Crouch)
            {
                halfWidth = .09f;
            }

            Vector3 ground = _floor.Centre - model.forward * .034f;
            Vector3 ankle = ground + Vector3.up * .076f;
            Vector3 step = model.right * halfWidth;
            Vector3 target = model.position + model.forward * 10 + Vector3.up * 1.325f;
            for (int angle = 0; angle < 360; angle += 5)
            {
                Vector3 offset = Quaternion.Euler(0, angle, 0) * model.forward;
                Vector3 eye = _floor.Centre + offset * 2.85f + Vector3.up * 1.65f;
                camera.transform.position = eye;
                camera.transform.LookAt(_floor.Centre + Vector3.up * .215f);
                _sight.Eye.position = eye;
                if (isAiming)
                {
                    _sprite.Poses.Aim(target, false, motion == StudyMotion.Carbine, 1);
                }
                else
                {
                    _sprite.Show(playback, eye);
                }

                Color32[] frame = _frame.ReadScene(camera, BootSize);
                int left = CountBoot(camera, frame, ankle - step);
                int right = CountBoot(camera, frame, ankle + step);
                string name = _sprite.Surface.sprite.name;
                string message = $"{name} at {angle}° · ankle coverage {left}, {right}";
                Assert.Greater(Mathf.Min(left, right), 93, message);
                Assert.AreEqual(0, CountBoot(camera, frame, ground - Vector3.up * .265f), name);
            }
        }

        private int CountBoot(Camera camera, Color32[] frame, Vector3 ankle)
        {
            Vector3 point = camera.WorldToViewportPoint(ankle);
            int x = Mathf.FloorToInt(point.x * BootSize);
            int y = Mathf.FloorToInt(point.y * BootSize);
            int count = 0;
            for (int v = y - 5; v <= y + 5; v++)
            {
                for (int u = x - 5; u <= x + 5; u++)
                {
                    if (IsInk(frame[v * BootSize + u], frame[0]))
                    {
                        count++;
                    }
                }
            }

            return count;
        }
    }
}
#endif

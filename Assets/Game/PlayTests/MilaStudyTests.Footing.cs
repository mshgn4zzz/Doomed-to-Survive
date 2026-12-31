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
            Transform ink = _sprite.Surface.transform;
            int layer = ink.gameObject.layer;
            Camera camera = CreateSilhouetteCamera(ink);
            camera.orthographic = true;
            camera.orthographicSize = .56f;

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

        [UnityTest]
        public IEnumerator PlantBothFeetWhenThePlayerLooksDownFromOneStepAway()
        {
            yield return OpenMap();
            Transform surface = _sprite.Surface.transform;
            int original = surface.gameObject.layer;
            Camera camera = CreateSilhouetteCamera(surface);
            camera.fieldOfView = 39;
            try
            {
                foreach (StudyMotion motion in new[] { StudyMotion.Pose, StudyMotion.Crouch, StudyMotion.Pistol,
                    StudyMotion.Carbine })
                {
                    _sprite.Reset();
                    CheckNearFooting(camera, motion);
                    yield return new WaitForSeconds(.119f);
                }
            }
            finally
            {
                surface.gameObject.layer = original;
                Object.Destroy(camera.gameObject);
            }
        }

        private void CheckNearFooting(Camera camera, StudyMotion motion)
        {
            Transform model = _floor.Illustration;
            Vector3 floor = _floor.Centre;
            var playback = new StudyPlayback();
            playback.Advance(new FieldInput { Selected = (int)motion + 1 }, 0);
            for (int angle = 0; angle < 360; angle += 5)
            {
                Vector3 side = Quaternion.Euler(0, angle, 0) * model.forward;
                Vector3 eye = floor + side * 1.31f + Vector3.up * 1.65f;
                camera.transform.position = eye;
                camera.transform.LookAt(floor + Vector3.up * .41f);
                _sight.Eye.position = eye;
                _sprite.Show(playback, eye);
                Color32[] pixels = _frame.ReadScene(camera, BootSize);
                CheckDrawing(camera, pixels, BootSize, 0, .135f);
                string name = _sprite.Surface.sprite.name;
                if (name == "Turn60" || name == "Turn120")
                {
                    CheckCalfContour(camera, pixels, floor, $"{name}, {angle}°");
                }
            }
        }

        private void CheckCalfContour(Camera camera, Color32[] pixels, Vector3 floor, string detail)
        {
            int ankle = Mathf.CeilToInt(camera.WorldToViewportPoint(floor + Vector3.up * .353f).y * BootSize);
            int knee = Mathf.FloorToInt(camera.WorldToViewportPoint(floor + Vector3.up * .691f).y * BootSize);
            int previous = 0;
            int worst = 0;
            for (int y = ankle; y <= knee; y++)
            {
                int first = 0;
                int last = BootSize - 1;
                while (first < last && IsInk(pixels[y * BootSize + first], pixels[0]) == false)
                {
                    first++;
                }

                while (last > first && IsInk(pixels[y * BootSize + last], pixels[0]) == false)
                {
                    last--;
                }

                int width = last - first;
                if (y > ankle)
                {
                    worst = Mathf.Max(worst, Mathf.Abs(previous - width));
                }

                Assert.Greater(width, 10, detail);
                previous = width;
            }

            Assert.LessOrEqual(worst, 7, $"Break in the outline of the shin, {detail}");
        }

        private void CheckFooting(Camera camera, StudyMotion motion, bool isAiming)
        {
            Transform model = _floor.Illustration;
            var playback = new StudyPlayback();
            playback.Advance(new FieldInput { Selected = (int)motion + 1 }, 0);
            _sprite.Reset();
            Vector3 ground = _floor.Centre;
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

                Assert.IsFalse(_sprite.Surface.forceRenderingOff);
                string name = _sprite.Surface.sprite.name;
                Color32[] frame = _frame.ReadScene(camera, BootSize);
                CheckDrawing(camera, frame, BootSize, 0, .159f);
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

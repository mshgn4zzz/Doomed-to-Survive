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
                yield return null;
                CheckFooting(camera, StudyMotion.Pose, false, true);
                CheckFooting(camera, StudyMotion.Crouch, false, true);
                CheckFooting(camera, StudyMotion.Pistol, false, true);
                CheckFooting(camera, StudyMotion.Carbine, false, true);
                CheckFooting(camera, StudyMotion.Pistol, true, true);
                CheckFooting(camera, StudyMotion.Carbine, true, true);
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
                    yield return null;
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
            float radius = .191f;
            if (motion == StudyMotion.Pose || motion == StudyMotion.Crouch)
            {
                radius = .09f;
            }

            Vector3 ankle = floor - model.forward * .034f + Vector3.up * .076f;
            var playback = new StudyPlayback();
            playback.Advance(new FieldInput { Selected = (int)motion + 1 }, 0);
            for (int angle = 0; angle < 360; angle += 5)
            {
                Vector3 side = Quaternion.Euler(0, angle, 0) * model.forward;
                Vector3 eye = floor + side * 1.31f + Vector3.up * 1.65f;
                camera.transform.position = eye;
                camera.transform.LookAt(floor + Vector3.up * .41f);
                _sight.Eye.position = eye;
                Color32[] reference = null;
                for (int mode = 0; mode < 2; mode++)
                {
                    _sprite.Show(playback, eye);
                    Color32[] pixels = _frame.ReadScene(camera, BootSize);
                    int left = CountBoot(camera, pixels, ankle - model.right * radius);
                    int right = CountBoot(camera, pixels, ankle + model.right * radius);
                    string name = _sprite.Surface.sprite.name;
                    string detail = $"{name}, {angle}°, layers {playback.IsLayered}, soles {left}, {right}";
                    if (mode == 0)
                    {
                        reference = pixels;
                    }
                    else
                    {
                        CompareSoles(reference, pixels, detail);
                    }

                    Assert.GreaterOrEqual(Mathf.Min(left, right), 87, detail);
                    if (name == "Turn60" || name == "Turn120")
                    {
                        CheckCalfContour(camera, pixels, floor, detail);
                    }

                    playback.Advance(new FieldInput { IsMap = true }, 0);
                }
            }
        }

        private void CompareSoles(Color32[] original, Color32[] cut, string detail)
        {
            int extra = 0;
            int start = 2 * BootSize + 2;
            int end = BootSize * (BootSize / 2) - 2;
            for (int i = start; i < end; i++)
            {
                if (IsInk(cut[i], cut[0]) == false || IsInk(original[i], original[0]))
                {
                    continue;
                }

                bool isSliver = true;
                for (int row = i - BootSize; row <= i + BootSize; row += BootSize)
                {
                    for (int at = row - 1; at <= row + 1; at++)
                    {
                        if (IsInk(original[at], original[0]))
                        {
                            isSliver = false;
                        }
                    }
                }

                if (isSliver)
                {
                    extra++;
                }
            }

            Assert.LessOrEqual(extra, 5, $"Stray outline between the planted boots, {detail}");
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

        private void CheckFooting(Camera camera, StudyMotion motion, bool isAiming, bool isLayered = false)
        {
            Transform model = _floor.Illustration;
            var playback = new StudyPlayback();
            playback.Advance(new FieldInput { Selected = (int)motion + 1, IsMap = isLayered }, 0);
            if (isLayered && isAiming)
            {
                playback.Advance(default, .605f);
            }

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
                if (isAiming && isLayered == false)
                {
                    _sprite.Poses.Aim(target, false, motion == StudyMotion.Carbine, 1);
                }
                else
                {
                    _sprite.Show(playback, eye);
                }

                if (isLayered)
                {
                    Assert.IsTrue(_sprite.Surface.forceRenderingOff);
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
